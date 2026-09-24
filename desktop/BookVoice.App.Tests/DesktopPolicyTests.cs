using System.Text;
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
    public async Task Abandoned_primary_mutex_is_acquired()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var sid = identity.User!.Value;
        var name = SingleInstance.GetIdentityNames(sid).MutexName;
        var abandoned = new Mutex(false, name);
        var owner = new Thread(() => abandoned.WaitOne());
        owner.Start();
        await Task.Run(() => owner.Join());
        abandoned.Dispose();

        using var recovered = SingleInstance.Acquire();
        Assert.True(recovered.IsPrimary);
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
    public void Early_exit_is_restartable_and_budget_is_bounded()
    {
        Assert.Equal(BackendOutcome.Restartable, BackendOutcomePolicy.Classify(true, false, false));
        Assert.Equal(BackendOutcome.Fatal, BackendOutcomePolicy.Classify(false, true, false));
        Assert.True(BackendOutcomePolicy.CanRestart(0, 1));
        Assert.False(BackendOutcomePolicy.CanRestart(1, 1));
    }
}
