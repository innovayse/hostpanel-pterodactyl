namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>Everything the panel's <c>POST /api/application/servers</c> needs, already checked.</summary>
/// <param name="ExternalId">The server's external id, <see cref="PterodactylExternalIds.Server"/>.</param>
/// <param name="Name">The server's display name.</param>
/// <param name="OwnerId">The panel user id of the owner.</param>
/// <param name="EggId">The egg the server is created from.</param>
/// <param name="DockerImage">The docker image the server runs.</param>
/// <param name="Startup">The startup command.</param>
/// <param name="Environment">The egg variable values by environment name.</param>
/// <param name="Limits">The resource limits.</param>
/// <param name="LocationId">The location the panel deploys the server to.</param>
internal sealed record PterodactylNewServer(
    string ExternalId,
    string Name,
    int OwnerId,
    int EggId,
    string DockerImage,
    string Startup,
    IReadOnlyDictionary<string, string> Environment,
    PterodactylLimits Limits,
    int LocationId);
