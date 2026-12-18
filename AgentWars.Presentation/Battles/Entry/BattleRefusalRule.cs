namespace AgentWars.Presentation.Battles.Entry;

/// <summary>What a refusal from the host means for a battle on screen.</summary>
/// <remarks>
/// <para>Purpose: Names the effects of one refusal, so the host class only applies them.</para>
/// <para>When to use: Built by <see cref="BattleRefusalRule.Of"/>.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="GivesBackReady">Whether the Ready button returns to its state before the press.</param>
/// <param name="GivesBackExit">Whether the Exit button works again, and a toast says that the exit was refused.</param>
/// <param name="Swallow">Whether the refusal belongs to a battle that this client has already left, so it is not worth a toast.</param>
public sealed record BattleRefusal(bool GivesBackReady, bool GivesBackExit, bool Swallow);

/// <summary>The rule for a refusal that arrives while a battle is on screen or waits.</summary>
/// <remarks>
/// <para>Purpose: A beat or an exit can cross the end of the battle, and the refusal is then not worth a toast. Only a refusal that a beat's Ready can earn gives the button back, because others, such as a refused message, say nothing of the beat. A refusal that did not cross the battle's end, while an Exit is pending and the scene is shown, is a real refusal of Exit.</para>
/// <para>When to use: When the host refuses a request.</para>
/// <para>Expected outcome: One <see cref="BattleRefusal"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleRefusalRule
{
    /// <summary>Decides what a refusal does.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rule above.</para>
    /// <para>When to use: When the host refuses a request.</para>
    /// <para>Expected outcome: Nothing at all when no battle is active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="notInBattle">Whether the host said that the seat is not in a battle, which is what a request that crosses the battle's end earns.</param>
    /// <param name="beatReason">Whether the reason is one that a beat's Ready can earn: not in a battle, a stale turn or invalid orders.</param>
    /// <param name="active">Whether a battle is on screen or waits.</param>
    /// <param name="exitSent">Whether this client sent Exit Battle.</param>
    /// <param name="sceneShown">Whether the battle's scene is on screen.</param>
    /// <param name="ended">Whether the battle's end notice has arrived.</param>
    public static BattleRefusal Of(bool notInBattle, bool beatReason, bool active, bool exitSent, bool sceneShown, bool ended)
    {
        if (!active)
        {
            return new BattleRefusal(false, false, false);
        }

        if (exitSent && sceneShown && !ended && !notInBattle)
        {
            return new BattleRefusal(beatReason, true, true);
        }

        return new BattleRefusal(beatReason, false, notInBattle && (exitSent || ended));
    }
}
