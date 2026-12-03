using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>One resource as the panel's transformers write it: <c>{"object": "server", "attributes": {…}}</c>.</summary>
/// <typeparam name="T">The attributes of the resource.</typeparam>
/// <param name="Object">The resource name, such as <c>server</c>, <c>user</c> or <c>egg</c>.</param>
/// <param name="Attributes">The attributes.</param>
internal sealed record PterodactylObjectWire<T>(
    [property: JsonPropertyName("object")] string? Object,
    [property: JsonPropertyName("attributes")] T? Attributes)
    where T : class;
