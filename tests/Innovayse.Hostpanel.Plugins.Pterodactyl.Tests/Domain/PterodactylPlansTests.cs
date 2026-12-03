using Innovayse.Hostpanel.Plugins.Pterodactyl.Domain;

namespace Innovayse.Hostpanel.Plugins.Pterodactyl.Tests.Domain;

/// <summary>Reading the <c>package_plans</c> setting.</summary>
public sealed class PterodactylPlansTests
{
    /// <summary>A full plan is read member by member.</summary>
    [Fact]
    public void Parse_FullPlan_ReadsEveryMember()
    {
        const string setting = """
            {"gold": {"nest": 2, "egg": 7, "location": 3, "memory": 4096, "swap": -1, "disk": 20480, "io": 700,
              "cpu": 250, "databases": 2, "backups": 3, "allocations": 4, "dockerImage": "ghcr.io/example/image:1",
              "startup": "./run.sh", "environment": {"MODE": "fast"}}}
            """;

        var plan = PterodactylPlans.Parse(setting).Find("gold");

        Assert.NotNull(plan);
        Assert.Equal(2, plan.NestId);
        Assert.Equal(7, plan.EggId);
        Assert.Equal(3, plan.LocationId);
        Assert.Equal(new PterodactylLimits(4096, -1, 20480, 700, 250, 2, 3, 4), plan.Limits);
        Assert.Equal("ghcr.io/example/image:1", plan.DockerImage);
        Assert.Equal("./run.sh", plan.Startup);
        Assert.Equal("fast", plan.Environment["MODE"]);
    }

    /// <summary>The optional members take the panel's defaults.</summary>
    [Fact]
    public void Parse_MinimalPlan_UsesTheDefaults()
    {
        var plan = PterodactylPlans
            .Parse("""{"s": {"nest": 1, "egg": 1, "location": 1, "memory": 512, "disk": 1024, "cpu": 50}}""")
            .Find("s");

        Assert.NotNull(plan);
        Assert.Equal(new PterodactylLimits(512, 0, 1024, PterodactylPlans.DefaultIoWeight, 50, 0, 0, 0), plan.Limits);
        Assert.Null(plan.DockerImage);
        Assert.Null(plan.Startup);
        Assert.Empty(plan.Environment);
    }

    /// <summary>A plan that breaks a rule is left out, while the valid plans beside it are kept.</summary>
    /// <param name="plan">The broken plan.</param>
    [Theory]
    [InlineData("""{"egg": 1, "location": 1, "memory": 512, "disk": 1024, "cpu": 50}""")]
    [InlineData("""{"nest": 1, "egg": 0, "location": 1, "memory": 512, "disk": 1024, "cpu": 50}""")]
    [InlineData("""{"nest": 1, "egg": 1, "location": 1, "memory": -1, "disk": 1024, "cpu": 50}""")]
    [InlineData("""{"nest": 1, "egg": 1, "location": 1, "memory": 512, "swap": -2, "disk": 1024, "cpu": 50}""")]
    [InlineData("""{"nest": 1, "egg": 1, "location": 1, "memory": 512, "disk": 1024, "cpu": 50, "io": 5}""")]
    [InlineData("""{"nest": 1, "egg": 1, "location": 1, "memory": 512, "disk": 1024, "cpu": 50, "io": 1001}""")]
    [InlineData("""{"nest": 1, "egg": 1, "location": 1, "memory": 1.5, "disk": 1024, "cpu": 50}""")]
    [InlineData("""{"nest": 1, "egg": 1, "location": 1, "memory": "512", "disk": 1024, "cpu": 50}""")]
    [InlineData("""{"nest": 1, "egg": 1, "location": 1, "memory": 512, "disk": 1024, "cpu": 50, "memroy": 1}""")]
    [InlineData("""{"nest": 1, "egg": 1, "location": 1, "memory": 512, "disk": 1024, "cpu": 50, "environment": {"A-B": "x"}}""")]
    [InlineData("""{"nest": 1, "egg": 1, "location": 1, "memory": 512, "disk": 1024, "cpu": 50, "environment": {"A": 1}}""")]
    [InlineData("""{"nest": 1, "egg": 1, "location": 1, "memory": 512, "disk": 1024, "cpu": 50, "startup": ""}""")]
    [InlineData("""[1, 2]""")]
    public void Parse_BrokenPlan_IsLeftOut(string plan)
    {
        var plans = PterodactylPlans.Parse(
            "{\"bad\": " + plan + ", \"good\": {\"nest\": 1, \"egg\": 1, \"location\": 1, \"memory\": 1, \"disk\": 1, \"cpu\": 1}}");

        Assert.Null(plans.Find("bad"));
        Assert.NotNull(plans.Find("good"));
        Assert.True(plans.IsReadable);
    }

    /// <summary>A setting that is empty or not a JSON object has no plans.</summary>
    /// <param name="setting">The setting.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("\"text\"")]
    public void Parse_UnreadableSetting_HasNoPlans(string? setting)
    {
        var plans = PterodactylPlans.Parse(setting);

        Assert.False(plans.IsReadable);
        Assert.Equal(0, plans.Count);
        Assert.Null(plans.Find("starter"));
    }

    /// <summary>Package names are matched exactly, case included.</summary>
    [Fact]
    public void Find_OtherCase_IsNotFound()
    {
        var plans = PterodactylPlans.Parse(
            """{"Starter": {"nest": 1, "egg": 1, "location": 1, "memory": 1, "disk": 1, "cpu": 1}}""");

        Assert.NotNull(plans.Find("Starter"));
        Assert.Null(plans.Find("starter"));
        Assert.Null(plans.Find(null));
    }
}
