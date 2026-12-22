using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;

namespace AgentWars.Godot.Battles;

/// <summary>What the replay of a battle's beats may ask of the battle screen.</summary>
/// <remarks>
/// <para>Purpose: The beat replay draws past beats on the battle's own scene, so it needs the scene, a way to make a unit board, a way to draw a past view without changing what the screen shows live, and a way to draw the live view again. The host keeps its fields private and hands out these lambdas.</para>
/// <para>When to use: Made by <see cref="BattleHost"/> and read through its <c>Replay</c> property by the live replay.</para>
/// <para>Expected outcome: Every member works only while a battle scene is on screen. <see cref="ShowPast"/> never changes the shown view, the board or the human battle, and <see cref="RedrawLive"/> brings them back.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record BeatReplayLinks
{
    /// <summary>Gets the scene on screen, or null.</summary>
    public required Func<BattleMap?> Scene { get; init; }

    /// <summary>Gets the live battle view on screen, or null.</summary>
    public required Func<BattleView?> Shown { get; init; }

    /// <summary>Gets the maker of the unit board of a view, as the newest world view's seats see the units.</summary>
    public required Func<BattleView, BattleUnitBoard> BoardOf { get; init; }

    /// <summary>Gets the drawing of a past view on the scene and in the header, which leaves the live view, its board and the order drafts alone. The flag says whether the beat that led to it plays back.</summary>
    public required Action<BattleView, BattleUnitBoard, bool> ShowPast { get; init; }

    /// <summary>Gets the drawing of the live view again, with the order drafts.</summary>
    public required Action RedrawLive { get; init; }

    /// <summary>Gets the test of whether a replay may start: the scene is on screen, the stage is planning, no ending shows, no update waits and Ready was not pressed.</summary>
    public required Func<bool> CanStart { get; init; }

    /// <summary>Gets the test of whether the battle scene is on screen for this client.</summary>
    public required Func<bool> InBattleScene { get; init; }

    /// <summary>Gets the maker of a player for the dice chips, which the replay advances on its own.</summary>
    public required Func<BattlePlayer> NewPlayer { get; init; }

    /// <summary>Gets the call that tells the battle that Escape is already used, so the same press does not leave a watched battle.</summary>
    public required Action EscapeUsed { get; init; }
}
