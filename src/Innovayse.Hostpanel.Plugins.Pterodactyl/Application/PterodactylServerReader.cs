using Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Application;

/// <summary>
/// The guard every operation on an existing server runs first: the server must exist and must carry the external id
/// of the service, so a reference that was edited, or a server id the panel reused, never lets an operation touch
/// another customer's server.
/// </summary>
internal static class PterodactylServerReader
{
    /// <summary>Reads the server of a service.</summary>
    /// <param name="api">The panel.</param>
    /// <param name="serverId">The server id from the service's reference.</param>
    /// <param name="serviceId">The host's service id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server and whether it is the service's; the server is <see langword="null"/> when it is gone.</returns>
    public static async Task<(PterodactylServer? Server, bool Owned)> ReadAsync(
        IPterodactylApi api,
        int serverId,
        int serviceId,
        CancellationToken ct)
    {
        var server = await api.FindServerAsync(serverId, ct);
        if (server is null)
        {
            return (null, false);
        }

        var owned = string.Equals(server.ExternalId, PterodactylExternalIds.Server(serviceId), StringComparison.Ordinal);
        return (server, owned);
    }
}
