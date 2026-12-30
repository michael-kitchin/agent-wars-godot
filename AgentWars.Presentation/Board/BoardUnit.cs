using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Board;

/// <summary>One unit that the map shows, whoever's it is.</summary>
/// <remarks>
/// <para>Purpose: Joins an own unit and a seen unit of a view into one shape, so the layers and panels need not tell them apart.</para>
/// <para>When to use: Built by <see cref="MapBoard.Create"/> for every unit that the viewer may see.</para>
/// <para>Expected outcome: An immutable unit with its owner, hex, number among its type and origin flag code.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit's ID.</param>
/// <param name="Owner">Who holds it.</param>
/// <param name="Cell">The hex it stands in.</param>
/// <param name="DisplayOrder">Its number among its side's units of its type, which orders a pile.</param>
public sealed record BoardUnit(UnitId Id, Owner Owner, HexCell Cell, int DisplayOrder)
{
    /// <summary>The code of the unit's origin flag.</summary>
    /// <remarks>
    /// <para>Purpose: Names the subdivision or country whose flag the unit shows.</para>
    /// <para>When to use: When a row or a callout draws the flag.</para>
    /// <para>Expected outcome: A code such as DE or DE-BY, or null when the view gave none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? OriginCode { get; init; }

    /// <summary>Whether the unit was hired as a mercenary.</summary>
    /// <remarks>
    /// <para>Purpose: Only a mercenary can be dismissed, and its piece shows the money mark.</para>
    /// <para>When to use: By the selection panel and the pieces.</para>
    /// <para>Expected outcome: True for the viewer's own mercenaries. False for another side's unit unless the caller named it, as a replay does, because a view does not say.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsMercenary { get; init; }

    /// <summary>The carrier that the unit is aboard, if any.</summary>
    /// <remarks>
    /// <para>Purpose: A unit aboard is listed in its hex but has no piece of its own.</para>
    /// <para>When to use: By <see cref="MapBoard"/> and the unit layer.</para>
    /// <para>Expected outcome: The carrier's ID, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitId? Carrier { get; init; }

    /// <summary>The kind of unit, read from its ID.</summary>
    /// <remarks>
    /// <para>Purpose: Saves callers the trip through the ID.</para>
    /// <para>When to use: When choosing a symbol or sorting a pile.</para>
    /// <para>Expected outcome: The type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitType Type => Id.Type;

    /// <summary>The unit's printed name, such as 3rd Infantry.</summary>
    /// <remarks>
    /// <para>Purpose: Rows and tooltips name units the same way as the host's reports.</para>
    /// <para>When to use: When a row shows the unit.</para>
    /// <para>Expected outcome: The battle's label when it has one, else the label from <see cref="UnitLabels.Of"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Name => Label ?? UnitLabels.Of(Id);

    /// <summary>The name that a battle gives its sub-unit, or null for a unit of the world map.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's stand-in ID holds the slot in its ordinal, so only the battle's own board may read it that way. A world unit with a high ordinal must keep its plain name.</para>
    /// <para>When to use: Set by the battle's board.</para>
    /// <para>Expected outcome: Null on the world map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Label { get; init; }

    /// <summary>The steps the unit has lost.</summary>
    /// <remarks>
    /// <para>Purpose: A damaged unit shows its strength and, on the map, cracks.</para>
    /// <para>When to use: With step losses on.</para>
    /// <para>Expected outcome: 0 for a whole unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StepsLost { get; init; }

    /// <summary>How cracked the unit's disk is.</summary>
    /// <remarks>
    /// <para>Purpose: Set where the match's options are known.</para>
    /// <para>When to use: By map pieces.</para>
    /// <para>Expected outcome: None on the boards of battles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CrackLevel Crack { get; init; }
}
