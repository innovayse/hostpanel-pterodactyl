using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Configuration;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Infrastructure;

/// <summary>The address and the key of a saved server.</summary>
public sealed class PterodactylEndpointTests
{
    /// <summary>A server without a port is reached over HTTPS on 443, below <c>/api/application/</c>.</summary>
    [Fact]
    public void TryCreate_NoPort_UsesHttpsOn443()
    {
        var endpoint = PterodactylEndpoint.TryCreate(ProviderHarness.Server());

        Assert.NotNull(endpoint);
        Assert.Equal(new Uri("https://panel.example.test:443/api/application/servers/5"), endpoint.Address("servers/5"));
    }

    /// <summary>A saved port is used.</summary>
    [Fact]
    public void TryCreate_SavedPort_IsUsed()
    {
        var server = ProviderHarness.Server() with { Port = 8443 };

        var endpoint = PterodactylEndpoint.TryCreate(server);

        Assert.Equal("https://panel.example.test:8443/", endpoint?.BaseAddress.ToString());
    }

    /// <summary>An IPv6 literal is put in brackets.</summary>
    [Fact]
    public void TryCreate_Ipv6_IsBracketed()
    {
        var server = ProviderHarness.Server() with { Hostname = "2001:db8::10" };

        var endpoint = PterodactylEndpoint.TryCreate(server);

        Assert.Equal("[2001:db8::10]", endpoint?.BaseAddress.Host);
    }

    /// <summary>A host name that carries a path, credentials or a space is refused.</summary>
    /// <param name="host">The saved host name.</param>
    [Theory]
    [InlineData("panel.example.test/evil")]
    [InlineData("user@panel.example.test")]
    [InlineData("panel example")]
    [InlineData("")]
    public void TryCreate_BadHost_IsNull(string host)
    {
        Assert.Null(PterodactylEndpoint.TryCreate(ProviderHarness.Server() with { Hostname = host }));
    }

    /// <summary>The key travels only as a Bearer token, and only over HTTPS.</summary>
    [Fact]
    public void Authorization_IsBearerWithTheKey()
    {
        var endpoint = PterodactylEndpoint.TryCreate(ProviderHarness.Server());

        var header = endpoint?.Authorization();

        Assert.Equal("Bearer", header?.Scheme);
        Assert.Equal(FakePterodactyl.Key, header?.Parameter);
        Assert.Null(PterodactylEndpoint.TryCreate(ProviderHarness.Server(useSsl: false)));
    }

    /// <summary>A Client API key is refused: the plugin needs the Application API.</summary>
    [Fact]
    public void TryCreate_ClientKey_IsNull()
    {
        var server = new PanelServerConnection(1, "p", FakePterodactyl.Host, null, null, true, null, null, "ptlc_abc123");

        Assert.Null(PterodactylEndpoint.TryCreate(server));
    }

    /// <summary>The description of the endpoint hides the key.</summary>
    [Fact]
    public void ToString_HidesTheKey()
    {
        var endpoint = PterodactylEndpoint.TryCreate(ProviderHarness.Server());

        Assert.DoesNotContain(FakePterodactyl.Key, endpoint?.ToString() ?? string.Empty, StringComparison.Ordinal);
    }

    /// <summary>A value in a path or a query is escaped, so it cannot add a segment or a parameter.</summary>
    [Fact]
    public void Paths_Values_AreEscaped()
    {
        Assert.Equal(
            "users?filter%5Bemail%5D=a%2Bb%26c%40example.test&per_page=100&page=2",
            PterodactylPaths.UsersByEmail("a+b&c@example.test", 2));
        Assert.Equal("servers/external/a%2F..%2Fb", PterodactylPaths.ServerByExternalId("a/../b"));
        Assert.Equal("nests/1/eggs/3?include=variables", PterodactylPaths.Egg(1, 3));
    }
}
