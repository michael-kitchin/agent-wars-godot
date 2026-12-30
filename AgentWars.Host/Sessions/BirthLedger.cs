using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Host.Sessions;

/// <summary>Keeps the births of the units that the last turn removed.</summary>
/// <remarks>
/// <para>Purpose: Electron shows a casualty's flag and tooltip in the turn summary even when the unit was never in sight. A casualty is gone from the state, so its birth is kept here until the next turn resolves.</para>
/// <para>When to use: One for each hosted match. <see cref="Note"/> after each resolution, <see cref="For"/> whenever a view for a human client or an observer is sent.</para>
/// <para>Expected outcome: Only the units of the last turn are kept. Nothing here ever reaches an AI side.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BirthLedger
{
    /// <summary>The units that the last resolved turn removed, by id, as they were before it.</summary>
    private FrozenDictionary<UnitId, MatchUnit> _gone = FrozenDictionary<UnitId, MatchUnit>.Empty;

    /// <summary>Remembers the units that a turn removed.</summary>
    /// <remarks>
    /// <para>Purpose: The turn summary of the next view may name them.</para>
    /// <para>When to use: After a turn resolved.</para>
    /// <para>Expected outcome: The units of the earlier turn are forgotten.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The match before the turn.</param>
    /// <param name="after">The match after it.</param>
    public void Note(MatchState before, MatchState after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        HashSet<UnitId> alive = [.. after.Units.Select(unit => unit.Id)];
        _gone = before.Units.Where(unit => !alive.Contains(unit.Id)).ToFrozenDictionary(unit => unit.Id);
    }

    /// <summary>Lists the birth records for a view.</summary>
    /// <remarks>
    /// <para>Purpose: The facts of the Bonuses tooltip for each unit in the view and each casualty of the last turn that the seat's report names.</para>
    /// <para>When to use: Beside a view for a human client or an observer.</para>
    /// <para>Expected outcome: The records of <see cref="UnitBirths.Of"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match.</param>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The seat the view is for, or null for every side.</param>
    /// <param name="readsAll">Whether the client may read every service record, as an observer may.</param>
    public ImmutableArray<UnitBirth> For(GameMap map, MatchState state, MatchView view, SeatId? viewer, bool readsAll = false) => UnitBirths.Of(map, state, view, _gone, viewer, readsAll);
}
