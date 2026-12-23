using System.Collections.Immutable;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests of the How to play guide's address and of the entry that opens it.</summary>
/// <remarks>
/// <para>Purpose: Proves that the guide's address is the one the owner chose, and that the game menu's How to play entry is always enabled with the reference's tip, whatever the match is doing.</para>
/// <para>When to use: Run after a change to <see cref="HowToPlayGuide"/> or <see cref="GameMenuModel"/>.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HowToPlayGuideTests
{
    /// <summary>The address is the guide's page on this repository's main branch, on GitHub.</summary>
    [Fact]
    public void TheAddressIsTheGuidesPageOnGitHub()
    {
        Assert.Equal("https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md", HowToPlayGuide.Url);
        Assert.StartsWith("https://github.com/", HowToPlayGuide.Url, StringComparison.Ordinal);
    }

    /// <summary>The sentences are the reference's.</summary>
    [Fact]
    public void TheSentencesAreTheReferences()
    {
        Assert.Equal("Open the How to play guide on GitHub in your web browser.", HowToPlayGuide.Tip);
        Assert.Equal("The How to play guide could not be opened in the browser.", HowToPlayGuide.FailedText);
    }

    /// <summary>How to play is enabled with its tip in solo play, in a match between computers and with the new-game screen open.</summary>
    [Fact]
    public void TheEntryIsEnabledInEveryState()
    {
        GameMenuState[] states =
        [
            new(false),
            new(false) { NetworkMatch = true },
            new(true),
            new(true, ChartsAvailable: true, ChartsOpen: true) { NetworkMatch = true },
        ];
        foreach (GameMenuState state in states)
        {
            ImmutableArray<GameMenuItem> items = GameMenuModel.Create(state);
            GameMenuItem entry = items.Single(item => item.Action == GameMenuAction.HowToPlay);

            Assert.True(entry.IsEnabled);
            Assert.Equal(HowToPlayGuide.Tip, entry.Tip);
            Assert.Equal("How to play", entry.Label);
        }
    }
}
