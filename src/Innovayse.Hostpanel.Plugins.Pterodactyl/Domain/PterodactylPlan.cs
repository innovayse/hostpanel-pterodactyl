namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// What the panel builds for one product package: the egg, where it is deployed, its limits and its egg variables.
/// Read from the <c>package_plans</c> setting by <see cref="PterodactylPlans"/>.
/// </summary>
/// <param name="NestId">The id of the nest that holds the egg; the panel reads an egg only through its nest.</param>
/// <param name="EggId">The id of the egg the server is created from.</param>
/// <param name="LocationId">
/// The id of the location the panel deploys the server to. The panel picks a node in that location with room for the
/// limits and a free allocation on it, so a location with a single node pins that node.
/// </param>
/// <param name="Limits">The resource limits of the server.</param>
/// <param name="DockerImage">The docker image to run, or <see langword="null"/> for the egg's default image.</param>
/// <param name="Startup">The startup command, or <see langword="null"/> for the egg's own command.</param>
/// <param name="Environment">
/// Egg variable values by environment name; they replace the egg's defaults. Empty when the defaults are kept.
/// </param>
internal sealed record PterodactylPlan(
    int NestId,
    int EggId,
    int LocationId,
    PterodactylLimits Limits,
    string? DockerImage,
    string? Startup,
    IReadOnlyDictionary<string, string> Environment);
