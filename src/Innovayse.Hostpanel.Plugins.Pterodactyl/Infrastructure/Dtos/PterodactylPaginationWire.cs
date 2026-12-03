using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>The pagination of a list.</summary>
/// <param name="Total">How many resources the whole list holds.</param>
/// <param name="CurrentPage">The page this answer is, counted from 1.</param>
/// <param name="TotalPages">How many pages the whole list has.</param>
internal sealed record PterodactylPaginationWire(
    [property: JsonPropertyName("total")] int? Total,
    [property: JsonPropertyName("current_page")] int? CurrentPage = null,
    [property: JsonPropertyName("total_pages")] int? TotalPages = null);
