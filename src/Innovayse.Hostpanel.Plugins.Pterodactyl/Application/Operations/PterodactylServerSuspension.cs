using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Operations;

/// <summary>
/// Suspends and unsuspends the server of a service. The panel's status is read first, so a repeat answers already
/// applied and sends nothing.
/// </summary>
internal sealed class PterodactylServerSuspension
{
    /// <summary>Moves the server to the wanted state.</summary>
    /// <param name="api">The panel.</param>
    /// <param name="serverId">The server id from the service's reference.</param>
    /// <param name="serviceId">The host's service id.</param>
    /// <param name="suspend"><see langword="true"/> to suspend, <see langword="false"/> to unsuspend.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c>, <c>NotFound</c> or a refusal.</returns>
    public async Task<PanelActionResult> RunAsync(
        IPterodactylApi api,
        int serverId,
        int serviceId,
        bool suspend,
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

        if ((server.State == PterodactylServerState.Suspended) == suspend)
        {
            return PanelActionResult.AlreadyDone();
        }

        var found = suspend
            ? await api.SuspendAsync(serverId, ct)
            : await api.UnsuspendAsync(serverId, ct);
        return found ? PanelActionResult.Done() : PanelActionResult.NotFound();
    }
}
