using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Operations;

/// <summary>
/// Reinstalls the server of a service from its egg. The panel's status is read first: a server that is already installing
/// answers pending and nothing is sent, so a retry after a lost answer never wipes the server twice, and a suspended server
/// is refused, because the panel does not reinstall one.
/// </summary>
internal sealed class PterodactylServerReinstall
{
    /// <summary>Reinstalls the server.</summary>
    /// <param name="api">The panel.</param>
    /// <param name="serverId">The server id from the service's reference.</param>
    /// <param name="serviceId">The host's service id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Pending</c> while the daemon reinstalls, <c>NotFound</c> or a refusal.</returns>
    public async Task<PanelActionResult> RunAsync(IPterodactylApi api, int serverId, int serviceId, CancellationToken ct)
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

        switch (server.State)
        {
            case PterodactylServerState.Installing:
                return PanelActionResult.Pending();
            case PterodactylServerState.Suspended:
                return PanelActionResult.Refused(PanelRefusalReason.Other);
        }

        return await api.ReinstallAsync(serverId, ct) ? PanelActionResult.Pending() : PanelActionResult.NotFound();
    }
}
