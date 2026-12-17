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

/// <summary>Tests the wrecks that a playback gives for lost coins.</summary>
/// <remarks>
/// <para>Purpose: A lost coin plays on as a wreck from the end of its stage's loss time for 0.7 seconds, at the cell where it stood, and never in a finished moment.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class PlaybackWreckTests
{
    /// <summary>A hex where a unit is lost.</summary>
    private static readonly HexCell A = HexCell.Parse("831f25fffffffff");

    /// <summary>The target hex.</summary>
    private static readonly HexCell B = HexCell.Parse("831f24fffffffff");

    /// <summary>The viewer's seat.</summary>
    private static readonly SeatId Me = new(1);

    /// <summary>The viewer.</summary>
    private static readonly Owner Mine = Owner.Of(Me);

    /// <summary>The enemy.</summary>
    private static readonly Owner Enemy = Owner.Of(new SeatId(2));

    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public PlaybackWreckTests(MapFixture maps) => _maps = maps;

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

    /// <summary>Makes a board that shows other sides' units.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer has no unit of its own on it.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The units that the viewer sees.</param>
    private MapBoard Board(params SeenUnit[] units)
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        return MapBoard.Create(map, view with { Own = view.Own with { Units = [] }, OtherUnits = [.. units] }, Me);
    }

    /// <summary>A lost unit's coin has no wreck before its loss time ends and one for 0.7 seconds after.</summary>
    /// <remarks>
    /// <para>Purpose: The pile's count follows the reference, so the wreck starts exactly when the coin leaves the pile.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No wreck at 2,999 ms, a wreck at the unit's cell from 3,000 ms with progress rising to 1, and none from 3,700 ms.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWreckPlaysFromTheEndOfTheLossTime()
    {
        UnitId lost = Id(Enemy, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1)
        {
            Shots = [new PlaybackShot(Mine, A, B, false)],
            Losses = [new PlaybackLoss(PlaybackStage.Ranged, lost, Enemy, B)],
        };
        var script = PlaybackScript.Create(Board(new SeenUnit(lost, Enemy, B, 1)), Board(), playback);
        Assert.Equal(3700.0, script.TotalMs);
        Assert.Empty(script.At(2999).Wrecks);
        PlaybackWreck start = Assert.Single(script.At(3000).Wrecks);
        Assert.Equal(B, start.Cell);
        Assert.Equal(lost, start.Unit.Id);
        Assert.Equal(0.0, start.Progress, 9);
        Assert.Equal(0.5, Assert.Single(script.At(3350).Wrecks).Progress, 9);
        Assert.Empty(script.At(3700).Wrecks);
        Assert.True(script.At(3700).IsFinished);
    }

    /// <summary>A moment that gives the same piles again gives the same empty wrecks.</summary>
    /// <remarks>
    /// <para>Purpose: The unit layer tells that nothing changed by comparing arrays, so an empty wrecks array must not be made again.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal empty arrays, and none in a finished moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoWreckInAFinishedMoment()
    {
        UnitId lost = Id(Enemy, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1)
        {
            Shots = [new PlaybackShot(Mine, A, B, false)],
            Losses = [new PlaybackLoss(PlaybackStage.Ranged, lost, Enemy, B)],
        };
        var script = PlaybackScript.Create(Board(new SeenUnit(lost, Enemy, B, 1)), Board(), playback);
        Assert.True(script.At(script.TotalMs).IsFinished);
        Assert.Empty(script.At(script.TotalMs).Wrecks);
        Assert.Single(script.At(script.TotalMs - 1).Wrecks);
        Assert.Equal(script.At(100).Wrecks, script.At(200).Wrecks);
    }

    /// <summary>An air unit lost over its target wrecks at the target, and cargo lost with it has no wreck.</summary>
    /// <remarks>
    /// <para>Purpose: The plane stands over the target until its casualty time ends, and a passenger is not drawn while its carrier flies.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One wreck at B after the air stage's loss time, for the plane only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAirUnitLostOverItsTargetWrecksThere()
    {
        UnitId plane = Id(Mine, UnitType.Air, 1);
        UnitId rider = Id(Mine, UnitType.Infantry, 1);
        var playback = new TurnPlayback(1)
        {
            Flights = [new PlaybackFlight(plane, Mine, A, B, false, [rider]) { Aboard = [rider] }],
            AirDice = [new DieRoll { Kind = DieRollKind.AntiAir, Owner = Enemy, Unit = UnitType.Infantry, Defense = null, Threshold = 3, Face = 2, Cell = B }],
            Losses = [new PlaybackLoss(PlaybackStage.Air, plane, Mine, B), new PlaybackLoss(PlaybackStage.Air, rider, Mine, B)],
        };
        var script = PlaybackScript.Create(Board(new SeenUnit(plane, Mine, A, 1), new SeenUnit(rider, Mine, A, 2)), Board(), playback);
        double lossEnd = Enumerable.Range(0, (int)script.TotalMs).First(time => script.At(time).Wrecks.Length > 0);
        PlaybackWreck wreck = Assert.Single(script.At(lossEnd + 1).Wrecks);
        Assert.Equal(plane, wreck.Unit.Id);
        Assert.Equal(B, wreck.Cell);
    }
}
