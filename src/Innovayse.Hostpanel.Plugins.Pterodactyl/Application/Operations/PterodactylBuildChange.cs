using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Operations;

/// <summary>
/// Moves a server to another package by replacing its build limits with the limits of the new package's plan. The
/// panel's build endpoint sets the whole build at once, so a repeat sets the same values again and changes nothing.
/// </summary>
/// <remarks>
/// The build endpoint changes limits only: it cannot move a server to another egg or location. A plan whose egg is not
/// the server's is refused, because changing only the limits would leave the client on the old egg while the host
/// shows the new package. Moving to another egg or node is an operator action in the panel.
/// </remarks>
internal sealed class PterodactylBuildChange
{
    /// <summary>Structured logger.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="PterodactylBuildChange"/> class.</summary>
    /// <param name="logger">Structured logger.</param>
    public PterodactylBuildChange(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>Changes the build.</summary>
    /// <param name="api">The panel.</param>
    /// <param name="serverId">The server id from the service's reference.</param>
    /// <param name="serviceId">The host's service id.</param>
    /// <param name="plan">The plan of the new package.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<PanelActionResult> RunAsync(
        IPterodactylApi api,
        int serverId,
        int serviceId,
        PterodactylPlan plan,
        CancellationToken ct)
    {
        var (server, owned) = await PterodactylServerReader.ReadAsync(api, serverId, serviceId, ct);
        if (server is null)
        {
            return PanelActionResult.NotFound();
        }

        if (!owned)
        {
            return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
        }

        if (server.EggId != plan.EggId)
        {
            _logger.LogWarning(
                "Pterodactyl package change of service {ServiceId} was refused: the new plan uses another egg.",
                serviceId);
            return PanelActionResult.Refused(PanelRefusalReason.PackageUnknown);
        }

        var changed = await api.UpdateBuildAsync(serverId, server.AllocationId, plan.Limits, ct);
        if (changed.Value is not null)
        {
            return PanelActionResult.Done();
        }

        var reason = changed.Rejection is { } rejection && PterodactylFieldNames.PlanFields.Any(rejection.Touches)
            ? PanelRefusalReason.PackageUnknown
            : PanelRefusalReason.Other;
        _logger.LogWarning(
            "Pterodactyl refused the build of service {ServiceId} ({Reason}).",
            serviceId,
            reason);
        return PanelActionResult.Refused(reason);
    }
}
