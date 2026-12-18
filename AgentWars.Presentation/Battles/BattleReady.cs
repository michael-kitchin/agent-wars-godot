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
    /// <summary>Whether the viewer only watches, and so cannot press Ready.</summary>
    public bool Watching { get; init; }
}

/// <summary>Gives the state of the Ready button during a battle.</summary>
/// <remarks>
/// <para>Purpose: Ready follows Electron: disabled while a beat opens, plays or closes, and while a model-led party plans. A scripted party gives no mark, so a missing mark never locks the button.</para>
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
        if (input.Stage != BattleStage.Planning || input.Watching)
        {
            return new ReadyState(ReadyMode.Playback, "Ready", null, false, ReadyPress.None);
        }

        if (input.Pressed || input.PlanningParties > 0)
        {
            return new ReadyState(ReadyMode.AiThinking, ReadyState.AiWait(input.AiWaitSeconds, input.PlanningParties), null, false, ReadyPress.None);
        }

        return new ReadyState(ReadyMode.NextTurn, "Ready", null, true, ReadyPress.NextBeat);
    }
}
