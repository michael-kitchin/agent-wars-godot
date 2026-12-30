using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.State;

/// <summary>A unit of a match.</summary>
/// <remarks>
/// <para>Purpose: Holds the unit's ID, owner, hex, origin and display order. The ID never changes, so after a knockout the owner is not the seat in the ID and code must read <see cref="Owner"/>.</para>
/// <para>When to use: In the match state.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit ID.</param>
/// <param name="Owner">Who owns the unit now.</param>
/// <param name="Cell">The strategic hex the unit stands on.</param>
/// <param name="Origin">Where the unit was born.</param>
/// <param name="DisplayOrder">The unit's number among its side's units of its type.</param>
public sealed record MatchUnit(UnitId Id, Owner Owner, HexCell Cell, UnitOrigin Origin, int DisplayOrder)
{
    /// <summary>The turn on which the unit was formed.</summary>
    /// <remarks>
    /// <para>Purpose: 1 for the opening units.</para>
    /// <para>When to use: For rules about new units.</para>
    /// <para>Expected outcome: A positive number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int FormedTurn { get; init; } = 1;

    /// <summary>Whether the unit was hired as a mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: False for opening units.</para>
    /// <para>When to use: For rules about hired units.</para>
    /// <para>Expected outcome: True for a hired unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsMercenary { get; init; }

    /// <summary>The hits that the unit has taken and not had repaired.</summary>
    /// <remarks>
    /// <para>Purpose: A damaged unit fights as a whole one and is destroyed when it has no hits left.</para>
    /// <para>When to use: Read it through <see cref="Strength.UnitStrength"/>, which knows how many hits each type takes.</para>
    /// <para>Expected outcome: 0 for a whole unit, and always 0 when step losses are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StepsLost { get; init; }

    /// <summary>The ship or air unit that carries this land unit, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A carried unit follows its carrier, is lost with it, lands in an air drop, and takes no part in fights at sea or in the air. A cargo slot edit or a boarding order puts it aboard.</para>
    /// <para>When to use: By <see cref="Cargo"/> and the rules that it serves.</para>
    /// <para>Expected outcome: Null for a unit that is not aboard.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitId? Carrier { get; init; }

    /// <summary>The unit's type.</summary>
    /// <remarks>
    /// <para>Purpose: Read from the ID so the two cannot disagree.</para>
    /// <para>When to use: By every rule that depends on type.</para>
    /// <para>Expected outcome: The type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitType Type => Id.Type;
}
