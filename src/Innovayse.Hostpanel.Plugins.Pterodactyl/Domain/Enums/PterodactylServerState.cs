namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;

/// <summary>
/// The state of a server as the panel's <c>status</c> attribute gives it. The panel writes <c>null</c> for a server
/// that is installed and not suspended. The values are written down: they never change.
/// </summary>
internal enum PterodactylServerState
{
    /// <summary>A status the plugin does not know; treated as not finished.</summary>
    Unknown = 0,

    /// <summary>Installed and not suspended: the panel's status is <c>null</c>.</summary>
    Ready = 1,

    /// <summary>The daemon is still installing the server (<c>installing</c>).</summary>
    Installing = 2,

    /// <summary>The installation script failed (<c>install_failed</c>).</summary>
    InstallFailed = 3,

    /// <summary>A reinstallation failed (<c>reinstall_failed</c>).</summary>
    ReinstallFailed = 4,

    /// <summary>The server is suspended (<c>suspended</c>).</summary>
    Suspended = 5,

    /// <summary>A backup is being restored (<c>restoring_backup</c>).</summary>
    RestoringBackup = 6,
}
