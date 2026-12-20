namespace AgentWars.Presentation.Players;

/// <summary>How serious a banner is.</summary>
/// <remarks>
/// <para>Purpose: Lets the screen pick the dot's color.</para>
/// <para>When to use: In a <see cref="Banner"/>.</para>
/// <para>Expected outcome: Bad news, a warning or information.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BannerTone
{
    /// <summary>Something is wrong, shown in red.</summary>
    Alert,

    /// <summary>Time is short or the match waits, shown in amber.</summary>
    Warning,

    /// <summary>For information, shown in the accent color.</summary>
    Info,
}
