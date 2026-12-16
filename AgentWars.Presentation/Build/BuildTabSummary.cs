using System.Collections.Immutable;

namespace AgentWars.Presentation.Build;

/// <summary>The summary block at the top of the Build tab.</summary>
/// <remarks>
/// <para>Purpose: Production, credits, upkeep, reserved credits and the fielded units against their caps.</para>
/// <para>When to use: In <see cref="BuildTabModel.Summary"/>.</para>
/// <para>Expected outcome: Ready-made text for each readout and one meter for each unit type.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="ProductionText">Production per turn, such as "⚒︎12 /turn".</param>
/// <param name="CreditsText">The credits, such as "¤40".</param>
/// <param name="UpkeepText">The mercenary upkeep, such as "¤3 /turn".</param>
/// <param name="ReservedText">The credits reserved for hires, such as "¤30".</param>
/// <param name="Caps">The five meters in order: Inf, Arm, Nav, Air and Msl.</param>
public sealed record BuildTabSummary(string ProductionText, string CreditsText, string UpkeepText, string ReservedText, ImmutableArray<CapMeter> Caps);
