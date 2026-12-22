namespace AgentWars.Godot.Replay;

/// <summary>Remembers whether Follow units is on, for the replay of turns and of a battle's beats alike.</summary>
/// <remarks>
/// <para>Purpose: The reference keeps one setting for both replays, so the player's choice carries from the world map into a battle and back.</para>
/// <para>When to use: Read when a replay panel is built, written when the toggle is pressed.</para>
/// <para>Expected outcome: Off at the start of the program, and kept until it closes. It is not saved.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReplayFollow
{
    /// <summary>Gets or sets whether Follow units is on.</summary>
    public static bool On { get; set; }
}
