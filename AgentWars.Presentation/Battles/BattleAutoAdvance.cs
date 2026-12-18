using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Battles;

/// <summary>Decides when the checkbox readies a beat by itself.</summary>
/// <remarks>
/// <para>Purpose: Presses once for each beat of each battle. It does not wait for the commander cards, because a lost mark would stop the match and the host waits for the commanders after the press anyway.</para>
/// <para>When to use: Each frame during a battle.</para>
/// <para>Expected outcome: Its key is the battle's ID and beat, apart from <see cref="AutoAdvance"/>'s turn key, so the first turn after a battle still starts.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleAutoAdvance
{
    /// <summary>Tells whether to press Ready for the beat now, never for a party.</summary>
    /// <remarks>
    /// <para>Purpose: The checkbox serves a person who only watches. A party presses its own Ready.</para>
    /// <para>When to use: Each frame during a battle.</para>
    /// <para>Expected outcome: False for a party. Otherwise as the overload without the party fact.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null state.</para>
    /// </remarks>
    /// <param name="ready">The button's state.</param>
    /// <param name="ticked">Whether the checkbox is on.</param>
    /// <param name="held">Whether something holds the automatic press.</param>
    /// <param name="isParty">Whether this client plays one of the two parties.</param>
    /// <param name="now">The battle and beat on screen.</param>
    /// <param name="asked">The battle and beat that were pressed last, or null.</param>
    public static bool ShouldPress(ReadyState ready, bool ticked, bool held, bool isParty, (string BattleId, int Beat) now, (string BattleId, int Beat)? asked) =>
        !isParty && ShouldPress(ready, ticked, held, now.BattleId, now.Beat, asked);

    /// <summary>Tells whether to press Ready for the beat now.</summary>
    /// <param name="ready">The button's state.</param>
    /// <param name="ticked">Whether the checkbox is on.</param>
    /// <param name="held">Whether something holds the automatic press, such as commanders that are asked to wait.</param>
    /// <param name="battleId">The battle's ID.</param>
    /// <param name="beat">The beat on screen.</param>
    /// <param name="asked">The battle and beat that were pressed last, or null.</param>
    public static bool ShouldPress(ReadyState ready, bool ticked, bool held, string battleId, int beat, (string BattleId, int Beat)? asked)
    {
        ArgumentNullException.ThrowIfNull(ready);
        return ticked && !held && ready is { IsEnabled: true, Press: ReadyPress.NextBeat } && asked != (battleId, beat);
    }
}
