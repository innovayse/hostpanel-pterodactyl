using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Application;

/// <summary>The connection test with the saved server.</summary>
public sealed class PterodactylConnectionTests
{
    /// <summary>A valid key connects and reports the number of servers, with no version (the API gives none).</summary>
    [Fact]
    public async Task TestConnection_ValidKey_ConnectsWithTheServerCount()
    {
        var harness = new ProviderHarness();
        harness.Panel.AddServer(null);
        harness.Panel.AddServer(null);

        var result = await harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Connected, result.Outcome);
        Assert.Equal(2, result.AccountCount);
        Assert.Null(result.Version);
    }

    /// <summary>The test sends the key as a Bearer token over HTTPS on port 443 and asks for JSON.</summary>
    [Fact]
    public async Task TestConnection_Request_CarriesTheBearerKeyAndAsksForJson()
    {
        var harness = new ProviderHarness();

        await harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        var request = Assert.Single(harness.Panel.Requests);
        Assert.Equal("Bearer " + FakePterodactyl.Key, request.Authorization);
        Assert.Equal("/api/application/servers?per_page=1", request.PathAndQuery);
        Assert.Contains("application/json", request.Accept, StringComparison.Ordinal);
    }

    /// <summary>The client is asked for with the server, so the operator's certificate setting applies, and is disposed.</summary>
    [Fact]
    public async Task TestConnection_Client_IsAskedForWithTheServer()
    {
        var harness = new ProviderHarness();

        await harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Single(harness.Transport.ServersAsked);
        Assert.Equal(0, harness.Transport.ClientsWithoutServer);
    }

    /// <summary>A key the panel does not accept is an authentication failure.</summary>
    [Fact]
    public async Task TestConnection_WrongKey_IsAuthenticationFailed()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server("ptla_WrongSyntheticKey000000000000000000000")),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, result.Outcome);
    }

    /// <summary>A server saved without a key answers that the credentials are missing, and nothing is sent.</summary>
    /// <param name="key">The saved key.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task TestConnection_NoKey_IsCredentialsMissing(string? key)
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server(key, true)),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.CredentialsMissing, result.Outcome);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>A Client API key, a malformed key or HTTPS off is not configured, and nothing is sent.</summary>
    /// <param name="key">The saved key.</param>
    /// <param name="useSsl">Whether HTTPS is on.</param>
    [Theory]
    [InlineData("ptlc_SyntheticClientKey00000000000000000000", true)]
    [InlineData("ptla_with space", true)]
    [InlineData(FakePterodactyl.Key, false)]
    public async Task TestConnection_UnusableSettings_IsNotConfigured(string? key, bool useSsl)
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server(key, useSsl)),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.NotConfigured, result.Outcome);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>A panel that cannot be reached is unreachable.</summary>
    [Fact]
    public async Task TestConnection_PanelUnreachable_IsUnreachable()
    {
        var harness = new ProviderHarness();

        var result = await harness.ProviderOver(new UnreachablePanel()).TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
    }

    /// <summary>A panel answering a server error is unreachable.</summary>
    [Fact]
    public async Task TestConnection_PanelBroken_IsUnreachable()
    {
        var harness = new ProviderHarness();
        harness.Panel.Broken = true;

        var result = await harness.Provider.TestConnectionAsync(
            new PanelTestConnectionContext(ProviderHarness.Server()),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
    }
}
