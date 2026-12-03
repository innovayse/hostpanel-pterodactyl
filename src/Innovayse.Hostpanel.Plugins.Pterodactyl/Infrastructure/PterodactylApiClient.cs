using System.Text.Json.Nodes;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure;

/// <summary>
/// The Application API calls of <see cref="IPterodactylApi"/>: builds each request and reads what its answer means.
/// HTTP 404 is "not there" for a read, HTTP 422 is a refusal naming fields, the documented success status is the
/// record, and anything else leaves the outcome unknown and is thrown.
/// </summary>
internal sealed class PterodactylApiClient : IPterodactylApi
{
    /// <summary>HTTP 200, the answer of a read or an update.</summary>
    private const int Ok = 200;

    /// <summary>HTTP 201, the answer of a create.</summary>
    private const int Created = 201;

    /// <summary>HTTP 204, the answer of a suspend, an unsuspend or a delete.</summary>
    private const int NoContent = 204;

    /// <summary>HTTP 404, the answer for a record the panel does not hold.</summary>
    private const int NotFound = 404;

    /// <summary>HTTP 422, the answer of a request the panel's validation refused.</summary>
    private const int Unprocessable = 422;

    /// <summary>
    /// The most pages of the e-mail look up the plugin reads (<see cref="PterodactylPaths.UsersPerPage"/> users each);
    /// a longer list is not read at all, so a panel can never keep the create looping.
    /// </summary>
    private const int MaxUserPages = 50;

    /// <summary>Sends the calls.</summary>
    private readonly PterodactylChannel _channel;

    /// <summary>Initializes a new instance of the <see cref="PterodactylApiClient"/> class.</summary>
    /// <param name="channel">Sends the calls; disposed with this client.</param>
    public PterodactylApiClient(PterodactylChannel channel)
    {
        _channel = channel;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _channel.Dispose();
    }

    /// <inheritdoc/>
    public Task<PterodactylServer?> FindServerByExternalIdAsync(string externalId, CancellationToken ct)
    {
        return ReadServerAsync(PterodactylPaths.FindServerByExternalId, PterodactylPaths.ServerByExternalId(externalId), ct);
    }

    /// <inheritdoc/>
    public Task<PterodactylServer?> FindServerAsync(int serverId, CancellationToken ct)
    {
        return ReadServerAsync(PterodactylPaths.FindServer, PterodactylPaths.Server(serverId), ct);
    }

    /// <inheritdoc/>
    public async Task<int?> CountServersAsync(CancellationToken ct)
    {
        var operation = PterodactylPaths.CountServers;
        var reply = await _channel.SendAsync(new PterodactylCall(operation, HttpMethod.Get, PterodactylPaths.ServerCount, null), ct);
        Expect(operation, reply, Ok);
        return PterodactylReplyReader.Total(operation, reply);
    }

    /// <inheritdoc/>
    public async Task<PterodactylUser?> FindUserByExternalIdAsync(string externalId, CancellationToken ct)
    {
        var operation = PterodactylPaths.FindUserByExternalId;
        var reply = await _channel.SendAsync(
            new PterodactylCall(operation, HttpMethod.Get, PterodactylPaths.UserByExternalId(externalId), null),
            ct);
        if (reply.Status == NotFound)
        {
            return null;
        }

        Expect(operation, reply, Ok);
        return PterodactylReplyReader.User(operation, reply);
    }

    /// <inheritdoc/>
    public async Task<PterodactylEmailMatch> FindUserByEmailAsync(string email, CancellationToken ct)
    {
        // The panel's filter is a partial match, so the exact match may be on any page: every page is read.
        var operation = PterodactylPaths.FindUserByEmail;
        var matches = new List<PterodactylUser>();
        var totalPages = 1;
        for (var page = 1; page <= totalPages; page++)
        {
            var reply = await _channel.SendAsync(
                new PterodactylCall(operation, HttpMethod.Get, PterodactylPaths.UsersByEmail(email, page), null),
                ct);
            Expect(operation, reply, Ok);
            var read = PterodactylReplyReader.UserPage(operation, reply, email);
            if (read.TotalPages > MaxUserPages)
            {
                // Without every page an exact match could be missed and a second user made: the outcome stays unknown.
                throw new PterodactylApiException(
                    operation,
                    PterodactylFailureKind.UnexpectedStatus,
                    reply.Status,
                    "the user list is longer than the plugin reads");
            }

            totalPages = read.TotalPages;
            matches.AddRange(read.Matches);
        }

        return matches.Select(m => m.Id).Distinct().Count() switch
        {
            0 => PterodactylEmailMatch.None,
            1 => PterodactylEmailMatch.One(matches[0]),
            _ => PterodactylEmailMatch.Ambiguous,
        };
    }

    /// <inheritdoc/>
    public async Task<PterodactylResult<PterodactylUser>> CreateUserAsync(PterodactylNewUser user, CancellationToken ct)
    {
        var body = new JsonObject
        {
            ["email"] = user.Email,
            ["username"] = user.Username,
            ["first_name"] = user.FirstName,
            ["last_name"] = user.LastName,
            ["password"] = user.Password,
        };
        if (user.ExternalId is not null)
        {
            body["external_id"] = user.ExternalId;
        }

        var operation = PterodactylPaths.CreateUser;
        var reply = await _channel.SendAsync(new PterodactylCall(operation, HttpMethod.Post, PterodactylPaths.Users, body), ct);
        if (reply.Status == Unprocessable)
        {
            return PterodactylResult<PterodactylUser>.Refuse(PterodactylReplyReader.Rejection(operation, reply));
        }

        Expect(operation, reply, Created);
        return PterodactylResult<PterodactylUser>.Ok(PterodactylReplyReader.User(operation, reply));
    }

    /// <inheritdoc/>
    public async Task<PterodactylEgg?> FindEggAsync(int nestId, int eggId, CancellationToken ct)
    {
        var operation = PterodactylPaths.FindEgg;
        var reply = await _channel.SendAsync(
            new PterodactylCall(operation, HttpMethod.Get, PterodactylPaths.Egg(nestId, eggId), null),
            ct);
        if (reply.Status == NotFound)
        {
            return null;
        }

        Expect(operation, reply, Ok);
        return PterodactylReplyReader.Egg(operation, reply);
    }

    /// <inheritdoc/>
    public async Task<PterodactylResult<PterodactylServer>> CreateServerAsync(
        PterodactylNewServer server,
        CancellationToken ct)
    {
        var environment = new JsonObject();
        foreach (var (name, value) in server.Environment)
        {
            environment[name] = value;
        }

        var body = new JsonObject
        {
            ["external_id"] = server.ExternalId,
            ["name"] = server.Name,
            ["user"] = server.OwnerId,
            ["egg"] = server.EggId,
            ["docker_image"] = server.DockerImage,
            ["startup"] = server.Startup,
            ["environment"] = environment,
            ["limits"] = LimitsBody(server.Limits),
            ["feature_limits"] = FeatureLimitsBody(server.Limits),
            ["deploy"] = new JsonObject
            {
                ["locations"] = new JsonArray(server.LocationId),
                ["dedicated_ip"] = false,
                ["port_range"] = new JsonArray(),
            },
        };

        var operation = PterodactylPaths.CreateServer;
        var reply = await _channel.SendAsync(new PterodactylCall(operation, HttpMethod.Post, PterodactylPaths.Servers, body), ct);
        if (reply.Status == Unprocessable)
        {
            return PterodactylResult<PterodactylServer>.Refuse(PterodactylReplyReader.Rejection(operation, reply));
        }

        Expect(operation, reply, Created);
        return PterodactylResult<PterodactylServer>.Ok(PterodactylReplyReader.Server(operation, reply));
    }

    /// <inheritdoc/>
    public async Task<PterodactylResult<PterodactylServer>> UpdateBuildAsync(
        int serverId,
        int allocationId,
        PterodactylLimits limits,
        CancellationToken ct)
    {
        var body = new JsonObject
        {
            ["allocation"] = allocationId,
            ["limits"] = LimitsBody(limits),
            ["feature_limits"] = FeatureLimitsBody(limits),
        };

        var operation = PterodactylPaths.UpdateBuild;
        var reply = await _channel.SendAsync(
            new PterodactylCall(operation, HttpMethod.Patch, PterodactylPaths.Server(serverId, PterodactylPaths.BuildAction), body),
            ct);
        if (reply.Status == Unprocessable)
        {
            return PterodactylResult<PterodactylServer>.Refuse(PterodactylReplyReader.Rejection(operation, reply));
        }

        Expect(operation, reply, Ok);
        return PterodactylResult<PterodactylServer>.Ok(PterodactylReplyReader.Server(operation, reply));
    }

    /// <inheritdoc/>
    public Task<bool> SuspendAsync(int serverId, CancellationToken ct)
    {
        return ActAsync(PterodactylPaths.Suspend, HttpMethod.Post, PterodactylPaths.Server(serverId, PterodactylPaths.SuspendAction), ct);
    }

    /// <inheritdoc/>
    public Task<bool> UnsuspendAsync(int serverId, CancellationToken ct)
    {
        return ActAsync(PterodactylPaths.Unsuspend, HttpMethod.Post, PterodactylPaths.Server(serverId, PterodactylPaths.UnsuspendAction), ct);
    }

    /// <inheritdoc/>
    public Task<bool> ReinstallAsync(int serverId, CancellationToken ct)
    {
        return ActAsync(PterodactylPaths.Reinstall, HttpMethod.Post, PterodactylPaths.Server(serverId, PterodactylPaths.ReinstallAction), ct);
    }

    /// <inheritdoc/>
    public Task<bool> DeleteServerAsync(int serverId, CancellationToken ct)
    {
        return ActAsync(PterodactylPaths.DeleteServer, HttpMethod.Delete, PterodactylPaths.Server(serverId), ct);
    }

    /// <summary>Builds the <c>limits</c> object; <c>threads</c> is left null so the server is not pinned to cores.</summary>
    /// <param name="limits">The limits.</param>
    /// <returns>The JSON object.</returns>
    private static JsonObject LimitsBody(PterodactylLimits limits)
    {
        return new JsonObject
        {
            ["memory"] = limits.MemoryMib,
            ["swap"] = limits.SwapMib,
            ["disk"] = limits.DiskMib,
            ["io"] = limits.IoWeight,
            ["cpu"] = limits.CpuPercent,
            ["threads"] = null,
        };
    }

    /// <summary>Builds the <c>feature_limits</c> object.</summary>
    /// <param name="limits">The limits.</param>
    /// <returns>The JSON object.</returns>
    private static JsonObject FeatureLimitsBody(PterodactylLimits limits)
    {
        return new JsonObject
        {
            ["databases"] = limits.Databases,
            ["allocations"] = limits.Allocations,
            ["backups"] = limits.Backups,
        };
    }

    /// <summary>Throws unless the answer has the documented success status.</summary>
    /// <param name="operation">The call's name.</param>
    /// <param name="reply">The answer.</param>
    /// <param name="expected">The documented status.</param>
    /// <exception cref="PterodactylApiException">The status is another one.</exception>
    private static void Expect(string operation, PterodactylReply reply, int expected)
    {
        if (reply.Status != expected)
        {
            throw new PterodactylApiException(
                operation,
                PterodactylFailureKind.UnexpectedStatus,
                reply.Status,
                "the panel answered a status the call does not document");
        }
    }

    /// <summary>Reads one server, where HTTP 404 means it does not exist.</summary>
    /// <param name="operation">The call's name.</param>
    /// <param name="path">The relative path.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The server, or <see langword="null"/>.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    private async Task<PterodactylServer?> ReadServerAsync(string operation, string path, CancellationToken ct)
    {
        var reply = await _channel.SendAsync(new PterodactylCall(operation, HttpMethod.Get, path, null), ct);
        if (reply.Status == NotFound)
        {
            return null;
        }

        Expect(operation, reply, Ok);
        return PterodactylReplyReader.Server(operation, reply);
    }

    /// <summary>Sends an action that answers HTTP 204, where HTTP 404 means the server does not exist.</summary>
    /// <param name="operation">The call's name.</param>
    /// <param name="method">The HTTP method.</param>
    /// <param name="path">The relative path.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="false"/> when the server does not exist.</returns>
    /// <exception cref="PterodactylApiException">The outcome is unknown.</exception>
    private async Task<bool> ActAsync(string operation, HttpMethod method, string path, CancellationToken ct)
    {
        var reply = await _channel.SendAsync(new PterodactylCall(operation, method, path, null), ct);
        if (reply.Status == NotFound)
        {
            return false;
        }

        Expect(operation, reply, NoContent);
        return true;
    }
}
