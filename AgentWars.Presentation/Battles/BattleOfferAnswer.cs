using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Presentation.Battles;

/// <summary>Answers a battle offer.</summary>
/// <remarks>
/// <para>Purpose: A client must always answer, or the host waits for it. Only an observer is offered a battle between AI seats, and it fights the first.</para>
/// <para>When to use: When an offer arrives. A battle can also open from its first view with no offer before it, which needs no answer.</para>
/// <para>Expected outcome: The first offered hex for an observer, and null, which declines, for anyone else.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleOfferAnswer
{
    /// <summary>Gives the answer.</summary>
    /// <param name="offered">The offered hexes.</param>
    /// <param name="observing">Whether the client only watches.</param>
    public static HexCell? For(ImmutableArray<HexCell> offered, bool observing) =>
        observing && !offered.IsDefaultOrEmpty ? offered[0] : null;
}
