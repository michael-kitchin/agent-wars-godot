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
}
