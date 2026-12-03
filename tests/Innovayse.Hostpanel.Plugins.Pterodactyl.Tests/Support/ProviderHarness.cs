using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

/// <summary>
/// The provider wired the way the host wires it, with the real classes and only the outside faked: a fake panel behind
/// a fake transport, the plugin settings in memory, a clock the test controls and a recording logger. It also builds
/// the contexts the tests send.
/// </summary>
internal sealed class ProviderHarness
{
    /// <summary>The password every sample create uses; synthetic.</summary>
    public const string SamplePassword = "Sample-pass-9154";

    /// <summary>The user name every sample create uses.</summary>
    public const string SampleUsername = "acme01";

    /// <summary>The e-mail address of the sample client.</summary>
    public const string SampleEmail = "owner@example.test";

    /// <summary>The host's reference of the sample client.</summary>
    public const string SampleClient = "client-1";

    /// <summary>The host's id of the sample service.</summary>
    public const int SampleServiceId = 42;

    /// <summary>The package plans the operator saved: <c>starter</c>, <c>business</c> and <c>other-egg</c>.</summary>
    public static readonly string SamplePlans = $$"""
        {
          "starter": {
            "nest": {{FakePterodactyl.NestId}}, "egg": {{FakePterodactyl.EggId}}, "location": {{FakePterodactyl.LocationId}},
            "memory": 2048, "swap": 0, "disk": 10240, "io": 500, "cpu": 100,
            "databases": 1, "backups": 1, "allocations": 1,
            "environment": { "BUILD_NUMBER": "1.20.4" }
          },
          "business": {
            "nest": {{FakePterodactyl.NestId}}, "egg": {{FakePterodactyl.EggId}}, "location": {{FakePterodactyl.LocationId}},
            "memory": 8192, "swap": -1, "disk": 51200, "cpu": 400, "databases": 5, "backups": 5, "allocations": 3
          },
          "other-egg": {
            "nest": {{FakePterodactyl.NestId}}, "egg": {{FakePterodactyl.OtherEggId}}, "location": {{FakePterodactyl.LocationId}},
            "memory": 1024, "disk": 5120, "cpu": 100
          },
          "missing-egg": {
            "nest": {{FakePterodactyl.NestId}}, "egg": 999, "location": {{FakePterodactyl.LocationId}},
            "memory": 1024, "disk": 5120, "cpu": 100
          }
        }
        """;

    /// <summary>Initializes the harness with an empty panel and the sample plans.</summary>
    /// <param name="plans">The <c>package_plans</c> setting, or <see langword="null"/> for none.</param>
    public ProviderHarness(string? plans = null)
    {
        Panel = new FakePterodactyl();
        Transport = new FakePanelTransport(Panel);
        Log = new RecordingLogger<PterodactylProvisioningProvider>();
        Clock = new FakeTimeProvider();
        Configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["integration:pterodactyl:package_plans"] = plans ?? SamplePlans,
            })
            .Build();
        Provider = new PterodactylProvisioningProvider(Configuration, Log, Transport, Clock);
    }

    /// <summary>Gets the fake panel.</summary>
    public FakePterodactyl Panel { get; }

    /// <summary>Gets the fake transport.</summary>
    public FakePanelTransport Transport { get; }

    /// <summary>Gets the logger the provider writes to.</summary>
    public RecordingLogger<PterodactylProvisioningProvider> Log { get; }

    /// <summary>Gets the clock the provider's deadlines run on.</summary>
    public FakeTimeProvider Clock { get; }

    /// <summary>Gets the configuration holding the plugin settings.</summary>
    public IConfiguration Configuration { get; }

    /// <summary>Gets the provider under test.</summary>
    public PterodactylProvisioningProvider Provider { get; }

    /// <summary>Builds the saved server of the fake panel, reached over HTTPS on the default port.</summary>
    /// <param name="key">The Application API key.</param>
    /// <param name="useSsl">Whether HTTPS is on.</param>
    /// <returns>The server.</returns>
    public static PanelServerConnection Server(string? key = FakePterodactyl.Key, bool useSsl = true)
    {
        return new PanelServerConnection(7, "panel-one", FakePterodactyl.Host, "192.0.2.10", null, useSsl, null, null, key);
    }

    /// <summary>Builds the service of an operation.</summary>
    /// <param name="reference">The provisioning reference, or <see langword="null"/> for a create.</param>
    /// <returns>The service.</returns>
    public static PanelService Service(string? reference)
    {
        return new PanelService(SampleServiceId, reference);
    }

    /// <summary>Builds the context of an operation on one server.</summary>
    /// <param name="reference">The provisioning reference.</param>
    /// <returns>The context.</returns>
    public static PanelAccountContext Account(string reference)
    {
        return new PanelAccountContext(Server(), Service(reference));
    }

    /// <summary>Builds a create for the sample client.</summary>
    /// <param name="package">The package name.</param>
    /// <param name="username">The user name the host chose.</param>
    /// <param name="email">The client's e-mail address.</param>
    /// <param name="password">The initial password.</param>
    /// <returns>The context.</returns>
    public static PanelCreateAccountContext Create(
        string package = "starter",
        string username = SampleUsername,
        string? email = SampleEmail,
        string password = SamplePassword)
    {
        return new PanelCreateAccountContext(
            Server(),
            Service(null),
            new PanelClientRef(SampleClient, email, "Sample Client"),
            new PanelPackage(package),
            "mc.example.test",
            username,
            password);
    }

    /// <summary>Builds a provider that reaches the panel through another handler, on the same clock and log.</summary>
    /// <param name="handler">The handler every client of the provider talks to.</param>
    /// <returns>The provider.</returns>
    public PterodactylProvisioningProvider ProviderOver(HttpMessageHandler handler)
    {
        return new PterodactylProvisioningProvider(Configuration, Log, new FakePanelTransport(handler), Clock);
    }
}
