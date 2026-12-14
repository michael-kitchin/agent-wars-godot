using System.Collections.Immutable;
using AgentWars.Core.CommanderTools;

namespace AgentWars.Core.Consultations;

/// <summary>The messages of a consultation and the tools it lists.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>buildConsultMessages</c> result, with the tool names and flags that the rest of the consultation reads.</para>
/// <para>When to use: Returned by <see cref="ConsultPrompt"/>.</para>
/// <para>Expected outcome: A system message and one or two user messages.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="System">The system message.</param>
/// <param name="Users">The user messages in order.</param>
/// <param name="Tools">The tool names listed to the commander.</param>
/// <param name="Flags">The tool flags of those tools.</param>
public sealed record ConsultMessages(string System, ImmutableArray<string> Users, ImmutableArray<string> Tools, ToolFlags Flags);
