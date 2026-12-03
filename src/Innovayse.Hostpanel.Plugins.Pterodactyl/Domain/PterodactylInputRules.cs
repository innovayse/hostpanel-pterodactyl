using System.Diagnostics.CodeAnalysis;
using System.Net.Mail;
using System.Text.RegularExpressions;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// What the plugin checks before it sends a value, taken from the panel's own validation rules so a value the panel
/// would refuse is refused here, before any request: <c>App\Rules\Username</c> for user names, <c>User</c> and
/// <c>Server::$validationRules</c> for lengths and e-mail addresses, <c>EggVariable</c> for variable names.
/// </summary>
internal static partial class PterodactylInputRules
{
    /// <summary>The longest text the panel stores in a name, an e-mail address, a user name or an external id.</summary>
    public const int MaxTextLength = 191;

    /// <summary>The longest startup command or docker image the plugin sends, in characters.</summary>
    public const int MaxStartupLength = 4096;

    /// <summary>Tells whether a value can be sent at all: present, not too long, no control character.</summary>
    /// <param name="value">The value.</param>
    /// <param name="maxLength">The longest value allowed, in characters.</param>
    /// <returns><see langword="true"/> when the value can be sent.</returns>
    public static bool IsSendable([NotNullWhen(true)] string? value, int maxLength = MaxTextLength)
    {
        return !string.IsNullOrWhiteSpace(value) && value.Length <= maxLength && !value.Any(char.IsControl);
    }

    /// <summary>
    /// Tells whether a user name is one the panel accepts: it lowercases the name, then requires it to start and end
    /// with a letter or digit and to hold only letters, digits, underscores, dots and hyphens, three characters at
    /// least.
    /// </summary>
    /// <param name="username">The user name.</param>
    /// <returns><see langword="true"/> when the panel would accept it.</returns>
    public static bool IsUsername([NotNullWhen(true)] string? username)
    {
        return username is not null
            && username.Length <= MaxTextLength
            && UsernamePattern().IsMatch(username.ToLowerInvariant());
    }

    /// <summary>Tells whether an e-mail address is a single plain address the panel can store.</summary>
    /// <param name="email">The address.</param>
    /// <returns><see langword="true"/> when it is usable.</returns>
    public static bool IsEmail([NotNullWhen(true)] string? email)
    {
        return IsSendable(email)
            && MailAddress.TryCreate(email, out var parsed)
            && string.Equals(parsed.Address, email, StringComparison.Ordinal)
            && string.IsNullOrEmpty(parsed.DisplayName);
    }

    /// <summary>Tells whether a name is an egg variable name the panel allows.</summary>
    /// <param name="name">The environment variable name.</param>
    /// <returns><see langword="true"/> when it is letters, digits and underscores, 1 to 191 of them.</returns>
    public static bool IsVariableName(string? name)
    {
        return name is not null && VariablePattern().IsMatch(name);
    }

    /// <summary>
    /// The panel's user name rule, applied to the lowercased name; ASCII only, as the panel's PCRE is. It ends at
    /// <c>\z</c>, not <c>$</c>, because .NET's <c>$</c> also matches before a final line feed, which would let a name with a
    /// trailing new line through.
    /// </summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[a-z0-9][a-z0-9_.-]+[a-z0-9]\\z", RegexOptions.CultureInvariant)]
    private static partial Regex UsernamePattern();

    /// <summary>The panel's egg variable name rule; <c>\z</c> so a trailing line feed is not accepted.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[A-Za-z0-9_]{1,191}\\z", RegexOptions.CultureInvariant)]
    private static partial Regex VariablePattern();
}
