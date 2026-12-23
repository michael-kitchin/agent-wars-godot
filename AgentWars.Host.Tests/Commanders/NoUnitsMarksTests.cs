using AgentWars.Core.Battles;
using AgentWars.Core.Consultations;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;
using AgentWars.Host.Commanders;
using AgentWars.Host.Sessions.Battles;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Checks that a seat with nothing left in its battle is marked on the status board.</summary>
/// <remarks>
/// <para>Purpose: The commander's tab says "No units left in this battle." for a party with no unit that can act.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: The flag is set for a seat with no unit, not set for a seat with one, and cleared at the end.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NoUnitsMarksTests
{
    /// <summary>The seat with no unit is marked, the seat with a unit is not, and the end clears the mark.</summary>
    [Fact]
    public void ASeatWithNoUnitIsMarkedUntilTheBattleEnds()
    {
        var board = new CommanderStatusBoard(null, TimeProvider.System);
        var roster = new CommanderRoster(null, null, null, ConsultMode.Events, true, board);
        var marks = new NoUnitsMarks(roster);
        var one = new SeatId(1);
        var two = new SeatId(2);
        HexCell hex = HexGrid.CellAt(new LatLng(20, 20), 4);
        var unit = new SubUnit(new SubUnitId(UnitId.TryParse("a1-a1") ?? throw new InvalidDataException("Bad unit"), 1), Owner.Of(one), UnitType.Infantry, hex);
        Battle battle = new(BattleId.For(hex, 1, 1), hex, 1, new BattleParties(Owner.Of(one), Owner.Of(two), BattleShape.WithHuman), [unit]);

        marks.Note(battle, one);
        marks.Note(battle, two);
        bool[] marked = [.. new[] { one, two }.Select(seat => board.Snapshot().FirstOrDefault(status => status.Seat == seat)?.NoUnitsInBattle == true)];
        marks.ClearAll();

        Assert.Equal([false, true], marked);
        Assert.DoesNotContain(board.Snapshot(), status => status.NoUnitsInBattle);
    }
}
