using BookVoice.App.Backend;
using Xunit;

public sealed class DesktopPolicyTests
{
    [Fact]
    public void Activation_payload_finds_quoted_book_path()
    {
        var path = Path.Combine(Path.GetTempPath(), $"bookvoice-{Guid.NewGuid():N}.bookvoice");
        File.WriteAllText(path, "fixture");
        try
        {
            var commandLine = $"--port 8756 \"{path}\"";
            Assert.Equal(path, ActivationPayload.FindBookPath(commandLine));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Secure_pipe_payload_parses_book_and_rejects_malformed_json()
    {
        Assert.Equal(@"C:\books\My Book.bookvoice", SingleInstance.TryParse("{\"book\":\"C:\\\\books\\\\My Book.bookvoice\"}"));
        Assert.Null(SingleInstance.TryParse("not-json"));
    }

    [Fact]
    public void Single_instance_identity_is_secure_global_per_user()
    {
        var first = SingleInstance.GetIdentityNames("S-1-5-21-1000");
        var second = SingleInstance.GetIdentityNames("S-1-5-21-2000");
        Assert.StartsWith(@"Global\", first.MutexName, StringComparison.Ordinal);
        Assert.Equal("BookVoice.Activation.S-1-5-21-1000.v2", first.PipeName);
        Assert.DoesNotContain(first.MutexName, second.MutexName, StringComparison.Ordinal);
        Assert.DoesNotContain(first.PipeName, second.PipeName, StringComparison.Ordinal);
    }

    [Fact]
    public void Abandoned_primary_mutex_is_acquired()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var name = SingleInstance.GetIdentityNames(identity.User!.Value).MutexName;
        var abandoned = new Mutex(false, name);
        var owner = new Thread(() => abandoned.WaitOne());
        owner.Start();
        owner.Join();
        try
        {
            using var recovered = SingleInstance.Acquire();
            Assert.True(recovered.IsPrimary);
        }
        finally
        {
            abandoned.Dispose();
        }
    }

    [Fact]
    public void Pipe_listener_stalled_client_does_not_block_next_activation()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var primary = SingleInstance.Acquire();
                Assert.True(primary.IsPrimary);
                var received = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
                primary.Listen(path => received.TrySetResult(path));
                var pipeName = SingleInstance.GetIdentityNames(CurrentSid()).PipeName;
                using var stalled = new System.IO.Pipes.NamedPipeClientStream(
                    ".", pipeName, System.IO.Pipes.PipeDirection.Out,
                    System.IO.Pipes.PipeOptions.Asynchronous | System.IO.Pipes.PipeOptions.CurrentUserOnly);
                stalled.Connect(5000);
                Assert.True(primary.TryForward(@"C:\books\after-stall.bookvoice"));
                Assert.True(received.Task.Wait(TimeSpan.FromSeconds(3)));
                Assert.Equal(@"C:\books\after-stall.bookvoice", received.Task.Result);
            }
            catch (Exception ex)
            {
                failure = ex;
            }
        });
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            throw failure;
        }
    }

    [Fact]
    public async Task Pipe_reader_rejects_oversized_payload_without_buffering_it()
    {
        using var oversized = new MemoryStream();
        oversized.Write(new byte[4 * 1024 * 1024 + 1]);
        oversized.Position = 0;
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            SingleInstance.ReadPayloadAsync(oversized, CancellationToken.None));
    }

    [Fact]
    public async Task Ui_queue_drops_superseded_generation()
    {
        var queue = new BookVoice.App.UiOperationQueue();
        var first = queue.BeginLatest();
        var second = queue.BeginLatest();
        var ran = new List<int>();
        await queue.RunLatestAsync(first, _ =>
        {
            ran.Add(1);
            return Task.CompletedTask;
        });
        await queue.RunLatestAsync(second, _ =>
        {
            ran.Add(2);
            return Task.CompletedTask;
        });
        Assert.Equal(new[] { 2 }, ran);
    }

    [Fact]
    public void Retry_gate_allows_one_replacement_at_a_time()
    {
        var gate = new BookVoice.App.UiRetryGate();
        Assert.True(gate.TryBegin());
        Assert.False(gate.TryBegin());
        gate.End();
        Assert.True(gate.TryBegin());
    }

    [Theory]
    [InlineData("BookVoice.PreparedBook", true)]
    [InlineData("Other.App", false)]
    [InlineData(null, false)]
    public void Association_only_deletes_owned_default(string? current, bool expected)
    {
        Assert.Equal(expected, FileAssociationPolicy.ShouldRemoveExtension(current));
    }

    [Fact]
    public void Published_error_wins_over_exited_process()
    {
        Assert.Equal(BackendOutcome.Fatal, BackendOutcomePolicy.Classify(true, true, false));
        Assert.Equal(BackendOutcome.Restartable, BackendOutcomePolicy.Classify(true, false, false));
        Assert.True(BackendOutcomePolicy.CanRestart(0, 1));
        Assert.False(BackendOutcomePolicy.CanRestart(1, 1));
        Assert.True(BackendOutcomePolicy.RequiresCleanup(BackendOutcome.Fatal));
        Assert.False(BackendOutcomePolicy.RequiresCleanup(BackendOutcome.Restartable));
    }

    private static string CurrentSid() =>
        System.Security.Principal.WindowsIdentity.GetCurrent().User!.Value;
}
