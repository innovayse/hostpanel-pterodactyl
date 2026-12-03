using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Application;

/// <summary>The reinstall of a server, and the plan a product carries in its options with the setting as the fallback.</summary>
public sealed class PterodactylReinstallAndProductPlanTests
{
    /// <summary>The external id the sample service's server carries.</summary>
    private static readonly string SampleExternalId = PterodactylExternalIds.Server(ProviderHarness.SampleServiceId);

    /// <summary>A ready server is reinstalled once; a repeat while it installs answers pending and sends nothing.</summary>
    [Fact]
    public async Task Reinstall_ReadyServer_PostsOnceThenPending()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);
        var context = ProviderHarness.Account(PterodactylServerRef.Format(server.Id));

        var first = await harness.Provider.ReinstallAccountAsync(context, CancellationToken.None);
        var second = await harness.Provider.ReinstallAccountAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, first.Outcome);
        Assert.Equal(PanelOperationOutcome.Pending, second.Outcome);
        Assert.Equal(1, harness.Panel.Count("POST", "/api/application/servers/" + server.Id + "/reinstall"));
    }

    /// <summary>A suspended server, one of another service and a missing one are never reinstalled.</summary>
    [Fact]
    public async Task Reinstall_ServerItMustNotTouch_IsNotReinstalled()
    {
        var harness = new ProviderHarness();
        var suspended = harness.Panel.AddServer(SampleExternalId, PterodactylServerStates.Suspended);
        var foreign = harness.Panel.AddServer(PterodactylExternalIds.Server(9999));

        var onSuspended = await harness.Provider.ReinstallAccountAsync(
            ProviderHarness.Account(PterodactylServerRef.Format(suspended.Id)), CancellationToken.None);
        var onForeign = await harness.Provider.ReinstallAccountAsync(
            ProviderHarness.Account(PterodactylServerRef.Format(foreign.Id)), CancellationToken.None);
        var onMissing = await harness.Provider.ReinstallAccountAsync(
            ProviderHarness.Account(PterodactylServerRef.Format(424242)), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, onSuspended.Outcome);
        Assert.Equal(PanelRefusalReason.AccessDenied, onForeign.Reason);
        Assert.Equal(PanelOperationOutcome.NotFound, onMissing.Outcome);
        Assert.Equal(0, harness.Panel.Count("POST", "/api/application/servers/" + suspended.Id + "/reinstall"));
        Assert.Equal(0, harness.Panel.Count("POST", "/api/application/servers/" + foreign.Id + "/reinstall"));
    }

    /// <summary>The options of a product describe a full plan, egg variables included.</summary>
    [Fact]
    public void FromProductOptions_ReadsAFullPlan()
    {
        var plan = PterodactylPlans.FromProductOptions(new Dictionary<string, string>
        {
            ["nest"] = "1", ["egg"] = "3", ["location"] = "1", ["memory"] = "2048", ["disk"] = "10240", ["cpu"] = "100",
            ["dockerImage"] = "ghcr.io/pterodactyl/yolks:java_21", ["env.SERVER_JARFILE"] = "server.jar",
        });

        Assert.NotNull(plan);
        Assert.Equal(3, plan.EggId);
        Assert.Equal(2048, plan.Limits.MemoryMib);
        Assert.Equal("ghcr.io/pterodactyl/yolks:java_21", plan.DockerImage);
        Assert.Equal("server.jar", plan.Environment["SERVER_JARFILE"]);
    }

    /// <summary>A missing required member, a number that is not one and an unknown key make the plan invalid.</summary>
    /// <param name="key">The key that breaks the plan.</param>
    /// <param name="value">Its value.</param>
    [Theory]
    [InlineData("egg", "")]
    [InlineData("memory", "lots")]
    [InlineData("memroy", "2048")]
    public void FromProductOptions_BrokenPlan_IsNull(string key, string value)
    {
        var options = new Dictionary<string, string>
        {
            ["nest"] = "1", ["egg"] = "3", ["location"] = "1", ["memory"] = "2048", ["disk"] = "10240", ["cpu"] = "100",
        };
        options[key] = value;

        Assert.Null(PterodactylPlans.FromProductOptions(options));
    }

    /// <summary>Only options that name a plan member or an egg variable describe a plan.</summary>
    [Fact]
    public void DescribesPlan_LooksForPlanKeysOnly()
    {
        Assert.False(PterodactylPlans.DescribesPlan(null));
        Assert.False(PterodactylPlans.DescribesPlan(new Dictionary<string, string> { ["region"] = "eu" }));
        Assert.True(PterodactylPlans.DescribesPlan(new Dictionary<string, string> { ["egg"] = "3" }));
        Assert.True(PterodactylPlans.DescribesPlan(new Dictionary<string, string> { ["env.SERVER_JARFILE"] = "a.jar" }));
    }

    /// <summary>A product whose options carry a broken plan is refused and never falls back to the setting.</summary>
    [Fact]
    public async Task Create_BrokenProductPlan_IsRefusedWithoutFallingBack()
    {
        var harness = new ProviderHarness();
        var context = ProviderHarness.Create() with { ProductOptions = new Dictionary<string, string> { ["egg"] = "3" } };

        var result = await harness.Provider.CreateAccountAsync(context, CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Empty(harness.Panel.Servers);
    }
}
