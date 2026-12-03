namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>A panel user, reduced to what the plugin decides on. The e-mail address is not kept.</summary>
/// <param name="Id">The panel's internal user id, which a new server names as its owner.</param>
/// <param name="IsAdministrator">Whether the user is a root administrator of the panel.</param>
internal sealed record PterodactylUser(int Id, bool IsAdministrator);
