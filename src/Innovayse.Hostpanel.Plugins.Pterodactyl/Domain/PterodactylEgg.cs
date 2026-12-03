namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>What a new server takes from its egg when the package plan does not say otherwise.</summary>
/// <param name="DockerImage">The egg's default docker image; empty when the egg has none.</param>
/// <param name="Startup">The egg's startup command; empty when the egg has none.</param>
/// <param name="Variables">The egg's variables by environment name, with their default values (empty for none).</param>
internal sealed record PterodactylEgg(
    string DockerImage,
    string Startup,
    IReadOnlyDictionary<string, string> Variables);
