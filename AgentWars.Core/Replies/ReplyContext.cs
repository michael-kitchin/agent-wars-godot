using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.State;

namespace AgentWars.Core.Replies;

/// <summary>What the reader of a reply needs to know about the match.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>CoordinateContext</c> and the state snapshot the reference passes to <c>parseOrdersResponse</c>: the map's two-character codes, the units the seat may see, whether this is a battle, and whether the production group is on.</para>
/// <para>When to use: Built once for each reply, from the commander's view.</para>
/// <para>Expected outcome: A value that reading never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Codes">The map's hex codes.</param>
/// <param name="Units">The units the seat may see. A unit the view hides is not found.</param>
/// <param name="Tactical">True in a battle, where standing orders, operations, missiles and the posture are not read.</param>
/// <param name="ProductionEnabled">True when the production tool group is on.</param>
public sealed record ReplyContext(MapCodes Codes, ImmutableArray<MatchUnit> Units, bool Tactical, bool ProductionEnabled)
{
    /// <summary>Whether the reply may carry decisions about agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sideAgreementsEnabled</c> for the reply reader.</para>
    /// <para>When to use: Read by the reply reader.</para>
    /// <para>Expected outcome: True while agreements are in play for a strategic consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AgreementDecisions { get; init; }

    /// <summary>Finds a unit by the ID the model wrote.</summary>
    /// <remarks>
    /// <para>Purpose: <c>state.units.find((unit) =&gt; unit.id === id)</c>.</para>
    /// <para>When to use: For a ranged target and for the ship of a transport move.</para>
    /// <para>Expected outcome: The unit, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The ID as written.</param>
    public MatchUnit? Find(string id) => Units.FirstOrDefault(unit => string.Equals(unit.Id.ToString(), id, StringComparison.Ordinal));
}
