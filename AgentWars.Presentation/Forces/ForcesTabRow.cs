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
/// <param name="Unit">The unit.</param>
/// <param name="Name">The unit's label, such as "3rd Infantry".</param>
/// <param name="OriginCode">The code of the unit's origin flag, or null.</param>
/// <param name="IsMercenary">Whether the unit is hired.</param>
/// <param name="Cell">The unit's hex.</param>
/// <param name="Code">The hex code, or "?".</param>
/// <param name="Status">The unit's status.</param>
/// <param name="IsSelectable">False for an embarked unit, which the map never selects.</param>
public sealed record ForcesTabRow(UnitId Unit, string Name, string? OriginCode, bool IsMercenary, HexCell Cell, string Code, UnitStatus Status, bool IsSelectable);
