using System.Text.Json;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure.Dtos;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure;

/// <summary>
/// Reads the panel's JSON into Domain types. An answer that is not the shape the panel's transformers write is a
/// <see cref="PterodactylApiException"/> of kind <see cref="PterodactylFailureKind.MalformedAnswer"/>; the body itself
/// is never put in it.
/// </summary>
internal static class PterodactylReplyReader
{
    /// <summary>The resource name of a server.</summary>
    public const string ServerObject = "server";

    /// <summary>The resource name of a user.</summary>
    public const string UserObject = "user";

    /// <summary>The resource name of an egg.</summary>
    public const string EggObject = "egg";

    /// <summary>The error code of a validation refusal.</summary>
    public const string ValidationCode = "ValidationException";

    /// <summary>Reads a server resource.</summary>
    /// <param name="operation">The call's name, for the failure.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The server.</returns>
    /// <exception cref="PterodactylApiException">The answer is not a server.</exception>
    public static PterodactylServer Server(string operation, PterodactylReply reply)
    {
        var wire = Parse<PterodactylObjectWire<PterodactylServerWire>>(operation, reply);
        return ToServer(operation, reply, wire);
    }

    /// <summary>Reads a user resource.</summary>
    /// <param name="operation">The call's name, for the failure.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The user.</returns>
    /// <exception cref="PterodactylApiException">The answer is not a user.</exception>
    public static PterodactylUser User(string operation, PterodactylReply reply)
    {
        var wire = Parse<PterodactylObjectWire<PterodactylUserWire>>(operation, reply);
        if (wire is not { Object: UserObject, Attributes: { Id: { } id } user })
        {
            throw Malformed(operation, reply);
        }

        return new PterodactylUser(id, user.RootAdmin ?? false);
    }

    /// <summary>
    /// Reads one page of a user list filtered by e-mail address and keeps every user whose address is exactly the one
    /// asked for, ignoring case as the panel's database does. The panel's filter is a partial match, so near misses are
    /// dropped here.
    /// </summary>
    /// <param name="operation">The call's name, for the failure.</param>
    /// <param name="reply">The answer.</param>
    /// <param name="email">The address that was looked up.</param>
    /// <returns>The exact matches of the page and how many pages the list has (1 when the answer carries no pagination).</returns>
    /// <exception cref="PterodactylApiException">The answer is not a user list.</exception>
    public static PterodactylUserPage UserPage(string operation, PterodactylReply reply, string email)
    {
        var wire = Parse<PterodactylListWire<PterodactylUserWire>>(operation, reply);
        if (wire?.Data is null)
        {
            throw Malformed(operation, reply);
        }

        var matches = new List<PterodactylUser>();
        foreach (var item in wire.Data)
        {
            if (item.Attributes is { Id: { } id } user
                && string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                matches.Add(new PterodactylUser(id, user.RootAdmin ?? false));
            }
        }

        var totalPages = wire.Meta?.Pagination?.TotalPages ?? 1;
        return new PterodactylUserPage(matches, Math.Max(totalPages, 1));
    }

    /// <summary>Reads the total of a list.</summary>
    /// <param name="operation">The call's name, for the failure.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The total, or <see langword="null"/> when the list carries none.</returns>
    /// <exception cref="PterodactylApiException">The answer is not a list.</exception>
    public static int? Total(string operation, PterodactylReply reply)
    {
        var wire = Parse<PterodactylListWire<PterodactylServerWire>>(operation, reply);
        if (wire?.Data is null)
        {
            throw Malformed(operation, reply);
        }

        return wire.Meta?.Pagination?.Total;
    }

    /// <summary>Reads an egg with its included variables.</summary>
    /// <param name="operation">The call's name, for the failure.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The egg.</returns>
    /// <exception cref="PterodactylApiException">The answer is not an egg, or its variables were not included.</exception>
    public static PterodactylEgg Egg(string operation, PterodactylReply reply)
    {
        var wire = Parse<PterodactylObjectWire<PterodactylEggWire>>(operation, reply);
        if (wire is not { Object: EggObject, Attributes: { } egg }
            || egg.Relationships?.Variables?.Data is not { } variables)
        {
            throw Malformed(operation, reply);
        }

        var defaults = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var variable in variables)
        {
            if (variable.Attributes?.EnvVariable is { } name && PterodactylInputRules.IsVariableName(name))
            {
                defaults[name] = variable.Attributes.DefaultValue ?? string.Empty;
            }
        }

        return new PterodactylEgg(egg.DockerImage ?? string.Empty, egg.Startup ?? string.Empty, defaults);
    }

    /// <summary>Reads the fields a validation refusal (HTTP 422) names.</summary>
    /// <param name="operation">The call's name, for the failure.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The refused fields; possibly empty when the panel named none.</returns>
    /// <exception cref="PterodactylApiException">The answer is not the panel's error shape.</exception>
    public static PterodactylRejection Rejection(string operation, PterodactylReply reply)
    {
        var wire = Parse<PterodactylErrorsWire>(operation, reply);
        if (wire?.Errors is null)
        {
            throw Malformed(operation, reply);
        }

        var fields = wire.Errors
            .Where(e => e.Code == ValidationCode && !string.IsNullOrEmpty(e.Meta?.SourceField))
            .Select(e => e.Meta?.SourceField ?? string.Empty)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return new PterodactylRejection(fields);
    }

    /// <summary>Maps a server resource.</summary>
    /// <param name="operation">The call's name, for the failure.</param>
    /// <param name="reply">The answer.</param>
    /// <param name="wire">The resource.</param>
    /// <returns>The server.</returns>
    /// <exception cref="PterodactylApiException">A member the plugin needs is missing.</exception>
    private static PterodactylServer ToServer(
        string operation,
        PterodactylReply reply,
        PterodactylObjectWire<PterodactylServerWire>? wire)
    {
        if (wire is not
            {
                Object: ServerObject,
                Attributes: { Id: { } id, Allocation: { } allocation, Egg: { } egg } server,
            })
        {
            throw Malformed(operation, reply);
        }

        return new PterodactylServer(id, server.ExternalId, PterodactylServerStates.Parse(server.Status), allocation, egg);
    }

    /// <summary>Parses the body.</summary>
    /// <typeparam name="T">The wire type.</typeparam>
    /// <param name="operation">The call's name, for the failure.</param>
    /// <param name="reply">The answer.</param>
    /// <returns>The wire value, or <see langword="null"/> for a JSON <c>null</c>.</returns>
    /// <exception cref="PterodactylApiException">The body is not JSON of that shape.</exception>
    private static T? Parse<T>(string operation, PterodactylReply reply)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(reply.Body);
        }
        catch (JsonException)
        {
            throw Malformed(operation, reply);
        }
    }

    /// <summary>Builds the failure for an answer the plugin cannot read.</summary>
    /// <param name="operation">The call's name.</param>
    /// <param name="reply">The answer, whose status is kept and whose body is not.</param>
    /// <returns>The exception to throw.</returns>
    private static PterodactylApiException Malformed(string operation, PterodactylReply reply)
    {
        return new PterodactylApiException(
            operation,
            PterodactylFailureKind.MalformedAnswer,
            reply.Status,
            "the answer is not the panel's JSON");
    }
}
