using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;

namespace AgentWars.Core.Briefings;

/// <summary>The match state as a seat knows it for the boarding and landing rules.</summary>
/// <remarks>
/// <para>Purpose: <see cref="TransportHexes"/> reads the seaports of a hex from the true state, so a bombed seaport that a side cannot see would change what an AI side plans. This type gives the same state with the seaports of each hex as the seat knows them: the seaport of the map where the seat has never explored the hex or controlled it, and the state's seaport where it has.</para>
/// <para>When to use: When an AI side plans a sea landing or a boarding, and when the briefing lists the hexes where it may board.</para>
/// <para>Expected outcome: A state that differs from the true one only in the infrastructure of hexes that have a seaport. Control stays true, because a water hex needs the seat's own control, which the seat knows.</para>
/// <para>Exceptions: An argument null exception for a null view.</para>
/// </remarks>
internal static class KnownTransportState
{
    /// <summary>Gives the state with the seaports as the seat knows them.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: Once for each view that plans or briefs a sea landing.</para>
    /// <para>Expected outcome: The state of the view with the known infrastructure of every hex that has a seaport in the map or in the state.</para>
    /// <para>Exceptions: An argument null exception for a null view.</para>
    /// </remarks>
    /// <param name="view">The commander's view.</param>
    public static MatchState Of(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        IEnumerable<HexCell> ported = view.Map.Hexes.Values.Where(hex => hex.Infrastructure.Seaports > 0).Select(hex => hex.Cell).Union(view.State.Infrastructure.Where(pair => pair.Value.Seaports > 0).Select(pair => pair.Key));
        ImmutableSortedDictionary<HexCell, HexInfrastructure> known = ported.ToImmutableSortedDictionary(cell => cell, cell => view.KnownInfrastructure(cell));
        return view.State with { Infrastructure = known };
    }
}
