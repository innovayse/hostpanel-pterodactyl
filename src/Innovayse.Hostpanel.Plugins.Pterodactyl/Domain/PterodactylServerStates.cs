using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>Reads the panel's <c>status</c> attribute of a server (the <c>Server::STATUS_*</c> constants).</summary>
internal static class PterodactylServerStates
{
    /// <summary>The status of a server the daemon is installing.</summary>
    public const string Installing = "installing";

    /// <summary>The status of a server whose installation failed.</summary>
    public const string InstallFailed = "install_failed";

    /// <summary>The status of a server whose reinstallation failed.</summary>
    public const string ReinstallFailed = "reinstall_failed";

    /// <summary>The status of a suspended server.</summary>
    public const string Suspended = "suspended";

    /// <summary>The status of a server that is restoring a backup.</summary>
    public const string RestoringBackup = "restoring_backup";

    /// <summary>Maps the status text to a state.</summary>
    /// <param name="status">The status, <see langword="null"/> for an installed server that is not suspended.</param>
    /// <returns>The state; <see cref="PterodactylServerState.Unknown"/> for a text the plugin does not know.</returns>
    public static PterodactylServerState Parse(string? status)
    {
        return status switch
        {
            null => PterodactylServerState.Ready,
            Installing => PterodactylServerState.Installing,
            InstallFailed => PterodactylServerState.InstallFailed,
            ReinstallFailed => PterodactylServerState.ReinstallFailed,
            Suspended => PterodactylServerState.Suspended,
            RestoringBackup => PterodactylServerState.RestoringBackup,
            _ => PterodactylServerState.Unknown,
        };
    }
}
