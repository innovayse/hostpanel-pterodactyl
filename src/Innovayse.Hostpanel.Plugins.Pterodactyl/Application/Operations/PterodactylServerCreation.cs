using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Operations;

/// <summary>
/// Creates the server of a service from the plan of its package, and the client's panel user when it has none.
/// </summary>
/// <remarks>
/// <para>
/// The create is safe to repeat. It first looks for a server carrying the service's external id, which the panel keeps
/// unique, so a retry after a timeout finds the server the first attempt made instead of making a second one. When two
/// attempts race and the panel refuses the second external id, the plugin looks the server up again and answers with
/// it.
/// </para>
/// <para>
/// The panel installs a new server in the background (status <c>installing</c>), so a create answers pending until a
/// repeat finds the installation finished; the service is never reported active before. A failed installation is
/// refused, since a repeat would not change it.
/// </para>
/// <para>
/// The user is found by the client's external id, then by e-mail address, and created only when neither finds one. A
/// user found by e-mail address is reused because the panel keeps addresses unique, so a second user with it cannot
/// exist. A root administrator is never made the owner of a client's server.
/// </para>
/// </remarks>
internal sealed class PterodactylServerCreation
{
    /// <summary>Structured logger; it never receives an e-mail address, a password, a key or a panel sentence.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="PterodactylServerCreation"/> class.</summary>
    /// <param name="logger">Structured logger.</param>
    public PterodactylServerCreation(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>Tells why a create cannot be sent at all, before any request.</summary>
    /// <param name="context">The create.</param>
    /// <returns>The refusal, or <see langword="null"/> when the create can be sent.</returns>
    public static PanelRefusalReason? InputRefusal(PanelCreateAccountContext context)
    {
        if (!PterodactylInputRules.IsUsername(context.Username))
        {
            return PanelRefusalReason.UsernameInvalid;
        }

        if (!PterodactylInputRules.IsSendable(context.Password, PterodactylInputRules.MaxStartupLength))
        {
            return PanelRefusalReason.PasswordRejected;
        }

        // The panel requires an e-mail address for every user, and the plugin does not invent one.
        return PterodactylInputRules.IsEmail(context.Client.Email) ? null : PanelRefusalReason.Other;
    }

    /// <summary>Runs the create.</summary>
    /// <param name="api">The panel.</param>
    /// <param name="context">The create, already checked by <see cref="InputRefusal"/>.</param>
    /// <param name="email">The client's e-mail address, already checked.</param>
    /// <param name="plan">The plan of the package.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>Pending</c> or a refusal.</returns>
    public async Task<PanelCreateResult> RunAsync(
        IPterodactylApi api,
        PanelCreateAccountContext context,
        string email,
        PterodactylPlan plan,
        CancellationToken ct)
    {
        var serviceId = context.Service.ServiceId;
        var externalId = PterodactylExternalIds.Server(serviceId);
        if (await api.FindServerByExternalIdAsync(externalId, ct) is { } existing)
        {
            return Answer(existing, serviceId, isNew: false);
        }

        var egg = await api.FindEggAsync(plan.NestId, plan.EggId, ct);
        if (egg is null)
        {
            _logger.LogWarning(
                "Pterodactyl create for service {ServiceId} was refused: the egg of the package plan does not exist.",
                serviceId);
            return PanelCreateResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        var image = plan.DockerImage ?? egg.DockerImage;
        var startup = plan.Startup ?? egg.Startup;
        if (!PterodactylInputRules.IsSendable(image, PterodactylInputRules.MaxStartupLength)
            || !PterodactylInputRules.IsSendable(startup, PterodactylInputRules.MaxStartupLength))
        {
            return PanelCreateResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        var owner = await OwnerAsync(api, context, email, ct);
        if (owner.Refusal is { } refusal)
        {
            _logger.LogWarning(
                "Pterodactyl create for service {ServiceId} was refused while preparing the panel user ({Reason}).",
                serviceId,
                refusal);
            return PanelCreateResult.Refused(refusal);
        }

        var server = new PterodactylNewServer(
            externalId,
            PterodactylInputRules.IsSendable(context.DomainName) ? context.DomainName : context.Username,
            owner.UserId,
            plan.EggId,
            image,
            startup,
            Variables(egg, plan),
            plan.Limits,
            plan.LocationId);
        var created = await api.CreateServerAsync(server, ct);
        if (created.Value is { } made)
        {
            _logger.LogInformation(
                "Pterodactyl server {ServerId} was created for service {ServiceId}.",
                made.Id,
                serviceId);
            return Answer(made, serviceId, isNew: true);
        }

        return await RefusedServerAsync(api, created.Rejection, externalId, serviceId, ct);
    }

    /// <summary>Answers for a server that carries the service's external id.</summary>
    /// <param name="server">The server.</param>
    /// <param name="serviceId">The host's service id, for the log.</param>
    /// <param name="isNew">Whether this call made it.</param>
    /// <returns>The answer.</returns>
    private PanelCreateResult Answer(PterodactylServer server, int serviceId, bool isNew)
    {
        var reference = PterodactylServerRef.Format(server.Id);
        switch (server.State)
        {
            case PterodactylServerState.Installing:
            case PterodactylServerState.Unknown:
                return PanelCreateResult.Pending(reference);
            case PterodactylServerState.InstallFailed:
                _logger.LogWarning(
                    "Pterodactyl server {ServerId} of service {ServiceId} failed to install.",
                    server.Id,
                    serviceId);
                return PanelCreateResult.Refused(PanelRefusalReason.Other);
            case PterodactylServerState.Ready:
            case PterodactylServerState.Suspended:
            case PterodactylServerState.ReinstallFailed:
            case PterodactylServerState.RestoringBackup:
                return isNew
                    ? PanelCreateResult.Created(reference)
                    : PanelCreateResult.AlreadyExists(reference, null);
            default:
                throw new ArgumentOutOfRangeException(nameof(server), server.State, "Unknown server state.");
        }
    }

    /// <summary>Decides what a refused server create means.</summary>
    /// <param name="api">The panel.</param>
    /// <param name="rejection">The refused fields.</param>
    /// <param name="externalId">The server's external id.</param>
    /// <param name="serviceId">The host's service id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The answer.</returns>
    private async Task<PanelCreateResult> RefusedServerAsync(
        IPterodactylApi api,
        PterodactylRejection? rejection,
        string externalId,
        int serviceId,
        CancellationToken ct)
    {
        // Another attempt made the server between the look up and the create.
        if (rejection is not null && rejection.Touches(PterodactylFieldNames.ExternalId)
            && await api.FindServerByExternalIdAsync(externalId, ct) is { } raced)
        {
            return Answer(raced, serviceId, isNew: false);
        }

        var reason = rejection is not null && PterodactylFieldNames.PlanFields.Any(rejection.Touches)
            ? PanelRefusalReason.PackageUnknown
            : PanelRefusalReason.Other;
        _logger.LogWarning(
            "Pterodactyl refused the server of service {ServiceId} ({Reason}); refused fields: {Fields}.",
            serviceId,
            reason,
            string.Join(",", rejection?.Fields ?? Array.Empty<string>()));
        return PanelCreateResult.Refused(reason);
    }

    /// <summary>Finds or creates the panel user of the client.</summary>
    /// <param name="api">The panel.</param>
    /// <param name="context">The create.</param>
    /// <param name="email">The client's e-mail address.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user id, or the refusal.</returns>
    private static async Task<(int UserId, PanelRefusalReason? Refusal)> OwnerAsync(
        IPterodactylApi api,
        PanelCreateAccountContext context,
        string email,
        CancellationToken ct)
    {
        var found = await FindUserAsync(api, context.Client.ClientReference, email, ct);
        if (found.IsAmbiguous)
        {
            return (0, PanelRefusalReason.Other);
        }

        var user = found.User;
        if (user is null)
        {
            var wanted = PterodactylNewUser.For(
                context.Client.ClientReference,
                email,
                context.Username,
                context.Client.Name,
                context.Password);
            var created = await api.CreateUserAsync(wanted, ct);
            if (created.Value is { } made)
            {
                return (made.Id, null);
            }

            // A concurrent attempt may have made the same user; it is found again instead of failing the create.
            found = await FindUserAsync(api, context.Client.ClientReference, email, ct);
            if (found.IsAmbiguous)
            {
                return (0, PanelRefusalReason.Other);
            }

            user = found.User;
            if (user is null)
            {
                return (0, UserRefusal(created.Rejection));
            }
        }

        return user.IsAdministrator ? (0, PanelRefusalReason.AccessDenied) : (user.Id, null);
    }

    /// <summary>Finds the client's user by external id, then by e-mail address.</summary>
    /// <param name="api">The panel.</param>
    /// <param name="clientReference">The host's reference of the client.</param>
    /// <param name="email">The client's e-mail address.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The user, none, or ambiguous when several users have exactly that address, in which case no user is picked and none
    /// is made.
    /// </returns>
    private static async Task<PterodactylEmailMatch> FindUserAsync(
        IPterodactylApi api,
        string clientReference,
        string email,
        CancellationToken ct)
    {
        if (PterodactylExternalIds.User(clientReference) is { } externalId
            && await api.FindUserByExternalIdAsync(externalId, ct) is { } byExternalId)
        {
            return PterodactylEmailMatch.One(byExternalId);
        }

        return await api.FindUserByEmailAsync(email, ct);
    }

    /// <summary>Maps a refused user create to the reason the host shows.</summary>
    /// <param name="rejection">The refused fields.</param>
    /// <returns>The reason.</returns>
    private static PanelRefusalReason UserRefusal(PterodactylRejection? rejection)
    {
        if (rejection is null)
        {
            return PanelRefusalReason.Other;
        }

        if (rejection.Touches(PterodactylFieldNames.Username))
        {
            return PanelRefusalReason.UsernameInvalid;
        }

        return rejection.Touches(PterodactylFieldNames.Password) ? PanelRefusalReason.PasswordRejected : PanelRefusalReason.Other;
    }

    /// <summary>Builds the egg variables of the server: the egg's defaults, replaced by the plan's values.</summary>
    /// <param name="egg">The egg.</param>
    /// <param name="plan">The plan.</param>
    /// <returns>The variables by environment name.</returns>
    private static Dictionary<string, string> Variables(PterodactylEgg egg, PterodactylPlan plan)
    {
        var variables = new Dictionary<string, string>(egg.Variables, StringComparer.Ordinal);
        foreach (var (name, value) in plan.Environment)
        {
            variables[name] = value;
        }

        return variables;
    }
}
