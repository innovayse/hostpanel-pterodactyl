using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// The provisioning reference the plugin hands the host for a service: the panel's internal server id, written in
/// invariant digits. Every Application API call on a server takes that id.
/// </summary>
internal static class PterodactylServerRef
{
    /// <summary>The most digits a reference may have; an <see cref="int"/> has ten.</summary>
    private const int MaxDigits = 10;

    /// <summary>Writes the reference of a server.</summary>
    /// <param name="serverId">The panel's internal server id.</param>
    /// <returns>The reference.</returns>
    public static string Format(int serverId)
    {
        return serverId.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Reads a reference the plugin handed out.</summary>
    /// <param name="reference">The stored reference, or <see langword="null"/> when the service has none.</param>
    /// <returns>The server id, or <see langword="null"/> when the text is not one the plugin writes.</returns>
    public static int? TryParse(string? reference)
    {
        if (string.IsNullOrEmpty(reference) || reference.Length > MaxDigits || !reference.All(char.IsAsciiDigit))
        {
            return null;
        }

        return int.TryParse(reference, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id
            : null;
    }
}
