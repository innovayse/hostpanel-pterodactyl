using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Application;

/// <summary>Suspend, unsuspend, delete and the build change on a server the service owns, and on one it does not.</summary>
public sealed class PterodactylServerActionTests
{
    /// <summary>The external id the sample service's server carries.</summary>
    private static readonly string SampleExternalId = PterodactylExternalIds.Server(ProviderHarness.SampleServiceId);

    /// <summary>Suspending a running server suspends it; a repeat answers already applied and sends nothing.</summary>
    [Fact]
    public async Task SuspendAccount_RunningServer_SuspendsOnceThenAlreadyApplied()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);
        var context = Suspend(server.Id);

        var first = await harness.Provider.SuspendAccountAsync(context, CancellationToken.None);
        var second = await harness.Provider.SuspendAccountAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(PterodactylServerStates.Suspended, server.Status);
        Assert.Equal(1, harness.Panel.Count("POST", "/api/application/servers/" + server.Id + "/suspend"));
    }

    /// <summary>Unsuspending a suspended server unsuspends it; a repeat answers already applied and sends nothing.</summary>
    [Fact]
    public async Task UnsuspendAccount_SuspendedServer_UnsuspendsOnceThenAlreadyApplied()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId, PterodactylServerStates.Suspended);
        var context = ProviderHarness.Account(PterodactylServerRef.Format(server.Id));

        var first = await harness.Provider.UnsuspendAccountAsync(context, CancellationToken.None);
        var second = await harness.Provider.UnsuspendAccountAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Null(server.Status);
        Assert.Equal(1, harness.Panel.Count("POST", "/api/application/servers/" + server.Id + "/unsuspend"));
    }

    /// <summary>A server that does not carry the service's external id is never suspended.</summary>
    [Fact]
    public async Task SuspendAccount_ServerOfAnotherService_IsRefused()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(PterodactylExternalIds.Server(9999));

        var result = await harness.Provider.SuspendAccountAsync(Suspend(server.Id), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Null(server.Status);
    }

    /// <summary>A server the panel does not hold is not found.</summary>
    [Fact]
    public async Task SuspendAccount_ServerGone_IsNotFound()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.SuspendAccountAsync(Suspend(12345), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
    }

    /// <summary>A reference the plugin never hands out is not found, without a request.</summary>
    /// <param name="reference">The reference.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("-1")]
    [InlineData("0")]
    [InlineData("99999999999")]
    public async Task SuspendAccount_ForeignReference_IsNotFoundWithoutARequest(string? reference)
    {
        var harness = new ProviderHarness();
        var context = new PanelSuspendContext(ProviderHarness.Server(), ProviderHarness.Service(reference), "unpaid");

        var result = await harness.Provider.SuspendAccountAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>Deleting the server deletes it; a repeat answers already applied.</summary>
    [Fact]
    public async Task TerminateAccount_Server_DeletesOnceThenAlreadyApplied()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);
        var context = Terminate(server.Id);

        var first = await harness.Provider.TerminateAccountAsync(context, CancellationToken.None);
        var second = await harness.Provider.TerminateAccountAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Empty(harness.Panel.Servers);
        Assert.Equal(1, harness.Panel.Count("DELETE", "/api/application/servers/"));
    }

    /// <summary>The delete is never forced, so the daemon removes the files too.</summary>
    [Fact]
    public async Task TerminateAccount_Request_IsNotForced()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);

        await harness.Provider.TerminateAccountAsync(Terminate(server.Id), CancellationToken.None);

        var delete = harness.Panel.Requests.Single(r => r.Method == "DELETE");
        Assert.Equal("/api/application/servers/" + server.Id, delete.PathAndQuery);
    }

    /// <summary>A server of another service is never deleted.</summary>
    [Fact]
    public async Task TerminateAccount_ServerOfAnotherService_IsRefusedAndKept()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(null);

        var result = await harness.Provider.TerminateAccountAsync(Terminate(server.Id), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Single(harness.Panel.Servers);
    }

    /// <summary>A panel that fails the delete (for example, its daemon is down) throws, so the host retries.</summary>
    [Fact]
    public async Task TerminateAccount_PanelBroken_Throws()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);
        harness.Panel.Broken = true;

        await Assert.ThrowsAsync<PterodactylApiException>(
            () => harness.Provider.TerminateAccountAsync(Terminate(server.Id), CancellationToken.None));
    }

    /// <summary>A package change replaces the build limits with the new plan's, keeping the primary allocation.</summary>
    [Fact]
    public async Task ChangePackage_NewPlan_ReplacesTheBuildLimits()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);

        var result = await harness.Provider.ChangePackageAsync(ChangeTo(server.Id, "business"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(8192, server.Limits["memory"]?.GetValue<long>());
        Assert.Equal(-1, server.Limits["swap"]?.GetValue<long>());
        Assert.Equal(400, server.Limits["cpu"]?.GetValue<int>());
        Assert.Equal(500, server.Limits["io"]?.GetValue<int>());
        Assert.Equal(5, server.FeatureLimits["databases"]?.GetValue<int>());
        Assert.Equal(3, server.FeatureLimits["allocations"]?.GetValue<int>());
    }

    /// <summary>A repeated package change sets the same values again and answers succeeded.</summary>
    [Fact]
    public async Task ChangePackage_Repeat_IsSafe()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);
        var context = ChangeTo(server.Id, "business");

        await harness.Provider.ChangePackageAsync(context, CancellationToken.None);
        var second = await harness.Provider.ChangePackageAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, second.Outcome);
        Assert.Equal(8192, server.Limits["memory"]?.GetValue<long>());
    }

    /// <summary>An invalid package: a package without a plan is refused before any request.</summary>
    [Fact]
    public async Task ChangePackage_PackageWithoutPlan_IsRefusedBeforeAnyRequest()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);

        var result = await harness.Provider.ChangePackageAsync(ChangeTo(server.Id, "nope"), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>A plan on another egg is refused: the build endpoint cannot change the egg.</summary>
    [Fact]
    public async Task ChangePackage_PlanOnAnotherEgg_IsRefused()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(SampleExternalId);

        var result = await harness.Provider.ChangePackageAsync(ChangeTo(server.Id, "other-egg"), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Equal(0, harness.Panel.Count("PATCH", "/api/application/servers/"));
    }

    /// <summary>A server of another service never gets its build changed.</summary>
    [Fact]
    public async Task ChangePackage_ServerOfAnotherService_IsRefused()
    {
        var harness = new ProviderHarness();
        var server = harness.Panel.AddServer(PterodactylExternalIds.Server(1));

        var result = await harness.Provider.ChangePackageAsync(ChangeTo(server.Id, "business"), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Equal(0, harness.Panel.Count("PATCH", "/api/application/servers/"));
    }

    /// <summary>Builds a suspend of a server.</summary>
    /// <param name="serverId">The server id.</param>
    /// <returns>The context.</returns>
    private static PanelSuspendContext Suspend(int serverId)
    {
        return new PanelSuspendContext(
            ProviderHarness.Server(),
            ProviderHarness.Service(PterodactylServerRef.Format(serverId)),
            "unpaid");
    }

    /// <summary>Builds a terminate of a server.</summary>
    /// <param name="serverId">The server id.</param>
    /// <returns>The context.</returns>
    private static PanelTerminateContext Terminate(int serverId)
    {
        return new PanelTerminateContext(
            ProviderHarness.Server(),
            ProviderHarness.Service(PterodactylServerRef.Format(serverId)),
            "cancelled");
    }

    /// <summary>Builds a package change of a server.</summary>
    /// <param name="serverId">The server id.</param>
    /// <param name="package">The new package.</param>
    /// <returns>The context.</returns>
    private static PanelChangePackageContext ChangeTo(int serverId, string package)
    {
        return new PanelChangePackageContext(
            ProviderHarness.Server(),
            ProviderHarness.Service(PterodactylServerRef.Format(serverId)),
            new PanelPackage(package));
    }
}
