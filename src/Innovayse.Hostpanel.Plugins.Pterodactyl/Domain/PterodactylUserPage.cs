namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>One page of a user list filtered by e-mail address, reduced to the users whose address matches exactly.</summary>
/// <param name="Matches">The users of this page whose address is exactly the one asked for, ignoring case.</param>
/// <param name="TotalPages">How many pages the whole list has; at least 1.</param>
internal sealed record PterodactylUserPage(IReadOnlyList<PterodactylUser> Matches, int TotalPages);
