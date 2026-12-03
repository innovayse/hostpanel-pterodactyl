using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Operations;

/// <summary>
/// Tests the saved server: one read of the server list, which needs a valid Application API key with read access to
/// servers, and reports the number of servers. The Application API does not report the panel's version, so none is
/// given.
/// </summary>
internal sealed class PterodactylConnectionTest
{
    /// <summary>Structured logger.</summary>
    private readonly ILogger _logger;

    /// <summary>Initializes a new instance of the <see cref="PterodactylConnectionTest"/> class.</summary>
    /// <param name="logger">Structured logger.</param>
    public PterodactylConnectionTest(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>Runs the test.</summary>
    /// <param name="api">The panel.</param>
    /// <param name="serverId">The host's server id, for the log.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Connected with the server count, or why not.</returns>
    public async Task<PanelConnectionTestResult> RunAsync(IPterodactylApi api, int serverId, CancellationToken ct)
    {
        try
        {
            var count = await api.CountServersAsync(ct);
            return PanelConnectionTestResult.Connected(null, count);
        }
        catch (PterodactylApiException ex)
        {
            _logger.LogWarning(
                "Pterodactyl connection test of server {ServerId} failed ({Kind}).",
                serverId,
                ex.Kind);
            return PanelConnectionTestResult.Failed(
                ex.Kind is PterodactylFailureKind.CredentialsRejected or PterodactylFailureKind.AccessDenied
                    ? PanelConnectionOutcome.AuthenticationFailed
                    : PanelConnectionOutcome.Unreachable);
        }
    }
}
