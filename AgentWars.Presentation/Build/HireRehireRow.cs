using AgentWars.Core.Units;

namespace AgentWars.Presentation.Build;

/// <summary>One Neutral unit that can be rehired.</summary>
/// <remarks>
/// <para>Purpose: A visible Neutral unit with the line that offers it.</para>
/// <para>When to use: In <see cref="HirePanelModel.Rehires"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit.</param>
/// <param name="Label">The line, such as "1st Infantry (¤3 + ¤3/turn)".</param>
public sealed record HireRehireRow(UnitId Unit, string Label);
