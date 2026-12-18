using AgentWars.Core.Battles;
using AgentWars.Core.Views;
using AgentWars.Presentation.Map;

namespace AgentWars.Godot.Battles;

/// <summary>Decides when the picture of a launch match with battles may be taken.</summary>
/// <remarks>
/// <para>Purpose: With <c>match=</c>, <c>screenshot=</c> and a battle mode, the client takes the picture when the first battle has played one beat and waits for the next, and fails when turn 40 comes without one. With <c>load=</c>, it waits for the scene of a battle that the file left open.</para>
/// <para>When to use: One for each match, used by <see cref="BattleHost"/>.</para>
/// <para>Expected outcome: Every question is answered "no wait" unless the launch options asked for a battle's picture.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="options">The launch options.</param>
internal sealed class BattlePicture(MapLaunchOptions options)
{
    /// <summary>The turn at which the wait gives up.</summary>
    private const int GiveUpTurn = 40;

    /// <summary>Whether the launch options want a picture of a battle.</summary>
    public bool Waits => options.Screenshot is not null && options.Match is not null && options.Battles.Mode != AiOnlyBattles.None;

    /// <summary>Tells whether the picture may be taken.</summary>
    /// <remarks>
    /// <para>Purpose: The picture needs a still battle that has played a beat.</para>
    /// <para>When to use: By the match screen, until the picture is taken.</para>
    /// <para>Expected outcome: True when no battle is wanted or open, when the battle of a loaded match stands still, and otherwise when a battle at beat 2 or later stands still.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">The battle view on screen, or null.</param>
    /// <param name="still">Whether the scene is open and no beat plays.</param>
    /// <param name="expected">Whether a battle is open that this client shows.</param>
    public bool IsReady(BattleView? shown, bool still, bool expected) =>
        options.Load is not null ? !expected || (still && shown is not null) : !Waits || (still && shown is { Beat: >= 2 });

    /// <summary>Tells whether the wait has run out.</summary>
    /// <remarks>
    /// <para>Purpose: The screenshot fails instead of waiting for a battle that never comes.</para>
    /// <para>When to use: By the match screen, until the picture is taken.</para>
    /// <para>Expected outcome: True when turn 40 has come and the picture is not ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The newest world view, or null.</param>
    /// <param name="ready">Whether the picture may be taken.</param>
    public bool HasFailed(MatchView? world, bool ready) => Waits && !ready && world is { TurnNumber: >= GiveUpTurn };

    /// <summary>Tells whether the automatic presses stop so that the picture can settle.</summary>
    /// <remarks>
    /// <para>Purpose: The picture waits for a still scene, and presses that go on by themselves would never let it settle.</para>
    /// <para>When to use: Before an automatic press of a beat.</para>
    /// <para>Expected outcome: True from the beat that is the first with a beat behind it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shown">The battle view on screen.</param>
    public bool HoldsPresses(BattleView shown) => Waits && shown.Beat >= 2;
}
