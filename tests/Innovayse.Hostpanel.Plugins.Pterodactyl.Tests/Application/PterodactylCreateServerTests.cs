using System.Globalization;
using System.Text.Json.Nodes;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Exceptions;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Application;

/// <summary>Creating a server: the user, the egg, the limits, idempotency and every way a create can fail.</summary>
public sealed class PterodactylCreateServerTests
{
    /// <summary>The external id the sample service's server carries.</summary>
    private static readonly string SampleExternalId = PterodactylExternalIds.Server(ProviderHarness.SampleServiceId);

    /// <summary>A new client gets a panel user and a server built from the package plan; the create answers pending.</summary>
    [Fact]
    public async Task CreateAccount_NewClient_CreatesUserAndServerFromThePlan()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, result.Outcome);
        var user = Assert.Single(harness.Panel.Users.Values);
        Assert.Equal(ProviderHarness.SampleEmail, user.Email);
        Assert.Equal(ProviderHarness.SampleUsername, user.Username);
        Assert.Equal(PterodactylExternalIds.UserPrefix + ProviderHarness.SampleClient, user.ExternalId);
        var server = Assert.Single(harness.Panel.Servers.Values);
        Assert.Equal(PterodactylServerRef.Format(server.Id), result.ProvisioningRef);
        Assert.Equal(SampleExternalId, server.ExternalId);
        Assert.Equal(user.Id, server.UserId);
        Assert.Equal(FakePterodactyl.EggId, server.EggId);
        Assert.Equal(2048, server.Limits["memory"]?.GetValue<long>());
        Assert.Equal(10240, server.Limits["disk"]?.GetValue<long>());
        Assert.Equal(100, server.Limits["cpu"]?.GetValue<int>());
        Assert.Equal(1, server.FeatureLimits["databases"]?.GetValue<int>());
        Assert.Equal("server.jar", server.Environment["SERVER_JARFILE"]?.GetValue<string>());
        Assert.Equal("1.20.4", server.Environment["BUILD_NUMBER"]?.GetValue<string>());
    }

    /// <summary>The create asks the panel to deploy to the plan's location, with the egg's image and startup.</summary>
    [Fact]
    public async Task CreateAccount_Request_DeploysToTheLocationWithTheEggDefaults()
    {
        var harness = new ProviderHarness();

        await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        var create = harness.Panel.Requests.Single(r => r.Method == "POST" && r.PathAndQuery == "/api/application/servers");
        var body = JsonNode.Parse(create.Body)?.AsObject() ?? throw new InvalidOperationException("No body.");
        Assert.Equal(FakePterodactyl.LocationId, body["deploy"]?["locations"]?[0]?.GetValue<int>());
        Assert.False(body["deploy"]?["dedicated_ip"]?.GetValue<bool>());
        Assert.Equal(FakePterodactyl.EggImage, body["docker_image"]?.GetValue<string>());
        Assert.Equal(FakePterodactyl.EggStartup, body["startup"]?.GetValue<string>());
        Assert.Equal("mc.example.test", body["name"]?.GetValue<string>());
    }

    /// <summary>A server that finished installing in the panel answers succeeded on the first create.</summary>
    [Fact]
    public async Task CreateAccount_PanelInstallsAtOnce_Succeeds()
    {
        var harness = new ProviderHarness();
        harness.Panel.StatusOnCreate = null;

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
    }

    /// <summary>A repeat while the server installs answers pending with the same reference and creates nothing.</summary>
    [Fact]
    public async Task CreateAccount_RepeatWhileInstalling_StaysPendingWithoutASecondServer()
    {
        var harness = new ProviderHarness();
        var first = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        var second = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Pending, second.Outcome);
        Assert.Equal(first.ProvisioningRef, second.ProvisioningRef);
        Assert.Single(harness.Panel.Servers);
        Assert.Single(harness.Panel.Users);
    }

    /// <summary>A repeat after the installation finished answers already applied with the same reference.</summary>
    [Fact]
    public async Task CreateAccount_RepeatAfterInstall_IsAlreadyApplied()
    {
        var harness = new ProviderHarness();
        var first = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);
        harness.Panel.Servers.Values.Single().Status = null;

        var second = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.Equal(first.ProvisioningRef, second.ProvisioningRef);
        Assert.Single(harness.Panel.Servers);
    }

    /// <summary>
    /// A duplicate account: the server of the service already exists, so the create sends no user or server create.
    /// </summary>
    [Fact]
    public async Task CreateAccount_ServerAlreadyExists_DoesNotCreateAgain()
    {
        var harness = new ProviderHarness();
        var existing = harness.Panel.AddServer(SampleExternalId);

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(PterodactylServerRef.Format(existing.Id), result.ProvisioningRef);
        Assert.Equal(0, harness.Panel.Count("POST", "/api/application/servers"));
        Assert.Equal(0, harness.Panel.Count("POST", "/api/application/users"));
    }

    /// <summary>A client who already has a panel user (same e-mail address) gets the server on that user.</summary>
    [Fact]
    public async Task CreateAccount_UserExistsByEmail_ReusesIt()
    {
        var harness = new ProviderHarness();
        var user = harness.Panel.AddUser(ProviderHarness.SampleEmail, "someone");

        await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Single(harness.Panel.Users);
        Assert.Equal(user.Id, harness.Panel.Servers.Values.Single().UserId);
    }

    /// <summary>A user whose address only contains the client's is not taken for the client.</summary>
    [Fact]
    public async Task CreateAccount_UserWithSimilarEmail_IsNotReused()
    {
        var harness = new ProviderHarness();
        harness.Panel.AddUser("co" + ProviderHarness.SampleEmail, "someone");

        await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(2, harness.Panel.Users.Count);
    }

    /// <summary>The exact address is found on a later page of the partial match list, and every page is read.</summary>
    [Fact]
    public async Task CreateAccount_ExactEmailOnALaterPage_IsReused()
    {
        var harness = new ProviderHarness();
        for (var i = 0; i < 150; i++)
        {
            var n = i.ToString(CultureInfo.InvariantCulture);
            harness.Panel.AddUser("x" + n + ProviderHarness.SampleEmail, "near" + n);
        }

        var user = harness.Panel.AddUser(ProviderHarness.SampleEmail, "someone");

        await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(user.Id, harness.Panel.Servers.Values.Single().UserId);
        Assert.Equal(0, harness.Panel.Count("POST", "/api/application/users"));
        Assert.Equal(2, harness.Panel.Count("GET", "/api/application/users?"));
    }

    /// <summary>The address is compared ignoring case, as the panel's database does.</summary>
    [Fact]
    public async Task CreateAccount_EmailInAnotherCase_IsReused()
    {
        var harness = new ProviderHarness();
        var user = harness.Panel.AddUser(ProviderHarness.SampleEmail.ToUpperInvariant(), "someone");

        await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Single(harness.Panel.Users);
        Assert.Equal(user.Id, harness.Panel.Servers.Values.Single().UserId);
    }

    /// <summary>Several users with exactly the address are ambiguous: none is picked, none is made, the create is refused.</summary>
    [Fact]
    public async Task CreateAccount_SeveralUsersWithTheExactEmail_IsRefused()
    {
        var harness = new ProviderHarness();
        harness.Panel.AddUser(ProviderHarness.SampleEmail, "first");
        harness.Panel.AddUser(ProviderHarness.SampleEmail.ToUpperInvariant(), "second");

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Equal(2, harness.Panel.Users.Count);
        Assert.Empty(harness.Panel.Servers);
        Assert.Equal(0, harness.Panel.Count("POST", "/api/application/users"));
    }

    /// <summary>A client known by external id gets the server on that user, even when the address changed.</summary>
    [Fact]
    public async Task CreateAccount_UserExistsByExternalId_ReusesIt()
    {
        var harness = new ProviderHarness();
        var user = harness.Panel.AddUser(
            "old@example.test",
            "someone",
            PterodactylExternalIds.UserPrefix + ProviderHarness.SampleClient);

        await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(user.Id, harness.Panel.Servers.Values.Single().UserId);
    }

    /// <summary>A root administrator is never made the owner of a client's server.</summary>
    [Fact]
    public async Task CreateAccount_EmailBelongsToAnAdministrator_IsRefused()
    {
        var harness = new ProviderHarness();
        harness.Panel.AddUser(ProviderHarness.SampleEmail, "admin", rootAdmin: true);

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(harness.Panel.Servers);
    }

    /// <summary>A user name another panel user holds is refused as an invalid user name.</summary>
    [Fact]
    public async Task CreateAccount_UsernameTaken_IsRefusedAsUsernameInvalid()
    {
        var harness = new ProviderHarness();
        harness.Panel.AddUser("someone@example.test", ProviderHarness.SampleUsername);

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.UsernameInvalid, result.Reason);
        Assert.Empty(harness.Panel.Servers);
    }

    /// <summary>An invalid package: a package without a plan is refused before any request.</summary>
    [Fact]
    public async Task CreateAccount_PackageWithoutPlan_IsRefusedBeforeAnyRequest()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(
            ProviderHarness.Create(package: "unknown"),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>An invalid package: a plan whose egg the panel does not hold is refused, and nothing is created.</summary>
    [Fact]
    public async Task CreateAccount_PlanEggMissing_IsRefusedAsPackageUnknown()
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(
            ProviderHarness.Create(package: "missing-egg"),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Empty(harness.Panel.Servers);
        Assert.Empty(harness.Panel.Users);
    }

    /// <summary>Settings that are not a JSON object refuse every package, and nothing is sent.</summary>
    [Fact]
    public async Task CreateAccount_PlansSettingBroken_IsRefusedAsPackageUnknown()
    {
        var harness = new ProviderHarness("not json");

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>A refused request: the panel refuses a field of the plan (HTTP 422), which reads as an unknown package.</summary>
    /// <param name="field">The field the panel refuses.</param>
    [Theory]
    [InlineData("environment.SERVER_JARFILE")]
    [InlineData("limits.memory")]
    [InlineData("deploy")]
    public async Task CreateAccount_PanelRefusesAPlanField_IsRefusedAsPackageUnknown(string field)
    {
        var harness = new ProviderHarness();
        harness.Panel.RefuseNextServerCreateOn = field;

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(PanelRefusalReason.PackageUnknown, result.Reason);
    }

    /// <summary>A timeout: the panel made the server but the answer was lost; the retry finds it and makes no second one.</summary>
    [Fact]
    public async Task CreateAccount_AnswerLostThenRetried_FindsTheFirstServer()
    {
        var harness = new ProviderHarness();
        harness.Panel.LoseNextCreateAnswer = true;

        var failure = await Assert.ThrowsAsync<PterodactylApiException>(
            () => harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None));
        var retry = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PterodactylFailureKind.TimedOut, failure.Kind);
        var server = Assert.Single(harness.Panel.Servers.Values);
        Assert.Equal(PanelOperationOutcome.Pending, retry.Outcome);
        Assert.Equal(PterodactylServerRef.Format(server.Id), retry.ProvisioningRef);
    }

    /// <summary>Two attempts race: the panel refuses the second external id, and the plugin answers with the first server.</summary>
    [Fact]
    public async Task CreateAccount_ExternalIdTakenByARace_AnswersWithThatServer()
    {
        var harness = new ProviderHarness();
        harness.Panel.RaceNextServerCreate = true;

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        var server = Assert.Single(harness.Panel.Servers.Values);
        Assert.Equal(PanelOperationOutcome.Pending, result.Outcome);
        Assert.Equal(PterodactylServerRef.Format(server.Id), result.ProvisioningRef);
    }

    /// <summary>A server whose installation failed is refused, since a repeat would not change it.</summary>
    [Fact]
    public async Task CreateAccount_InstallFailed_IsRefused()
    {
        var harness = new ProviderHarness();
        harness.Panel.AddServer(SampleExternalId, PterodactylServerStates.InstallFailed);

        var result = await harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
    }

    /// <summary>An unreachable panel throws, so the service stays pending; it is never reported active.</summary>
    [Fact]
    public async Task CreateAccount_PanelUnreachable_Throws()
    {
        var harness = new ProviderHarness();
        var provider = harness.ProviderOver(new UnreachablePanel());

        var failure = await Assert.ThrowsAsync<PterodactylApiException>(
            () => provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None));

        Assert.Equal(PterodactylFailureKind.TransportFailed, failure.Kind);
    }

    /// <summary>A panel answering a server error throws, so the host retries.</summary>
    [Fact]
    public async Task CreateAccount_PanelBroken_Throws()
    {
        var harness = new ProviderHarness();
        harness.Panel.Broken = true;

        await Assert.ThrowsAsync<PterodactylApiException>(
            () => harness.Provider.CreateAccountAsync(ProviderHarness.Create(), CancellationToken.None));
    }

    /// <summary>A user name the panel's rule refuses is refused before any request.</summary>
    /// <param name="username">The user name.</param>
    [Theory]
    [InlineData("ab")]
    [InlineData("-abc")]
    [InlineData("abc-")]
    [InlineData("ab c")]
    public async Task CreateAccount_BadUsername_IsRefusedBeforeAnyRequest(string username)
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(
            ProviderHarness.Create(username: username),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.UsernameInvalid, result.Reason);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>A client without a usable e-mail address is refused before any request: the panel requires one.</summary>
    /// <param name="email">The address.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-an-address")]
    [InlineData("Name <owner@example.test>")]
    public async Task CreateAccount_NoUsableEmail_IsRefusedBeforeAnyRequest(string? email)
    {
        var harness = new ProviderHarness();

        var result = await harness.Provider.CreateAccountAsync(
            ProviderHarness.Create(email: email),
            CancellationToken.None);

        Assert.Equal(PanelRefusalReason.Other, result.Reason);
        Assert.Empty(harness.Panel.Requests);
    }

    /// <summary>A server saved without HTTPS is not called: the key would travel in clear text.</summary>
    [Fact]
    public async Task CreateAccount_ServerWithoutHttps_IsRefusedWithoutARequest()
    {
        var harness = new ProviderHarness();
        var context = ProviderHarness.Create() with { Server = ProviderHarness.Server(useSsl: false) };

        var result = await harness.Provider.CreateAccountAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Empty(harness.Panel.Requests);
    }
}
