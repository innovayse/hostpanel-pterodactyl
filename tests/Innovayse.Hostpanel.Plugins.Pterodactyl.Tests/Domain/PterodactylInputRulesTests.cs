using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Domain;

/// <summary>The panel's own validation rules, applied before a request.</summary>
public sealed class PterodactylInputRulesTests
{
    /// <summary>User names the panel's <c>Username</c> rule accepts, after lowercasing.</summary>
    /// <param name="username">The user name.</param>
    [Theory]
    [InlineData("abc")]
    [InlineData("acme01")]
    [InlineData("a.b-c_d")]
    [InlineData("ACME01")]
    public void IsUsername_PanelAccepts_IsTrue(string username)
    {
        Assert.True(PterodactylInputRules.IsUsername(username));
    }

    /// <summary>User names the panel's rule refuses: too short, edges not alphanumeric, other characters.</summary>
    /// <param name="username">The user name.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("_abc")]
    [InlineData("abc.")]
    [InlineData("ab c")]
    [InlineData("ab@c")]
    [InlineData("äbc")]
    [InlineData("abc\n")]
    [InlineData("abc\r")]
    public void IsUsername_PanelRefuses_IsFalse(string? username)
    {
        Assert.False(PterodactylInputRules.IsUsername(username));
    }

    /// <summary>A user name longer than the panel's 191 characters is refused.</summary>
    [Fact]
    public void IsUsername_TooLong_IsFalse()
    {
        Assert.False(PterodactylInputRules.IsUsername(new string('a', 192)));
    }

    /// <summary>A plain address is an e-mail address; a display name, a list or a broken one is not.</summary>
    /// <param name="email">The address.</param>
    /// <param name="expected">Whether it is accepted.</param>
    [Theory]
    [InlineData("owner@example.test", true)]
    [InlineData("owner@example", true)]
    [InlineData("Owner <owner@example.test>", false)]
    [InlineData("a@example.test, b@example.test", false)]
    [InlineData("owner", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsEmail_Address_IsCheckedPlain(string? email, bool expected)
    {
        Assert.Equal(expected, PterodactylInputRules.IsEmail(email));
    }

    /// <summary>A control character or an over long value is not sendable.</summary>
    [Fact]
    public void IsSendable_ControlOrTooLong_IsFalse()
    {
        Assert.False(PterodactylInputRules.IsSendable("a\nb"));
        Assert.False(PterodactylInputRules.IsSendable(new string('a', PterodactylInputRules.MaxTextLength + 1)));
        Assert.True(PterodactylInputRules.IsSendable(new string('a', PterodactylInputRules.MaxTextLength)));
    }

    /// <summary>Egg variable names are letters, digits and underscores.</summary>
    /// <param name="name">The name.</param>
    /// <param name="expected">Whether it is accepted.</param>
    [Theory]
    [InlineData("SERVER_JARFILE", true)]
    [InlineData("build_2", true)]
    [InlineData("A-B", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("SERVER_JARFILE\n", false)]
    public void IsVariableName_Name_FollowsThePanelRule(string? name, bool expected)
    {
        Assert.Equal(expected, PterodactylInputRules.IsVariableName(name));
    }
}
