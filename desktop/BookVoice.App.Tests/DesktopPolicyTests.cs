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
    public async Task Single_instance_identity_is_per_user()
    {
        using var first = SingleInstance.Acquire();
        using var second = await Task.Run(SingleInstance.Acquire);
        Assert.True(first.IsPrimary);
        Assert.False(second.IsPrimary);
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
