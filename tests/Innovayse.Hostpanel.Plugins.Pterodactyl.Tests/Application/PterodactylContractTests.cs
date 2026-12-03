using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Application;

/// <summary>The SDK's own contract checks, run against the provider and the fake panel.</summary>
public sealed class PterodactylContractTests
{
    /// <summary>The external id the sample service's server carries.</summary>
    private static readonly string SampleExternalId = PterodactylExternalIds.Server(ProviderHarness.SampleServiceId);

    /// <summary>Creating the same service three times gives one server and one stable reference.</summary>
    [Fact]
    public async Task CreateAccount_IsIdempotent()
    {
        var harness = new ProviderHarness();

        await ProvisioningContract.AssertCreateIsIdempotentAsync(harness.Provider, ProviderHarness.Create());

        Assert.Single(harness.Panel.Servers);
    }

    /// <summary>Suspending three times is safe.</summary>
    [Fact]
    public async Task SuspendAccount_IsIdempotent()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);

        await ProvisioningContract.AssertSuspendIsIdempotentAsync(
            harness.Provider,
            new PanelSuspendContext(
                ProviderHarness.Server(),
                ProviderHarness.Service(PterodactylServerRef.Format(server.Id)),
                "unpaid"));
    }

    /// <summary>Unsuspending three times is safe.</summary>
    [Fact]
    public async Task UnsuspendAccount_IsIdempotent()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId, PterodactylServerStates.Suspended);

        await ProvisioningContract.AssertUnsuspendIsIdempotentAsync(
            harness.Provider,
            ProviderHarness.Account(PterodactylServerRef.Format(server.Id)));
    }

    /// <summary>Terminating three times is safe.</summary>
    [Fact]
    public async Task TerminateAccount_IsIdempotent()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);

        await ProvisioningContract.AssertTerminateIsIdempotentAsync(
            harness.Provider,
            new PanelTerminateContext(
                ProviderHarness.Server(),
                ProviderHarness.Service(PterodactylServerRef.Format(server.Id)),
                "cancelled"));
    }

    /// <summary>Changing the package three times is safe.</summary>
    [Fact]
    public async Task ChangePackage_IsIdempotent()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);

        await ProvisioningContract.AssertChangePackageIsIdempotentAsync(
            harness.Provider,
            new PanelChangePackageContext(
                ProviderHarness.Server(),
                ProviderHarness.Service(PterodactylServerRef.Format(server.Id)),
                new PanelPackage("business")));
    }

    /// <summary>The connection test answers in the shape the contract requires.</summary>
    [Fact]
    public async Task TestConnection_Answers()
    {
        var harness = new ProviderHarness();

        await ProvisioningContract.AssertTestConnectionAnswersAsync(
            harness.Provider,
            new PanelTestConnectionContext(ProviderHarness.Server()));
    }
}
