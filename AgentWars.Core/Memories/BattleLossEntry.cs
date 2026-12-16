using AgentWars.Core.Battles;
using AgentWars.Core.Losses;

namespace AgentWars.Core.Memories;

/// <summary>One commander's loss note of one tactical battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's strategic loss row with a battle id: the units a battle destroyed whole, split into the seat's own and the others'. It sits apart from the turn's own row.</para>
/// <para>When to use: In <see cref="CommanderMemory.BattleLosses"/>. It is kept in memory only and is not stored in the match file yet.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle that destroyed the units.</param>
/// <param name="TurnNumber">The strategic turn of the battle.</param>
/// <param name="OwnLossJson">The seat's own losses as JSON.</param>
/// <param name="OtherLossJson">The other sides' losses as JSON.</param>
public sealed record BattleLossEntry(BattleId Battle, int TurnNumber, string? OwnLossJson, string? OtherLossJson)
{
    /// <summary>Reads the entry as the row that the loss window takes.</summary>
    /// <remarks>
    /// <para>Purpose: The briefings read battle rows without the battle id.</para>
    /// <para>When to use: When a commander's notes are built.</para>
    /// <para>Expected outcome: A row with the same turn and texts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleLossRow Row => new(TurnNumber, OwnLossJson, OtherLossJson);
}
