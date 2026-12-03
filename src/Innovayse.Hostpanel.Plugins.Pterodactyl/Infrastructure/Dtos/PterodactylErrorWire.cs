using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>One error. The <c>detail</c> sentence is not mapped: it can repeat a submitted value.</summary>
/// <param name="Code">The error class, such as <c>ValidationException</c>.</param>
/// <param name="Meta">The validation details of a field.</param>
internal sealed record PterodactylErrorWire(
    [property: JsonPropertyName("code")] string? Code,
    [property: JsonPropertyName("meta")] PterodactylErrorMetaWire? Meta);
