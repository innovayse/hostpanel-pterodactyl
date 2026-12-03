namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;

/// <summary>
/// Why a call to the panel ended without an answer the plugin can act on, so a caller can tell a rejected key from a
/// panel that cannot be reached or does not speak its API. The values are written down: they never change.
/// </summary>
internal enum PterodactylFailureKind
{
    /// <summary>The panel answered a server error, or a status the call is not known to answer.</summary>
    UnexpectedStatus = 1,

    /// <summary>The panel answered HTTP 401: it does not accept the saved Application API key.</summary>
    CredentialsRejected = 2,

    /// <summary>
    /// The panel answered HTTP 403: the key is known but its owner is not a root administrator, or the key has no
    /// permission for the resource the call touches.
    /// </summary>
    AccessDenied = 3,

    /// <summary>The answer is longer than the plugin reads.</summary>
    ResponseTooLarge = 4,

    /// <summary>The panel did not answer in time, so the outcome of the call is unknown.</summary>
    TimedOut = 5,

    /// <summary>The answer is not the panel's JSON, or lacks a member the call is known to answer with.</summary>
    MalformedAnswer = 6,

    /// <summary>
    /// The panel could not be reached, or the connection broke before the answer was complete, so the outcome of the
    /// call is unknown.
    /// </summary>
    TransportFailed = 7,

    /// <summary>The answer did not come from the panel the call was sent to (a redirect to another host).</summary>
    UnexpectedHost = 8,
}
