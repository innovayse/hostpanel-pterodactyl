using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Application;

/// <summary>
/// The account name rules the host asks for before any provisioning: the panel user name rule the create applies,
/// answered without contacting the panel.
/// </summary>
public sealed class PterodactylAccountRulesTests
{
    /// <summary>A user name the panel accepts is accepted, any domain is, and no request is sent.</summary>
    [Fact]
    public async Task CheckAccountNames_ValidUsername_IsAcceptedWithoutARequest()
    {
        var harness = new ProviderHarness();

        var check = await harness.Provider.CheckAccountNamesAsync(
            new PanelAccountNamesContext(ProviderHarness.SampleUsername, "play.example.test", PanelAccountNameUse.NewAccount),
            CancellationToken.None);

        Assert.Equal(PanelAccountNamesCheck.Accepted, check);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>A user name the create would refuse, a trailing line feed included, is refused here too.</summary>
    /// <param name="username">The user name.</param>
    [Theory]
    [InlineData("ab")]
    [InlineData("acme01\n")]
    [InlineData("acme 01")]
    [InlineData("_acme")]
    public async Task CheckAccountNames_InvalidUsername_IsRefused(string username)
    {
        var harness = new ProviderHarness();

        var check = await harness.Provider.CheckAccountNamesAsync(
            new PanelAccountNamesContext(username, null, PanelAccountNameUse.NewAccount),
            CancellationToken.None);

        Assert.Equal(new PanelAccountNamesCheck(false, true), check);
    }

    /// <summary>A create with a user name ending in a line feed is refused before any request.</summary>
    [Fact]
    public async Task Create_UsernameWithTrailingLineFeed_IsRefusedBeforeAnyRequest()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(
            ProviderHarness.Create(username: "acme01\n"),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.UsernameInvalid, result.Reason);
        Assert.Empty(harness.Panel.Requests);
    }
}
