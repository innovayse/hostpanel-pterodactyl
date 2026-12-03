namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Infrastructure;

/// <summary>An answer the channel did not decide on its own: its status and its body, read within the size limit.</summary>
/// <param name="Status">The HTTP status.</param>
/// <param name="Body">The body as text; never logged or put in a failure.</param>
internal sealed record PterodactylReply(int Status, string Body)
{
    /// <summary>Writes the reply without its body.</summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"PterodactylReply {{ Status = {Status} }}";
    }
}
