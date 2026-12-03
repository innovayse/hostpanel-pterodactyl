using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Operations;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Application;

/// <summary>
/// The Pterodactyl game server panel as a Hostpanel provisioning plugin (<see cref="IProvisioningPanelPlugin"/>). One
/// instance serves every Pterodactyl server record: each call carries its server, and the plugin keeps no state
/// between calls. A service is one panel server; its provisioning reference is the panel's server id
/// (<see cref="PterodactylServerRef"/>), and the server carries the external id <c>hostpanel-service-{id}</c>.
/// </summary>
/// <remarks>
/// <para>
/// The plugin calls the panel's Application API with the Application API key (<c>ptla_…</c>) saved as the server's
/// API token, sent as a Bearer token over HTTPS only. A product package is mapped to a nest, an egg, a location and
/// limits by the product's own options when it carries a plan in them (<see cref="PanelCreateAccountContext.ProductOptions"/>),
/// else by the <c>package_plans</c> setting of the server, else by the deprecated global one (<see cref="PterodactylPlans"/>);
/// a package without a valid plan is refused. A server is reinstalled from its egg on request (<see cref="IProvisioningPanelReinstallPlugin"/>).
/// </para>
/// <para>
/// Every operation on an existing server first reads it and acts only when it carries the service's external id. A
/// failure the plugin cannot read is thrown, so the host retries and the service stays pending. The panel's sentences,
/// the key and the client's password and e-mail address are never returned or logged.
/// </para>
/// <para>
/// Single sign on, usage figures, a password change and the account listing are answered as not supported: the
/// Application API has no sign in link and no usage figures, and the plugin does not change the password of a panel
/// user who may own servers of other services.
/// </para>
/// </remarks>
public sealed class PterodactylProvisioningProvider : ProvisioningProviderBase,
    IProvisioningPanelReinstallPlugin,
    IProvisioningPanelAccountRulesPlugin
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "pterodactyl";

    /// <summary>The host's transport, the only way the plugin reaches a panel.</summary>
    private readonly IPanelTransport _transport;

    /// <summary>The clock the clients' deadlines run on.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates servers.</summary>
    private readonly PterodactylServerCreation _creation;

    /// <summary>Deletes servers.</summary>
    private readonly PterodactylServerTermination _termination;

    /// <summary>Suspends and unsuspends servers.</summary>
    private readonly PterodactylServerSuspension _suspension;

    /// <summary>Changes the build limits of servers.</summary>
    private readonly PterodactylBuildChange _buildChange;

    /// <summary>Reinstalls servers.</summary>
    private readonly PterodactylServerReinstall _reinstall = new();

    /// <summary>Tests the connection to a panel.</summary>
    private readonly PterodactylConnectionTest _connectionTest;

    /// <summary>Initializes the provider; called by the plugin activator through its one public constructor.</summary>
    /// <param name="configuration">The configuration the host composed for this plugin, holding its settings.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport, which creates the client every panel request is sent on.</param>
    public PterodactylProvisioningProvider(
        IConfiguration configuration,
        ILogger<PterodactylProvisioningProvider> logger,
        IPanelTransport transport)
        : this(configuration, logger, transport, TimeProvider.System)
    {
    }

    /// <summary>Initializes the provider with a clock the caller controls.</summary>
    /// <param name="configuration">The configuration the host composed for this plugin, holding its settings.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="transport">The host's transport, which creates the client every panel request is sent on.</param>
    /// <param name="timeProvider">The clock the deadlines of every panel request run on.</param>
    internal PterodactylProvisioningProvider(
        IConfiguration configuration,
        ILogger<PterodactylProvisioningProvider> logger,
        IPanelTransport transport,
        TimeProvider timeProvider)
        : base(PluginId, configuration, logger)
    {
        _transport = transport;
        _timeProvider = timeProvider;
        _creation = new PterodactylServerCreation(logger);
        _termination = new PterodactylServerTermination(logger);
        _suspension = new PterodactylServerSuspension();
        _buildChange = new PterodactylBuildChange(logger);
        _connectionTest = new PterodactylConnectionTest(logger);
    }

    /// <inheritdoc/>
    public async Task<PanelCreateResult> CreateAccountAsync(PanelCreateAccountContext context, CancellationToken ct)
    {
        if (PterodactylServerCreation.InputRefusal(context) is { } invalid)
        {
            Logger.LogWarning(
                "Pterodactyl create for service {ServiceId} was refused before any request ({Reason}).",
                context.Service.ServiceId,
                invalid);
            return PanelCreateResult.Refused(invalid);
        }

        if (PlanOf(context.Server, context.Package, context.ProductOptions) is not { } plan)
        {
            return PanelCreateResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        // InputRefusal has checked the address; the pattern only carries that fact to the compiler.
        if (context.Client.Email is not { } email)
        {
            return PanelCreateResult.Refused(PanelRefusalReason.Other);
        }

        using var api = ApiFor(context.Server);
        return api is null
            ? PanelCreateResult.Refused(PanelRefusalReason.Other)
            : await _creation.RunAsync(api, context, email, plan, ct);
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> SuspendAccountAsync(PanelSuspendContext context, CancellationToken ct)
    {
        return SetSuspendedAsync(context.Server, context.Service, true, ct);
    }

    /// <inheritdoc/>
    public Task<PanelActionResult> UnsuspendAccountAsync(PanelAccountContext context, CancellationToken ct)
    {
        return SetSuspendedAsync(context.Server, context.Service, false, ct);
    }

    /// <inheritdoc/>
    public async Task<PanelActionResult> TerminateAccountAsync(PanelTerminateContext context, CancellationToken ct)
    {
        // A reference the plugin never handed out names no server, and a server that is not there is already gone.
        if (PterodactylServerRef.TryParse(context.Service.ProvisioningRef) is not { } serverId)
        {
            return PanelActionResult.AlreadyDone();
        }

        using var api = ApiFor(context.Server);
        return api is null
            ? PanelActionResult.Refused(PanelRefusalReason.Other)
            : await _termination.RunAsync(api, serverId, context.Service.ServiceId, ct);
    }

    /// <inheritdoc/>
    public async Task<PanelActionResult> ChangePackageAsync(PanelChangePackageContext context, CancellationToken ct)
    {
        if (PterodactylServerRef.TryParse(context.Service.ProvisioningRef) is not { } serverId)
        {
            return PanelActionResult.NotFound();
        }

        if (PlanOf(context.Server, context.Package, context.ProductOptions) is not { } plan)
        {
            return PanelActionResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        using var api = ApiFor(context.Server);
        return api is null
            ? PanelActionResult.Refused(PanelRefusalReason.Other)
            : await _buildChange.RunAsync(api, serverId, context.Service.ServiceId, plan, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The panel user is shared by every server of the client, so changing its password from one service would change
    /// it for all of them; the client changes it in the panel's own account page.
    /// </remarks>
    public Task<PanelActionResult> ChangePasswordAsync(PanelChangePasswordContext context, CancellationToken ct)
    {
        return Task.FromResult(PanelActionResult.NotSupported());
    }

    /// <inheritdoc/>
    /// <remarks>The panel's Application API has no call that issues a sign in link for a user.</remarks>
    public Task<PanelSsoResult> CreateSsoLinkAsync(PanelSsoContext context, CancellationToken ct)
    {
        return Task.FromResult(PanelSsoResult.NotSupported());
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The Application API gives no resource usage; only the Client API does, and it needs a key of the server's owner.
    /// </remarks>
    public Task<PanelUsageResult> GetUsageAsync(PanelAccountContext context, CancellationToken ct)
    {
        return Task.FromResult(PanelUsageResult.NotSupported());
    }

    /// <inheritdoc/>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(
        PanelTestConnectionContext context,
        CancellationToken ct)
    {
        // A server saved without a key is told apart from one that cannot be called for another reason (HTTPS off, an
        // unusable address, a key that is not an Application API key), so the host asks the operator for the right thing.
        if (string.IsNullOrWhiteSpace(context.Server.ApiToken))
        {
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.CredentialsMissing);
        }

        using var api = ApiFor(context.Server);
        return api is null
            ? PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured)
            : await _connectionTest.RunAsync(api, context.Server.ServerId, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// The user name is the panel user's and follows the rule the create applies (<see cref="PterodactylInputRules"/>). The
    /// domain only names the server and is replaced by the user name when it cannot be sent, so every domain is accepted.
    /// The panel is not contacted.
    /// </remarks>
    public Task<PanelAccountNamesCheck> CheckAccountNamesAsync(PanelAccountNamesContext context, CancellationToken ct)
    {
        return Task.FromResult(new PanelAccountNamesCheck(
            context.Username is null || PterodactylInputRules.IsUsername(context.Username),
            true));
    }

    /// <inheritdoc/>
    /// <remarks>Importing existing panel servers is not part of this plugin.</remarks>
    public Task<PanelAccountListResult> ListAccountsAsync(PanelListAccountsContext context, CancellationToken ct)
    {
        return Task.FromResult(PanelAccountListResult.NotSupported());
    }

    /// <inheritdoc/>
    public async Task<PanelActionResult> ReinstallAccountAsync(PanelAccountContext context, CancellationToken ct)
    {
        if (PterodactylServerRef.TryParse(context.Service.ProvisioningRef) is not { } serverId)
        {
            return PanelActionResult.NotFound();
        }

        using var api = ApiFor(context.Server);
        return api is null
            ? PanelActionResult.Refused(PanelRefusalReason.Other)
            : await _reinstall.RunAsync(api, serverId, context.Service.ServiceId, ct);
    }

    /// <summary>
    /// Finds the plan of a product: the one its options describe when they describe one; else the plan of its package in the
    /// <c>package_plans</c> setting of the server (<c>serverSettings</c>), since egg and location ids differ per panel; else,
    /// only for a server with no such setting saved, the plan in the deprecated global <c>package_plans</c> setting, kept so
    /// existing installs keep working. A source that is used is the whole answer: plans are never mixed between sources.
    /// </summary>
    /// <param name="server">The server the account is on.</param>
    /// <param name="package">The package.</param>
    /// <param name="productOptions">The product's options, or <see langword="null"/> when it has none.</param>
    /// <returns>The plan, or <see langword="null"/> when the product has no valid plan.</returns>
    private PterodactylPlan? PlanOf(
        PanelServerConnection server,
        PanelPackage package,
        IReadOnlyDictionary<string, string>? productOptions)
    {
        if (PterodactylPlans.DescribesPlan(productOptions))
        {
            var own = PterodactylPlans.FromProductOptions(productOptions);
            if (own is null)
            {
                Logger.LogWarning("The Pterodactyl plan in the product options of package {Package} is not valid.", package.Name);
            }

            return own;
        }

        if (server.Settings.Get(PterodactylConfigKeys.ServerPackagePlans) is { } serverPlans)
        {
            var perServer = PterodactylPlans.Parse(serverPlans);
            if (!perServer.IsReadable)
            {
                Logger.LogWarning(
                    "The Pterodactyl package_plans setting of server {ServerId} is not a JSON object.",
                    server.ServerId);
            }

            return perServer.Find(package.Name);
        }

        var plans = PterodactylPlans.Parse(GetConfig(PterodactylConfigKeys.PackagePlans));
        if (!plans.IsReadable)
        {
            Logger.LogWarning(
                "Server {ServerId} has no Pterodactyl package_plans setting, and the global one is empty or is not a JSON object.",
                server.ServerId);
        }

        return plans.Find(package.Name);
    }

    /// <summary>Builds the client for a server.</summary>
    /// <param name="server">The server the host saved.</param>
    /// <returns>
    /// The client, which the caller disposes, or <see langword="null"/> when the saved server cannot be called (no
    /// Application API key, HTTPS off, an unusable address).
    /// </returns>
    private IPterodactylApi? ApiFor(PanelServerConnection server)
    {
        var endpoint = PterodactylEndpoint.TryCreate(server);
        if (endpoint is null)
        {
            Logger.LogWarning(
                "Pterodactyl server {ServerId} cannot be called: it needs HTTPS, a usable address and an Application API key.",
                server.ServerId);
            return null;
        }

        // The server is passed so the operator's "accept a self signed certificate" setting applies to this panel
        // only; without it the certificate is validated.
        var channel = new PterodactylChannel(
            _transport.CreateClient(server),
            endpoint,
            new PluginHttp(_timeProvider),
            Logger);
        return new PterodactylApiClient(channel);
    }

    /// <summary>Moves a server to the suspended or the unsuspended state.</summary>
    /// <param name="server">The server record the service lives on.</param>
    /// <param name="service">The service and its reference.</param>
    /// <param name="suspend"><see langword="true"/> to suspend, <see langword="false"/> to unsuspend.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    private async Task<PanelActionResult> SetSuspendedAsync(
        PanelServerConnection server,
        PanelService service,
        bool suspend,
        CancellationToken ct)
    {
        if (PterodactylServerRef.TryParse(service.ProvisioningRef) is not { } serverId)
        {
            return PanelActionResult.NotFound();
        }

        using var api = ApiFor(server);
        return api is null
            ? PanelActionResult.Refused(PanelRefusalReason.Other)
            : await _suspension.RunAsync(api, serverId, service.ServiceId, suspend, ct);
    }
}
