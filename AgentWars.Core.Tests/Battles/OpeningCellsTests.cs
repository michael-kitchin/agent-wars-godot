using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Start;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Battles;

/// <summary>The walk over the opening cells of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ported one to one from the reference's tests of the same name, with the typed terrain of the port.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OpeningCellsTests
{
    /// <summary>The other side gets a different cell and the same side may reuse one.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning for the opening claims.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOtherSideGetsADifferentCellAndTheSameSideMayReuseOne()
    {
        HexCell[] cells = [.. HexGrid.Disk(BattleWorld.Start().Hex, 1).Take(2)];
        Dictionary<HexCell, Owner> claims = [];
        Owner one = Owner.Of(new SeatId(1));
        Owner two = Owner.Of(new SeatId(2));

        OpeningCell? first = OpeningCells.TakeNext(cells, 0, 6, _ => true, claims, one);
        OpeningCell? other = OpeningCells.TakeNext(cells, 0, 6, _ => true, claims, two);
        OpeningCell? again = OpeningCells.TakeNext(cells, 0, 6, _ => true, claims, one);

        Assert.Equal(cells[0], first?.Cell);
        Assert.Equal(cells[1], other?.Cell);
        Assert.Equal(cells[0], again?.Cell);
    }

    /// <summary>Nothing is taken when the only passable cell is held by the other side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: a cell held by the other side is not given, and the walk ends.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingIsTakenWhenTheOnlyPassableCellIsHeldByTheOtherSide()
    {
        HexCell[] cells = [BattleWorld.Start().Hex];
        Dictionary<HexCell, Owner> claims = new() { [cells[0]] = Owner.Of(new SeatId(2)) };

        OpeningCell? taken = OpeningCells.TakeNext(cells, 0, 3, _ => true, claims, Owner.Of(new SeatId(1)));

        Assert.Null(taken);
    }

    /// <summary>An impassable cell is skipped and an empty list gives nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference test of the same meaning: the walk goes past a cell the unit may not stand on, and an empty list gives nothing.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnImpassableCellIsSkippedAndAnEmptyListGivesNothing()
    {
        HexCell[] cells = [.. HexGrid.Disk(BattleWorld.Start().Hex, 1).Take(2)];
        Owner side = Owner.Of(new SeatId(1));

        OpeningCell? skipped = OpeningCells.TakeNext(cells, 0, 6, cell => cell != cells[0], [], side);
        OpeningCell? empty = OpeningCells.TakeNext([], 0, 6, _ => true, [], side);

        Assert.Equal(cells[1], skipped?.Cell);
        Assert.Null(empty);
    }
}
