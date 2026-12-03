using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Exceptions;

/// <summary>
/// A call to the panel ended in a way that leaves the outcome unknown: the panel could not be reached, answered too
/// slowly, answered from another host, answered a server error or something that is not its JSON API, or did not
/// accept the saved key. The host treats the operation as unfinished and retries it, so a service stays pending and is
/// never reported active. The message names the call and the HTTP status and nothing else: no response body, no
/// address, no key, no e-mail address and no text of the transport's own fault, which is never kept as an inner
/// exception.
/// </summary>
internal sealed class PterodactylApiException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="PterodactylApiException"/> class.</summary>
    /// <param name="operation">The name of the call, for example <c>create-server</c>; never a path with values.</param>
    /// <param name="kind">Why the call failed.</param>
    /// <param name="httpStatus">
    /// The HTTP status the panel answered, or <see langword="null"/> when the failure is not an HTTP status.
    /// </param>
    /// <param name="problem">What was wrong, in words that carry no panel text.</param>
    public PterodactylApiException(string operation, PterodactylFailureKind kind, int? httpStatus, string problem)
        : base($"Pterodactyl {operation} failed: {problem} (HTTP status {httpStatus?.ToString() ?? "none"}).")
    {
        Kind = kind;
    }

    /// <summary>Gets why the call failed.</summary>
    public PterodactylFailureKind Kind { get; }
}
