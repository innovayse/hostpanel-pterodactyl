using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;
using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Domain;

/// <summary>The provisioning reference, the external ids and the server states.</summary>
public sealed class PterodactylIdentifiersTests
{
    /// <summary>A reference round trips through its text.</summary>
    [Fact]
    public void ServerRef_FormatThenParse_RoundTrips()
    {
        Assert.Equal(42, PterodactylServerRef.TryParse(PterodactylServerRef.Format(42)));
    }

    /// <summary>Text the plugin never writes is not a reference.</summary>
    /// <param name="reference">The text.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" 1")]
    [InlineData("+1")]
    [InlineData("0")]
    [InlineData("1.0")]
    [InlineData("٣")]
    [InlineData("2147483648")]
    public void ServerRef_ForeignText_IsNull(string? reference)
    {
        Assert.Null(PterodactylServerRef.TryParse(reference));
    }

    /// <summary>The server's external id names the service.</summary>
    [Fact]
    public void ExternalIds_Server_NamesTheService()
    {
        Assert.Equal("hostpanel-service-42", PterodactylExternalIds.Server(42));
    }

    /// <summary>A client reference of safe characters becomes the user's external id; anything else gives none.</summary>
    /// <param name="reference">The client reference.</param>
    /// <param name="expected">The external id, or <see langword="null"/>.</param>
    [Theory]
    [InlineData("client-1", "hostpanel-client-client-1")]
    [InlineData("a.b_c", "hostpanel-client-a.b_c")]
    [InlineData("a/b", null)]
    [InlineData("a b", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void ExternalIds_User_KeepsOnlySafeReferences(string? reference, string? expected)
    {
        Assert.Equal(expected, PterodactylExternalIds.User(reference));
    }

    /// <summary>A client reference that would make the id longer than the panel stores gives none.</summary>
    [Fact]
    public void ExternalIds_User_TooLong_IsNull()
    {
        Assert.Null(PterodactylExternalIds.User(new string('a', 180)));
    }

    /// <summary>The panel's status texts map to the states; null is ready and anything new is unknown.</summary>
    /// <param name="status">The status.</param>
    /// <param name="expected">The state.</param>
    [Theory]
    [InlineData(null, nameof(PterodactylServerState.Ready))]
    [InlineData("installing", nameof(PterodactylServerState.Installing))]
    [InlineData("install_failed", nameof(PterodactylServerState.InstallFailed))]
    [InlineData("reinstall_failed", nameof(PterodactylServerState.ReinstallFailed))]
    [InlineData("suspended", nameof(PterodactylServerState.Suspended))]
    [InlineData("restoring_backup", nameof(PterodactylServerState.RestoringBackup))]
    [InlineData("transferring", nameof(PterodactylServerState.Unknown))]
    public void ServerStates_Parse_MapsThePanelStatus(string? status, string expected)
    {
        Assert.Equal(expected, PterodactylServerStates.Parse(status).ToString());
    }

    /// <summary>The state values are written down and never change.</summary>
    [Fact]
    public void ServerState_Values_AreStable()
    {
        Assert.Equal(1, (int)PterodactylServerState.Ready);
        Assert.Equal(2, (int)PterodactylServerState.Installing);
        Assert.Equal(5, (int)PterodactylServerState.Suspended);
    }

    /// <summary>A new user without a name takes the user name for both names; a full name is split once.</summary>
    /// <param name="name">The client's name.</param>
    /// <param name="first">The expected first name.</param>
    /// <param name="last">The expected last name.</param>
    [Theory]
    [InlineData("Sample Client", "Sample", "Client")]
    [InlineData("Ann Marie Smith", "Ann", "Marie Smith")]
    [InlineData("Plato", "Plato", "Plato")]
    [InlineData(null, "acme01", "acme01")]
    [InlineData("   ", "acme01", "acme01")]
    public void NewUser_For_SplitsTheName(string? name, string first, string last)
    {
        var user = PterodactylNewUser.For("client-1", "owner@example.test", "acme01", name, "pw-123456");

        Assert.Equal(first, user.FirstName);
        Assert.Equal(last, user.LastName);
    }
}
