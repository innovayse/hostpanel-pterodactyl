namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

/// <summary>
/// The resource limits of a server, as the panel's <c>limits</c> and <c>feature_limits</c> objects take them. The
/// ranges are the panel's own validation rules (<c>Server::$validationRules</c>), checked before anything is sent.
/// </summary>
/// <param name="MemoryMib">Memory in MiB; 0 means unlimited.</param>
/// <param name="SwapMib">Swap in MiB; -1 means unlimited, 0 means none.</param>
/// <param name="DiskMib">Disk space in MiB; 0 means unlimited.</param>
/// <param name="IoWeight">The block IO weight, 10 to 1000.</param>
/// <param name="CpuPercent">CPU in percent of one core (200 is two cores); 0 means unlimited.</param>
/// <param name="Databases">How many databases the client may create.</param>
/// <param name="Backups">How many backups the client may keep.</param>
/// <param name="Allocations">How many allocations (ports) the client may hold.</param>
internal sealed record PterodactylLimits(
    long MemoryMib,
    long SwapMib,
    long DiskMib,
    int IoWeight,
    int CpuPercent,
    int Databases,
    int Backups,
    int Allocations)
{
    /// <summary>The smallest IO weight the panel accepts.</summary>
    public const int MinIoWeight = 10;

    /// <summary>The largest IO weight the panel accepts.</summary>
    public const int MaxIoWeight = 1000;

    /// <summary>The swap value that means unlimited swap.</summary>
    public const long UnlimitedSwap = -1;

    /// <summary>Tells whether every value is inside the range the panel validates.</summary>
    /// <returns><see langword="true"/> when the panel would accept the limits.</returns>
    public bool AreValid()
    {
        return MemoryMib >= 0
            && SwapMib >= UnlimitedSwap
            && DiskMib >= 0
            && IoWeight is >= MinIoWeight and <= MaxIoWeight
            && CpuPercent >= 0
            && Databases >= 0
            && Backups >= 0
            && Allocations >= 0;
    }
}
