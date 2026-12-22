using Godot;

namespace AgentWars.Godot.Replay;

/// <summary>Joins the replay panel's presses to a player.</summary>
/// <remarks>
/// <para>Purpose: The replay of a recording and the replay over a match are driven by the same panel, so the presses reach the player the same way.</para>
/// <para>When to use: When a panel and a player are made.</para>
/// <para>Expected outcome: Each press calls the player, and the grip and Follow units tell the caller.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReplayPanelLinks
{
    /// <summary>Connects the panel's events to the player.</summary>
    /// <remarks>
    /// <para>Purpose: Rewind, the step buttons, Fast forward, Play, the slider and the turn field go to the player.</para>
    /// <para>When to use: Once for each panel and player.</para>
    /// <para>Expected outcome: A press moves the player. The caller is told of a drag of the grip and of Follow units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="panel">The panel.</param>
    /// <param name="player">The player.</param>
    /// <param name="dragged">Called with the movement of a drag of the grip.</param>
    /// <param name="followed">Called when Follow units is switched.</param>
    public static void Connect(ReplayPanel panel, ReplayPlayer player, Action<Vector2> dragged, Action<bool> followed)
    {
        panel.RewindPressed += () => player.GoTo(0);
        panel.StepBackPressed += () => player.GoTo(player.Position.Index - 1);
        panel.StepForwardPressed += () => player.GoTo(player.Position.Index + 1);
        panel.FastForwardPressed += () => player.GoTo(player.Position.StepCount - 1);
        panel.PlayPressed += player.TogglePlay;
        panel.SliderPressed += _ => player.SliderPressed();
        panel.SliderMoved += player.SliderMoved;
        panel.SliderReleased += player.SliderReleased;
        panel.SliderKeyed += player.SliderKeyed;
        panel.TurnEntered += player.GoTo;
        panel.GripDragged += dragged;
        panel.FollowToggled += on =>
        {
            player.Follow = on;
            followed(on);
        };
    }
}
