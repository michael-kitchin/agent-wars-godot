using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>What a turn summary needs to know about the match besides the report.</summary>
/// <remarks>
/// <para>Purpose: Names, hex codes and who holds what travel together, so the builder takes one argument.</para>
/// <para>When to use: When <see cref="TurnSummary.Build"/> is called.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Viewer">The viewing seat, or null for an observer.</param>
/// <param name="SeatOrder">The seats in order.</param>
/// <param name="SideName">Names a side.</param>
/// <param name="UnitName">Gives a unit's display name.</param>
/// <param name="Codes">The code of each hex.</param>
/// <param name="ControllerOf">Says who holds a hex now, or null for nobody.</param>
public sealed record TurnSummaryContext(
    SeatId? Viewer,
    IReadOnlyList<SeatId> SeatOrder,
    Func<Owner, string> SideName,
    Func<UnitId, string> UnitName,
    IReadOnlyDictionary<HexCell, string> Codes,
    Func<HexCell, Owner?> ControllerOf)
{
    /// <summary>Hexes that changed hands beyond the viewer's own losses, from views of other sides.</summary>
    public ImmutableArray<HexTransition> MoreTransitions { get; init; } = [];

    /// <summary>The sentence about battles that nobody could see, or null.</summary>
    public string? UnseenBattles { get; init; }

    /// <summary>The "{units} destroyed in battle." line of each owner whose strategic units a battle destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: The host's end notice lists the strategic units that a battle destroyed, and the turn's report says so in each owner's section.</para>
    /// <para>When to use: Fill it from <see cref="Core.Battles.DestroyedInBattleLine.ByOwner(IEnumerable{Core.Views.DestroyedBattleUnit})"/>.</para>
    /// <para>Expected outcome: Empty by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<(Owner Owner, string Line)> DestroyedInBattle { get; init; } = [];
}
