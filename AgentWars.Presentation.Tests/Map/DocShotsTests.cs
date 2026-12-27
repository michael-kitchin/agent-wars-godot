using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the <c>docshot=</c> launch option.</summary>
/// <remarks>
/// <para>Purpose: Proves the names, the screens each shot asks for, and the options a shot refuses.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DocShotsTests
{
    /// <summary>A good name is found in any case and asks for its screen.</summary>
    /// <remarks>
    /// <para>Purpose: The title shot opens the title screen, and the new-game shots open the new-game screen, with the map proof off.</para>
    /// <para>When to use: Run after a change to the catalog.</para>
    /// <para>Expected outcome: The shot, its screen and no problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANameAsksForItsScreen()
    {
        MapLaunchOptions title = MapLaunchOptions.Parse(["docshot=Title-Screen", "screenshot=a.png"]);
        Assert.Equal((DocShot.TitleScreen, false, false), (title.DocShot, title.ProofRequested, title.NewGameScreenRequested));
        Assert.Empty(title.Problems);

        MapLaunchOptions newGame = MapLaunchOptions.Parse(["docshot=start-button", "screenshot=a.png", "sides=3"]);
        Assert.Equal((DocShot.StartButton, false, true), (newGame.DocShot, newGame.ProofRequested, newGame.NewGameScreenRequested));
        Assert.Empty(newGame.Problems);
    }

    /// <summary>An unknown name is a problem and is ignored.</summary>
    /// <remarks>
    /// <para>Purpose: A typo never stops the client.</para>
    /// <para>When to use: Run after a change to the parser.</para>
    /// <para>Expected outcome: One problem sentence and no shot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownNameIsRefused()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["docshot=dungeon", "screenshot=a.png"]);

        Assert.Equal(DocShot.None, options.DocShot);
        Assert.Equal(["Bad option 'docshot=dungeon'. It is not a documentation shot. It is ignored."], options.Problems);
    }

    /// <summary>A shot needs a screenshot file.</summary>
    /// <remarks>
    /// <para>Purpose: Without <c>screenshot=</c> nothing would be saved.</para>
    /// <para>When to use: Run after a change to the rules.</para>
    /// <para>Expected outcome: The shot is ignored with a sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShotNeedsAScreenshot()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["docshot=title-screen"]);

        Assert.Equal(DocShot.None, options.DocShot);
        Assert.Equal(["Bad option 'docshot=title-screen'. It needs screenshot=<file>. It is ignored."], options.Problems);
    }

    /// <summary>A shot clashes with the options that open something else.</summary>
    /// <remarks>
    /// <para>Purpose: Each clashing option is named in the sentence, and the shot is ignored.</para>
    /// <para>When to use: Run after a change to the rules.</para>
    /// <para>Expected outcome: One problem naming the clashing option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("panel=game-options", "panel")]
    [InlineData("measure=m.json", "measure")]
    [InlineData("map=global", "map")]
    [InlineData("select=831f9dfffffffff", "select")]
    [InlineData("match=western_europe", "match")]
    [InlineData("recording=r.agentwars", "recording")]
    [InlineData("join=localhost", "join")]
    [InlineData("host=on", "host")]
    [InlineData("weather=rain", "weather")]
    public void AShotClashesWithOtherScreens(string other, string name)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["docshot=title-screen", "screenshot=a.png", other]);

        Assert.Equal(DocShot.None, options.DocShot);
        Assert.Contains($"Bad option 'docshot=title-screen'. It cannot be used with {name}=. It is ignored.", options.Problems);
    }

    /// <summary>A match shot needs a saved match, and a lobby shot needs a hosted lobby.</summary>
    /// <remarks>
    /// <para>Purpose: Each context asks for the option that opens its screen.</para>
    /// <para>When to use: Run after a change to the rules.</para>
    /// <para>Expected outcome: The shot is kept with the option and ignored without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MatchAndLobbyShotsNeedTheirOption()
    {
        Assert.Equal(DocShot.CommandTab, MapLaunchOptions.Parse(["docshot=command-tab", "screenshot=a.png", "load=m.sqlite"]).DocShot);
        MapLaunchOptions noLoad = MapLaunchOptions.Parse(["docshot=command-tab", "screenshot=a.png"]);
        Assert.Equal(DocShot.None, noLoad.DocShot);
        Assert.Equal(["Bad option 'docshot=command-tab'. It needs load=<file>. It is ignored."], noLoad.Problems);

        Assert.Equal(DocShot.NetworkLobby, MapLaunchOptions.Parse(["docshot=network-lobby", "screenshot=a.png", "host=on"]).DocShot);
        MapLaunchOptions noHost = MapLaunchOptions.Parse(["docshot=network-lobby", "screenshot=a.png"]);
        Assert.Equal(["Bad option 'docshot=network-lobby'. It needs host=on. It is ignored."], noHost.Problems);
    }

    /// <summary>The camera options stay allowed.</summary>
    /// <remarks>
    /// <para>Purpose: Some shots aim the camera with <c>view=</c>, <c>look=</c>, <c>turn=</c> and <c>relief=</c>.</para>
    /// <para>When to use: Run after a change to the rules.</para>
    /// <para>Expected outcome: The shot is kept and the proof stays off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CameraOptionsGoWithAShot()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["docshot=new-game-global", "screenshot=a.png", "view=close", "look=831f9dfffffffff", "turn=30", "relief=high"]);

        Assert.Equal((DocShot.NewGameGlobal, false), (options.DocShot, options.ProofRequested));
        Assert.Empty(options.Problems);
    }

    /// <summary>The name round-trips.</summary>
    /// <remarks>
    /// <para>Purpose: Messages spell a shot as the option does.</para>
    /// <para>When to use: Run after a change to the catalog.</para>
    /// <para>Expected outcome: The lowercase name, and an empty text for none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamesRoundTrip()
    {
        Assert.Equal("start-button", DocShots.Name(DocShot.StartButton));
        Assert.Equal(string.Empty, DocShots.Name(DocShot.None));
        Assert.Equal(DocShotContext.TitleScreen, DocShots.ContextOf(DocShot.TitleScreen));
    }

    /// <summary>Every shot has a catalog entry with a name of its own in kebab case.</summary>
    /// <remarks>
    /// <para>Purpose: A shot without an entry could never be asked for, and two shots with one name would clash.</para>
    /// <para>When to use: Run after a shot is added.</para>
    /// <para>Expected outcome: Each name is found again as its shot, and no name is used twice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryShotHasItsOwnKebabCaseName()
    {
        DocShot[] shots = [.. Enum.GetValues<DocShot>().Where(shot => shot != DocShot.None)];
        string[] names = [.. shots.Select(DocShots.Name)];

        Assert.All(names, name => Assert.Matches("^[a-z]+(-[a-z]+)*$", name));
        Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
        foreach (DocShot shot in shots)
        {
            Assert.True(DocShots.TryFind(DocShots.Name(shot), out DocShot found));
            Assert.Equal(shot, found);
        }
    }

    /// <summary>The shots of a started match and of a recording need their option.</summary>
    /// <remarks>
    /// <para>Purpose: A started match needs <c>match=</c> and a recording needs <c>recording=</c>, and each clashes with the other way of opening a match.</para>
    /// <para>When to use: Run after a change to the rules.</para>
    /// <para>Expected outcome: The shot is kept with its option and ignored without it or with a clash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StartedMatchAndRecordingShotsNeedTheirOption()
    {
        Assert.Equal(DocShot.StackSelectOne, MapLaunchOptions.Parse(["docshot=stack-select-one", "screenshot=a.png", "match=western_europe"]).DocShot);
        Assert.Equal(["Bad option 'docshot=stack-select-one'. It needs match=<map>. It is ignored."], MapLaunchOptions.Parse(["docshot=stack-select-one", "screenshot=a.png"]).Problems);
        Assert.Contains("It cannot be used with load=.", MapLaunchOptions.Parse(["docshot=stack-select-one", "screenshot=a.png", "match=western_europe", "load=m.sqlite"]).Problems[0]);

        Assert.Equal(DocShot.RecordingReplay, MapLaunchOptions.Parse(["docshot=recording-replay", "screenshot=a.png", "recording=r.agentwars"]).DocShot);
        Assert.Equal(["Bad option 'docshot=recording-replay'. It needs recording=<file>. It is ignored."], MapLaunchOptions.Parse(["docshot=recording-replay", "screenshot=a.png"]).Problems);
    }

    /// <summary>The economy shots play in a started match and take no other way of opening one.</summary>
    /// <remarks>
    /// <para>Purpose: The build popup, the Hire tab, the Credits readout and the fortified hex need a match whose turns the shot sends itself.</para>
    /// <para>When to use: Run after a change to the rules.</para>
    /// <para>Expected outcome: Each shot is kept with <c>match=</c> and refused with <c>load=</c> or without a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("unit-building", DocShot.UnitBuilding)]
    [InlineData("fortification-map", DocShot.FortificationMap)]
    [InlineData("hire-panel", DocShot.HirePanel)]
    [InlineData("credits-topbar", DocShot.CreditsTopbar)]
    public void EconomyShotsPlayInAStartedMatch(string name, DocShot shot)
    {
        Assert.Equal(DocShotContext.StartedMatch, DocShots.ContextOf(shot));
        Assert.Equal(shot, MapLaunchOptions.Parse([$"docshot={name}", "screenshot=a.png", "match=western_europe", "view=close"]).DocShot);
        Assert.Equal([$"Bad option 'docshot={name}'. It needs match=<map>. It is ignored."], MapLaunchOptions.Parse([$"docshot={name}", "screenshot=a.png"]).Problems);
        Assert.Contains("It cannot be used with load=.", MapLaunchOptions.Parse([$"docshot={name}", "screenshot=a.png", "match=western_europe", "load=m.sqlite"]).Problems[0]);
    }
}
