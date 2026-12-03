namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// What a look up by e-mail address found: no user, exactly one user, or several users whose address is the one asked
/// for (ignoring case). Several is ambiguous: the plugin then picks none and creates none.
/// </summary>
/// <param name="User">The one user, or <see langword="null"/> when none or several match.</param>
/// <param name="IsAmbiguous">Whether several users match.</param>
internal sealed record PterodactylEmailMatch(PterodactylUser? User, bool IsAmbiguous)
{
    /// <summary>Gets the answer for no user with that address.</summary>
    public static PterodactylEmailMatch None { get; } = new(null, false);

    /// <summary>Gets the answer for several users with that address.</summary>
    public static PterodactylEmailMatch Ambiguous { get; } = new(null, true);

    /// <summary>Builds the answer for exactly one user.</summary>
    /// <param name="user">The user.</param>
    /// <returns>The answer.</returns>
    public static PterodactylEmailMatch One(PterodactylUser user)
    {
        ArgumentNullException.ThrowIfNull(user);
        return new PterodactylEmailMatch(user, false);
    }
}
