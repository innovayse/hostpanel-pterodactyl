using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>A server as the panel lists it, reduced to what the plugin decides on.</summary>
/// <param name="Id">The panel's internal server id, which every Application API call on a server takes.</param>
/// <param name="ExternalId">The external id the server was created with, or <see langword="null"/> for none.</param>
/// <param name="State">The state read from the panel's <c>status</c> attribute.</param>
/// <param name="AllocationId">The id of the server's primary allocation, which a build change must repeat.</param>
/// <param name="EggId">The id of the egg the server runs.</param>
internal sealed record PterodactylServer(
    int Id,
    string? ExternalId,
    PterodactylServerState State,
    int AllocationId,
    int EggId);
