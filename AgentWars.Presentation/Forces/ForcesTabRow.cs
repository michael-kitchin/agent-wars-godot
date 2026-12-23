using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Forces;

/// <summary>One unit's row on the Forces tab.</summary>
/// <remarks>
/// <para>Purpose: Holds what a row draws, so the control holds no rules. It is not named ForcesRow because the lobby has a type of that name.</para>
/// <para>When to use: In <see cref="ForcesGroup.Rows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ForcesTabRow
{
    /// <summary>The unit.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the unit.</para>
    /// <para>When to use: Set it when a <see cref="ForcesTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitId Unit { get; init; }

    /// <summary>The unit's label, such as "3rd Infantry".</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the unit's label, such as "3rd Infantry".</para>
    /// <para>When to use: Set it when a <see cref="ForcesTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Name { get; init; }

    /// <summary>The code of the unit's origin flag, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the code of the unit's origin flag, or null.</para>
    /// <para>When to use: Set it when a <see cref="ForcesTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? OriginCode { get; init; }

    /// <summary>Whether the unit is hired.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies whether the unit is hired.</para>
    /// <para>When to use: Set it when a <see cref="ForcesTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsMercenary { get; init; }

    /// <summary>The unit's hex.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the unit's hex.</para>
    /// <para>When to use: Set it when a <see cref="ForcesTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HexCell Cell { get; init; }

    /// <summary>The hex code, or "?".</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the hex code, or "?".</para>
    /// <para>When to use: Set it when a <see cref="ForcesTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Code { get; init; }

    /// <summary>The unit's status.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies the unit's status.</para>
    /// <para>When to use: Set it when a <see cref="ForcesTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitStatus Status { get; init; }

    /// <summary>False for an embarked unit, which the map never selects.</summary>
    /// <remarks>
    /// <para>Purpose: Supplies false for an embarked unit, which the map never selects.</para>
    /// <para>When to use: Set it when a <see cref="ForcesTabRow"/> is built.</para>
    /// <para>Expected outcome: The reader gets the value as it was set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsSelectable { get; init; }
}
