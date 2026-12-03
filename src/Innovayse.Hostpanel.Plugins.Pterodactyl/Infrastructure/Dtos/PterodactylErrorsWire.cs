using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>The panel's error answer: <c>{"errors": [{"code": …, "status": …, "detail": …, "meta": {…}}]}</c>.</summary>
/// <param name="Errors">The errors.</param>
internal sealed record PterodactylErrorsWire(
    [property: JsonPropertyName("errors")] IReadOnlyList<PterodactylErrorWire>? Errors);
