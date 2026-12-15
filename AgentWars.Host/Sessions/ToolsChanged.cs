using System.Collections.Immutable;

namespace AgentWars.Host.Sessions;

/// <summary>The player changed the tool groups or the consultation rule.</summary>
/// <remarks>
/// <para>Purpose: Carries the cells of the Commanders tab to the host's loop.</para>
/// <para>When to use: Posted by the controls of the commanders.</para>
/// <para>Expected outcome: Every model-led seat uses the groups from its next consultation. No consultation is cancelled.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Groups">The ids of the groups that are on.</param>
/// <param name="Events">Whether a consultation follows events, instead of every turn.</param>
internal sealed record ToolsChanged(ImmutableArray<string> Groups, bool Events) : CommanderCommand;
