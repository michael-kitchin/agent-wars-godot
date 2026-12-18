using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests the rules that place units and effects on the timeline.</summary>
/// <remarks>
/// <para>Purpose: Every rule of <c>doc/ux/resolution-playback.md</c> about what is drawn when has a case here.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class PlaybackScriptTests
{
    /// <summary>The start hex.</summary>
    private static readonly HexCell A = HexCell.Parse("831f25fffffffff");

    /// <summary>The middle hex.</summary>
    private static readonly HexCell B = HexCell.Parse("831f24fffffffff");

    /// <summary>The end hex.</summary>
    private static readonly HexCell C = HexCell.Parse("83194bfffffffff");

    /// <summary>The viewer.</summary>
    private static readonly SeatId Me = new(1);

    /// <summary>The owner that is the viewer.</summary>
    private static readonly Owner Mine = Owner.Of(Me);

    /// <summary>The enemy.</summary>
    private static readonly Owner Enemy = Owner.Of(new SeatId(2));

    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public PlaybackScriptTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes a unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: An ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    /// <param name="type">The type.</param>
    /// <param name="ordinal">The number.</param>
    private static UnitId Id(Owner owner, UnitType type, int ordinal) => new(new SideCode(SeatKind.Ai, owner.Seat?.Number ?? 1), type, ordinal);

    /// <summary>Makes a seen unit.</summary>
    /// <remarks>
    /// <para>Purpose: Boards are built from seen units, with the viewer's own among them.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A seen unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The ID.</param>
    /// <param name="owner">The owner.</param>
    /// <param name="cell">The hex.</param>
    private static SeenUnit Seen(UnitId id, Owner owner, HexCell cell) => new(id, owner, cell, id.Ordinal);

    /// <summary>Builds the board of a viewer from seen units.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test describe the board before and after by hand.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A board with no fog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units.</param>
    private MapBoard Board(params SeenUnit[] units)
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        return MapBoard.Create(map, view with { Own = view.Own with { Units = [] }, OtherUnits = [.. units] }, Me);
    }

    /// <summary>Makes a unit of the viewer.</summary>
    /// <remarks>
    /// <para>Purpose: Only a view's own units name their carrier.</para>
    /// <para>When to use: By the tests with cargo.</para>
    /// <para>Expected outcome: An own unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The ID.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="carrier">The carrier, or null.</param>
    private static OwnUnit Own(UnitId id, HexCell cell, UnitId? carrier = null) => new(id, cell, id.Ordinal, 0, false, carrier);

    /// <summary>Builds the viewer's board from its own units.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test say which units are aboard before and after the turn.</para>
    /// <para>When to use: By the tests with cargo.</para>
    /// <para>Expected outcome: A board with no fog and no other side's unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units.</param>
    private MapBoard OwnBoard(params OwnUnit[] units)
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        return MapBoard.Create(map, view with { Own = view.Own with { Units = [.. units] }, OtherUnits = [] }, Me);
    }

    /// <summary>Finds a unit's drawing at a time.</summary>
    /// <remarks>
    /// <para>Purpose: Looks in the piles and the movers of a moment.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The unit to draw, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="script">The script.</param>
    /// <param name="time">The time.</param>
    /// <param name="id">The unit.</param>
    private static PlaybackUnit? Find(PlaybackScript script, double time, UnitId id)
    {
        PlaybackMoment moment = script.At(time);
        BoardUnit? resting = moment.Piles.SelectMany(pile => pile.Units).FirstOrDefault(unit => unit.Id == id);
        return resting is not null ? new PlaybackUnit(resting, [resting.Cell], 0, 1) : moment.Movers.FirstOrDefault(unit => unit.Unit.Id == id);
    }

    /// <summary>A turn with sight lines and nothing else still plays.</summary>
    /// <remarks>
    /// <para>Purpose: An observer's turn whose only content is the lines must not be skipped.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The script has content, and a playback with nothing has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnWithOnlySightLinesStillPlays()
    {
        UnitId unit = Id(Enemy, UnitType.Infantry, 1);
        MapBoard board = Board(Seen(unit, Enemy, A));
        var beams = ImmutableArray.Create(new AgentWars.Core.Recordings.SightBeam(new SeatId(2), B, A, true));

        Assert.True(PlaybackScript.Create(board, board, new TurnPlayback(1), new PlaybackExtras(beams, [])).HasContent);
        Assert.False(PlaybackScript.Create(board, board, new TurnPlayback(1)).HasContent);
    }

    /// <summary>A moving unit stands on its start, glides in the movement stage and stands on its end.</summary>
    /// <remarks>
    /// <para>Purpose: Until the movement stage, every unit that moves is drawn on its start hex.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At the start of the playback in A, halfway along the path, and at the end in C.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchGlidesInTheMovementStage()
    {
        UnitId unit = Id(Enemy, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1)
        {
            Launches = [new PlaybackLaunch(Enemy, null, B)],
            Moves = [new PlaybackMove(unit, Enemy, A, C, [A, B, C])],
        };
        var script = PlaybackScript.Create(Board(Seen(unit, Enemy, A)), Board(Seen(unit, Enemy, C)), playback);
        Assert.Equal(3000, script.TotalMs);
        Assert.Equal(A, Find(script, 0, unit)!.Unit.Cell);
        Assert.Equal(A, Find(script, 1499, unit)!.Unit.Cell);
        PlaybackUnit gliding = Find(script, 1500 + 750, unit)!;
        Assert.Equal(0.5, gliding.Along, 6);
        Assert.Equal([A, B, C], gliding.Path);
        Assert.Equal(C, Find(script, 3000, unit)!.Unit.Cell);
    }

    /// <summary>A move with one unknown end fades at the other and never glides.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing may hint at a direction.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A unit with no known start fades in at its end, and one with no known end fades out at its start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnseenEndFadesInsteadOfGliding()
    {
        UnitId arriving = Id(Enemy, UnitType.Infantry, 1);
        UnitId leaving = Id(Enemy, UnitType.Armor, 2);
        var playback = new TurnPlayback(1)
        {
            Moves = [new PlaybackMove(arriving, Enemy, null, C, []), new PlaybackMove(leaving, Enemy, A, null, [])],
        };
        var script = PlaybackScript.Create(Board(Seen(leaving, Enemy, A)), Board(Seen(arriving, Enemy, C)), playback);
        Assert.Null(Find(script, 0, arriving));
        PlaybackUnit fadingIn = Find(script, 750, arriving)!;
        Assert.Equal((C, 0.5), (fadingIn.Unit.Cell, fadingIn.Opacity));
        Assert.Single(fadingIn.Path);
        PlaybackUnit fadingOut = Find(script, 750, leaving)!;
        Assert.Equal((A, 0.5), (fadingOut.Unit.Cell, fadingOut.Opacity));
        Assert.Null(Find(script, 1500, leaving));
        Assert.Equal(C, Find(script, 1500, arriving)!.Unit.Cell);
    }

    /// <summary>A strike shows the combat mark on its target, and an air drop does not.</summary>
    /// <remarks>
    /// <para>Purpose: The reference marks the hexes of strikes and missiles only.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A mark on the strike's target and none on the drop's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAStrikeMarksItsTarget()
    {
        UnitId bomber = Id(Mine, UnitType.Air, 1);
        UnitId carrier = Id(Mine, UnitType.Air, 2);
        UnitId rider = Id(Mine, UnitType.Infantry, 3);
        UnitId victim = Id(Enemy, UnitType.Infantry, 4);
        var playback = new TurnPlayback(1)
        {
            Flights = [new PlaybackFlight(bomber, Mine, A, B, true, []), new PlaybackFlight(carrier, Mine, A, C, true, [rider]) { Aboard = [rider] }],
            Losses = [new PlaybackLoss(PlaybackStage.Air, victim, Enemy, B)],
        };
        MapBoard board = Board(Seen(bomber, Mine, A), Seen(carrier, Mine, A));
        var script = PlaybackScript.Create(board, board, playback);
        PlaybackMark[] marks = [.. Enumerable.Range(0, (int)script.TotalMs / 100).SelectMany(step => script.At(step * 100).Marks).Where(mark => mark.Kind == PlaybackMarkKind.Combat).Distinct()];
        Assert.Equal([new PlaybackMark(B, PlaybackMarkKind.Combat)], marks);
    }

    /// <summary>A lost unit stands until its stage's casualty time ends.</summary>
    /// <remarks>
    /// <para>Purpose: A unit lost in ranged fire stays drawn through the casualty stage and is not drawn again.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Present just before the end of the ranged casualty stage and gone at its end. A loss row for a unit on neither board is skipped and still marks its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostUnitStandsUntilItsCasualtyTimeEnds()
    {
        UnitId lost = Id(Enemy, UnitType.Infantry, 1);
        UnitId ghost = Id(Enemy, UnitType.Armor, 7);
        var playback = new TurnPlayback(1)
        {
            Shots = [new PlaybackShot(Mine, A, B, false)],
            Losses = [new PlaybackLoss(PlaybackStage.Ranged, lost, Enemy, B), new PlaybackLoss(PlaybackStage.Ranged, ghost, Enemy, C)],
        };
        var script = PlaybackScript.Create(Board(Seen(lost, Enemy, B)), Board(), playback);
        Assert.Equal(B, Find(script, 2999, lost)!.Unit.Cell);
        Assert.Null(Find(script, 3000, lost));
        Assert.Null(Find(script, 2000, ghost));
        PlaybackMoment during = script.At(2000);
        Assert.Contains(new PlaybackMark(C, PlaybackMarkKind.Loss), during.Marks);
        Assert.Contains(new PlaybackMark(B, PlaybackMarkKind.Combat), script.At(500).Marks);
        Assert.DoesNotContain(new PlaybackMark(C, PlaybackMarkKind.Loss), script.At(500).Marks);
    }

    /// <summary>A shot or flight with no known origin draws no line.</summary>
    /// <remarks>
    /// <para>Purpose: Only the target hex is marked, so nothing hints at the shooter.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A shot with an origin has a line and one without has only a mark. The same holds for a launch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownOriginDrawsNoLine()
    {
        var playback = new TurnPlayback(1)
        {
            Launches = [new PlaybackLaunch(Enemy, null, C)],
            Shots = [new PlaybackShot(null, null, B, false), new PlaybackShot(Mine, A, B, true)],
        };
        var script = PlaybackScript.Create(Board(), Board(), playback);
        PlaybackMoment missiles = script.At(100);
        Assert.Empty(missiles.Lines);
        Assert.Contains(new PlaybackMark(C, PlaybackMarkKind.Combat), missiles.Marks);
        PlaybackLine line = Assert.Single(script.At(1600).Lines);
        Assert.Equal((PlaybackLineKind.Shot, A, B, true), (line.Kind, line.From, line.To, line.Dashed));
    }

    /// <summary>An air unit is drawn by its flight and goes home when it lives.</summary>
    /// <remarks>
    /// <para>Purpose: A unit on a flight is drawn by the flight until it is home, and infantry that lands stands on the target from the end of the air stage.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The plane flies from A to B, waits over B, returns to A. Its passenger is gone while it flies and stands in B afterwards.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFlightCarriesItsUnitOutAndHome()
    {
        UnitId plane = Id(Mine, UnitType.Air, 1);
        UnitId rider = Id(Mine, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1)
        {
            Flights = [new PlaybackFlight(plane, Mine, A, B, true, [rider])],
        };
        MapBoard before = Board(Seen(plane, Mine, A), Seen(rider, Mine, A));
        var script = PlaybackScript.Create(before, Board(Seen(plane, Mine, A), Seen(rider, Mine, B)), playback);
        Assert.Equal(3000, script.TotalMs);
        Assert.Equal(0.5, Find(script, 750, plane)!.Along, 6);
        Assert.Equal(B, Find(script, 1500, plane)!.Unit.Cell);
        PlaybackUnit home = Find(script, 2250, plane)!;
        Assert.Equal([B, A], home.Path);
        Assert.Equal(0.5, home.Along, 6);
        Assert.Null(Find(script, 1000, rider));
        Assert.Equal(B, Find(script, 3000, rider)!.Unit.Cell);
        Assert.Equal(A, Find(script, 3000, plane)!.Unit.Cell);
        Assert.Equal(PlaybackLineKind.Outbound, Assert.Single(script.At(500).Lines).Kind);
        Assert.Equal(PlaybackLineKind.Return, Assert.Single(script.At(2000).Lines).Kind);
        Assert.True(Find(script, 750, plane)!.Flies);
        Assert.True(Find(script, 2250, plane)!.Flies);
        Assert.False(Find(script, 3000, plane)!.Flies);
    }

    /// <summary>Infantry lost with its carrier is not drawn landing.</summary>
    /// <remarks>
    /// <para>Purpose: A shot-down air unit lands nobody.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The passenger never shows on the target, and the plane stands until its casualty time ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostCarrierLandsNobody()
    {
        UnitId plane = Id(Mine, UnitType.Air, 1);
        UnitId rider = Id(Mine, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1)
        {
            Flights = [new PlaybackFlight(plane, Mine, A, B, false, [rider])],
            AirDice = [new DieRoll { Kind = DieRollKind.AntiAir, Owner = Enemy, Unit = UnitType.Infantry, Defense = null, Threshold = 3, Face = 2, Cell = B }],
            Losses = [new PlaybackLoss(PlaybackStage.Air, plane, Mine, B), new PlaybackLoss(PlaybackStage.Air, rider, Mine, B)],
        };
        var script = PlaybackScript.Create(Board(Seen(plane, Mine, A), Seen(rider, Mine, A)), Board(), playback);
        Assert.Equal(B, Find(script, 3000 - 1, plane)!.Unit.Cell);
        Assert.Null(Find(script, 4500, plane));
        Assert.All([0d, 1500, 3000, 4000, 4500], time => Assert.True(Find(script, time, rider) is null || time == 0));
    }

    /// <summary>Cargo has no coin of its own while its carrier travels, also cargo that boarded this turn or is lost with it later.</summary>
    /// <remarks>
    /// <para>Purpose: The board before shows a unit that boards this turn as ashore, and a board after a loss does not show it at all, so only the move row can tell.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The ship glides alone. Its cargo is in its hex before and after, and is aboard afterwards.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isLost">Whether the ship and its cargo are lost in melee afterwards.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CargoTravelsInsideItsCarrier(bool isLost)
    {
        UnitId ship = Id(Mine, UnitType.Naval, 1);
        UnitId boarder = Id(Mine, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1)
        {
            Moves = [new PlaybackMove(ship, Mine, A, B, []), new PlaybackMove(boarder, Mine, A, B, []) { Carrier = ship }],
            Losses = isLost ? [new PlaybackLoss(PlaybackStage.Melee, ship, Mine, B), new PlaybackLoss(PlaybackStage.Melee, boarder, Mine, B)] : [],
        };
        MapBoard after = isLost ? Board() : OwnBoard(Own(ship, B), Own(boarder, B, ship));
        var script = PlaybackScript.Create(OwnBoard(Own(ship, A), Own(boarder, A)), after, playback);
        // A melee loss also plays in the ranged casualty stage, so movement starts 1,500 ms later.
        double shift = isLost ? 1500 : 0;
        Assert.Equal(A, Find(script, 0, boarder)!.Unit.Cell);
        Assert.Equal(ship, Assert.Single(script.At(shift + 750).Movers).Unit.Id);
        Assert.Null(Find(script, shift + 750, boarder));
        BoardUnit arrived = Find(script, shift + 1500, boarder)!.Unit;
        Assert.Equal((B, ship), (arrived.Cell, arrived.Carrier));
    }

    /// <summary>A unit that goes ashore by its move travels by itself, although the board before shows it aboard.</summary>
    /// <remarks>
    /// <para>Purpose: A move takes the unit of an AI seat off its carrier.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The unit glides from the ship's hex to the shore while the ship stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitThatGoesAshoreTravelsByItself()
    {
        UnitId ship = Id(Mine, UnitType.Naval, 1);
        UnitId lander = Id(Mine, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1) { Moves = [new PlaybackMove(lander, Mine, A, B, [])] };
        var script = PlaybackScript.Create(OwnBoard(Own(ship, A), Own(lander, A, ship)), OwnBoard(Own(ship, A), Own(lander, B)), playback);
        PlaybackUnit gliding = Find(script, 750, lander)!;
        Assert.Equal(0.5, gliding.Along, 6);
        Assert.Null(gliding.Unit.Carrier);
        Assert.Equal(A, Find(script, 750, ship)!.Unit.Cell);
        Assert.Null(Find(script, 1500, lander)!.Unit.Carrier);
    }

    /// <summary>A passenger is away while its carrier strikes, also when it boarded this turn.</summary>
    /// <remarks>
    /// <para>Purpose: Without it the infantry would stand alone at the airport while its air unit is over the target.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The passenger is at the airport before the flight and after it, and is not drawn during it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APassengerIsAwayWhileItsCarrierFlies()
    {
        UnitId plane = Id(Mine, UnitType.Air, 1);
        UnitId boarder = Id(Mine, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1) { Flights = [new PlaybackFlight(plane, Mine, A, B, true, []) { Aboard = [boarder] }] };
        var script = PlaybackScript.Create(OwnBoard(Own(plane, A), Own(boarder, A)), OwnBoard(Own(plane, A), Own(boarder, A, plane)), playback);
        Assert.Equal(A, Find(script, 0, boarder)!.Unit.Cell);
        Assert.Null(Find(script, 1500, boarder));
        Assert.Equal((A, plane), (Find(script, 3000, boarder)!.Unit.Cell, Find(script, 3000, boarder)!.Unit.Carrier));
    }

    /// <summary>Infantry that is dropped and then moves on lands first.</summary>
    /// <remarks>
    /// <para>Purpose: A unit with a march can board an air unit, be dropped and follow its march in one turn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The unit stands on the drop's target after the air stage, glides from there, and ends on its destination.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DroppedInfantryCanMoveOn()
    {
        UnitId plane = Id(Mine, UnitType.Air, 1);
        UnitId rider = Id(Mine, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1)
        {
            Flights = [new PlaybackFlight(plane, Mine, A, B, true, [rider]) { Aboard = [rider] }],
            Moves = [new PlaybackMove(rider, Mine, B, C, [])],
        };
        var script = PlaybackScript.Create(OwnBoard(Own(plane, A), Own(rider, A, plane)), OwnBoard(Own(plane, A), Own(rider, C)), playback);
        Assert.Equal(B, Find(script, 3000, rider)!.Unit.Cell);
        PlaybackUnit gliding = Find(script, 3750, rider)!;
        Assert.Equal([B, C], gliding.Path);
        Assert.Equal(C, Find(script, 4500, rider)!.Unit.Cell);
    }

    /// <summary>Another side's unit whose move starts in a hidden hex stays where it was last seen until movement.</summary>
    /// <remarks>
    /// <para>Purpose: Infantry that was dropped out of sight and marched back into sight has a move with no known start, although the board before shows it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The unit stands on its old hex, then fades in at its end without gliding.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMoveFromAHiddenHexKeepsTheUnitWhereItWasSeen()
    {
        UnitId dropped = Id(Enemy, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1)
        {
            Launches = [new PlaybackLaunch(Enemy, null, B)],
            Moves = [new PlaybackMove(dropped, Enemy, null, C, [])],
        };
        var script = PlaybackScript.Create(Board(Seen(dropped, Enemy, A)), Board(Seen(dropped, Enemy, C)), playback);
        Assert.Equal(A, Find(script, 1000, dropped)!.Unit.Cell);
        PlaybackUnit fading = Find(script, 2250, dropped)!;
        Assert.Equal((C, 0.5), (fading.Unit.Cell, fading.Opacity));
        Assert.Single(fading.Path);
    }

    /// <summary>New own units appear and missing own units go after the last stage.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that was built or deserted, and a unit that changed owner, switch after the last stage. Another side's unit that came into or went out of sight switches when movement ends.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each switch happens at its own time, and a changed owner keeps its old color until the end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnitsSwitchAtTheRightMoment()
    {
        UnitId built = Id(Mine, UnitType.Infantry, 1);
        UnitId deserter = Id(Mine, UnitType.Infantry, 2);
        UnitId seenLater = Id(Enemy, UnitType.Infantry, 1);
        UnitId lostSight = Id(Enemy, UnitType.Infantry, 2);
        UnitId turned = Id(Enemy, UnitType.Armor, 1);
        UnitId mover = Id(Enemy, UnitType.Naval, 1);
        var playback = new TurnPlayback(1) { Moves = [new PlaybackMove(mover, Enemy, A, B, [])] };
        MapBoard before = Board(Seen(deserter, Mine, A), Seen(lostSight, Enemy, B), Seen(turned, Enemy, C), Seen(mover, Enemy, A));
        MapBoard after = Board(Seen(built, Mine, A), Seen(seenLater, Enemy, B), Seen(turned, Mine, C), Seen(mover, Enemy, B));
        var script = PlaybackScript.Create(before, after, playback);
        Assert.Equal(1500, script.TotalMs);
        Assert.Null(Find(script, 1499, built));
        Assert.NotNull(Find(script, 1500, built));
        Assert.NotNull(Find(script, 1499, deserter));
        Assert.Null(Find(script, 1500, deserter));
        Assert.Null(Find(script, 100, seenLater));
        Assert.NotNull(Find(script, 1500, seenLater));
        Assert.Equal(Enemy, Find(script, 1499, turned)!.Unit.Owner);
        Assert.Equal(Mine, Find(script, 1500, turned)!.Unit.Owner);
        Assert.NotNull(Find(script, 1499, lostSight));
        Assert.Null(Find(script, 1500, lostSight));
    }

    /// <summary>An observer's new units appear after the last stage.</summary>
    /// <remarks>
    /// <para>Purpose: With no viewer, a unit that is new cannot have come into sight, so it was built or hired.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Another side's new unit appears at the end, not when movement ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutAViewerNewUnitsAppearLast()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai), 1);
        UnitId built = Id(Enemy, UnitType.Infantry, 1);
        UnitId mover = Id(Enemy, UnitType.Armor, 1);
        MapBoard before = MapBoard.Create(map, view with { Own = view.Own with { Units = [] }, OtherUnits = [Seen(mover, Enemy, A)] }, null);
        MapBoard after = MapBoard.Create(map, view with { Own = view.Own with { Units = [] }, OtherUnits = [Seen(mover, Enemy, B), Seen(built, Enemy, C)] }, null);
        var playback = new TurnPlayback(1) { Moves = [new PlaybackMove(mover, Enemy, A, B, [])] };
        var script = PlaybackScript.Create(before, after, playback);
        Assert.Null(Find(script, 1499, built));
        Assert.NotNull(Find(script, 1500, built));
    }

    /// <summary>Dice chips fade in with their phase and can outlast the stages.</summary>
    /// <remarks>
    /// <para>Purpose: The playback lasts until the last chip has faded, which the stages alone do not cover.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Ranged dice show at their combat time and the total covers twice the beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChipsOutlastTheStages()
    {
        var die = new DieRoll { Kind = DieRollKind.Ranged, Owner = Mine, Unit = UnitType.Armor, Defense = null, Threshold = 3, Face = 2, Cell = B };
        var playback = new TurnPlayback(1) { RangedDice = [die], Shots = [new PlaybackShot(Mine, A, B, false)] };
        var script = PlaybackScript.Create(Board(), Board(), playback);
        Assert.Equal(3000, script.TotalMs);
        Assert.Empty(script.At(0).Chips);
        Assert.Equal(1, script.At(1500).Chips.Single().Opacity);
        Assert.Contains(new PlaybackMark(B, PlaybackMarkKind.Combat), script.At(0).Marks);
        Assert.True(script.At(3000).IsFinished);
    }

    /// <summary>A playback with no rows has no content, and strange rows never throw.</summary>
    /// <remarks>
    /// <para>Purpose: A playback never starts when it has nothing to show, and a row that names a unit or hex that neither board holds is skipped.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No content for an empty playback, and no exception for rows about unknown units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EmptyAndUnknownRowsAreHarmless()
    {
        Assert.False(PlaybackScript.Create(Board(), Board(), new TurnPlayback(1)).HasContent);
        UnitId stranger = Id(Enemy, UnitType.Infantry, 9);
        var playback = new TurnPlayback(1)
        {
            Moves = [new PlaybackMove(stranger, Enemy, A, B, [A, B])],
            Flights = [new PlaybackFlight(stranger, Enemy, A, B, true, [stranger])],
            Losses = [new PlaybackLoss(PlaybackStage.Melee, stranger, Enemy, B)],
        };
        var script = PlaybackScript.Create(Board(), Board(), playback);
        Assert.True(script.HasContent);
        Assert.Empty(script.At(1000).Movers);
        Assert.Empty(script.At(script.TotalMs).Piles);
    }

    /// <summary>The boards of a script must be for the same viewer.</summary>
    /// <remarks>
    /// <para>Purpose: A playback of one seat cannot be laid over the board of another.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An argument exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BoardsOfTwoViewersAreRefused()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Ai, SeatKind.Ai), 1);
        MapBoard all = MapBoard.Create(map, view, null);
        Assert.Throws<ArgumentException>(() => PlaybackScript.Create(Board(), all, new TurnPlayback(1)));
    }
}
