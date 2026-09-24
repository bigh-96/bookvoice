using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;

namespace BookVoice.App.Backend;

/// <summary>Per-user activation IPC for the unpackaged desktop shell.</summary>
internal sealed class SingleInstance : IDisposable
{
    private const int MaxPayloadBytes = 4 * 1024 * 1024;
    private const int ForwardTimeoutMilliseconds = 5000;
    private const int ForwardRetryMilliseconds = 100;
    private const int RequestTimeoutMilliseconds = 2000;
    private const PipeOptions SecurePipeOptions = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private readonly Mutex? _primaryMutex;
    private readonly string _pipeName;
    private readonly CancellationTokenSource _shutdown = new();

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
        var mutex = CreateProtectedMutex(mutexName, userSid);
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
        // Global\ shares the election across terminal sessions; the SID keeps
        // identities separate. The pipe remains CurrentUserOnly.
        return (
            $@"Global\BookVoice.DesktopShell.Primary.{userSid}",
            $"BookVoice.Activation.{userSid}.v2");
    }


    private static Mutex CreateProtectedMutex(string name, string userSid)
    {
        var security = new MutexSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new MutexAccessRule(
            new SecurityIdentifier(userSid),
            MutexRights.FullControl,
            AccessControlType.Allow));
        security.AddAccessRule(new MutexAccessRule(
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            MutexRights.FullControl,
            AccessControlType.Allow));
        return MutexAcl.Create(false, name, out _, security);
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
        while (Environment.TickCount64 < deadline && !_shutdown.IsCancellationRequested)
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
            _ = Task.Run(() => ListenLoopAsync(callback));
        }
    }

    private async Task ListenLoopAsync(Action<string?> callback)
    {
        while (!_shutdown.IsCancellationRequested)
        {
            try
            {
                using var pipe = new NamedPipeServerStream(
                    _pipeName,
                    PipeDirection.In,
                    NamedPipeServerStream.MaxAllowedServerInstances,
                    PipeTransmissionMode.Byte,
                    SecurePipeOptions);
                await pipe.WaitForConnectionAsync(_shutdown.Token);
                if (_shutdown.IsCancellationRequested)
                {
                    return;
                }
                using var request = CancellationTokenSource.CreateLinkedTokenSource(_shutdown.Token);
                request.CancelAfter(RequestTimeoutMilliseconds);
                var payload = await ReadPayloadAsync(pipe, request.Token);
                if (payload is not null)
                {
                    callback(TryParse(payload));
                }
            }
            catch (OperationCanceledException) when (_shutdown.IsCancellationRequested)
            {
                return;
            }
            catch (OperationCanceledException)
            {
                ShellLog.Write("single-instance activation request timed out");
            }
            catch (InvalidDataException)
            {
                ShellLog.Write("single-instance activation request exceeded the payload limit");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                ShellLog.Write($"single-instance activation listener error: {ex.Message}");
            }
        }
    }

    internal static async Task<string?> ReadPayloadAsync(Stream stream, CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];
        using var payload = new MemoryStream(capacity: 8192);
        while (true)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(), cancellationToken);
            if (read == 0)
            {
                return Encoding.UTF8.GetString(payload.GetBuffer(), 0, checked((int)payload.Length));
            }
            if (payload.Length + read > MaxPayloadBytes)
            {
                throw new InvalidDataException("Activation payload exceeds the size limit.");
            }
            await payload.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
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
        _shutdown.Cancel();
        _primaryMutex?.ReleaseMutex();
        _primaryMutex?.Dispose();
        _shutdown.Dispose();
    }


    private sealed record Payload(string? Book);
}
