namespace AgentWars.Presentation.Commanders;

/// <summary>The colour of the dot in the footer's status line.</summary>
/// <remarks>
/// <para>Purpose: The reference's dot is grey while planning is off, teal while it is on, and rose while a commander plans.</para>
/// <para>When to use: By <see cref="CommandersModel.Dot"/> and the footer.</para>
/// <para>Expected outcome: One value for each colour.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum CommanderFooterDot
{
    /// <summary>Planning is off: grey.</summary>
    Off,

    /// <summary>Planning is on, or the built-in commanders play: teal.</summary>
    On,

    /// <summary>A commander plans: rose.</summary>
    Planning,
}
