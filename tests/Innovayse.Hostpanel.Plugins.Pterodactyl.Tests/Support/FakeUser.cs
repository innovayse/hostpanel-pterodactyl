namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Support;

/// <summary>A user the fake panel holds.</summary>
internal sealed class FakeUser
{
    /// <summary>Gets or sets the internal id.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the external id, or <see langword="null"/>.</summary>
    public string? ExternalId { get; set; }

    /// <summary>Gets or sets the user name.</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>Gets or sets the e-mail address.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the user is a root administrator.</summary>
    public bool RootAdmin { get; set; }

    /// <summary>Gets or sets the password the user was created with, so a test can prove where it went.</summary>
    public string? Password { get; set; }
}
