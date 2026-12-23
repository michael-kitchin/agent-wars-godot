using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Tooltips;

/// <summary>Checks the list of opponents under a ranged aim and the collapse of crowded types.</summary>
/// <remarks>
/// <para>Purpose: Electron names the units on a target with the same rule as a loss line of a turn summary.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Units sort by type, name and ID, a type of more than three collapses, and the viewer and Neutral have no line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RangedRosterTests
{
    /// <summary>The seats of the tests.</summary>
    private static readonly RosterSeat[] Seats = [new(new SeatId(1), "Human"), new(new SeatId(2), "France"), new(new SeatId(3), "Spain")];

    /// <summary>Makes a defender.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A defender with the given owner, type and name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    /// <param name="type">The type.</param>
    /// <param name="name">The display name, which is also its ID.</param>
    private static RosterUnit Unit(Owner owner, UnitType type, string name) => new(new LossUnit(name, type, name), owner, null);

    /// <summary>Reads the lines as text.</summary>
    /// <remarks>
    /// <para>Purpose: The tests compare words.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: One string for each line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The defenders.</param>
    private static string[] Lines(params RosterUnit[] units) => [.. RangedRoster.Lines(units, Seats, new SeatId(1)).Select(line => string.Concat(line.Select(run => run.Text)))];

    /// <summary>Three units of a type stay named and a fourth collapses all of them.</summary>
    /// <remarks>
    /// <para>Purpose: Ports splitLossEntries and its cap of three.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Three infantry list by name, and four read 4x Infantry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATypeOfFourCollapses()
    {
        Owner france = Owner.Of(new SeatId(2));
        Assert.Equal(["France: A, B, C"], Lines(Unit(france, UnitType.Infantry, "A"), Unit(france, UnitType.Infantry, "B"), Unit(france, UnitType.Infantry, "C")));
        Assert.Equal(["France: 4x Infantry"], Lines(Unit(france, UnitType.Infantry, "A"), Unit(france, UnitType.Infantry, "B"), Unit(france, UnitType.Infantry, "C"), Unit(france, UnitType.Infantry, "D")));
    }

    /// <summary>Named units sort by type, then name, and collapsed types follow.</summary>
    /// <remarks>
    /// <para>Purpose: The order is naval, air, armor, infantry, missile, then the name and the ID.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A crowded infantry type collapses after the named naval and armor units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NamedUnitsComeFirstInTypeOrderThenGroups()
    {
        Owner spain = Owner.Of(new SeatId(3));
        string[] lines = Lines(
            Unit(spain, UnitType.Infantry, "a"), Unit(spain, UnitType.Infantry, "b"), Unit(spain, UnitType.Infantry, "c"), Unit(spain, UnitType.Infantry, "d"),
            Unit(spain, UnitType.Armor, "II Armored"), Unit(spain, UnitType.Naval, "I Fleet"), Unit(spain, UnitType.Armor, "I Armored"));
        Assert.Equal(["Spain: I Fleet, I Armored, II Armored, 4x Infantry"], lines);
    }

    /// <summary>The viewer's own units and Neutral's are left off.</summary>
    /// <remarks>
    /// <para>Purpose: Only opponents are named.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One line for the opponent, in seat order, and none for the others.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheViewerAndNeutralHaveNoLine()
    {
        string[] lines = Lines(Unit(Owner.Of(new SeatId(1)), UnitType.Armor, "mine"), Unit(Owner.Neutral, UnitType.Armor, "neutral"), Unit(Owner.Of(new SeatId(3)), UnitType.Air, "s"), Unit(Owner.Of(new SeatId(2)), UnitType.Air, "f"));
        Assert.Equal(["France: f", "Spain: s"], lines);
        Assert.Empty(Lines());
    }

    /// <summary>The side run carries its seat, a group its icon and a named unit its origin.</summary>
    /// <remarks>
    /// <para>Purpose: The reference draws the side's flag, the group's token and the unit's origin flag.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The bold run has the seat, the collapsed group has the type's icon and the named unit has its origin code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RunsCarryTheSeatTheIconAndTheOrigin()
    {
        Owner france = Owner.Of(new SeatId(2));
        RosterUnit[] units = [.. "abcd".Select(letter => Unit(france, UnitType.Infantry, letter.ToString())), new RosterUnit(new LossUnit("Lyon", UnitType.Armor, "Lyon"), france, "FR")];
        var runs = RangedRoster.Lines(units, Seats, new SeatId(1)).Single();
        Assert.Equal(new SeatId(2), runs[0].Seat);
        Assert.Contains(runs, run => run.Text == "Lyon" && run.FlagCode == "FR");
        Assert.Contains(runs, run => run.Text == "4x Infantry" && run.Icon == TipIcon.UnitInfantry);
    }
}
