using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

/// <summary>
/// A Pterodactyl panel's Application API in memory, for the routes the plugin calls. It keeps users and servers,
/// checks the Bearer key, and answers with the shapes the panel's transformers and exception handler write
/// (<c>{"object": …, "attributes": …}</c>, lists with <c>meta.pagination</c>, and <c>{"errors": [...]}</c> with
/// <c>meta.source_field</c> on HTTP 422). It records every request and can be told to misbehave once.
/// </summary>
internal sealed partial class FakePterodactyl : HttpMessageHandler
{
    /// <summary>The Application API key the fake accepts; synthetic.</summary>
    public const string Key = "ptla_SyntheticApplicationKey0123456789abcdefABCDEF";

    /// <summary>The host name of the fake panel.</summary>
    public const string Host = "panel.example.test";

    /// <summary>The nest the sample egg is in.</summary>
    public const int NestId = 1;

    /// <summary>The sample egg.</summary>
    public const int EggId = 3;

    /// <summary>A second egg in the same nest.</summary>
    public const int OtherEggId = 4;

    /// <summary>The location the fake deploys to.</summary>
    public const int LocationId = 1;

    /// <summary>The default image of the sample egg.</summary>
    public const string EggImage = "ghcr.io/pterodactyl/yolks:java_17";

    /// <summary>The startup command of the sample egg.</summary>
    public const string EggStartup = "java -Xms128M -Xmx{{SERVER_MEMORY}}M -jar {{SERVER_JARFILE}}";

    /// <summary>How many resources a list page holds when the request names no <c>per_page</c>, as the panel does.</summary>
    private const int DefaultPerPage = 50;

    /// <summary>The next id a new record gets.</summary>
    private int _nextId = 100;

    /// <summary>Gets the users by id.</summary>
    public Dictionary<int, FakeUser> Users { get; } = [];

    /// <summary>Gets the servers by id.</summary>
    public Dictionary<int, FakeServer> Servers { get; } = [];

    /// <summary>Gets every request, in order.</summary>
    public List<RecordedRequest> Requests { get; } = [];

    /// <summary>Gets or sets the status a new server gets; <c>installing</c>, as the panel does.</summary>
    public string? StatusOnCreate { get; set; } = "installing";

    /// <summary>
    /// Gets or sets a value indicating whether the next server create is stored and then answered with a timeout, as
    /// when the answer is lost on the way back.
    /// </summary>
    public bool LoseNextCreateAnswer { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether another attempt makes the same server just before the next server
    /// create arrives, so the panel refuses that create's external id as taken.
    /// </summary>
    public bool RaceNextServerCreate { get; set; }

    /// <summary>Gets or sets a field name the next server create is refused on with HTTP 422, or none.</summary>
    public string? RefuseNextServerCreateOn { get; set; }

    /// <summary>Gets or sets a value indicating whether every request answers HTTP 500.</summary>
    public bool Broken { get; set; }

    /// <summary>Counts the requests with a method and a path that starts with a prefix.</summary>
    /// <param name="method">The HTTP method.</param>
    /// <param name="pathPrefix">The path prefix, such as <c>/api/application/servers</c>.</param>
    /// <returns>The count.</returns>
    public int Count(string method, string pathPrefix)
    {
        return Requests.Count(r => r.Method == method && r.PathAndQuery.StartsWith(pathPrefix, StringComparison.Ordinal));
    }

    /// <summary>Adds a user.</summary>
    /// <param name="email">The e-mail address.</param>
    /// <param name="username">The user name.</param>
    /// <param name="externalId">The external id, or <see langword="null"/>.</param>
    /// <param name="rootAdmin">Whether the user is a root administrator.</param>
    /// <returns>The user.</returns>
    public FakeUser AddUser(string email, string username, string? externalId = null, bool rootAdmin = false)
    {
        var user = new FakeUser
        {
            Id = _nextId++,
            Email = email,
            Username = username,
            ExternalId = externalId,
            RootAdmin = rootAdmin,
        };
        Users[user.Id] = user;
        return user;
    }

    /// <summary>Adds a server.</summary>
    /// <param name="externalId">The external id, or <see langword="null"/>.</param>
    /// <param name="status">The status.</param>
    /// <param name="eggId">The egg.</param>
    /// <returns>The server.</returns>
    public FakeServer AddServer(string? externalId, string? status = null, int eggId = EggId)
    {
        var server = new FakeServer
        {
            Id = _nextId++,
            ExternalId = externalId,
            Status = status,
            EggId = eggId,
            AllocationId = _nextId++,
            Name = "sample",
        };
        Servers[server.Id] = server;
        return server;
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var uri = request.RequestUri ?? throw new InvalidOperationException("A request without an address.");
        Requests.Add(new RecordedRequest(
            request.Method.Method,
            uri.PathAndQuery,
            request.Headers.Authorization?.ToString(),
            request.Headers.Accept.ToString(),
            body));

        if (request.Headers.Authorization?.ToString() != "Bearer " + Key)
        {
            return Answer(request, Error(HttpStatusCode.Unauthorized, "AuthenticationException", "Unauthenticated."));
        }

        if (Broken)
        {
            return Answer(
                request,
                Error(HttpStatusCode.InternalServerError, "HttpException", "An unexpected error was encountered."));
        }

        return Answer(request, Route(request.Method.Method, uri, body));
    }

    /// <summary>Tells the answer which request it answers, as a real handler does.</summary>
    /// <param name="request">The request.</param>
    /// <param name="response">The answer.</param>
    /// <returns>The same answer.</returns>
    private static HttpResponseMessage Answer(HttpRequestMessage request, HttpResponseMessage response)
    {
        response.RequestMessage ??= request;
        return response;
    }

    /// <summary>Answers the route of a request.</summary>
    /// <param name="method">The HTTP method.</param>
    /// <param name="uri">The address.</param>
    /// <param name="body">The body.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Route(string method, Uri uri, string body)
    {
        var path = uri.AbsolutePath;
        var query = Uri.UnescapeDataString(uri.Query);
        Match match;
        if (method == "GET" && (match = ExternalServer().Match(path)).Success)
        {
            var externalId = Uri.UnescapeDataString(match.Groups[1].Value);
            var server = Servers.Values.FirstOrDefault(s => s.ExternalId == externalId);
            return server is null ? NotFound() : Json(HttpStatusCode.OK, ServerObject(server));
        }

        if ((match = OneServer().Match(path)).Success)
        {
            var id = int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            var action = match.Groups[2].Success ? match.Groups[2].Value : null;
            return ServerRoute(method, id, action, body);
        }

        if (method == "GET" && path == "/api/application/servers")
        {
            var list = Servers.Values.Take(1).Select(ServerObject).ToList();
            return Json(HttpStatusCode.OK, List(list, Servers.Count));
        }

        if (method == "POST" && path == "/api/application/servers")
        {
            return CreateServer(body);
        }

        if (method == "GET" && (match = ExternalUser().Match(path)).Success)
        {
            var externalId = Uri.UnescapeDataString(match.Groups[1].Value);
            var user = Users.Values.FirstOrDefault(u => u.ExternalId == externalId);
            return user is null ? NotFound() : Json(HttpStatusCode.OK, UserObject(user));
        }

        if (method == "GET" && path == "/api/application/users")
        {
            // Spatie's filter is a partial match on the column, so a near miss is listed too; the list is paged.
            var parameters = QueryParameters(query);
            var email = parameters.GetValueOrDefault("filter[email]", string.Empty);
            var perPage = int.TryParse(parameters.GetValueOrDefault("per_page"), out var size) ? size : DefaultPerPage;
            var page = int.TryParse(parameters.GetValueOrDefault("page"), out var number) ? number : 1;
            var matching = Users.Values
                .Where(u => u.Email.Contains(email, StringComparison.OrdinalIgnoreCase))
                .OrderBy(u => u.Id)
                .ToList();
            var users = matching.Skip((page - 1) * perPage).Take(perPage).Select(UserObject).ToList();
            return Json(HttpStatusCode.OK, List(users, matching.Count, perPage, page));
        }

        if (method == "POST" && path == "/api/application/users")
        {
            return CreateUser(body);
        }

        if (method == "GET" && (match = Egg().Match(path)).Success)
        {
            var nest = int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            var egg = int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
            return nest == NestId && (egg == EggId || egg == OtherEggId)
                ? Json(HttpStatusCode.OK, EggObject(egg))
                : NotFound();
        }

        return NotFound();
    }

    /// <summary>Answers a route on one server.</summary>
    /// <param name="method">The HTTP method.</param>
    /// <param name="id">The server id.</param>
    /// <param name="action">The action, or <see langword="null"/>.</param>
    /// <param name="body">The body.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage ServerRoute(string method, int id, string? action, string body)
    {
        if (!Servers.TryGetValue(id, out var server))
        {
            return NotFound();
        }

        switch (method, action)
        {
            case ("GET", null):
                return Json(HttpStatusCode.OK, ServerObject(server));
            case ("DELETE", null):
                Servers.Remove(id);
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            case ("POST", "suspend"):
                server.Status = "suspended";
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            case ("POST", "unsuspend"):
                server.Status = null;
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            case ("POST", "reinstall"):
                // ReinstallServerService::handle marks the server installing and asks the daemon to reinstall it.
                server.Status = "installing";
                return new HttpResponseMessage(HttpStatusCode.NoContent);
            case ("PATCH", "build"):
                var build = JsonNode.Parse(body)?.AsObject() ?? new JsonObject();
                if (build["allocation"]?.GetValue<int>() != server.AllocationId)
                {
                    return Validation("allocation", "required");
                }

                server.Limits = build["limits"]?.DeepClone().AsObject() ?? new JsonObject();
                server.FeatureLimits = build["feature_limits"]?.DeepClone().AsObject() ?? new JsonObject();
                return Json(HttpStatusCode.OK, ServerObject(server));
            default:
                return NotFound();
        }
    }

    /// <summary>Creates a user the way <c>StoreUserRequest</c> validates it.</summary>
    /// <param name="body">The body.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage CreateUser(string body)
    {
        var request = JsonNode.Parse(body)?.AsObject() ?? new JsonObject();
        var email = request["email"]?.GetValue<string>() ?? string.Empty;
        var username = request["username"]?.GetValue<string>() ?? string.Empty;
        if (Users.Values.Any(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)))
        {
            return Validation("email", "unique");
        }

        if (Users.Values.Any(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase)))
        {
            return Validation("username", "unique");
        }

        var user = AddUser(email, username, request["external_id"]?.GetValue<string>());
        user.Password = request["password"]?.GetValue<string>();
        return Json(HttpStatusCode.Created, UserObject(user));
    }

    /// <summary>Creates a server the way <c>StoreServerRequest</c> validates it.</summary>
    /// <param name="body">The body.</param>
    /// <returns>The answer.</returns>
    /// <exception cref="TaskCanceledException">The answer is lost on purpose.</exception>
    private HttpResponseMessage CreateServer(string body)
    {
        var request = JsonNode.Parse(body)?.AsObject() ?? new JsonObject();
        if (RefuseNextServerCreateOn is { } field)
        {
            RefuseNextServerCreateOn = null;
            return Validation(field, "required");
        }

        var externalId = request["external_id"]?.GetValue<string>();
        if (RaceNextServerCreate)
        {
            // Another attempt makes the same server between the plugin's look up and this create.
            RaceNextServerCreate = false;
            AddServer(externalId, StatusOnCreate);
        }

        if (externalId is not null && Servers.Values.Any(s => s.ExternalId == externalId))
        {
            return Validation("external_id", "unique");
        }

        var server = AddServer(externalId, StatusOnCreate, request["egg"]?.GetValue<int>() ?? 0);
        server.UserId = request["user"]?.GetValue<int>() ?? 0;
        server.Name = request["name"]?.GetValue<string>() ?? string.Empty;
        server.Limits = request["limits"]?.DeepClone().AsObject() ?? new JsonObject();
        server.FeatureLimits = request["feature_limits"]?.DeepClone().AsObject() ?? new JsonObject();
        server.Environment = request["environment"]?.DeepClone().AsObject() ?? new JsonObject();
        if (LoseNextCreateAnswer)
        {
            LoseNextCreateAnswer = false;
            throw new TaskCanceledException("The answer was lost.");
        }

        return Json(HttpStatusCode.Created, ServerObject(server));
    }

    /// <summary>Writes a server the way <c>ServerTransformer</c> does.</summary>
    /// <param name="server">The server.</param>
    /// <returns>The resource.</returns>
    private static JsonObject ServerObject(FakeServer server)
    {
        return new JsonObject
        {
            ["object"] = "server",
            ["attributes"] = new JsonObject
            {
                ["id"] = server.Id,
                ["external_id"] = server.ExternalId,
                ["uuid"] = "0b6b1c4d-5f9a-4e1a-9b55-3f1c2a7d8e90",
                ["identifier"] = "0b6b1c4d",
                ["name"] = server.Name,
                ["description"] = string.Empty,
                ["status"] = server.Status,
                ["suspended"] = server.Status == "suspended",
                ["limits"] = server.Limits.DeepClone(),
                ["feature_limits"] = server.FeatureLimits.DeepClone(),
                ["user"] = server.UserId,
                ["node"] = 1,
                ["allocation"] = server.AllocationId,
                ["nest"] = NestId,
                ["egg"] = server.EggId,
                ["container"] = new JsonObject
                {
                    ["startup_command"] = EggStartup,
                    ["image"] = EggImage,
                    ["installed"] = server.Status == "installing" ? 0 : 1,
                    ["environment"] = server.Environment.DeepClone(),
                },
                ["updated_at"] = "2026-11-30T10:00:00+00:00",
                ["created_at"] = "2026-11-30T10:00:00+00:00",
            },
        };
    }

    /// <summary>Writes a user the way <c>UserTransformer</c> does.</summary>
    /// <param name="user">The user.</param>
    /// <returns>The resource.</returns>
    private static JsonObject UserObject(FakeUser user)
    {
        return new JsonObject
        {
            ["object"] = "user",
            ["attributes"] = new JsonObject
            {
                ["id"] = user.Id,
                ["external_id"] = user.ExternalId,
                ["uuid"] = "7c1d0f0e-2a4b-4c55-8f0e-1d2c3b4a5f60",
                ["username"] = user.Username,
                ["email"] = user.Email,
                ["first_name"] = "Sample",
                ["last_name"] = "Client",
                ["language"] = "en",
                ["root_admin"] = user.RootAdmin,
                ["2fa"] = false,
                ["created_at"] = "2026-11-30T10:00:00+00:00",
                ["updated_at"] = "2026-11-30T10:00:00+00:00",
            },
        };
    }

    /// <summary>Writes an egg with its variables the way <c>EggTransformer</c> does with <c>include=variables</c>.</summary>
    /// <param name="eggId">The egg id.</param>
    /// <returns>The resource.</returns>
    private static JsonObject EggObject(int eggId)
    {
        return new JsonObject
        {
            ["object"] = "egg",
            ["attributes"] = new JsonObject
            {
                ["id"] = eggId,
                ["uuid"] = "5a1b2c3d-4e5f-4a6b-8c7d-9e0f1a2b3c4d",
                ["name"] = "Paper",
                ["nest"] = NestId,
                ["author"] = "support@example.test",
                ["description"] = "A sample egg.",
                ["docker_image"] = EggImage,
                ["docker_images"] = new JsonObject { ["Java 17"] = EggImage },
                ["startup"] = EggStartup,
                ["created_at"] = "2026-11-30T10:00:00+00:00",
                ["updated_at"] = "2026-11-30T10:00:00+00:00",
                ["relationships"] = new JsonObject
                {
                    ["variables"] = new JsonObject
                    {
                        ["object"] = "list",
                        ["data"] = new JsonArray(
                            Variable("SERVER_JARFILE", "server.jar"),
                            Variable("BUILD_NUMBER", "latest")),
                    },
                },
            },
        };
    }

    /// <summary>Writes one egg variable.</summary>
    /// <param name="name">The environment name.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <returns>The resource.</returns>
    private static JsonObject Variable(string name, string defaultValue)
    {
        return new JsonObject
        {
            ["object"] = "egg_variable",
            ["attributes"] = new JsonObject
            {
                ["id"] = 1,
                ["egg_id"] = EggId,
                ["name"] = name,
                ["description"] = string.Empty,
                ["env_variable"] = name,
                ["default_value"] = defaultValue,
                ["user_viewable"] = true,
                ["user_editable"] = true,
                ["rules"] = "required|string|max:20",
            },
        };
    }

    /// <summary>Splits an unescaped query (<c>?a=1&amp;b=2</c>) into its parameters; a repeated name keeps the last value.</summary>
    /// <param name="query">The query, with its leading <c>?</c> or empty.</param>
    /// <returns>The parameters by name.</returns>
    private static Dictionary<string, string> QueryParameters(string query)
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var equals = part.IndexOf('=', StringComparison.Ordinal);
            if (equals > 0)
            {
                parameters[part[..equals]] = part[(equals + 1)..];
            }
        }

        return parameters;
    }

    /// <summary>Writes a list with its pagination.</summary>
    /// <param name="items">The resources of the page.</param>
    /// <param name="total">The total of the whole list.</param>
    /// <returns>The list.</returns>
    private static JsonObject List(IEnumerable<JsonObject> items, int total)
    {
        return List(items, total, DefaultPerPage, 1);
    }

    /// <summary>Writes one page of a list with its pagination.</summary>
    /// <param name="items">The resources of the page.</param>
    /// <param name="total">The total of the whole list.</param>
    /// <param name="perPage">How many resources a page holds.</param>
    /// <param name="page">The page, counted from 1.</param>
    /// <returns>The list.</returns>
    private static JsonObject List(IEnumerable<JsonObject> items, int total, int perPage, int page)
    {
        var data = new JsonArray();
        foreach (var item in items)
        {
            data.Add(item);
        }

        return new JsonObject
        {
            ["object"] = "list",
            ["data"] = data,
            ["meta"] = new JsonObject
            {
                ["pagination"] = new JsonObject
                {
                    ["total"] = total,
                    ["count"] = data.Count,
                    ["per_page"] = perPage,
                    ["current_page"] = page,
                    ["total_pages"] = Math.Max(1, (total + perPage - 1) / perPage),
                    ["links"] = new JsonObject(),
                },
            },
        };
    }

    /// <summary>Answers HTTP 404 the way the panel's handler does.</summary>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage NotFound()
    {
        return Error(
            HttpStatusCode.NotFound,
            "NotFoundHttpException",
            "The requested resource could not be found on the server.");
    }

    /// <summary>Answers HTTP 422 for one field, with a sentence that repeats a value, as the panel's can.</summary>
    /// <param name="field">The refused field.</param>
    /// <param name="rule">The failed rule.</param>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage Validation(string field, string rule)
    {
        var error = new JsonObject
        {
            ["code"] = "ValidationException",
            ["status"] = "422",
            ["detail"] = $"The {field} field is invalid: owner@example.test.",
            ["meta"] = new JsonObject { ["source_field"] = field, ["rule"] = rule },
        };
        return Json((HttpStatusCode)422, new JsonObject { ["errors"] = new JsonArray(error) });
    }

    /// <summary>Answers an error the way the panel's handler does.</summary>
    /// <param name="status">The status.</param>
    /// <param name="code">The error class.</param>
    /// <param name="detail">The sentence.</param>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage Error(HttpStatusCode status, string code, string detail)
    {
        var error = new JsonObject
        {
            ["code"] = code,
            ["status"] = ((int)status).ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["detail"] = detail,
        };
        return Json(status, new JsonObject { ["errors"] = new JsonArray(error) });
    }

    /// <summary>Answers JSON.</summary>
    /// <param name="status">The status.</param>
    /// <param name="body">The body.</param>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage Json(HttpStatusCode status, JsonNode body)
    {
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
    }

    /// <summary>The server look up by external id.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^/api/application/servers/external/([^/]+)$")]
    private static partial Regex ExternalServer();

    /// <summary>One server and an optional action.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^/api/application/servers/([0-9]+)(?:/([a-z]+))?$")]
    private static partial Regex OneServer();

    /// <summary>The user look up by external id.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^/api/application/users/external/([^/]+)$")]
    private static partial Regex ExternalUser();

    /// <summary>One egg of a nest.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^/api/application/nests/([0-9]+)/eggs/([0-9]+)$")]
    private static partial Regex Egg();
}
