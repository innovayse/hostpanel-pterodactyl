using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>The attributes of an egg variable the plugin reads.</summary>
/// <param name="EnvVariable">The environment variable name.</param>
/// <param name="DefaultValue">The default value, or <see langword="null"/> for none.</param>
internal sealed record PterodactylEggVariableWire(
    [property: JsonPropertyName("env_variable")] string? EnvVariable,
    [property: JsonPropertyName("default_value")] string? DefaultValue);
