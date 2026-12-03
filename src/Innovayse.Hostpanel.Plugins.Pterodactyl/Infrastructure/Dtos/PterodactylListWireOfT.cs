using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>A list as the panel writes it: <c>{"object": "list", "data": [...], "meta": {"pagination": {...}}}</c>.</summary>
/// <typeparam name="T">The attributes of each resource.</typeparam>
/// <param name="Data">The resources of this page.</param>
/// <param name="Meta">The pagination, absent on an included relationship.</param>
internal sealed record PterodactylListWire<T>(
    [property: JsonPropertyName("data")] IReadOnlyList<PterodactylObjectWire<T>>? Data,
    [property: JsonPropertyName("meta")] PterodactylMetaWire? Meta)
    where T : class;
