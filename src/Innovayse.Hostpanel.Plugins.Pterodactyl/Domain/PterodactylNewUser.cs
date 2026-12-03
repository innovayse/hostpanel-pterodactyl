using System.Text;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// The panel user the plugin creates for a client who has none. The password is a secret: it never appears in
/// <see cref="ToString"/>.
/// </summary>
/// <param name="ExternalId">The user's external id, or <see langword="null"/> when the client reference cannot be one.</param>
/// <param name="Email">The client's e-mail address.</param>
/// <param name="Username">The user name the host chose.</param>
/// <param name="FirstName">The first name the panel requires.</param>
/// <param name="LastName">The last name the panel requires.</param>
/// <param name="Password">The initial password of the user.</param>
internal sealed record PterodactylNewUser(
    string? ExternalId,
    string Email,
    string Username,
    string FirstName,
    string LastName,
    string Password)
{
    /// <summary>Builds the user of a client from what the host sent.</summary>
    /// <param name="clientReference">The host's reference of the client.</param>
    /// <param name="email">The client's e-mail address, already checked.</param>
    /// <param name="username">The user name, already checked.</param>
    /// <param name="name">The client's full name, or <see langword="null"/> when the host has none.</param>
    /// <param name="password">The initial password.</param>
    /// <returns>The user; the user name stands in for a missing first or last name, since the panel requires both.</returns>
    public static PterodactylNewUser For(
        string clientReference,
        string email,
        string username,
        string? name,
        string password)
    {
        var parts = (name ?? string.Empty)
            .Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var first = parts.Length > 0 && PterodactylInputRules.IsSendable(parts[0]) ? parts[0] : username;
        var last = parts.Length > 1 && PterodactylInputRules.IsSendable(parts[1]) ? parts[1] : first;
        return new PterodactylNewUser(
            PterodactylExternalIds.User(clientReference),
            email,
            username,
            first,
            last,
            password);
    }

    /// <summary>Writes the members without the e-mail address, the names and the password.</summary>
    /// <param name="builder">The text being built.</param>
    /// <returns><see langword="true"/>, members were written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("ExternalId = ").Append(ExternalId).Append(", Username = ").Append(Username)
            .Append(", Email = ***, FirstName = ***, LastName = ***, Password = ***");
        return true;
    }
}
