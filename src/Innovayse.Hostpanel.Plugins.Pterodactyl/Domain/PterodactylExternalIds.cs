using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// The external ids the plugin gives the panel's servers and users. The panel keeps an external id unique per table
/// (<c>unique:servers</c> and <c>unique:users,external_id</c>) and can look a record up by it, which is what makes a
/// create safe to repeat: a retry after a timeout finds the server the first attempt made.
/// </summary>
internal static class PterodactylExternalIds
{
    /// <summary>The prefix of a server's external id.</summary>
    public const string ServerPrefix = "hostpanel-service-";

    /// <summary>The prefix of a user's external id.</summary>
    public const string UserPrefix = "hostpanel-client-";

    /// <summary>Builds the external id of a service's server.</summary>
    /// <param name="serviceId">The host's service id.</param>
    /// <returns>The external id, <c>hostpanel-service-{serviceId}</c>.</returns>
    public static string Server(int serviceId)
    {
        return ServerPrefix + serviceId.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Builds the external id of a client's panel user.</summary>
    /// <param name="clientReference">The host's reference of the client.</param>
    /// <returns>
    /// The external id, <c>hostpanel-client-{reference}</c>, or <see langword="null"/> when the reference holds
    /// something other than letters, digits, dots, underscores and hyphens or would make the id too long.
    /// </returns>
    public static string? User(string? clientReference)
    {
        if (string.IsNullOrEmpty(clientReference)
            || UserPrefix.Length + clientReference.Length > PterodactylInputRules.MaxTextLength
            || !clientReference.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-'))
        {
            return null;
        }

        return UserPrefix + clientReference;
    }
}
