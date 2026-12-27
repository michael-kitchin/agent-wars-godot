using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests for the <c>buildtime=</c> launch option.</summary>
/// <remarks>
/// <para>Purpose: The trial only makes sense on a loaded match.</para>
/// <para>When to use: After a change to the launch options.</para>
/// <para>Expected outcome: The option is kept with <c>load=</c> and otherwise refused with one problem.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildTimeLaunchTests
{
    /// <summary>With <c>load=</c> the option is kept.</summary>
    [Fact]
    public void ALoadedMatchKeepsIt()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["load=a.sqlite", "buildtime=t.json"]);

        Assert.Equal("t.json", options.BuildTime);
        Assert.Empty(options.Problems);
    }

    /// <summary>A picture of the footer goes with it.</summary>
    [Fact]
    public void AScreenshotGoesWithIt()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["load=a.sqlite", "buildtime=t.json", "screenshot=p.png"]);

        Assert.Equal("t.json", options.BuildTime);
        Assert.Equal("p.png", options.Screenshot);
        Assert.Empty(options.Problems);
    }

    /// <summary>Without <c>load=</c> it is refused.</summary>
    [Fact]
    public void ItNeedsALoadedMatch()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["buildtime=t.json"]);

        Assert.Null(options.BuildTime);
        Assert.Contains("load=", Assert.Single(options.Problems), StringComparison.Ordinal);
    }

    /// <summary>Each clashing option refuses it.</summary>
    [Theory]
    [InlineData("match=western_europe")]
    [InlineData("map=western_europe")]
    [InlineData("select=831f9dfffffffff")]
    [InlineData("battle=831f9dfffffffff")]
    [InlineData("busy=http://127.0.0.1:1")]
    [InlineData("measure=m.json")]
    [InlineData("recording=r.agentwars")]
    [InlineData("join=localhost")]
    [InlineData("host=on")]
    [InlineData("panel=settings-match")]
    [InlineData("docshot=title")]
    [InlineData("weather=rain")]
    public void AClashRefusesIt(string other)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["load=a.sqlite", "buildtime=t.json", other]);

        Assert.Null(options.BuildTime);
        Assert.Contains(options.Problems, problem => problem.StartsWith("Bad option 'buildtime'", StringComparison.Ordinal));
    }
}
