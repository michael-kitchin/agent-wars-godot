using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Host.Protocol;

/// <summary>A side that holds an offered hex, with its units there.</summary>
/// <remarks>
/// <para>Purpose: Tells the player whom a battle would be against.</para>
/// <para>When to use: In an <see cref="OfferedHex"/>.</para>
/// <para>Expected outcome: One row for each other side on the hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Side">The side's name, or Neutral.</param>
/// <param name="Units">The side's units on the hex by category.</param>
public sealed record OfferedParty(string Side, string Units);

/// <summary>A hex that may be fought.</summary>
/// <remarks>
/// <para>Purpose: One choice of an offer.</para>
/// <para>When to use: In a <see cref="BattleOfferUpdate"/>.</para>
/// <para>Expected outcome: The hex and the other sides on it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Hex">The hex.</param>
/// <param name="Others">The other sides on it.</param>
public sealed record OfferedHex(HexCell Hex, ImmutableArray<OfferedParty> Others)
{
    /// <summary>The chooser's own units on the hex by category, or null when it has none there.</summary>
    /// <remarks>
    /// <para>Purpose: The list's Yours column.</para>
    /// <para>When to use: Read on an offer to a seated human.</para>
    /// <para>Expected outcome: Null for an observer's offer and for a hex where the chooser has no unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Yours { get; init; }
}

/// <summary>An offer of tactical battles to one human, or to a local observer.</summary>
/// <remarks>
/// <para>Purpose: Asks one client to answer with a <see cref="BattleChoiceRequest"/>. Humans are asked one at a time, in seat order.</para>
/// <para>When to use: Sent only in a match with battles on, so no client of a match with them off ever gets one.</para>
/// <para>Expected outcome: The client answers once for the turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn the offer is for.</param>
/// <param name="Offered">The hexes that may be fought.</param>
public sealed record BattleOfferUpdate(int TurnNumber, ImmutableArray<OfferedHex> Offered) : HostMessage
{
    /// <summary>The contested hexes the seat sees that cannot be fought and are resolved on the world map.</summary>
    /// <remarks>
    /// <para>Purpose: The list's "Resolve on the world map this turn" part.</para>
    /// <para>When to use: Read on an offer to a seated human.</para>
    /// <para>Expected outcome: Hexes with three or more sides, hexes between two other sides, and hexes of the chooser's whose battle could not be placed. Empty for an observer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<OfferedHex> WorldMapOnly { get; init; } = [];
}
