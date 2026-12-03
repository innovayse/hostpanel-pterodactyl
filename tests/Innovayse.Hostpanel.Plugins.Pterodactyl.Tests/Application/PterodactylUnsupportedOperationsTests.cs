using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Application;

/// <summary>The operations the Application API cannot honestly serve answer not supported, without a request.</summary>
public sealed class PterodactylUnsupportedOperationsTests
{
    /// <summary>A password change is not supported: the panel user is shared by every server of the client.</summary>
    [Fact]
    public async Task ChangePassword_IsNotSupported()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.ChangePasswordAsync(
            new PanelChangePasswordContext(ProviderHarness.Server(), ProviderHarness.Service("5"), "New-pass-1234"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>Single sign on is not supported: the Application API issues no sign in link.</summary>
    [Fact]
    public async Task CreateSsoLink_IsNotSupported()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateSsoLinkAsync(
            new PanelSsoContext(ProviderHarness.Server(), ProviderHarness.Service("5"), null),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>Usage is not supported: the Application API reports no resource usage.</summary>
    [Fact]
    public async Task GetUsage_IsNotSupported()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.GetUsageAsync(ProviderHarness.Account("5"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>The account listing is not supported.</summary>
    [Fact]
    public async Task ListAccounts_IsNotSupported()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.ListAccountsAsync(
            new PanelListAccountsContext(ProviderHarness.Server(), null),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, result.Outcome);
        Assert.Empty(harness.Panel.Requests);
    }
}
