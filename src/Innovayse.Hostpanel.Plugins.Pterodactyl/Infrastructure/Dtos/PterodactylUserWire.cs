using System.Text.Json.Serialization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

/// <summary>The attributes of a user (<c>UserTransformer</c>) the plugin reads.</summary>
/// <param name="Id">The internal user id.</param>
/// <param name="Email">The e-mail address, compared with the one looked up and then dropped.</param>
/// <param name="RootAdmin">Whether the user is a root administrator.</param>
internal sealed record PterodactylUserWire(
    [property: JsonPropertyName("id")] int? Id,
    [property: JsonPropertyName("email")] string? Email,
    [property: JsonPropertyName("root_admin")] bool? RootAdmin);
