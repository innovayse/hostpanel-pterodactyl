using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Application;

/// <summary>The key, the password and the e-mail address never reach a log line, a failure or a result.</summary>
public sealed class PterodactylSecretsTests
{
    /// <summary>A whole create writes no key, password or e-mail address to the log, and returns none.</summary>
    [Fact]
    public async Task CreateAccount_Success_LeaksNoSecret()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        AssertClean(harness.Log.Lines);
        ProvisioningContract.AssertHidesSecrets(result, FakePterodactyl.Key, ProviderHarness.SamplePassword);
    }

    /// <summary>A refusal whose panel sentence repeats a value is not passed on to the log.</summary>
    [Fact]
    public async Task CreateAccount_PanelRefusal_LogsNoPanelSentence()
    {
        var harness = new ProviderHarness();
        harness.Panel.RefuseNextServerCreateOn = "limits.memory";

        await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        AssertClean(harness.Log.Lines);
        Assert.DoesNotContain(harness.Log.Lines, line => line.Contains("is invalid", StringComparison.Ordinal));
    }

    /// <summary>A failure of the transport keeps neither its own text (which names the address) nor a secret.</summary>
    [Fact]
    public async Task CreateAccount_Unreachable_FailureCarriesNoSecretOrAddress()
    {
        var harness = new ProviderHarness();

        var failure = await Assert.ThrowsAsync<PterodactylApiException>(
            () => harness.ProviderOver(new UnreachablePanel()).CreateAccountAsync(
                ProviderHarness.Create(),
                CancellationToken.None));

        Assert.Null(failure.InnerException);
        Assert.DoesNotContain(UnreachablePanel.FaultText, failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(FakePterodactyl.Host, failure.Message, StringComparison.Ordinal);
        AssertClean([failure.Message, .. harness.Log.Lines]);
    }

    /// <summary>A rejected key leaves no trace of itself in the log.</summary>
    [Fact]
    public async Task TestConnection_WrongKey_LogsNoKey()
    {
        var harness = new ProviderHarness();
        const string wrong = "ptla_WrongSyntheticKey000000000000000000000";

        await harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server(wrong)),
            CancellationToken.None);

        Assert.DoesNotContain(harness.Log.Lines, line => line.Contains(wrong, StringComparison.Ordinal));
    }

    /// <summary>The new user's description hides its password, e-mail address and names.</summary>
    [Fact]
    public void NewUser_ToString_HidesThePasswordAndEmail()
    {
        var user = PterodactylNewUser.For(
            ProviderHarness.SampleClient,
            ProviderHarness.SampleEmail,
            ProviderHarness.SampleUsername,
            "Sample Client",
            ProviderHarness.SamplePassword);

        var text = user.ToString();

        Assert.DoesNotContain(ProviderHarness.SamplePassword, text, StringComparison.Ordinal);
        Assert.DoesNotContain(ProviderHarness.SampleEmail, text, StringComparison.Ordinal);
    }

    /// <summary>Asserts that no line holds the key, the password or the e-mail address.</summary>
    /// <param name="lines">The lines.</param>
    private static void AssertClean(IEnumerable<string> lines)
    {
        foreach (var line in lines)
        {
            Assert.DoesNotContain(FakePterodactyl.Key, line, StringComparison.Ordinal);
            Assert.DoesNotContain(ProviderHarness.SamplePassword, line, StringComparison.Ordinal);
            Assert.DoesNotContain(ProviderHarness.SampleEmail, line, StringComparison.Ordinal);
        }
    }
}
