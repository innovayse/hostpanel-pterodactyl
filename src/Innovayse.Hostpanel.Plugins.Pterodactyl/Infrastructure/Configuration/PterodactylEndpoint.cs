using System.Net.Http.Headers;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Configuration;

/// <summary>
/// Where one panel answers and the Application API key the plugin authenticates with. The key is sent as a Bearer
/// token, so it travels only over HTTPS: a server saved without HTTPS is not called. The key never appears in
/// <see cref="ToString"/>.
/// </summary>
internal sealed class PterodactylEndpoint
{
    /// <summary>The port the panel answers on when the server record names none: the HTTPS port.</summary>
    public const int DefaultPort = 443;

    /// <summary>The prefix of an Application API key (<c>ApiKey::getPrefixForType</c>); a Client API key is <c>ptlc_</c>.</summary>
    public const string ApplicationKeyPrefix = "ptla_";

    /// <summary>The authentication scheme of the <c>Authorization</c> header.</summary>
    private const string BearerScheme = "Bearer";

    /// <summary>The key, kept private so only <see cref="Authorization"/> reads it.</summary>
    private readonly string _key;

    /// <summary>Initializes the endpoint.</summary>
    /// <param name="baseAddress">The address of the panel, ending at its root.</param>
    /// <param name="key">The Application API key.</param>
    private PterodactylEndpoint(Uri baseAddress, string key)
    {
        BaseAddress = baseAddress;
        _key = key;
    }

    /// <summary>Gets the address of the panel, ending at its root.</summary>
    public Uri BaseAddress { get; }

    /// <summary>Builds the endpoint of a server the host saved.</summary>
    /// <param name="server">The server: host name, optional port, the HTTPS setting and the key as its API token.</param>
    /// <returns>
    /// The endpoint, or <see langword="null"/> when HTTPS is off, or the address or the key cannot be used.
    /// </returns>
    public static PterodactylEndpoint? TryCreate(PanelServerConnection server)
    {
        var key = server.ApiToken;
        if (!server.UseSsl
            || !PterodactylInputRules.IsSendable(key)
            || !key.StartsWith(ApplicationKeyPrefix, StringComparison.Ordinal)
            || key.Any(char.IsWhiteSpace))
        {
            return null;
        }

        // The scheme, the port, the IPv6 brackets and the refusal of a host name that is not one all come from the SDK.
        try
        {
            return new PterodactylEndpoint(PanelServerAddress.BaseUri(server, DefaultPort), key);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Builds the address of an Application API path.</summary>
    /// <param name="relative">The path below <c>/api/application/</c>, with its query, already escaped.</param>
    /// <returns>The absolute address.</returns>
    public Uri Address(string relative)
    {
        return new Uri(BaseAddress, PterodactylPaths.Root + relative);
    }

    /// <summary>Builds the <c>Authorization</c> header value.</summary>
    /// <returns>The Bearer header carrying the key.</returns>
    public AuthenticationHeaderValue Authorization()
    {
        return new AuthenticationHeaderValue(BearerScheme, _key);
    }

    /// <summary>Describes the endpoint without its key, so a log line or an assertion cannot leak it.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"PterodactylEndpoint {{ BaseAddress = {BaseAddress}, Key = *** }}";
    }
}
