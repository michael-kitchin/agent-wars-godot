namespace AgentWars.Presentation.Tooltips;

/// <summary>The kinds of order that a reticle button aims.</summary>
/// <remarks>
/// <para>Purpose: Chooses the sentences of an aim button.</para>
/// <para>When to use: Pass to <see cref="ControlTips.Aim"/>.</para>
/// <para>Expected outcome: One value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AimTipKind
{
    /// <summary>A ranged attack.</summary>
    /// <remarks>
    /// <para>Purpose: Fire.</para>
    /// <para>When to use: For a selection that can fire.</para>
    /// <para>Expected outcome: The ranged sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Ranged,

    /// <summary>An air strike.</summary>
    /// <remarks>
    /// <para>Purpose: Strike.</para>
    /// <para>When to use: For an all-air selection.</para>
    /// <para>Expected outcome: The strike sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Strike,

    /// <summary>A missile launch.</summary>
    /// <remarks>
    /// <para>Purpose: Launch.</para>
    /// <para>When to use: For a selection of missiles.</para>
    /// <para>Expected outcome: The launch sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Launch,

    /// <summary>An air drop.</summary>
    /// <remarks>
    /// <para>Purpose: Drop.</para>
    /// <para>When to use: For air units that carry infantry.</para>
    /// <para>Expected outcome: The drop sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AirDrop,
}
