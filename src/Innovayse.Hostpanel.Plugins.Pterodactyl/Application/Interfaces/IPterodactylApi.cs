using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Interfaces;

/// <summary>
/// The calls the plugin makes to one panel's Application API (<c>/api/application</c>). Every method throws
/// <see cref="PterodactylApiException"/> when the outcome is unknown: the panel could not be reached, timed out,
/// answered a server error, did not accept the key or answered something that is not its JSON. A record the panel
/// does not hold is <see langword="null"/> or <see langword="false"/>, never an exception. The client is disposed with
/// the operation that made it.
/// </summary>
internal interface IPterodactylApi : IDisposable
{
    /// <summary>Finds a server by its external id: <c>GET /servers/external/{external_id}</c>.</summary>
    /// <param name="externalId">The external id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server, or <see langword="null"/> when no server has that external id.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    Task<PterodactylServer?> FindServerByExternalIdAsync(string externalId, CancellationToken ct);

    /// <summary>Reads a server: <c>GET /servers/{id}</c>.</summary>
    /// <param name="serverId">The panel's internal server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server, or <see langword="null"/> when the panel holds no server with that id.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    Task<PterodactylServer?> FindServerAsync(int serverId, CancellationToken ct);

    /// <summary>Counts the servers of the panel: <c>GET /servers?per_page=1</c>, read from its pagination.</summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The number of servers, or <see langword="null"/> when the answer carries no total.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    Task<int?> CountServersAsync(CancellationToken ct);

    /// <summary>Finds a user by external id: <c>GET /users/external/{external_id}</c>.</summary>
    /// <param name="externalId">The external id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user, or <see langword="null"/> when no user has that external id.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    Task<PterodactylUser?> FindUserByExternalIdAsync(string externalId, CancellationToken ct);

    /// <summary>
    /// Finds a user by e-mail address: <c>GET /users?filter[email]=…</c>, every page of it. The filter is a partial match,
    /// so only users whose address is exactly that one, ignoring case, count.
    /// </summary>
    /// <param name="email">The e-mail address.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>No user, the one user, or ambiguous when several users have exactly that address.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown, or the list is too long to read whole.</exception>
    Task<PterodactylEmailMatch> FindUserByEmailAsync(string email, CancellationToken ct);

    /// <summary>Creates a user: <c>POST /users</c>.</summary>
    /// <param name="user">The user.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The user, or the fields the panel refused (HTTP 422).</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    Task<PterodactylResult<PterodactylUser>> CreateUserAsync(PterodactylNewUser user, CancellationToken ct);

    /// <summary>Reads an egg with its variables: <c>GET /nests/{nest}/eggs/{egg}?include=variables</c>.</summary>
    /// <param name="nestId">The nest that holds the egg.</param>
    /// <param name="eggId">The egg.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The egg, or <see langword="null"/> when the nest or the egg does not exist.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    Task<PterodactylEgg?> FindEggAsync(int nestId, int eggId, CancellationToken ct);

    /// <summary>Creates a server: <c>POST /servers</c> with a deployment to a location.</summary>
    /// <param name="server">The server.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server, or the fields the panel refused (HTTP 422).</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    Task<PterodactylResult<PterodactylServer>> CreateServerAsync(PterodactylNewServer server, CancellationToken ct);

    /// <summary>Replaces the build limits of a server: <c>PATCH /servers/{id}/build</c>.</summary>
    /// <param name="serverId">The panel's internal server id.</param>
    /// <param name="allocationId">The server's primary allocation, which the panel requires on every build change.</param>
    /// <param name="limits">The new limits.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server, or the fields the panel refused (HTTP 422).</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown, or the server is gone.</exception>
    Task<PterodactylResult<PterodactylServer>> UpdateBuildAsync(
        int serverId,
        int allocationId,
        PterodactylLimits limits,
        CancellationToken ct);

    /// <summary>Suspends a server: <c>POST /servers/{id}/suspend</c>.</summary>
    /// <param name="serverId">The panel's internal server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="false"/> when the panel holds no server with that id.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    Task<bool> SuspendAsync(int serverId, CancellationToken ct);

    /// <summary>Unsuspends a server: <c>POST /servers/{id}/unsuspend</c>.</summary>
    /// <param name="serverId">The panel's internal server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="false"/> when the panel holds no server with that id.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    Task<bool> UnsuspendAsync(int serverId, CancellationToken ct);

    /// <summary>
    /// Reinstalls a server from its egg: <c>POST /servers/{id}/reinstall</c>. The panel marks the server installing and the
    /// daemon reinstalls it in the background.
    /// </summary>
    /// <param name="serverId">The panel's internal server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="false"/> when the panel holds no server with that id.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown, for example the panel refused it.</exception>
    Task<bool> ReinstallAsync(int serverId, CancellationToken ct);

    /// <summary>Deletes a server: <c>DELETE /servers/{id}</c>, without force, so the daemon removes its files too.</summary>
    /// <param name="serverId">The panel's internal server id.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="false"/> when the panel holds no server with that id.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown, for example the daemon could not be reached.</exception>
    Task<bool> DeleteServerAsync(int serverId, CancellationToken ct);
}
