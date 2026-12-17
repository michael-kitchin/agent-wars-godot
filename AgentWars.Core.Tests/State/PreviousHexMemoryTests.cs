using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;

namespace AgentWars.Core.Tests.State;

/// <summary>The memory of the hex each unit stood in before its latest move.</summary>
/// <remarks>
/// <para>Purpose: Checks the reference's <c>rememberStrategicHexBeforeMove</c> rule as the port applies it to whole stages.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PreviousHexMemoryTests
{
    /// <summary>Record writes the hex a unit left.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that a unit whose hex changed gets an entry with the hex it left, and a unit that stayed gets none.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RecordWritesTheHexAUnitLeft()
    {
        MatchState before = BattleWorld.Start().State;
        MatchUnit mover = before.Units[0];
        MatchUnit still = before.Units[1];
        HexCell elsewhere = before.Units.First(unit => unit.Cell != mover.Cell).Cell;
        MatchState after = before with { Units = [.. before.Units.Select(unit => unit.Id == mover.Id ? unit with { Cell = elsewhere } : unit)] };

        MatchState recorded = PreviousHexMemory.Record(before, after);

        Assert.Equal(mover.Cell, recorded.PreviousHexes[mover.Id]);
        Assert.False(recorded.PreviousHexes.ContainsKey(still.Id));
    }

    /// <summary>Record keeps an entry until the unit moves again.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that an entry stays while the unit stands, and is replaced by the next move.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RecordKeepsAnEntryUntilTheUnitMovesAgain()
    {
        MatchState start = BattleWorld.Start().State;
        MatchUnit mover = start.Units[0];
        HexCell second = start.Units.First(unit => unit.Cell != mover.Cell).Cell;
        HexCell third = start.Units.First(unit => unit.Cell != mover.Cell && unit.Cell != second).Cell;
        MatchState once = PreviousHexMemory.Record(start, start with { Units = [.. start.Units.Select(unit => unit.Id == mover.Id ? unit with { Cell = second } : unit)] });

        MatchState idle = PreviousHexMemory.Record(once, once);
        MatchState twice = PreviousHexMemory.Record(once, once with { Units = [.. once.Units.Select(unit => unit.Id == mover.Id ? unit with { Cell = third } : unit)] });

        Assert.Equal(mover.Cell, idle.PreviousHexes[mover.Id]);
        Assert.Equal(second, twice.PreviousHexes[mover.Id]);
    }

    /// <summary>Record keeps the entries of units that no longer exist.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the reference's habit of never dropping an entry, even for a unit that is gone.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RecordKeepsTheEntriesOfUnitsThatNoLongerExist()
    {
        MatchState start = BattleWorld.Start().State;
        MatchUnit gone = start.Units[0];
        HexCell old = start.Units.First(unit => unit.Cell != gone.Cell).Cell;
        MatchState with = start with { PreviousHexes = start.PreviousHexes.Add(gone.Id, old) };

        MatchState after = PreviousHexMemory.Record(with, with with { Units = [.. with.Units.Where(unit => unit.Id != gone.Id)] });

        Assert.Equal(old, after.PreviousHexes[gone.Id]);
    }

    /// <summary>Cargo that follows its carrier remembers where it was.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that land cargo carried to its ship's hex gets an entry, as the reference's sealift sync does.</para>
    /// <para>When to use: Runs with the Core tests.</para>
    /// <para>Expected outcome: Passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CargoThatFollowsItsCarrierRemembersWhereItWas()
    {
        MatchState start = BattleWorld.Start().State;
        MatchUnit ship = start.Units[0];
        MatchUnit cargo = start.Units.First(unit => unit.Id != ship.Id && unit.Cell != ship.Cell);
        MatchState aboard = start with { Units = [.. start.Units.Select(unit => unit.Id == cargo.Id ? unit with { Carrier = ship.Id } : unit)] };

        MatchState followed = Cargo.Follow(aboard);

        Assert.Equal(cargo.Cell, followed.PreviousHexes[cargo.Id]);
        Assert.Equal(ship.Cell, followed.Units.First(unit => unit.Id == cargo.Id).Cell);
    }
}
