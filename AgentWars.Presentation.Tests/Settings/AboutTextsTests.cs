using AgentWars.Presentation.Settings;

namespace AgentWars.Presentation.Tests.Settings;

/// <summary>Checks the words of the About tab.</summary>
/// <remarks>
/// <para>Purpose: The tab names the version honestly and shows no path.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The version, the development build wording and the log sentence read as planned.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AboutTextsTests
{
    /// <summary>The version loses its build metadata, and a build with none says so.</summary>
    /// <remarks>
    /// <para>Purpose: The same rule as the title screen's footer.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The preview version, or "Development build".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheVersionIsHonest()
    {
        Assert.Equal("0.1.0-preview.1", AboutTexts.Version("0.1.0-preview.1+abc"));
        Assert.Equal("Development build", AboutTexts.Version(null));
    }

    /// <summary>The sentence names the log and shows no path.</summary>
    /// <remarks>
    /// <para>Purpose: A path holds the player's user name.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: It names godot.log, and holds no percent sign or backslash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSentenceShowsNoPath()
    {
        Assert.Contains("godot.log", AboutTexts.LogSentence, StringComparison.Ordinal);
        Assert.DoesNotContain('%', AboutTexts.LogSentence);
        Assert.DoesNotContain('\\', AboutTexts.LogSentence);
    }
}
