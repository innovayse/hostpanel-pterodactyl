namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// The request field names the panel's validation reports in <c>meta.source_field</c> of an HTTP 422 answer
/// (<c>StoreUserRequest</c>, <c>StoreServerRequest</c>, <c>UpdateServerBuildConfigurationRequest</c>).
/// </summary>
internal static class PterodactylFieldNames
{
    /// <summary>The external id of a user or a server.</summary>
    public const string ExternalId = "external_id";

    /// <summary>The user name of a user.</summary>
    public const string Username = "username";

    /// <summary>The password of a user.</summary>
    public const string Password = "password";

    /// <summary>The egg of a server.</summary>
    public const string Egg = "egg";

    /// <summary>The docker image of a server.</summary>
    public const string DockerImage = "docker_image";

    /// <summary>The startup command of a server.</summary>
    public const string Startup = "startup";

    /// <summary>The egg variables of a server; each is reported as <c>environment.NAME</c>.</summary>
    public const string Environment = "environment";

    /// <summary>The resource limits of a server.</summary>
    public const string Limits = "limits";

    /// <summary>The feature limits of a server.</summary>
    public const string FeatureLimits = "feature_limits";

    /// <summary>The deployment of a new server.</summary>
    public const string Deploy = "deploy";

    /// <summary>The fields a package plan supplies: a refusal of one of them means the plan does not fit the panel.</summary>
    public static readonly IReadOnlyList<string> PlanFields =
        [Egg, DockerImage, Startup, Environment, Limits, FeatureLimits, Deploy];
}
