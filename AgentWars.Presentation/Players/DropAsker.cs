namespace AgentWars.Presentation.Players;

/// <summary>Who the drop dialog opens for.</summary>
/// <remarks>
/// <para>Purpose: The two cases of the dialog.</para>
/// <para>When to use: In a <see cref="DropDialogInput"/>.</para>
/// <para>Expected outcome: The player in control, or another player after the wait on a dedicated host.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum DropAsker
{
    /// <summary>The player in control answers.</summary>
    Control,

    /// <summary>Another player answers, because the host did not for 2 minutes.</summary>
    OtherAfterWait,
}
