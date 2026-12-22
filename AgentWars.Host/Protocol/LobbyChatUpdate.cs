using System.Collections.Immutable;

namespace AgentWars.Host.Protocol;

/// <summary>Lines of the lobby chat.</summary>
/// <remarks>
/// <para>Purpose: Chat travels apart from the lobby state, because one line inside the state would send the whole lobby again to everyone.</para>
/// <para>When to use: To every client of the lobby, with the kept lines when it arrives and each new line after.</para>
/// <para>Expected outcome: The client adds the lines, or replaces what it has when this is a restart.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRestart">True when the lines are the whole kept history.</param>
/// <param name="Lines">The lines.</param>
public sealed record LobbyChatUpdate(bool IsRestart, ImmutableArray<LobbyChatLine> Lines) : HostMessage;
