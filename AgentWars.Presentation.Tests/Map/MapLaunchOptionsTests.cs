using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Tests the parsing of the launch options.</summary>
/// <remarks>
/// <para>Purpose: Proves the defaults, each option, and that a bad option is reported and does not stop the parse.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapLaunchOptionsTests
{
    /// <summary>No arguments give the defaults.</summary>
    /// <remarks>
    /// <para>Purpose: Global, Default relief, wide view.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The documented defaults and no problems.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefaultsAreTheDocumentedOnes()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse([]);
        Assert.Equal(("global", "default", "wide", null, 0.0, null), (options.MapId, options.Relief, options.View, options.Look, options.Turn, options.Screenshot));
        Assert.Empty(options.Problems);
    }

    /// <summary>Every option is read.</summary>
    /// <remarks>
    /// <para>Purpose: Reads all nine options, with a decimal turn in the invariant culture.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The given values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryOptionIsRead()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["map=western_europe", "relief=high", "view=close", "look=831f9dfffffffff", "select=831969fffffffff", "battle=831f9dfffffffff", "turn=22.5", "screenshot=a.png", "measure=m.json"]);
        Assert.Equal(("western_europe", "high", "close", "831f9dfffffffff", 22.5, "a.png", "831969fffffffff"), (options.MapId, options.Relief, options.View, options.Look, options.Turn, options.Screenshot, options.Select));
        Assert.Equal("closest", MapLaunchOptions.Parse(["view=closest"]).View);
        Assert.Equal(("831f9dfffffffff", "m.json"), (options.Battle, options.Measure));
        Assert.Empty(options.Problems);
    }

    /// <summary>Bad options are reported and the defaults stay.</summary>
    /// <remarks>
    /// <para>Purpose: A typo, a bad value and a bare word each give one message.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: Four problems and the defaults.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadOptionsAreReported()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["projection=miller", "veiw=close", "turn=much", "bare"]);
        Assert.Equal(4, options.Problems.Length);
        Assert.Equal(("wide", 0.0), (options.View, options.Turn));
    }

    /// <summary>A loopback http address is accepted with a measurement.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the busy option reads the address.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The address, and no problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The address.</param>
    [Theory]
    [InlineData("http://127.0.0.1:5000/")]
    [InlineData("http://localhost:5000")]
    [InlineData("http://[::1]:5000/v1/")]
    public void BusyAddressOnThisMachineIsRead(string address)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["measure=m.json", "busy=" + address]);

        Assert.Equal(new Uri(address), options.Busy);
        Assert.Empty(options.Problems);
    }

    /// <summary>An address that could leave this machine is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the busy option can never point at another machine, use another scheme or carry a sign-in.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem and no address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The address.</param>
    [Theory]
    [InlineData("https://127.0.0.1:5000/")]
    [InlineData("http://openrouter.ai/api/v1/")]
    [InlineData("http://192.168.1.5:5000/")]
    [InlineData("http://0.0.0.0:5000/")]
    [InlineData("http://user:pw@127.0.0.1:5000/")]
    [InlineData("127.0.0.1:5000")]
    [InlineData("/api")]
    [InlineData("")]
    public void BusyAddressThatCouldLeaveThisMachineIsRefused(string address)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["measure=m.json", "busy=" + address]);

        Assert.Null(options.Busy);
        Assert.Single(options.Problems);
    }

    /// <summary>The busy option without a measurement is a problem.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the load runs only inside a measurement.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem and no address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BusyWithoutMeasureIsAProblem()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["busy=http://127.0.0.1:5000/"]);

        Assert.Null(options.Busy);
        Assert.Single(options.Problems);
    }

    /// <summary>The match options are read.</summary>
    /// <remarks>
    /// <para>Purpose: <c>match=</c>, <c>sides=</c>, <c>observe=</c>, <c>seed=</c> and <c>matches=</c> start a match and do not open the map proof.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The given values, no problems, and the game opens instead of the proof.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MatchOptionsAreRead()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["match=western_europe", "sides=3", "observe=on", "seed=7", "matches=m", "screenshot=a.png", "view=close", "turn=10", "relief=high"]);
        Assert.Equal(("western_europe", 3, true, 7u, "m"), (options.Match, options.Sides, options.Observe, options.Seed, options.Matches));
        Assert.Empty(options.Problems);
        Assert.False(options.OpensMapProof);
    }

    /// <summary>The program opens on the new-game screen unless a proof option was given.</summary>
    /// <remarks>
    /// <para>Purpose: No options, or only the match options, do not open the map proof. The older options do.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: False for the first two, true for the others. Sides defaults to 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyProofOptionsOpenTheMapProof()
    {
        Assert.False(MapLaunchOptions.Parse([]).OpensMapProof);
        Assert.False(MapLaunchOptions.Parse(["sides=4", "observe=off", "seed=1", "matches=x"]).OpensMapProof);
        Assert.Equal(2, MapLaunchOptions.Parse([]).Sides);
        Assert.True(MapLaunchOptions.Parse(["map=global"]).OpensMapProof);
        Assert.True(MapLaunchOptions.Parse(["screenshot=a.png"]).OpensMapProof);
        Assert.False(MapLaunchOptions.Parse(["screenshot=a.png", "sides=3"]).OpensMapProof);
        Assert.True(MapLaunchOptions.Parse(["screenshot=a.png", "sides=3", "map=global"]).OpensMapProof);
        Assert.True(MapLaunchOptions.Parse(["measure=m.json"]).OpensMapProof);
    }

    /// <summary>Full detail is off unless asked for, and does not open the map proof.</summary>
    /// <remarks>
    /// <para>Purpose: <c>full-detail=on|off</c> counts for one run, and a bad value is a problem that is ignored.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: Off by default, on for <c>on</c>, one problem for another value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FullDetailIsOffUnlessAskedForAndDoesNotOpenTheMapProof()
    {
        Assert.False(MapLaunchOptions.Parse([]).FullDetail);
        MapLaunchOptions on = MapLaunchOptions.Parse(["match=western_europe", "full-detail=on"]);
        Assert.True(on.FullDetail);
        Assert.False(on.OpensMapProof);
        Assert.False(MapLaunchOptions.Parse(["full-detail=off"]).FullDetail);
        MapLaunchOptions bad = MapLaunchOptions.Parse(["full-detail=yes"]);
        Assert.False(bad.FullDetail);
        Assert.Single(bad.Problems);
    }

    /// <summary>Bad match options are problems, and proof options clash with a match.</summary>
    /// <remarks>
    /// <para>Purpose: A side count outside 2 to 6, a bad seed or switch, and <c>map=</c>, <c>select=</c>, <c>battle=</c> or <c>busy=</c> with <c>match=</c> each give a message.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem for each.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadMatchOptionsAreProblems()
    {
        Assert.Equal(4, MapLaunchOptions.Parse(["sides=1", "sides=7", "seed=-1", "observe=yes"]).Problems.Length);
        MapLaunchOptions clash = MapLaunchOptions.Parse(["match=global", "map=global", "select=831969fffffffff", "battle=831f9dfffffffff", "measure=m.json", "busy=http://127.0.0.1:1"]);
        Assert.Equal(["map", "select", "battle", "busy"], clash.Problems.Select(problem => problem.Split('\'')[1]));
    }

    /// <summary>A recording is read, and it works with the display options.</summary>
    /// <remarks>
    /// <para>Purpose: <c>recording=</c> and <c>recording-turn=</c> are read, and <c>screenshot</c>, <c>measure</c>, <c>view</c>, <c>look</c>, <c>turn</c> and <c>relief</c> stay allowed with them. The turn is the camera's rotation and not the recorded turn.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The values, no problem, and no map proof.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARecordingIsReadWithTheDisplayOptions()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["recording=c:/x/a b.agentwars", "recording-turn=5", "screenshot=a.png", "measure=m.json", "view=close", "look=831f9dfffffffff", "turn=30", "relief=off"]);
        Assert.Equal(("c:/x/a b.agentwars", 5, 30.0), (options.Recording, options.RecordingTurn, options.Turn));
        Assert.Empty(options.Problems);
        Assert.False(options.OpensMapProof);
        Assert.False(MapLaunchOptions.Parse(["recording=r.agentwars"]).OpensMapProof);
        Assert.Null(MapLaunchOptions.Parse(["recording=r.agentwars"]).RecordingTurn);
    }

    /// <summary>A match option with a recording is a problem and is ignored.</summary>
    /// <remarks>
    /// <para>Purpose: The recording is opened and the other option is dropped, in a fixed order, and no message holds the file name.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem for each clashing option, and no match left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MatchOptionsClashWithARecording()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["recording=secret-name.agentwars", "match=global", "map=global", "select=831969fffffffff", "battle=831f9dfffffffff", "busy=http://127.0.0.1:1", "measure=m.json", "sides=3", "observe=on", "seed=1", "matches=x", "full-detail=on"]);
        Assert.Equal(["match", "map", "select", "battle", "busy", "sides", "observe", "seed", "matches", "full-detail"], options.Problems.Select(problem => problem.Split('\'')[1]));
        Assert.All(options.Problems, problem => Assert.DoesNotContain("secret-name", problem, StringComparison.Ordinal));
        Assert.Null(options.Match);
        Assert.Equal("secret-name.agentwars", options.Recording);
    }

    /// <summary>A bad recording turn, or one without a recording, is a problem.</summary>
    /// <remarks>
    /// <para>Purpose: <c>recording-turn=</c> needs a whole number of 1 or more and a recording.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem for each, and no turn kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABadRecordingTurnIsAProblem()
    {
        MapLaunchOptions bad = MapLaunchOptions.Parse(["recording=r.agentwars", "recording-turn=0", "recording-turn=x", "recording-turn=-2", "recording-turn=1.5"]);
        Assert.Equal(4, bad.Problems.Length);
        Assert.Null(bad.RecordingTurn);
        MapLaunchOptions alone = MapLaunchOptions.Parse(["recording-turn=3"]);
        Assert.Equal(["recording-turn"], alone.Problems.Select(problem => problem.Split('\'')[1]));
        Assert.Null(alone.RecordingTurn);
    }

    /// <summary>A path that a space split into several arguments never enters a message.</summary>
    /// <remarks>
    /// <para>Purpose: Unquoted, <c>recording=D:\Saved games\a.agentwars</c> arrives as two arguments. The rest of the path must not be logged, and an empty value names nothing.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: A fixed sentence for the stray part, and a message with no value for an empty name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStrayPartOfAPathIsNotLogged()
    {
        MapLaunchOptions split = MapLaunchOptions.Parse(["recording=D:/Saved", "games/a.agentwars"]);
        string problem = Assert.Single(split.Problems);
        Assert.Equal("Unknown option. Use name=value, and put a path with spaces in quotes.", problem);
        Assert.Equal("Unknown option 'x'. Use name=value.", Assert.Single(MapLaunchOptions.Parse(["x"]).Problems));
        string empty = Assert.Single(MapLaunchOptions.Parse(["recording="]).Problems);
        Assert.DoesNotContain("=", empty, StringComparison.Ordinal);
    }

    /// <summary>A loopback http address is accepted as the model service.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the models option reads the address and leaves the options a match start.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The address, the match, no problem, and no map proof.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The address.</param>
    [Theory]
    [InlineData("http://127.0.0.1:5000/")]
    [InlineData("http://localhost:5000")]
    [InlineData("http://[::1]:5000/v1/")]
    public void ModelServiceOnThisMachineIsRead(string address)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["match=western_europe", "models=" + address]);

        Assert.Equal(new Uri(address), options.Models);
        Assert.Equal("western_europe", options.Match);
        Assert.Empty(options.Problems);
        Assert.False(options.ProofRequested);
    }

    /// <summary>An address that could leave this machine is refused as the model service.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the models option can never send a key to another machine, use another scheme or carry a sign-in.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem that does not repeat the address, and no address.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="address">The address.</param>
    [Theory]
    [InlineData("https://127.0.0.1:5000/")]
    [InlineData("http://openrouter.ai/api/v1/")]
    [InlineData("http://192.168.1.5:5000/")]
    [InlineData("http://user:pw@127.0.0.1:5000/")]
    [InlineData("127.0.0.1:5000")]
    [InlineData("")]
    public void ModelServiceThatCouldLeaveThisMachineIsRefused(string address)
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["models=" + address]);

        Assert.Null(options.Models);
        Assert.Single(options.Problems);
    }

    /// <summary>The effects list is read.</summary>
    /// <remarks>
    /// <para>Purpose: One name, several names, a repeated name, and an empty value.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The named effects, and no problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EffectsOffTakesNames()
    {
        Assert.Equal([LookEffect.Glint], MapLaunchOptions.Parse(["effects-off=glint"]).EffectsOff);
        MapLaunchOptions several = MapLaunchOptions.Parse(["effects-off=hints,waves,hints,ssao"]);
        Assert.Equal(3, several.EffectsOff.Count);
        Assert.Contains(LookEffect.Waves, several.EffectsOff);
        Assert.Empty(several.Problems);
        MapLaunchOptions empty = MapLaunchOptions.Parse(["effects-off="]);
        Assert.Empty(empty.EffectsOff);
        Assert.Empty(empty.Problems);
        Assert.Empty(MapLaunchOptions.Parse([]).EffectsOff);
    }

    /// <summary>The palette option takes the name of a palette, in any case.</summary>
    /// <remarks>
    /// <para>Purpose: Each candidate is chosen by name, the default stays the default palette, and a word that is no palette is a problem that leaves the default.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The named palette, the default one, and the sentence for a bad name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PaletteTakesAName()
    {
        Assert.Same(MapPalettes.Default, MapLaunchOptions.Parse([]).Palette);
        foreach (MapPalette palette in MapPalettes.All)
        {
            MapLaunchOptions options = MapLaunchOptions.Parse([$"palette={palette.Name.ToUpperInvariant()}"]);
            Assert.Same(palette, options.Palette);
            Assert.True(options.PaletteGiven);
            Assert.Empty(options.Problems);
        }

        MapLaunchOptions bad = MapLaunchOptions.Parse(["palette=chartreuse"]);
        Assert.Same(MapPalettes.Default, bad.Palette);
        Assert.False(bad.PaletteGiven);
        Assert.False(MapLaunchOptions.Parse([]).PaletteGiven);
        Assert.Equal(["Bad option 'palette=chartreuse'. It is not a palette. It is ignored."], bad.Problems);
        Assert.Single(MapLaunchOptions.Parse(["palette="]).Problems);
        Assert.False(MapLaunchOptions.Parse(["palette=calm"]).OpensMapProof);
    }

    /// <summary>The unit effects have names in the option.</summary>
    /// <remarks>
    /// <para>Purpose: Each effect of the coins and their feedback can be switched off for a measurement.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: Each name is read without a problem, in any case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUnitEffectsHaveNames()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["effects-off=LostCoins"]);
        Assert.Empty(options.Problems);
        Assert.Equal([LookEffect.LostCoins], options.EffectsOff);

        // The coins' rim switch went with the coins, so its name is reported and ignored.
        Assert.Single(MapLaunchOptions.Parse(["effects-off=rims"]).Problems);
        Assert.Equal([LookEffect.MarkMotion, LookEffect.LostCoins], MapLaunchOptions.Parse(["effects-off=markmotion,lostcoins"]).EffectsOff);
        Assert.Equal([LookEffect.RouteFlow], MapLaunchOptions.Parse(["effects-off=routeflow"]).EffectsOff);
        Assert.Equal([LookEffect.Warmup], MapLaunchOptions.Parse(["effects-off=warmup"]).EffectsOff);
        Assert.Equal([LookEffect.Clouds, LookEffect.Precipitation, LookEffect.Shimmer], MapLaunchOptions.Parse(["effects-off=clouds,precipitation,shimmer"]).EffectsOff.Order());
    }

    /// <summary>An unknown effect is a problem and the known ones still count.</summary>
    /// <remarks>
    /// <para>Purpose: A typo never stops the program or drops the other names.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem, and the known name switched off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownEffectIsAProblem()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["effects-off=glint,fog,3"]);
        Assert.Equal([LookEffect.Glint], options.EffectsOff);
        Assert.Equal(2, options.Problems.Length);
    }

    /// <summary>The effects option never changes which screen opens.</summary>
    /// <remarks>
    /// <para>Purpose: It goes with a match, a recording and a map without a new problem, and alone it opens neither the proof nor the new-game screen.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: No problems, and the screens as without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EffectsOffChangesNoScreen()
    {
        Assert.Empty(MapLaunchOptions.Parse(["match=western_europe", "effects-off=haze"]).Problems);
        Assert.Empty(MapLaunchOptions.Parse(["recording=a.agentwars", "effects-off=haze"]).Problems);
        Assert.Empty(MapLaunchOptions.Parse(["map=global", "effects-off=haze"]).Problems);
        MapLaunchOptions alone = MapLaunchOptions.Parse(["effects-off=haze", "sides=3"]);
        Assert.False(alone.OpensMapProof);
        Assert.False(alone.NewGameScreenRequested);
        Assert.True(MapLaunchOptions.Parse(["effects-off=haze", "screenshot=a.png", "sides=3"]).NewGameScreenRequested);
    }

    /// <summary>A saved match is read with its seats, and it works with the display options.</summary>
    /// <remarks>
    /// <para>Purpose: <c>load=</c>, <c>ai-seats=</c> and <c>human-seats=</c> are read, and <c>matches</c>, <c>models</c>, <c>full-detail</c>, <c>screenshot</c>, <c>measure</c>, <c>view</c>, <c>look</c>, <c>turn</c> and <c>relief</c> stay allowed with them.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: No problem, the seat numbers kept in order, and no map proof.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASavedMatchIsReadWithItsSeats()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["load=c:/x/a.sqlite", "ai-seats=3, 2", "human-seats=4", "matches=m", "models=http://127.0.0.1:1", "full-detail=on", "screenshot=a.png", "measure=m.json", "view=close", "look=831f9dfffffffff", "turn=30", "relief=off"]);
        Assert.Empty(options.Problems);
        Assert.Equal("c:/x/a.sqlite", options.Load);
        Assert.Equal([3, 2], options.AiSeats);
        Assert.Equal([4], options.HumanSeats);
        Assert.False(options.OpensMapProof);
        Assert.True(options.FullDetail);
    }

    /// <summary>Every option that starts a new match is a problem beside load, and none shows the path.</summary>
    /// <remarks>
    /// <para>Purpose: The saved match is loaded and the clashing option is dropped, in a fixed order, and no message holds the file name, also when an unquoted path with spaces arrives in pieces.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: One problem for each clashing option, and the match options back at their defaults.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NewMatchOptionsClashWithALoad()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["load=secret-name.sqlite", "match=global", "map=global", "select=831969fffffffff", "battle=831f9dfffffffff", "busy=http://127.0.0.1:1", "measure=m.json", "sides=3", "observe=on", "seed=1", "ai-only-battles=balanced", "My", "Games/secret.sqlite"]);
        Assert.Equal(["Unknown option. Use name=value, and put a path with spaces in quotes.", "Unknown option. Use name=value, and put a path with spaces in quotes."], options.Problems.Where(problem => problem.StartsWith("Unknown", StringComparison.Ordinal)));
        Assert.Equal(["match", "map", "select", "battle", "busy", "sides", "observe", "seed"], options.Problems.Where(problem => problem.Contains("load=", StringComparison.Ordinal) && !problem.Contains("ai-only", StringComparison.Ordinal)).Select(problem => problem.Split('\'')[1]));
        Assert.Contains(options.Problems, problem => problem.Contains("'ai-only-battles'", StringComparison.Ordinal) && problem.Contains("load=", StringComparison.Ordinal));
        Assert.All(options.Problems, problem => Assert.DoesNotContain("secret", problem, StringComparison.Ordinal));
        Assert.Null(options.Match);
        Assert.Equal((2, false, (uint?)null), (options.Sides, options.Observe, options.Seed));
        Assert.Equal("secret-name.sqlite", options.Load);
        Assert.False(options.OpensMapProof);
        Assert.Equal(AgentWars.Core.Battles.AiOnlyBattles.None, options.Battles.Mode);
    }

    /// <summary>A recording wins over a load, and the seat lists need a load.</summary>
    /// <remarks>
    /// <para>Purpose: <c>recording=</c> opens and the load is a problem. A seat list without a load is a problem, and a bad one is too.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The recording kept, the load and the lists dropped, and no problem text with a file name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARecordingWinsAndTheSeatListsNeedALoad()
    {
        MapLaunchOptions both = MapLaunchOptions.Parse(["recording=secret-rec.agentwars", "load=secret-save.sqlite", "ai-seats=2"]);
        Assert.Equal(["load", "ai-seats"], both.Problems.Select(problem => problem.Split('\'')[1]));
        Assert.Null(both.Load);
        Assert.Empty(both.AiSeats);
        Assert.Equal("secret-rec.agentwars", both.Recording);
        Assert.All(both.Problems, problem => Assert.DoesNotContain("secret", problem, StringComparison.Ordinal));

        MapLaunchOptions alone = MapLaunchOptions.Parse(["ai-seats=2", "human-seats=3"]);
        Assert.Equal(["ai-seats", "human-seats"], alone.Problems.Select(problem => problem.Split('\'')[1]));

        MapLaunchOptions bad = MapLaunchOptions.Parse(["load=a.sqlite", "ai-seats=0", "ai-seats=7", "ai-seats=2,2", "human-seats=x", "load="]);
        Assert.Equal(5, bad.Problems.Length);
        Assert.Empty(bad.AiSeats);
        Assert.Empty(bad.HumanSeats);
        Assert.Contains("Bad option 'load'. The file name is empty. It is ignored.", bad.Problems);
    }

    /// <summary>A good panel name, in any case, with <c>screenshot=</c> alone.</summary>
    /// <remarks>
    /// <para>Purpose: The five panels over the new-game screen show that screen with <c>screenshot=</c> alone, and not the map proof.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The panel is kept, the new-game screen is asked for, the proof is not, and there is no problem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APanelNameOpensTheNewGameScreen()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["panel=Game-Options", "screenshot=a.png"]);

        Assert.Equal(LaunchPanel.GameOptions, options.Panel);
        Assert.True(options.NewGameScreenRequested);
        Assert.False(options.OpensMapProof);
        Assert.Empty(options.Problems);
    }

    /// <summary>An unknown panel name is a problem.</summary>
    /// <remarks>
    /// <para>Purpose: A typo never stops the program, and leaves no panel.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The panel is none and one sentence names the bad option.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownPanelIsAProblem()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["panel=dungeon", "screenshot=a.png"]);

        Assert.Equal(LaunchPanel.None, options.Panel);
        Assert.Equal(["Bad option 'panel=dungeon'. It is not a panel. It is ignored."], options.Problems);
    }

    /// <summary>A panel without <c>screenshot=</c> is a problem.</summary>
    /// <remarks>
    /// <para>Purpose: The option is only a picture tool.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The panel is none and one sentence says what it needs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APanelNeedsAScreenshot()
    {
        MapLaunchOptions options = MapLaunchOptions.Parse(["panel=settings-about"]);

        Assert.Equal(LaunchPanel.None, options.Panel);
        Assert.Equal(["Bad option 'panel=settings-about'. It needs screenshot=<file>. It is ignored."], options.Problems);
    }

    /// <summary>A panel that clashes with another option is a problem.</summary>
    /// <remarks>
    /// <para>Purpose: A panel over the new-game screen cannot go with a match, and the lobby panel needs <c>host=on</c>.</para>
    /// <para>When to use: Run after a change to the options.</para>
    /// <para>Expected outcome: The panel is none and one sentence names the clash or the need.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APanelThatClashesIsRefused()
    {
        MapLaunchOptions clash = MapLaunchOptions.Parse(["panel=game-options", "screenshot=a.png", "match=western_europe"]);
        Assert.Equal(LaunchPanel.None, clash.Panel);
        Assert.Equal(["Bad option 'panel=game-options'. It cannot be used with match=. It is ignored."], clash.Problems);

        MapLaunchOptions painted = MapLaunchOptions.Parse(["panel=game-options", "screenshot=a.png", "weather=rain"]);
        Assert.Equal(LaunchPanel.None, painted.Panel);
        Assert.Equal(["Bad option 'panel=game-options'. It cannot be used with weather=. It is ignored."], painted.Problems);

        MapLaunchOptions needsHost = MapLaunchOptions.Parse(["panel=lobby-options", "screenshot=a.png"]);
        Assert.Equal(LaunchPanel.None, needsHost.Panel);
        Assert.Equal(["Bad option 'panel=lobby-options'. It needs host=on. It is ignored."], needsHost.Problems);

        MapLaunchOptions good = MapLaunchOptions.Parse(["panel=settings-match", "screenshot=a.png", "match=western_europe"]);
        Assert.Equal(LaunchPanel.SettingsMatch, good.Panel);
        Assert.False(good.NewGameScreenRequested);
        Assert.Empty(good.Problems);
    }
}
