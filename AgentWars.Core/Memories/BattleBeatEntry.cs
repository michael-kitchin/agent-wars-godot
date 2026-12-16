using AgentWars.Core.Battles;

namespace AgentWars.Core.Memories;

/// <summary>What a commander wrote in one beat of a tactical battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's tactical strategy note and tactical broadcast, one for each seat, battle and beat. The strategy feeds the Recent Beat Notes of the next beat, and the broadcast is what the commander tells the world.</para>
/// <para>When to use: In <see cref="CommanderMemory.BattleBeats"/>. It is kept in memory only and is not stored in the match file yet.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Battle">The battle the commander was consulted in.</param>
/// <param name="Beat">The beat of the consultation.</param>
/// <param name="Strategy">The strategy text of the reply, or null when it wrote none.</param>
/// <param name="Propaganda">The cleaned broadcast, or an empty text when it wrote none.</param>
public sealed record BattleBeatEntry(BattleId Battle, int Beat, string? Strategy, string Propaganda)
{
    /// <summary>Gets the strategic turn the battle was fought in.</summary>
    /// <remarks>The battle prompt dates a broadcast by it, as the reference's stored broadcast does.</remarks>
    public int StrategicTurn { get; init; }
}
