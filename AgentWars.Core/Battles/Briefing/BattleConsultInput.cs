using System.Collections.Immutable;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>What a battle consultation needs besides the workspace.</summary>
/// <remarks>
/// <para>Purpose: The port keeps no per-beat notes of a battle in the match, so the host that runs the battle passes the seat's notes in.</para>
/// <para>When to use: One for each battle consultation, in <c>ConsultSettings.Battle</c>.</para>
/// <para>Expected outcome: A record with the seat's beat notes, oldest first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Notes">The seat's notes of the beats already fought.</param>
public sealed record BattleConsultInput(ImmutableArray<BattleBeatNote> Notes)
{
    /// <summary>A battle consultation with no notes.</summary>
    public static BattleConsultInput None { get; } = new([]);
}
