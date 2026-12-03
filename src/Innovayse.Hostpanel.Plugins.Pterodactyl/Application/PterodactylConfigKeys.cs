namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Application;

/// <summary>
/// The keys of the plugin settings and the per server settings declared in <c>plugin.json</c>; a key is never renamed in
/// a release.
/// </summary>
internal static class PterodactylConfigKeys
{
    /// <summary>
    /// The global setting: the JSON object that maps each product package to its plan (see <c>PterodactylPlans</c>).
    /// Deprecated: egg and location ids differ per panel, so it is only the fallback for a server that has no
    /// <see cref="ServerPackagePlans"/> saved, kept so existing installs keep working.
    /// </summary>
    public const string PackagePlans = "package_plans";

    /// <summary>
    /// The per server setting (<c>serverSettings</c>): the same JSON object as <see cref="PackagePlans"/>, for the panel of
    /// that server only.
    /// </summary>
    public const string ServerPackagePlans = "package_plans";
}
