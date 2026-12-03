using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Application;

/// <summary>
/// The package plans saved on the server (<c>serverSettings</c>), which win over the deprecated global setting, and the
/// global setting as the fallback for a server that has none.
/// </summary>
public sealed class PterodactylServerPlansTests
{
    /// <summary>A server plan for <c>starter</c> with other limits than the global sample plan.</summary>
    private static readonly string ServerPlans = $$"""
        {
          "starter": {
            "nest": {{FakePterodactyl.NestId}}, "egg": {{FakePterodactyl.EggId}}, "location": {{FakePterodactyl.LocationId}},
            "memory": 3072, "disk": 20480, "cpu": 150
          }
        }
        """;

    /// <summary>Builds a create on a server that carries its own package plans.</summary>
    /// <param name="plans">The server's <c>package_plans</c> value.</param>
    /// <param name="package">The package name.</param>
    /// <returns>The context.</returns>
    private static PanelCreateAccountContext CreateOnServerWith(string plans, string package = "starter")
    {
        var create = ProviderHarness.Create(package);
        var server = create.Server with
        {
            Settings = new PanelServerSettings(new Dictionary<string, string>
            {
                [PterodactylConfigKeys.ServerPackagePlans] = plans,
            }),
        };
        return create with { Server = server };
    }

    /// <summary>The server's plan is used, not the global one.</summary>
    [Fact]
    public async Task Create_ServerPlan_WinsOverTheGlobalSetting()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(CreateOnServerWith(ServerPlans), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, result.Outcome);
        Assert.Equal(3072, harness.Panel.Servers.Values.Single().Limits["memory"]?.GetValue<long>());
    }

    /// <summary>A package the server's plans do not list is refused, never taken from the global setting.</summary>
    [Fact]
    public async Task Create_PackageMissingFromTheServerPlans_IsRefusedWithoutFallingBack()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(
            CreateOnServerWith(ServerPlans, "business"),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Empty(harness.Panel.Servers);
    }

    /// <summary>Server plans that are not a JSON object are refused, never mixed with the global setting.</summary>
    [Fact]
    public async Task Create_BrokenServerPlans_IsRefusedWithoutFallingBack()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(CreateOnServerWith("not json"), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Empty(harness.Panel.Servers);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>A server with no plans of its own keeps using the global setting, so existing installs keep working.</summary>
    [Fact]
    public async Task Create_ServerWithoutPlans_FallsBackToTheGlobalSetting()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, result.Outcome);
        Assert.Equal(2048, harness.Panel.Servers.Values.Single().Limits["memory"]?.GetValue<long>());
    }

    /// <summary>Server plans work when the global setting is empty.</summary>
    [Fact]
    public async Task Create_ServerPlanWithoutAGlobalSetting_IsUsed()
    {
        var harness = new ProviderHarness(string.Empty);

        var result = await harness.Provider.CreateAccountAsync(CreateOnServerWith(ServerPlans), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, result.Outcome);
        Assert.Single(harness.Panel.Servers);
    }

    /// <summary>A change of package reads the server's plans too.</summary>
    [Fact]
    public async Task ChangePackage_ServerPlan_IsUsed()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(PterodactylExternalIds.Server(ProviderHarness.SampleServiceId));
        var connection = ProviderHarness.Server() with
        {
            Settings = new PanelServerSettings(new Dictionary<string, string>
            {
                [PterodactylConfigKeys.ServerPackagePlans] = ServerPlans,
            }),
        };
        var context = new PanelChangePackageContext(
            connection,
            ProviderHarness.Service(PterodactylServerRef.Format(server.Id)),
            new PanelPackage("starter"));

        await harness.Provider.ChangePackageAsync(context, CancellationToken.None);

        Assert.Equal(3072, server.Limits["memory"]?.GetValue<long>());
    }
}
