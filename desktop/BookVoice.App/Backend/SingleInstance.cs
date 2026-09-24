using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace BookVoice.App.Backend;

/// <summary>Per-user activation IPC for the unpackaged desktop shell.</summary>
internal sealed class SingleInstance : IDisposable
{
    private const int MaxPayloadBytes = 4 * 1024 * 1024;
    private const int ForwardTimeoutMilliseconds = 5000;
    private const int ForwardRetryMilliseconds = 100;
    private const PipeOptions SecurePipeOptions = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly Mutex? _primaryMutex;
    private readonly string _pipeName;
    private volatile bool _stopping;

    private SingleInstance(Mutex? primaryMutex, string pipeName)
    {
        _primaryMutex = primaryMutex;
        _pipeName = pipeName;
    }

    /// <summary>Returns the primary lease, or a secondary that can forward an activation.</summary>
    public static SingleInstance Acquire()
    {
        using var current = WindowsIdentity.GetCurrent();
        var userSid = current.User?.Value
            ?? throw new InvalidOperationException("The current Windows user SID is unavailable.");
        var (mutexName, pipeName) = GetIdentityNames(userSid);
        var mutex = new Mutex(initiallyOwned: false, mutexName, out _);
        var isPrimary = false;
        try
        {
            isPrimary = mutex.WaitOne(TimeSpan.Zero);
        }
        catch (AbandonedMutexException)
        {
            // Windows grants ownership to the waiter that observes abandonment.
            ShellLog.Write("single-instance election recovered an abandoned primary mutex");
            isPrimary = true;
        }
        return new SingleInstance(isPrimary ? mutex : null, pipeName);
    }

    internal static (string MutexName, string PipeName) GetIdentityNames(string userSid)
    {
        // Local\ limits the mutex to the current terminal session. Including
        // the SID prevents separate users in that session from contending for
        // the same shell even when their session namespaces overlap.
        return (
            $@"Local\BookVoice.DesktopShell.Primary.{userSid}",
            $"BookVoice.Activation.{userSid}.v2");
    }

    public bool IsPrimary => _primaryMutex is not null;

    /// <summary>
    /// Retries briefly so a second launch cannot race the primary's listener
    /// startup. The caller must exit whether this returns true or false.
    /// </summary>
    public bool TryForward(string? bookPath)
    {
        var payload = JsonSerializer.Serialize(new Payload(bookPath), SerializerOptions);
        var bytes = Encoding.UTF8.GetBytes(payload);
        if (bytes.Length > MaxPayloadBytes)
        {
            ShellLog.Write("single-instance activation failed: payload is too large");
            return false;
        }

        var deadline = Environment.TickCount64 + ForwardTimeoutMilliseconds;
        Exception? lastError = null;
        while (Environment.TickCount64 < deadline && !_stopping)
        {
            try
            {
                using var pipe = new NamedPipeClientStream(
                    ".", _pipeName, PipeDirection.Out, SecurePipeOptions);
                pipe.Connect((int)Math.Max(1, Math.Min(
                    ForwardRetryMilliseconds,
                    deadline - Environment.TickCount64)));
                pipe.Write(bytes);
                pipe.Flush();
                ShellLog.Write("single-instance activation handoff completed");
                return true;
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
            {
                lastError = ex;
                Thread.Sleep(ForwardRetryMilliseconds);
            }
        }

        ShellLog.Write($"single-instance activation handoff failed: {lastError?.Message ?? "timed out"}");
        return false;
    }

    public void Listen(Action<string?> callback)
    {
        if (!IsPrimary)
        {
            throw new InvalidOperationException("Only the primary shell can listen for activations.");
        }
        for (var slot = 0; slot < 2; slot++)
        {
            var thread = new Thread(() => ListenLoop(callback))
            {
                IsBackground = true,
                Name = $"BookVoiceActivationListener{slot + 1}",
            };
            thread.Start();
        }
    }

    private void ListenLoop(Action<string?> callback)
    {
        while (!_stopping)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(
                    _pipeName,
                    PipeDirection.In,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte,
                    SecurePipeOptions);
                pipe.WaitForConnection();
                if (_stopping)
                {
                    continue;
                }
                using var reader = new StreamReader(pipe, Encoding.UTF8, false, 4096, leaveOpen: true);
                var payload = reader.ReadToEnd();
                callback(TryParse(payload));
            }
            catch (Exception ex) when (!_stopping && ex is IOException or UnauthorizedAccessException)
            {
                ShellLog.Write($"single-instance activation listener error: {ex.Message}");
            }
        }
    }

    internal static string? TryParse(string payload)
    {
        if (Encoding.UTF8.GetByteCount(payload) > MaxPayloadBytes)
        {
            return null;
        }
        try
        {
            using var document = JsonDocument.Parse(payload);
            return document.RootElement.TryGetProperty("book", out var value)
                && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Dispose()
    {
        _stopping = true;
        _primaryMutex?.ReleaseMutex();
        _primaryMutex?.Dispose();
    }

    private sealed record Payload(string? Book);
}
