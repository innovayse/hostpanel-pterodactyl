using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>The validation details of one refused field.</summary>
/// <param name="SourceField">The request field, such as <c>username</c>.</param>
/// <param name="Rule">The rule that failed, such as <c>unique</c>.</param>
internal sealed record PterodactylErrorMetaWire(
    [property: JsonPropertyName("source_field")] string? SourceField,
    [property: JsonPropertyName("rule")] string? Rule);
