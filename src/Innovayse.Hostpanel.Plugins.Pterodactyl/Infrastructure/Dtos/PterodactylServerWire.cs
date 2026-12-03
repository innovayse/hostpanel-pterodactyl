using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>The attributes of a server (<c>ServerTransformer</c>) the plugin reads.</summary>
/// <param name="Id">The internal server id.</param>
/// <param name="ExternalId">The external id, or <see langword="null"/> for none.</param>
/// <param name="Status">The status; <see langword="null"/> for an installed server that is not suspended.</param>
/// <param name="Allocation">The id of the primary allocation.</param>
/// <param name="Egg">The id of the egg.</param>
internal sealed record PterodactylServerWire(
    [property: JsonPropertyName("id")] int? Id,
    [property: JsonPropertyName("external_id")] string? ExternalId,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("allocation")] int? Allocation,
    [property: JsonPropertyName("egg")] int? Egg);
