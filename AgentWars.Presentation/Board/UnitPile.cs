using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Board;

/// <summary>The units that stand in one hex, in pile order.</summary>
/// <remarks>
/// <para>Purpose: The map draws one pile for a hex, and the callout lists the same units in the same order.</para>
/// <para>When to use: Read from <see cref="MapBoard.Piles"/>.</para>
/// <para>Expected outcome: Units ordered by owner (the viewer first, then seats in order, then Neutral), type (naval, air, armor, infantry, missile) and number. The first unit with a coin is on top.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Units">Every unit that the viewer sees in the hex, aboard units included.</param>
public sealed record UnitPile(HexCell Cell, ImmutableArray<BoardUnit> Units)
{
    /// <summary>The unit whose symbol the pile shows.</summary>
    /// <remarks>
    /// <para>Purpose: A pile shows its first unit that has a coin of its own.</para>
    /// <para>When to use: When choosing the symbol and the color of the pile.</para>
    /// <para>Expected outcome: The first unit that is not aboard a carrier, or the first unit when all are aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BoardUnit Top => Units.FirstOrDefault(unit => unit.Carrier is null) ?? Units[0];

    /// <summary>The number on the pile's badge.</summary>
    /// <remarks>
    /// <para>Purpose: The badge counts every unit the viewer sees in the hex, aboard ones included.</para>
    /// <para>When to use: When drawing the badge.</para>
    /// <para>Expected outcome: The number of units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Count => Units.Length;

    /// <summary>Whether more than one owner has units here.</summary>
    /// <remarks>
    /// <para>Purpose: A mixed pile is drawn in gray with a dark symbol.</para>
    /// <para>When to use: When choosing the pile's color.</para>
    /// <para>Expected outcome: True when the units have at least two owners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsMixed => Units.Select(unit => unit.Owner).Distinct().Skip(1).Any();

    /// <summary>The type of the top unit.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the symbol on top of the pile.</para>
    /// <para>When to use: When drawing the pile.</para>
    /// <para>Expected outcome: The top unit's type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitType TopType => Top.Type;

    /// <summary>The owner of the top unit.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the pile's color when it is not mixed.</para>
    /// <para>When to use: When drawing the pile.</para>
    /// <para>Expected outcome: The top unit's owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Owner TopOwner => Top.Owner;
}
