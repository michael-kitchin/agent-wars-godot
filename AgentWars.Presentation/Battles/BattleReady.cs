using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Battles;

/// <summary>What the battle's Ready button is told.</summary>
/// <remarks>
/// <para>Purpose: Holds the facts that decide the button.</para>
/// <para>When to use: Built each frame by the screen.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Stage">Where the battle is.</param>
/// <param name="PlanningParties">The parties whose commander card shows that it plans.</param>
/// <param name="Pressed">Whether Ready was pressed for the beat on screen.</param>
/// <param name="AiWaitSeconds">The seconds that the commanders have been asked for.</param>
public sealed record BattleReadyInput(BattleStage Stage, int PlanningParties, bool Pressed, int AiWaitSeconds)
{
    /// <summary>Whether this client plays one of the battle's two parties.</summary>
    /// <remarks>
    /// <para>Purpose: A party's Ready is its own press, and it waits for the other party's commander, where an observer's waits for both.</para>
    /// <para>When to use: Fill it from <see cref="Planning.BattleParty.Of"/> with the newest view each frame.</para>
    /// <para>Expected outcome: False for an observer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsParty { get; init; }

    /// <summary>Whether the viewer only watches, and so cannot press Ready.</summary>
    public bool Watching { get; init; }
}

/// <summary>Gives the state of the Ready button during a battle.</summary>
/// <remarks>
/// <para>Purpose: Ready follows Electron: disabled while a beat opens, plays or closes, and while a model-led party plans. A scripted party gives no mark, so a missing mark never locks the button. A party with no orders may press Ready, and after its press the button stays disabled until the next beat or a refusal. A battle has no Un-ready.</para>
/// <para>When to use: Each frame during a battle.</para>
/// <para>Expected outcome: An enabled state carries <see cref="ReadyPress.NextBeat"/>, never a turn press.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleReady
{
    /// <summary>Gives the button's state.</summary>
    /// <param name="input">The facts.</param>
    public static ReadyState Of(BattleReadyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Watching)
        {
            return new ReadyState(ReadyMode.Playback, BattleWatchText.ReadyLine, null, false, ReadyPress.None);
        }

        if (input.Stage != BattleStage.Planning)
        {
            return new ReadyState(ReadyMode.Playback, "Ready", null, false, ReadyPress.None);
        }

        if (input.IsParty && input.Pressed && input.PlanningParties == 0)
        {
            // The press was sent and the host resolves the beat. Nobody plans, so there is no wait to show.
            return new ReadyState(ReadyMode.Playback, "Ready", null, false, ReadyPress.None);
        }

        if (input.Pressed || input.PlanningParties > 0)
        {
            return new ReadyState(ReadyMode.AiThinking, ReadyState.AiWait(input.AiWaitSeconds, input.PlanningParties), null, false, ReadyPress.None);
        }

        return new ReadyState(ReadyMode.NextTurn, "Ready", null, true, ReadyPress.NextBeat);
    }
}
