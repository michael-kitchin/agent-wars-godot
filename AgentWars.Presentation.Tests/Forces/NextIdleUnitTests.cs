using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Presentation.Forces;
using AgentWars.Presentation.Selection;

namespace AgentWars.Presentation.Tests.Forces;

/// <summary>Checks which idle unit comes next.</summary>
/// <remarks>
/// <para>Purpose: The button and the N key walk the idle units as a ring.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The first with no selection, the next after one, and a wrap after the last.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NextIdleUnitTests
{
    /// <summary>Makes an infantry unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: The tests need a few units.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A unit ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ordinal">The ordinal.</param>
    private static UnitId Unit(int ordinal) => new(new SideCode(SeatKind.Human, 1), UnitType.Infantry, ordinal);

    /// <summary>The ring rule in each case.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: First, next, wrap, first for a non-idle selection, and null for an empty ring.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRingTakesTheFirstTheNextAndWrapsAround()
    {
        ImmutableArray<UnitId> idle = [Unit(1), Unit(3), Unit(5)];
        Assert.Equal(Unit(1), NextIdleUnit.After(idle, UnitSelection.Empty));
        Assert.Equal(Unit(3), NextIdleUnit.After(idle, UnitSelection.Of([Unit(1)])));
        Assert.Equal(Unit(1), NextIdleUnit.After(idle, UnitSelection.Of([Unit(5)])));
        Assert.Equal(Unit(1), NextIdleUnit.After(idle, UnitSelection.Of([Unit(2)])));
        Assert.Equal(Unit(1), NextIdleUnit.After(idle, UnitSelection.Of([Unit(1), Unit(3)])));
        Assert.Null(NextIdleUnit.After([], UnitSelection.Of([Unit(1)])));
    }
}
