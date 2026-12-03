using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>The <c>meta</c> member of a list.</summary>
/// <param name="Pagination">The pagination of the list.</param>
internal sealed record PterodactylMetaWire(
    [property: JsonPropertyName("pagination")] PterodactylPaginationWire? Pagination);
