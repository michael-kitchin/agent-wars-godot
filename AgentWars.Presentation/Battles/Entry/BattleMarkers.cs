using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Presentation.Board;

namespace AgentWars.Presentation.Battles.Entry;

/// <summary>What decides which hexes carry a battle marker.</summary>
/// <remarks>
/// <para>Purpose: Plain facts, so each condition can be tested.</para>
/// <para>When to use: Build one each time the view or the board changes.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BattleMarkerFacts
{
    /// <summary>The seat of this client, or null when it observes.</summary>
    /// <remarks>
    /// <para>Purpose: Only a player starts a battle.</para>
    /// <para>When to use: Each build.</para>
    /// <para>Expected outcome: The seat or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatId? Player { get; init; }

    /// <summary>Whether the match is in its planning phase.</summary>
    /// <remarks>
    /// <para>Purpose: A marker is for planning only.</para>
    /// <para>When to use: Each build.</para>
    /// <para>Expected outcome: True during planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Planning { get; init; }

    /// <summary>What the match allows for battles with humans.</summary>
    /// <remarks>
    /// <para>Purpose: Off gives no marker, and only Every lets a battle with another human start.</para>
    /// <para>When to use: Each build.</para>
    /// <para>Expected outcome: The match's setting, which a battle with humans ignores for the "Offer tactical battles" tick.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HumanBattles Allowed { get; init; }

    /// <summary>Whether the player already fought a battle this turn.</summary>
    /// <remarks>
    /// <para>Purpose: One battle for each player and turn.</para>
    /// <para>When to use: Each build.</para>
    /// <para>Expected outcome: True after a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Fought { get; init; }

    /// <summary>Whether the world map plays something, a replay is open, the client observes or a battle is on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Markers hide while a turn plays, because the map then still shows the old board.</para>
    /// <para>When to use: Each build.</para>
    /// <para>Expected outcome: True when no marker may show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Blocked { get; init; }

    /// <summary>The board of the view.</summary>
    /// <remarks>
    /// <para>Purpose: Names the owners on each hex.</para>
    /// <para>When to use: Each build.</para>
    /// <para>Expected outcome: The board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IUnitBoard Board { get; init; }

    /// <summary>Tells whether a hex is known to the player.</summary>
    /// <remarks>
    /// <para>Purpose: A marker never shows on a hex that the player has not seen.</para>
    /// <para>When to use: For each contested hex.</para>
    /// <para>Expected outcome: True for an explored or visible hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<HexCell, bool> IsKnown { get; init; }

    /// <summary>Tells whether an owner is a human side.</summary>
    /// <remarks>
    /// <para>Purpose: The other side must not be human unless the match allows every battle.</para>
    /// <para>When to use: For each contested hex.</para>
    /// <para>Expected outcome: True for a human seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<Owner, bool> IsHuman { get; init; }
}

/// <summary>Gives the hexes that carry a battle marker.</summary>
/// <remarks>
/// <para>Purpose: The second way into a battle, besides the list. Every condition must hold: planning phase, battles with humans on, the player has not fought this turn, the hex is known, exactly two owners are on it with the player among them, and the other one is not human unless the match allows every battle. There are none while observing, in a replay, during playback or in a battle. The rules mirror the host's <c>PlanningEntry</c>; the host validates every request. It does not look at "Offer tactical battles": markers show with the setting off too, as in the reference.</para>
/// <para>When to use: When the view, the board or the playback state changes.</para>
/// <para>Expected outcome: The hexes in order.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for null facts.</para>
/// </remarks>
public static class BattleMarkers
{
    /// <summary>The share of the opening distance at which the battle markers appear.</summary>
    public const double ZoomShare = 0.5;

    /// <summary>Tells whether the camera is close enough to show battle markers.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows its map buttons at its default zoom plus two wheel steps of half a level, which is a factor of two.</para>
    /// <para>When to use: Each frame that the camera moves.</para>
    /// <para>Expected outcome: True when the distance is at most half the opening distance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance.</param>
    /// <param name="openingDistance">The distance of the opening view.</param>
    public static bool ZoomShown(double distance, double openingDistance) => distance <= openingDistance * ZoomShare + 1e-9;

    /// <summary>Gives the hexes with a marker.</summary>
    /// <remarks>
    /// <para>Purpose: Applies each condition in turn.</para>
    /// <para>When to use: When the facts change.</para>
    /// <para>Expected outcome: The hexes, in hex order, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The facts.</param>
    public static ImmutableArray<HexCell> Of(BattleMarkerFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        if (facts.Blocked || facts.Player is not { } seat || !facts.Planning || facts.Allowed == HumanBattles.Off || facts.Fought || facts.Board.IsObserving)
        {
            return [];
        }

        Owner own = Owner.Of(seat);
        ImmutableArray<HexCell>.Builder cells = ImmutableArray.CreateBuilder<HexCell>();
        foreach (UnitPile pile in facts.Board.Piles)
        {
            Owner[] owners = [.. pile.Units.Select(unit => unit.Owner).Distinct()];
            if (owners.Length != 2 || !owners.Contains(own) || !facts.IsKnown(pile.Cell))
            {
                continue;
            }

            Owner other = owners.First(owner => owner != own);
            if (facts.Allowed == HumanBattles.Every || !facts.IsHuman(other))
            {
                cells.Add(pile.Cell);
            }
        }

        return [.. cells.OrderBy(cell => cell)];
    }
}
