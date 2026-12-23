using System.Collections.Immutable;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the words of the title screen and the launch form that asks for the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: The title screen has the reference mockup words and an honest version line.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The buttons, the footer and the launch options read as the plan says.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TitleModelTests
{


    /// <summary>The title has the tagline, the name and four buttons.</summary>
    /// <remarks>
    /// <para>Purpose: Continue, Load, Host and Join are hidden.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: New game, Watch a recording, Settings and Quit with their captions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTitleHasFiveButtonsAndTheMockupWords()
    {
        Assert.Equal("GRAND STRATEGY WITH LLM COMMANDERS", TitleModel.Tagline);
        Assert.Equal("Agent Wars", TitleModel.Name);
        Assert.Equal(["New game", "Load game", "Watch a recording", "Settings", "Quit"], TitleModel.Entries.Select(entry => entry.Label));
        Assert.Equal(["Solo, against AI commanders", string.Empty, "Electron recordings"], TitleModel.Entries.Take(3).Select(entry => entry.Caption));
    }

    /// <summary>The footer drops the part after a plus sign and says Development build when there is no version.</summary>
    /// <remarks>
    /// <para>Purpose: The version is the assembly informational version.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A real version is shown, and an empty one or the default is a development build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFooterDropsTheBuildSuffixAndNeverInventsAVersion()
    {
        Assert.Equal("Version 0.3.1 · Godot .NET · Map data credits in Settings › About", TitleModel.Footer("0.3.1+abc123"));
        Assert.Equal("Development build · Godot .NET · Map data credits in Settings › About", TitleModel.Footer(null));
        Assert.Equal("Development build · Godot .NET · Map data credits in Settings › About", TitleModel.Footer("1.0.0+abc123"));
        Assert.Equal("Development build · Godot .NET · Map data credits in Settings › About", TitleModel.Footer(" "));
    }

    /// <summary>The new-game screen is asked for only by a screenshot with sides or observe and no map option.</summary>
    /// <remarks>
    /// <para>Purpose: Tools use that form, and every other start opens on the title.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The flag is set for those forms and not for the others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyScreenshotWithSidesOrObserveAsksForTheNewGameScreen()
    {
        Assert.True(MapLaunchOptions.Parse(["screenshot=a.png", "sides=3"]).NewGameScreenRequested);
        Assert.True(MapLaunchOptions.Parse(["screenshot=a.png", "observe=on"]).NewGameScreenRequested);
        Assert.False(MapLaunchOptions.Parse(["screenshot=a.png"]).NewGameScreenRequested);
        Assert.False(MapLaunchOptions.Parse(["sides=3"]).NewGameScreenRequested);
        Assert.False(MapLaunchOptions.Parse(["screenshot=a.png", "sides=3", "map=global"]).NewGameScreenRequested);
    }

    /// <summary>The multiplayer buttons sit after New game, carry the New mark, and appear only where the screen offers them.</summary>
    /// <remarks>
    /// <para>Purpose: Solo play reads as today unless a screen asks for the multiplayer buttons.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No flags give the four buttons, and the flags add Host and Join in the mockup's order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MultiplayerButtonsAppearOnlyWhenOfferedAndKeepTheMockupOrder()
    {
        DateTimeOffset now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        Assert.Equal(TitleModel.Entries, TitleModel.EntriesFor(null, false, false, now));
        Assert.Equal(["New game", "Join multiplayer", "Load game", "Watch a recording", "Settings", "Quit"], TitleModel.EntriesFor(null, false, true, now).Select(entry => entry.Label));
        var both = TitleModel.EntriesFor(null, true, true, now);
        Assert.Equal(["New game", "Host multiplayer", "Join multiplayer", "Load game", "Watch a recording", "Settings", "Quit"], both.Select(entry => entry.Label));
        Assert.Equal([TitleAction.HostMultiplayer, TitleAction.JoinMultiplayer], both.Where(entry => entry.IsNew).Select(entry => entry.Action));
    }

    /// <summary>Continue appears first, with the map, the turn and when the match was saved.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the order of the buttons and the caption of Continue.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Continue before New game, with its caption, and Load game with none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ContinueSitsFirstAndNamesTheMatch()
    {
        DateTimeOffset now = new(2026, 12, 21, 12, 0, 0, TimeSpan.Zero);
        ImmutableArray<TitleEntry> entries = TitleModel.EntriesFor(new ContinueEntry("Western Europe", 12, now - TimeSpan.FromHours(3)), true, true, now);

        Assert.Equal(["Continue", "New game", "Host multiplayer", "Join multiplayer", "Load game", "Watch a recording", "Settings", "Quit"], entries.Select(entry => entry.Label));
        Assert.Equal("Western Europe · Turn 12 · saved 3 h ago", entries[0].Caption);
        Assert.Equal(TitleAction.Continue, entries[0].Action);
        Assert.Equal(string.Empty, entries.First(entry => entry.Action == TitleAction.LoadGame).Caption);
    }
}
