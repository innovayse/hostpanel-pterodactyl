namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

/// <summary>One request the fake panel received.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="PathAndQuery">The path and query, as sent (escaped).</param>
/// <param name="Authorization">The <c>Authorization</c> header, or <see langword="null"/> when none was sent.</param>
/// <param name="Accept">The <c>Accept</c> header.</param>
/// <param name="Body">The body text, or empty for none.</param>
internal sealed record RecordedRequest(
    string Method,
    string PathAndQuery,
    string? Authorization,
    string Accept,
    string Body);
