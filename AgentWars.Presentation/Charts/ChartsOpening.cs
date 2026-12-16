namespace AgentWars.Presentation.Charts;

/// <summary>The rule for when the charts dialog may open.</summary>
/// <remarks>
/// <para>Purpose: Ports chartsDialogMayOpen. The dialog opens while a match is loaded and no dialog that needs a choice is open. In the port those dialogs are the knocked-out dialog, the match-stopped dialog, a confirm dialog, the Game Options popover, a commander popover and the Settings dialog. The new-game screen over a running or finished match does not block it, because the reference lists "New game over a running match" and "Game over" among the places the dialog opens.</para>
/// <para>When to use: By the Godot host of the dialog, for the C key and for the game menu.</para>
/// <para>Expected outcome: A pure function.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ChartsOpening
{
    /// <summary>Tells whether the dialog may open.</summary>
    /// <remarks>
    /// <para>Purpose: One decision for the key and the menu.</para>
    /// <para>When to use: Before opening.</para>
    /// <para>Expected outcome: True only with a match loaded and no blocking dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="matchLoaded">Whether a match, or a recording, is loaded.</param>
    /// <param name="blockingDialogOpen">Whether a dialog that needs a choice is showing.</param>
    /// <returns>Whether it may open.</returns>
    public static bool MayOpen(bool matchLoaded, bool blockingDialogOpen) => matchLoaded && !blockingDialogOpen;
}
