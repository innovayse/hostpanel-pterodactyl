using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Infrastructure;

/// <summary>
/// Reading the panel's answers. The bodies follow the panel's transformers (<c>ServerTransformer</c>,
/// <c>UserTransformer</c>, <c>EggTransformer</c>) and its exception handler, with synthetic values.
/// </summary>
public sealed class PterodactylReplyReaderTests
{
    /// <summary>A server resource as <c>GET /api/application/servers/5</c> answers it.</summary>
    private const string ServerBody = """
        {"object":"server","attributes":{"id":5,"external_id":"hostpanel-service-42",
        "uuid":"1a7ce997-259b-452e-8b4e-cecc464142ca","identifier":"1a7ce997","name":"Gaming","description":"",
        "status":"suspended","suspended":true,
        "limits":{"memory":512,"swap":0,"disk":200,"io":500,"cpu":0,"threads":null,"oom_disabled":true},
        "feature_limits":{"databases":5,"allocations":5,"backups":2},"user":1,"node":1,"allocation":9,"nest":1,
        "egg":5,"container":{"startup_command":"java -jar server.jar","image":"quay.io/example/java","installed":1,
        "environment":{"SERVER_JARFILE":"server.jar"}},"updated_at":"2026-11-30T10:00:00+00:00",
        "created_at":"2026-11-30T10:00:00+00:00"}}
        """;

    /// <summary>A server is read with its id, external id, state, allocation and egg.</summary>
    [Fact]
    public void Server_DocumentedBody_IsRead()
    {
        var server = PterodactylReplyReader.Server("find-server", new PterodactylReply(200, ServerBody));

        Assert.Equal(5, server.Id);
        Assert.Equal("hostpanel-service-42", server.ExternalId);
        Assert.Equal(PterodactylServerState.Suspended, server.State);
        Assert.Equal(9, server.AllocationId);
        Assert.Equal(5, server.EggId);
    }

    /// <summary>A null status is a ready server.</summary>
    [Fact]
    public void Server_NullStatus_IsReady()
    {
        var body = ServerBody.Replace("\"status\":\"suspended\"", "\"status\":null", StringComparison.Ordinal);

        var server = PterodactylReplyReader.Server("find-server", new PterodactylReply(200, body));

        Assert.Equal(PterodactylServerState.Ready, server.State);
    }

    /// <summary>An answer that is not a server is malformed, and the failure does not repeat it.</summary>
    /// <param name="body">The answer.</param>
    [Theory]
    [InlineData("<html>login</html>")]
    [InlineData("{\"object\":\"user\",\"attributes\":{\"id\":1}}")]
    [InlineData("{\"object\":\"server\",\"attributes\":{\"id\":1}}")]
    [InlineData("null")]
    public void Server_OtherBody_IsMalformed(string body)
    {
        var failure = Assert.Throws<PterodactylApiException>(
            () => PterodactylReplyReader.Server("find-server", new PterodactylReply(200, body)));

        Assert.Equal(PterodactylFailureKind.MalformedAnswer, failure.Kind);
        Assert.DoesNotContain(body, failure.Message, StringComparison.Ordinal);
    }

    /// <summary>The user list keeps only the exact address, ignoring case; a partial match is not the user.</summary>
    [Fact]
    public void UserPage_PartialMatches_KeepsOnlyTheExactAddress()
    {
        const string body = """
            {"object":"list","data":[
            {"object":"user","attributes":{"id":1,"external_id":null,"uuid":"c4022c6c-9bf1-4a23-bff9-519cceb38335",
            "username":"codeco","email":"cOwner@example.test","first_name":"A","last_name":"B","language":"en",
            "root_admin":false,"2fa":false,"created_at":"2026-11-30T10:00:00+00:00","updated_at":"2026-11-30T10:00:00+00:00"}},
            {"object":"user","attributes":{"id":2,"external_id":null,"uuid":"d4022c6c-9bf1-4a23-bff9-519cceb38335",
            "username":"owner","email":"Owner@Example.test","first_name":"A","last_name":"B","language":"en",
            "root_admin":true,"2fa":false,"created_at":"2026-11-30T10:00:00+00:00","updated_at":"2026-11-30T10:00:00+00:00"}}],
            "meta":{"pagination":{"total":2,"count":2,"per_page":50,"current_page":1,"total_pages":1,"links":{}}}}
            """;

        var page = PterodactylReplyReader.UserPage("find-user-by-email", new PterodactylReply(200, body), "owner@example.test");

        var user = Assert.Single(page.Matches);
        Assert.Equal(2, user.Id);
        Assert.True(user.IsAdministrator);
        Assert.Equal(1, page.TotalPages);
    }

    /// <summary>The page count comes from the pagination, and a list without one is a single page.</summary>
    [Theory]
    [InlineData("""{"object":"list","data":[],"meta":{"pagination":{"total":250,"count":0,"per_page":100,"current_page":1,"total_pages":3,"links":{}}}}""", 3)]
    [InlineData("""{"object":"list","data":[]}""", 1)]
    [InlineData("""{"object":"list","data":[],"meta":{"pagination":{"total":0,"count":0,"per_page":100,"current_page":1,"total_pages":0,"links":{}}}}""", 1)]
    public void UserPage_TotalPages_IsReadFromThePagination(string body, int expected)
    {
        var page = PterodactylReplyReader.UserPage("find-user-by-email", new PterodactylReply(200, body), "owner@example.test");

        Assert.Empty(page.Matches);
        Assert.Equal(expected, page.TotalPages);
    }

    /// <summary>The total of a list comes from its pagination.</summary>
    [Fact]
    public void Total_List_IsReadFromThePagination()
    {
        const string body = """
            {"object":"list","data":[],"meta":{"pagination":{"total":17,"count":0,"per_page":1,"current_page":1,
            "total_pages":17,"links":{}}}}
            """;

        Assert.Equal(17, PterodactylReplyReader.Total("count-servers", new PterodactylReply(200, body)));
    }

    /// <summary>An egg is read with its image, startup and the default of each variable.</summary>
    [Fact]
    public void Egg_WithVariables_IsRead()
    {
        const string body = """
            {"object":"egg","attributes":{"id":3,"uuid":"9ac39f3d-0c34-4d93-8174-c52ab9e6c57b","name":"Paper","nest":1,
            "author":"parker@example.test","description":"A sample.","docker_image":"ghcr.io/example/java:17",
            "docker_images":{"Java 17":"ghcr.io/example/java:17"},"startup":"java -jar {{SERVER_JARFILE}}",
            "created_at":"2026-11-30T10:00:00+00:00","updated_at":"2026-11-30T10:00:00+00:00",
            "relationships":{"variables":{"object":"list","data":[
            {"object":"egg_variable","attributes":{"id":1,"egg_id":3,"name":"Server Jar File","description":"",
            "env_variable":"SERVER_JARFILE","default_value":"server.jar","user_viewable":true,"user_editable":true,
            "rules":"required|string|max:20","created_at":"2026-11-30T10:00:00+00:00","updated_at":"2026-11-30T10:00:00+00:00"}},
            {"object":"egg_variable","attributes":{"id":2,"egg_id":3,"name":"Version","description":"",
            "env_variable":"VERSION","default_value":null,"user_viewable":true,"user_editable":true,
            "rules":"nullable|string","created_at":"2026-11-30T10:00:00+00:00","updated_at":"2026-11-30T10:00:00+00:00"}}]}}}}
            """;

        var egg = PterodactylReplyReader.Egg("find-egg", new PterodactylReply(200, body));

        Assert.Equal("ghcr.io/example/java:17", egg.DockerImage);
        Assert.Equal("java -jar {{SERVER_JARFILE}}", egg.Startup);
        Assert.Equal("server.jar", egg.Variables["SERVER_JARFILE"]);
        Assert.Equal(string.Empty, egg.Variables["VERSION"]);
    }

    /// <summary>An egg without its included variables is malformed: the create would miss required variables.</summary>
    [Fact]
    public void Egg_WithoutVariables_IsMalformed()
    {
        const string body = """{"object":"egg","attributes":{"id":3,"docker_image":"x","startup":"y"}}""";

        var failure = Assert.Throws<PterodactylApiException>(
            () => PterodactylReplyReader.Egg("find-egg", new PterodactylReply(200, body)));

        Assert.Equal(PterodactylFailureKind.MalformedAnswer, failure.Kind);
    }

    /// <summary>A validation refusal gives the refused field names only, never the sentence.</summary>
    [Fact]
    public void Rejection_ValidationErrors_GiveTheFieldNames()
    {
        const string body = """
            {"errors":[{"code":"ValidationException","status":"422","detail":"The username has already been taken.",
            "meta":{"source_field":"username","rule":"unique"}},
            {"code":"ValidationException","status":"422","detail":"The environment.SERVER_JARFILE field is required.",
            "meta":{"source_field":"environment.SERVER_JARFILE","rule":"required"}}]}
            """;

        var rejection = PterodactylReplyReader.Rejection("create-user", new PterodactylReply(422, body));

        Assert.Equal(new[] { "username", "environment.SERVER_JARFILE" }, rejection.Fields);
        Assert.True(rejection.Touches("environment"));
        Assert.False(rejection.Touches("env"));
    }
}
