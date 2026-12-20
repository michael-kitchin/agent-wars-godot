using AgentWars.Core.Battles;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Sessions;

/// <summary>Tells whether the battle waits for a human party to come back, and logs each change.</summary>
/// <remarks>
/// <para>Purpose: A battle whose human parties have all dropped pauses until one of them reclaims its seat, so the player can carry on, and the session reads its queue meanwhile instead of playing empty beats.</para>
/// <para>When to use: One for each session, asked before the vacant parties' beats are committed.</para>
/// <para>Expected outcome: The pause and the return are each logged once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="claims">The seat claims, which know which seats are vacant.</param>
/// <param name="turn">Gives the number of the turn.</param>
internal sealed class BattlePause(SeatClaims claims, Func<int> turn)
{
    /// <summary>Whether the battle was waiting when last checked.</summary>
    private bool _paused;

    /// <summary>Tells whether the battle waits now.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: By the turn cycle, once for each play of a battle.</para>
    /// <para>Expected outcome: True while every human party is vacant.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle in progress, or null.</param>
    public bool Check(Battle? battle)
    {
        bool paused = claims.BattleWaitsForReturn(battle);
        if (paused != _paused)
        {
            _paused = paused;
            GameLog.Info(paused ? "The battle on turn {0} waits for a human party to return" : "The battle on turn {0} no longer waits for a human party", turn());
        }

        return paused;
    }
}
