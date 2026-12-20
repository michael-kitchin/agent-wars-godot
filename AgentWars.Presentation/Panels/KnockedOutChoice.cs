namespace AgentWars.Presentation.Panels;

/// <summary>What <see cref="KnockedOutChoices"/> decided for one seat.</summary>
/// <remarks>
/// <para>Purpose: Carries the four answers to the screens.</para>
/// <para>When to use: Read it after each view.</para>
/// <para>Expected outcome: All false for a seat that is still in.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsOut">Whether the seat is knocked out in a match that goes on.</param>
/// <param name="OthersStillPlay">Whether another human seat is still in.</param>
/// <param name="WatchesEverySide">Whether the client asks the host to show every side, and the View as picker is shown.</param>
/// <param name="MayWrite">Whether the player may write to anyone. The host's view says so.</param>
public sealed record KnockedOutChoice(bool IsOut, bool OthersStillPlay, bool WatchesEverySide, bool MayWrite)
{
    /// <summary>Whether the View as picker is shown.</summary>
    /// <remarks>
    /// <para>Purpose: The picker belongs to a player who watches every side, and to nobody else.</para>
    /// <para>When to use: When the top bar is built.</para>
    /// <para>Expected outcome: The same as <see cref="WatchesEverySide"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ShowsViewPicker => WatchesEverySide;
}
