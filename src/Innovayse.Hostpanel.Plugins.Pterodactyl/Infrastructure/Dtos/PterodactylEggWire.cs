using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>The attributes of an egg (<c>EggTransformer</c>) the plugin reads, with its included variables.</summary>
/// <param name="DockerImage">The default docker image (the first of the egg's images), or empty.</param>
/// <param name="Startup">The startup command.</param>
/// <param name="Relationships">The included relationships; the plugin asks for <c>variables</c>.</param>
internal sealed record PterodactylEggWire(
    [property: JsonPropertyName("docker_image")] string? DockerImage,
    [property: JsonPropertyName("startup")] string? Startup,
    [property: JsonPropertyName("relationships")] PterodactylEggRelationshipsWire? Relationships);
