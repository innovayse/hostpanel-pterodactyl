using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>The included relationships of an egg.</summary>
/// <param name="Variables">The egg variables, present when <c>include=variables</c> was asked for.</param>
internal sealed record PterodactylEggRelationshipsWire(
    [property: JsonPropertyName("variables")] PterodactylListWire<PterodactylEggVariableWire>? Variables);
