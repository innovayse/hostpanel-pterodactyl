using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// The package plans the operator saved in the <c>package_plans</c> setting: a JSON object whose member names are the
/// product package names and whose values describe what the panel builds for each (<see cref="PterodactylPlan"/>).
/// A plan that breaks a rule is left out, so its package is refused as unknown instead of being built wrong. Package
/// names are matched exactly, case included.
/// </summary>
/// <remarks>
/// <code>
/// {
///   "starter": {
///     "nest": 1, "egg": 3, "location": 1,
///     "memory": 2048, "swap": 0, "disk": 10240, "io": 500, "cpu": 100,
///     "databases": 1, "backups": 1, "allocations": 1,
///     "dockerImage": null, "startup": null,
///     "environment": { "SERVER_JARFILE": "server.jar" }
///   }
/// }
/// </code>
/// <c>nest</c>, <c>egg</c>, <c>location</c>, <c>memory</c>, <c>disk</c> and <c>cpu</c> are required. <c>swap</c>,
/// <c>databases</c>, <c>backups</c> and <c>allocations</c> default to 0 and <c>io</c> to 500, the panel's own default
/// weight. A member the plugin does not know makes the plan invalid, so a misspelt limit is not silently dropped.
/// </remarks>
internal sealed class PterodactylPlans
{
    /// <summary>The IO weight a plan gets when it names none; the panel's default.</summary>
    public const int DefaultIoWeight = 500;

    /// <summary>The longest package name, docker image or startup command the plugin accepts, in characters.</summary>
    public const int MaxTextLength = 191;

    /// <summary>The prefix of a product option that sets an egg variable, as in <c>env.SERVER_JARFILE</c>.</summary>
    public const string EnvironmentPrefix = "env.";

    /// <summary>The members a plan may carry.</summary>
    private static readonly HashSet<string> KnownMembers = new(StringComparer.Ordinal)
    {
        "nest", "egg", "location", "memory", "swap", "disk", "io", "cpu", "databases", "backups", "allocations",
        "dockerImage", "startup", "environment",
    };

    /// <summary>The valid plans by package name.</summary>
    private readonly IReadOnlyDictionary<string, PterodactylPlan> _plans;

    /// <summary>Initializes the plans.</summary>
    /// <param name="plans">The valid plans by package name.</param>
    /// <param name="isReadable">Whether the setting was a JSON object at all.</param>
    private PterodactylPlans(IReadOnlyDictionary<string, PterodactylPlan> plans, bool isReadable)
    {
        _plans = plans;
        IsReadable = isReadable;
    }

    /// <summary>Gets a value indicating whether the setting was a JSON object; <see langword="false"/> when empty.</summary>
    public bool IsReadable { get; }

    /// <summary>Gets how many plans are valid.</summary>
    public int Count => _plans.Count;

    /// <summary>Reads the setting.</summary>
    /// <param name="setting">The setting text, or <see langword="null"/> when the operator saved none.</param>
    /// <returns>The plans; none when the text is not a JSON object.</returns>
    public static PterodactylPlans Parse(string? setting)
    {
        var empty = new PterodactylPlans(new Dictionary<string, PterodactylPlan>(StringComparer.Ordinal), false);
        if (string.IsNullOrWhiteSpace(setting))
        {
            return empty;
        }

        try
        {
            using var document = JsonDocument.Parse(setting);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                return empty;
            }

            var plans = new Dictionary<string, PterodactylPlan>(StringComparer.Ordinal);
            foreach (var member in document.RootElement.EnumerateObject())
            {
                if (member.Name.Length is > 0 and <= MaxTextLength && ReadPlan(member.Value) is { } plan)
                {
                    plans[member.Name] = plan;
                }
            }

            return new PterodactylPlans(plans, true);
        }
        catch (JsonException)
        {
            return empty;
        }
    }

    /// <summary>
    /// Tells whether a product's options describe a plan of their own: one of them names a plan member or an egg variable
    /// (<c>env.NAME</c>). A product without one falls back to the plan of its package in the <c>package_plans</c> setting.
    /// </summary>
    /// <param name="options">The product options, or <see langword="null"/> for none.</param>
    /// <returns><see langword="true"/> when the product carries its own plan.</returns>
    public static bool DescribesPlan([NotNullWhen(true)] IReadOnlyDictionary<string, string>? options)
    {
        return options is not null
            && options.Keys.Any(key => KnownMembers.Contains(key) || key.StartsWith(EnvironmentPrefix, StringComparison.Ordinal));
    }

    /// <summary>
    /// Reads the plan a product's options describe, with the members of a <c>package_plans</c> entry as keys and every value as
    /// text (<c>egg</c> = <c>3</c>, <c>memory</c> = <c>2048</c>, <c>dockerImage</c> = an image) and each egg variable as
    /// <c>env.NAME</c>. The rules of the setting apply: a required member missing, a number that is not one or a key the plugin
    /// does not know makes the plan invalid, so the product is refused instead of being built wrong.
    /// </summary>
    /// <param name="options">The product options.</param>
    /// <returns>The plan, or <see langword="null"/> when it breaks a rule.</returns>
    public static PterodactylPlan? FromProductOptions(IReadOnlyDictionary<string, string> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var plan = new JsonObject();
        var environment = new JsonObject();
        foreach (var (key, value) in options)
        {
            if (key.StartsWith(EnvironmentPrefix, StringComparison.Ordinal))
            {
                environment[key[EnvironmentPrefix.Length..]] = value;
            }
            else if (key is "dockerImage" or "startup")
            {
                plan[key] = value;
            }
            else if (KnownMembers.Contains(key) && key != "environment"
                && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                plan[key] = number;
            }
            else
            {
                return null;
            }
        }

        if (environment.Count > 0)
        {
            plan["environment"] = environment;
        }

        using var document = JsonDocument.Parse(plan.ToJsonString());
        return ReadPlan(document.RootElement);
    }

    /// <summary>Finds the plan of a package.</summary>
    /// <param name="package">The product package name.</param>
    /// <returns>The plan, or <see langword="null"/> when the package has no valid plan.</returns>
    public PterodactylPlan? Find(string? package)
    {
        return package is not null && _plans.TryGetValue(package, out var plan) ? plan : null;
    }

    /// <summary>Reads one plan.</summary>
    /// <param name="value">The plan's JSON value.</param>
    /// <returns>The plan, or <see langword="null"/> when it breaks a rule.</returns>
    private static PterodactylPlan? ReadPlan(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var member in value.EnumerateObject())
        {
            if (!KnownMembers.Contains(member.Name))
            {
                return null;
            }
        }

        var nest = Integer(value, "nest", null);
        var egg = Integer(value, "egg", null);
        var location = Integer(value, "location", null);
        var memory = Integer(value, "memory", null);
        var disk = Integer(value, "disk", null);
        var cpu = Integer(value, "cpu", null);
        var swap = Integer(value, "swap", 0);
        var io = Integer(value, "io", DefaultIoWeight);
        var databases = Integer(value, "databases", 0);
        var backups = Integer(value, "backups", 0);
        var allocations = Integer(value, "allocations", 0);
        if (nest is not > 0 || egg is not > 0 || location is not > 0
            || memory is null || disk is null || cpu is null || swap is null || io is null
            || databases is null || backups is null || allocations is null
            || cpu > int.MaxValue || io > int.MaxValue
            || databases > int.MaxValue || backups > int.MaxValue || allocations > int.MaxValue
            || nest > int.MaxValue || egg > int.MaxValue || location > int.MaxValue)
        {
            return null;
        }

        var limits = new PterodactylLimits(
            memory.Value,
            swap.Value,
            disk.Value,
            (int)io.Value,
            (int)cpu.Value,
            (int)databases.Value,
            (int)backups.Value,
            (int)allocations.Value);
        if (!limits.AreValid()
            || !OptionalText(value, "dockerImage", out var image)
            || !OptionalText(value, "startup", out var startup)
            || Variables(value) is not { } environment)
        {
            return null;
        }

        return new PterodactylPlan(
            (int)nest.Value,
            (int)egg.Value,
            (int)location.Value,
            limits,
            image,
            startup,
            environment);
    }

    /// <summary>Reads a whole number member.</summary>
    /// <param name="plan">The plan object.</param>
    /// <param name="name">The member name.</param>
    /// <param name="fallback">The value when the member is missing, or <see langword="null"/> when it is required.</param>
    /// <returns>The number; <see langword="null"/> when it is required and missing, or is not a whole number.</returns>
    private static long? Integer(JsonElement plan, string name, long? fallback)
    {
        if (!plan.TryGetProperty(name, out var member))
        {
            return fallback;
        }

        return member.ValueKind == JsonValueKind.Number && member.TryGetInt64(out var number) ? number : null;
    }

    /// <summary>Reads an optional text member.</summary>
    /// <param name="plan">The plan object.</param>
    /// <param name="name">The member name.</param>
    /// <param name="text">The text, or <see langword="null"/> when the member is missing or null.</param>
    /// <returns><see langword="false"/> when the member is present but not usable text.</returns>
    private static bool OptionalText(JsonElement plan, string name, out string? text)
    {
        text = null;
        if (!plan.TryGetProperty(name, out var member) || member.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (member.ValueKind != JsonValueKind.String || member.GetString() is not { } value
            || !PterodactylInputRules.IsSendable(value, PterodactylInputRules.MaxStartupLength))
        {
            return false;
        }

        text = value;
        return true;
    }

    /// <summary>Reads the egg variables of a plan.</summary>
    /// <param name="plan">The plan object.</param>
    /// <returns>The variables, empty when the member is missing; <see langword="null"/> when one is not text.</returns>
    private static Dictionary<string, string>? Variables(JsonElement plan)
    {
        var variables = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!plan.TryGetProperty("environment", out var member) || member.ValueKind == JsonValueKind.Null)
        {
            return variables;
        }

        if (member.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var variable in member.EnumerateObject())
        {
            if (variable.Value.ValueKind != JsonValueKind.String
                || !PterodactylInputRules.IsVariableName(variable.Name))
            {
                return null;
            }

            variables[variable.Name] = variable.Value.GetString() ?? string.Empty;
        }

        return variables;
    }
}
