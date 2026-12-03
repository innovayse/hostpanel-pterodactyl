using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Operations;

/// <summary>
/// Deletes the server of a service. The panel user is kept: it may own other servers, and the Application API has no
/// way to tell whether this was its last one without listing every server.
/// </summary>
/// <remarks>
/// The delete is not forced. A forced delete removes the panel's record even when the daemon cannot be reached, which
/// would leave the server's container and files on the node. Without force, a daemon that cannot be reached makes the
/// panel answer an error, the plugin throws, and the host retries.
/// </remarks>
internal sealed class PterodactylServerTermination
{
    /// <summary>Structured logger.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="PterodactylServerTermination"/> class.</summary>
    /// <param name="logger">Structured logger.</param>
    public PterodactylServerTermination(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>Deletes the server.</summary>
    /// <param name="api">The panel.</param>
    /// <param name="serverId">The server id from the service's reference.</param>
    /// <param name="serviceId">The host's service id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><c>Succeeded</c>, <c>AlreadyApplied</c> when the server is gone, or a refusal.</returns>
    public async Task<PanelActionResult> RunAsync(IPterodactylApi api, int serverId, int serviceId, CancellationToken ct)
    {
        var (server, owned) = await PterodactylServerReader.ReadAsync(api, serverId, serviceId, ct);
        if (server is null)
        {
            return PanelActionResult.AlreadyDone();
        }

        if (!owned)
        {
            _logger.LogWarning(
                "Pterodactyl server {ServerId} does not carry the external id of service {ServiceId}; not deleted.",
                serverId,
                serviceId);
            return PanelActionResult.Refused(PanelRefusalReason.AccessDenied);
        }

        var deleted = await api.DeleteServerAsync(serverId, ct);
        return deleted ? PanelActionResult.Done() : PanelActionResult.AlreadyDone();
    }
}
