using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests how a beat's playback becomes a turn's playback.</summary>
/// <remarks>
/// <para>Purpose: One case for each fact of the beat, and a script that plays what the mapping gives.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BeatScriptTests
{
    private static readonly HashSet<SeatId> NoAi = [];

    private static readonly SubUnitId Foot = BattleSamples.Sub(1, UnitType.Infantry, 1, 1);

    private static readonly SubUnitId Foe = BattleSamples.Sub(2, UnitType.Infantry, 1, 1);

    private static readonly SubUnitId Jet = BattleSamples.Sub(1, UnitType.Air, 1, 1);

    private static BattleUnitBoard BoardOf(params BattleUnitView[] rows) => BattleUnitBoard.Create(BattleSamples.View(1, rows), null, NoAi);

    private static HexCell Cell(int index) => BattleSamples.Cells[index];

    /// <summary>Lead and opposing marches become moves with the whole path.</summary>
    [Fact]
    public void MarchesBecomeMovesWithTheWholePath()
    {
        BattleUnitBoard board = BoardOf(BattleSamples.Row(Foot, Cell(0)), BattleSamples.Row(Foe, Cell(3)));
        var playback = new BeatPlayback
        {
            LeadMoves = [new PlaybackMarch(Foot, Cell(0), Cell(2), [Cell(0), Cell(1), Cell(2)])],
            OpposingMoves = [new PlaybackMarch(Foe, Cell(3), Cell(4), null)],
        };

        TurnPlayback turn = BeatScript.ToTurn(playback, 4, board);

        Assert.Equal(4, turn.TurnNumber);
        Assert.Equal(2, turn.Moves.Length);
        Assert.Equal([Cell(0), Cell(1), Cell(2)], turn.Moves[0].Path);
        Assert.Equal([Cell(3), Cell(4)], turn.Moves[1].Path);
        Assert.Equal(TacticalLossIds.Encode(Foot), turn.Moves[0].Unit);
    }

    /// <summary>A strike and a drop become flights, each returning only when it does, and dropped infantry lands.</summary>
    [Fact]
    public void StrikesAndDropsBecomeFlights()
    {
        SubUnitId rider = BattleSamples.Sub(1, UnitType.Infantry, 2, 1);
        BattleUnitBoard board = BoardOf(BattleSamples.Row(Jet, Cell(0)), BattleSamples.Row(rider, Cell(0), Jet.ToString()));
        var playback = new BeatPlayback
        {
            StrikeMoves = [new AirStrikeMove(Jet, BattleSamples.Lead, UnitType.Air, Cell(0), Cell(2), true)],
            DropMoves = [new AirDropMove(BattleSamples.Sub(1, UnitType.Air, 5, 1), BattleSamples.Lead, Cell(0), Cell(3), false, [rider])],
        };

        TurnPlayback turn = BeatScript.ToTurn(playback, 2, board);

        Assert.Equal(2, turn.Flights.Length);
        Assert.True(turn.Flights[0].Returns);
        Assert.Equal([TacticalLossIds.Encode(rider)], turn.Flights[0].Aboard);
        Assert.False(turn.Flights[1].Returns);
        Assert.Equal([TacticalLossIds.Encode(rider)], turn.Flights[1].Landed);
    }

    /// <summary>Shot lines become shots, and an air strike line is from the air.</summary>
    [Fact]
    public void ShotLinesBecomeShots()
    {
        var playback = new BeatPlayback { ShotLines = [new ShotLine(Cell(0), Cell(1), ShotLineStyle.Ranged), new ShotLine(Cell(2), Cell(3), ShotLineStyle.AirStrike)] };

        TurnPlayback turn = BeatScript.ToTurn(playback, 1, BoardOf());

        Assert.Equal([false, true], turn.Shots.Select(shot => shot.FromAir));
        Assert.All(turn.Shots, shot => Assert.Null(shot.Owner));
    }

    /// <summary>An air unit that is shot down on its flight is lost on the hex it flew to, with what it carried.</summary>
    /// <remarks>
    /// <para>Purpose: The result names the base as the hex of both, and the loss mark would play there.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The target for the carrier and its passenger, listed or not. A unit lost on its base by ranged fire keeps its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitShotDownOnAFlightIsLostAtTheTarget()
    {
        SubUnitId rider = BattleSamples.Sub(1, UnitType.Infantry, 2, 1);
        SubUnitId unlisted = BattleSamples.Sub(1, UnitType.Infantry, 3, 1);
        BattleUnitBoard board = BoardOf(BattleSamples.Row(Jet, Cell(0)), BattleSamples.Row(rider, Cell(0), Jet.ToString()), BattleSamples.Row(unlisted, Cell(0), Jet.ToString()), BattleSamples.Row(Foot, Cell(0)));
        var playback = new BeatPlayback
        {
            DropMoves = [new AirDropMove(Jet, BattleSamples.Lead, Cell(0), Cell(3), false, [rider])],
            AirRemoved = [BattleSamples.Unit(Jet, Cell(0)), BattleSamples.Unit(rider, Cell(0))],
            RangedRemoved = [BattleSamples.Unit(Foot, Cell(0))],
        };

        TurnPlayback turn = BeatScript.ToTurn(playback, 1, board);

        Dictionary<UnitId, HexCell> cells = turn.Losses.ToDictionary(loss => loss.Unit, loss => loss.Cell);
        Assert.Equal(Cell(3), cells[TacticalLossIds.Encode(Jet)]);
        Assert.Equal(Cell(3), cells[TacticalLossIds.Encode(rider)]);
        Assert.Equal(Cell(3), cells[TacticalLossIds.Encode(unlisted)]);
        Assert.Equal(Cell(0), cells[TacticalLossIds.Encode(Foot)]);
    }

    /// <summary>Removed sub-units become losses at the stage of their list, with their cargo, and the dice are kept.</summary>
    [Fact]
    public void RemovedSubUnitsBecomeLossesByStage()
    {
        SubUnitId ship = BattleSamples.Sub(2, UnitType.Naval, 1, 1);
        SubUnitId rider = BattleSamples.Sub(2, UnitType.Infantry, 3, 1);
        BattleUnitBoard board = BoardOf(BattleSamples.Row(Foot, Cell(0)), BattleSamples.Row(Foe, Cell(1)), BattleSamples.Row(ship, Cell(2)), BattleSamples.Row(rider, Cell(2), ship.ToString()));
        var playback = new BeatPlayback
        {
            AirRemoved = [BattleSamples.Unit(Foot, Cell(0))],
            RangedRemoved = [BattleSamples.Unit(ship, Cell(2))],
            MeleeRemoved = [BattleSamples.Unit(Foe, Cell(1))],
            AirDice = [BattleSamples.Die(Cell(0))],
            RangedDice = [BattleSamples.Die(Cell(1)), BattleSamples.Die(Cell(2))],
            MeleeDice = [BattleSamples.Die(Cell(3))],
        };

        TurnPlayback turn = BeatScript.ToTurn(playback, 1, board);

        Assert.Equal([PlaybackStage.Air, PlaybackStage.Ranged, PlaybackStage.Melee, PlaybackStage.Ranged], turn.Losses.Select(loss => loss.Stage));
        Assert.Equal(TacticalLossIds.Encode(rider), turn.Losses[3].Unit);
        Assert.Equal((1, 2, 1), (turn.AirDice.Length, turn.RangedDice.Length, turn.MeleeDice.Length));
    }

    /// <summary>Cargo that the march does not list rides with its carrier.</summary>
    [Fact]
    public void CargoMovesWithItsCarrier()
    {
        SubUnitId ship = BattleSamples.Sub(1, UnitType.Naval, 1, 1);
        SubUnitId rider = BattleSamples.Sub(1, UnitType.Infantry, 3, 1);
        BattleUnitBoard board = BoardOf(BattleSamples.Row(ship, Cell(0)), BattleSamples.Row(rider, Cell(0), ship.ToString()));
        var playback = new BeatPlayback { LeadMoves = [new PlaybackMarch(ship, Cell(0), Cell(2), [Cell(0), Cell(1), Cell(2)])] };

        TurnPlayback turn = BeatScript.ToTurn(playback, 1, board);

        PlaybackMove ridden = turn.Moves.Single(move => move.Unit == TacticalLossIds.Encode(rider));
        Assert.Equal(TacticalLossIds.Encode(ship), ridden.Carrier);
        Assert.Equal(Cell(2), ridden.To);
    }

    /// <summary>A unit lost before it could march plays no move, and one lost where it arrived does.</summary>
    [Fact]
    public void AMoveOfALostUnitPlaysOnlyWhenItWasLostWhereItArrived()
    {
        SubUnitId other = BattleSamples.Sub(2, UnitType.Infantry, 2, 1);
        BattleUnitBoard board = BoardOf(BattleSamples.Row(Foe, Cell(3)), BattleSamples.Row(other, Cell(3)));
        var playback = new BeatPlayback
        {
            OpposingMoves = [new PlaybackMarch(Foe, Cell(3), Cell(4), null), new PlaybackMarch(other, Cell(3), Cell(5), null)],
            RangedRemoved = [BattleSamples.Unit(Foe, Cell(3))],
            MeleeRemoved = [BattleSamples.Unit(other, Cell(5))],
        };

        TurnPlayback turn = BeatScript.ToTurn(playback, 1, board);

        Assert.Equal([TacticalLossIds.Encode(other)], turn.Moves.Select(move => move.Unit));
    }

    /// <summary>An empty beat has no content, and the script of it ends at once.</summary>
    [Fact]
    public void AnEmptyBeatHasNoContent()
    {
        BattleUnitBoard board = BoardOf(BattleSamples.Row(Foot, Cell(0)));

        TurnPlayback turn = BeatScript.ToTurn(new BeatPlayback(), 1, board);

        Assert.Empty(turn.Moves);
        Assert.Empty(turn.Flights);
        Assert.Empty(turn.Shots);
        Assert.Empty(turn.Losses);
        Assert.Empty(BeatScript.ExtrasOf(new BeatPlayback()).LostHexes);
    }

    /// <summary>The extra marks name melee cells that no die names.</summary>
    [Fact]
    public void ExtraMarksNameMeleeCellsWithNoDie()
    {
        var playback = new BeatPlayback { MeleeCombatCells = [Cell(0), Cell(1)], MeleeDice = [BattleSamples.Die(Cell(1))], RangedCombatCells = [Cell(2)] };

        Assert.Equal([Cell(0)], BeatScript.ExtrasOf(playback).LostHexes);
    }

    /// <summary>A script of a marching beat plays from the first board to the second.</summary>
    [Fact]
    public void AScriptPlaysAMarchFromTheFirstBoardToTheSecond()
    {
        BattleUnitBoard before = BoardOf(BattleSamples.Row(Foot, Cell(0)));
        BattleUnitBoard after = BoardOf(BattleSamples.Row(Foot, Cell(2)));
        var playback = new BeatPlayback { LeadMoves = [new PlaybackMarch(Foot, Cell(0), Cell(2), [Cell(0), Cell(1), Cell(2)])] };

        PlaybackScript script = PlaybackScript.Create(before, after, BeatScript.ToTurn(playback, 1, before), BeatScript.ExtrasOf(playback));

        Assert.True(script.TotalMs > 0);
        Assert.NotEmpty(script.At(script.TotalMs / 2).Movers.Concat<object>(script.At(script.TotalMs / 2).Piles));
        Assert.Equal(Cell(2), script.At(script.TotalMs).Piles.Single().Cell);
    }
}
