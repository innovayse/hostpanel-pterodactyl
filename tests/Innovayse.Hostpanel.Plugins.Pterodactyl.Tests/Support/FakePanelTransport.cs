using Hostpanel.Sdk.Plugins.Provisioning;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

/// <summary>
/// The fake of the host's transport: it hands the plugin a client that talks to the fake panel, and records every
/// client and every server a client was asked for, so a test can tell that the plugin asked with the server (which is
/// what applies the operator's certificate setting) and that it disposed the client.
/// </summary>
internal sealed class FakePanelTransport : IPanelTransport
{
    /// <summary>The handler every client talks to.</summary>
    private readonly HttpMessageHandler _panel;

    /// <summary>Initializes the transport.</summary>
    /// <param name="panel">The handler every client talks to.</param>
    public FakePanelTransport(HttpMessageHandler panel)
    {
        _panel = panel;
    }

    /// <summary>Gets every client the transport created, in order.</summary>
    public List<HttpClient> Clients { get; } = [];

    /// <summary>Gets the servers the plugin named when it asked for a client.</summary>
    public List<PanelServerConnection> ServersAsked { get; } = [];

    /// <summary>Gets how many clients were asked for without a server, which bypasses the certificate setting.</summary>
    public int ClientsWithoutServer { get; private set; }

    /// <inheritdoc/>
    public HttpClient CreateClient()
    {
        ClientsWithoutServer++;
        return NewClient();
    }

    /// <inheritdoc/>
    public HttpClient CreateClient(PanelServerConnection server)
    {
        ServersAsked.Add(server);
        return NewClient();
    }

    /// <summary>Creates a client on the shared handler.</summary>
    /// <returns>The client.</returns>
    private HttpClient NewClient()
    {
        // The handler is the test's, shared by every client, so a client must not dispose it.
        var client = new HttpClient(_panel, disposeHandler: false);
        Clients.Add(client);
        return client;
    }
}
