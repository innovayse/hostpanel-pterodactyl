using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Application;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests;

/// <summary>The shipped <c>plugin.json</c>: it must read as the SDK's manifest and agree with the code.</summary>
public sealed class PluginManifestTests
{
    /// <summary>Reads the manifest the way the SDK types describe it: camelCase names, enum names in any case.</summary>
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>The languages every setting text is written in.</summary>
    private static readonly string[] Languages = ["en", "ru", "hy"];

    /// <summary>Loads the manifest copied next to the test assembly.</summary>
    /// <returns>The manifest.</returns>
    private static PluginManifest Load()
    {
        var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "plugin.json"));
        return JsonSerializer.Deserialize<PluginManifest>(text, Options)!;
    }

    /// <summary>The manifest declares version 2, a provisioning plugin owned by Innovayse, and the provider's id.</summary>
    [Fact]
    public void Manifest_DeclaresAV2ProvisioningPlugin()
    {
        var manifest = Load();

        Assert.Equal(2, manifest.ManifestVersion);
        Assert.Equal(PluginType.Provisioning, manifest.Type);
        Assert.Equal(PterodactylProvisioningProvider.PluginId, manifest.Id);
        Assert.Matches("^[a-z0-9-]{1,64}$", manifest.Id);
        Assert.Equal("Innovayse", manifest.Author);
        Assert.Equal("1.0", manifest.SdkVersion);
        Assert.True(manifest.ShowInIntegrations);
    }

    /// <summary>The manifest promises the panel, the reinstall and the account name rules capabilities, and lists a well formed server module.</summary>
    [Fact]
    public void Manifest_DeclaresThePanelCapabilityAndAServerModule()
    {
        var manifest = Load();

        Assert.Equal(
            new[]
            {
                PluginCapabilities.ProvisioningPanel,
                PluginCapabilities.ProvisioningPanelReinstall,
                PluginCapabilities.ProvisioningPanelAccountRules,
            },
            manifest.Capabilities.ToArray());
        Assert.True(typeof(IProvisioningPanelReinstallPlugin).IsAssignableFrom(typeof(PterodactylProvisioningProvider)));
        Assert.True(typeof(IProvisioningPanelAccountRulesPlugin).IsAssignableFrom(typeof(PterodactylProvisioningProvider)));
        Assert.False(typeof(IProvisioningPanelLoginPlugin).IsAssignableFrom(typeof(PterodactylProvisioningProvider)));
        Assert.False(typeof(IProvisioningPanelPackagesPlugin).IsAssignableFrom(typeof(PterodactylProvisioningProvider)));
        Assert.Equal(new[] { "pterodactyl" }, manifest.ServerModules.ToArray());
        Assert.Empty(PluginServerModules.Validate(manifest.ServerModules));
    }

    /// <summary>The entry point names the provider class, and that class implements the panel contract.</summary>
    [Fact]
    public void Manifest_EntryPointIsThePanelProvider()
    {
        var type = typeof(PterodactylProvisioningProvider).Assembly.GetType(Load().EntryPoint);

        Assert.Equal(typeof(PterodactylProvisioningProvider), type);
        Assert.True(typeof(IProvisioningPanelPlugin).IsAssignableFrom(type));
    }

    /// <summary>The provider has the one public constructor the host activates, with the configuration and transport.</summary>
    [Fact]
    public void Provider_HasOnePublicConstructorThatTakesTheConfiguration()
    {
        var constructor = Assert.Single(typeof(PterodactylProvisioningProvider).GetConstructors());

        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType.Name == "IConfiguration");
        Assert.Contains(constructor.GetParameters(), parameter => parameter.ParameterType == typeof(IPanelTransport));
    }

    /// <summary>
    /// The one global setting is the deprecated package plans, under the key the code reads, as an optional text area
    /// kept as the fallback for servers without plans of their own.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheDeprecatedGlobalPackagePlansSetting()
    {
        var setting = Assert.Single(Load().GetSettings());

        Assert.Equal(PterodactylConfigKeys.PackagePlans, setting.Key);
        Assert.Equal(PluginSettingType.Textarea, setting.Type);
        Assert.False(setting.Required);
    }

    /// <summary>The one per server setting is the package plans, under the key the code reads, as an optional text area.</summary>
    [Fact]
    public void Manifest_DeclaresThePerServerPackagePlansSetting()
    {
        var setting = Assert.Single(Load().ServerSettings);

        Assert.Equal(PterodactylConfigKeys.ServerPackagePlans, setting.Key);
        Assert.Equal(PluginSettingType.Textarea, setting.Type);
        Assert.False(setting.Required);
        Assert.Null(setting.ConnectionRole);
    }

    /// <summary>Every setting text is written in English, Russian and Armenian.</summary>
    /// <param name="key">The text key.</param>
    [Theory]
    [InlineData("setting.packagePlans")]
    [InlineData("setting.packagePlans.help")]
    [InlineData("serverSetting.packagePlans")]
    [InlineData("serverSetting.packagePlans.help")]
    public void Manifest_SettingTexts_AreInEveryLanguage(string key)
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "plugin.json")));
        var locales = manifest.RootElement.GetProperty("locales");

        foreach (var language in Languages)
        {
            Assert.False(string.IsNullOrWhiteSpace(locales.GetProperty(language).GetProperty(key).GetString()));
        }
    }

    /// <summary>The manifest version equals the assembly version, so a release cannot ship a stale manifest.</summary>
    [Fact]
    public void Manifest_VersionMatchesTheAssembly()
    {
        var assemblyVersion = typeof(PterodactylProvisioningProvider).Assembly.GetName().Version!;

        var trimmed = new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build);

        Assert.Equal(Version.Parse(Load().Version), trimmed);
    }

    /// <summary>The plugin compiles against the SDK major the host requires.</summary>
    [Fact]
    public void Plugin_IsBuiltAgainstSdkThree()
    {
        var references = typeof(PterodactylProvisioningProvider).Assembly.GetReferencedAssemblies();
        var sdk = references.Single(name => name.Name == "Hostpanel.Sdk");

        Assert.Equal(3, sdk.Version!.Major);
    }

    /// <summary>
    /// The plugin builds the server address with <c>PanelServerAddress</c> (SDK 3.11.0), so it needs host 0.9.0 or
    /// later, the first release that ships SDK 3.11.0.
    /// </summary>
    [Fact]
    public void Manifest_MinHostVersion_IsTheFirstHostThatShipsTheSdkMembersTheCodeCalls()
    {
        Assert.Equal("0.12.0", Load().MinHostVersion);
    }
}
