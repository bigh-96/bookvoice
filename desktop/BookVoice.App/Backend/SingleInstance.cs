using System.IO.Pipes;
using System.Text;
using System.Text.Json;

namespace BookVoice.App.Backend;

/// <summary>Machine-wide named-pipe activation IPC for the unpackaged desktop shell.</summary>
internal static class SingleInstance
{
    private const string PipeName = "BookVoice.DesktopShell.Activation.v1";
    private const int MaxPayloadBytes = 4 * 1024 * 1024;
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static bool TryForward(string? bookPath)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(
                ".", PipeName, PipeDirection.Out, PipeOptions.Asynchronous);
            pipe.Connect(1500);
            var payload = JsonSerializer.Serialize(new Payload(bookPath), SerializerOptions);
            var bytes = Encoding.UTF8.GetBytes(payload);
            if (bytes.Length > MaxPayloadBytes)
            {
                return false;
            }
            pipe.Write(bytes);
            pipe.Flush();
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static void Listen(Action<string?> callback)
    {
        var thread = new Thread(() =>
        {
            try
            {
                while (true)
                {
                    using var pipe = new NamedPipeServerStream(
                        PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                    pipe.WaitForConnection();
                    using var reader = new StreamReader(pipe, Encoding.UTF8, false, 4096, leaveOpen: true);
                    var payload = reader.ReadToEnd();
                    callback(TryParse(payload));
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        })
        {
            IsBackground = true,
            Name = "BookVoiceActivationListener",
        };
        thread.Start();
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

    private sealed record Payload(string? Book);
}
