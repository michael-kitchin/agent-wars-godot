namespace AgentWars.Presentation.Battles;

/// <summary>Decides the state of the Exit Battle button.</summary>
/// <remarks>
/// <para>Purpose: As in Electron, the button stays enabled while the commanders plan and after Ready was pressed, so a watcher can leave during a long model call.</para>
/// <para>When to use: Each frame during a battle.</para>
/// <para>Expected outcome: Disabled while the battle opens, plays a beat or closes, and hidden while the result shows. A watcher's button only goes back to the world map, so it works in every stage but the result.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleExit
{
    /// <summary>Tells whether the button can be pressed.</summary>
    /// <param name="stage">Where the battle is.</param>
    public static bool IsEnabled(BattleStage stage, bool watching = false) => watching ? stage != BattleStage.Result : stage == BattleStage.Planning;

    /// <summary>Tells whether the button shows.</summary>
    /// <param name="stage">Where the battle is.</param>
    public static bool IsVisible(BattleStage stage) => stage != BattleStage.Result;
}
