namespace AgentWars.Presentation.Replay;

/// <summary>What the steps of a replay are.</summary>
/// <remarks>
/// <para>Purpose: The replay panel words its label, field and slider by the kind of step.</para>
/// <para>When to use: By <see cref="ReplayPanelModel.Of"/>.</para>
/// <para>Expected outcome: Turns on the world map, beats inside a battle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ReplayNoun
{
    /// <summary>The steps are turns of the world map.</summary>
    Turn,

    /// <summary>The steps are beats of a battle.</summary>
    Beat,
}
