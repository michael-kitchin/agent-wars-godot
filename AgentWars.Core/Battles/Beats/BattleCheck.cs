namespace AgentWars.Core.Battles.Beats;

/// <summary>The answer of an order check in a battle: allowed, or refused with a reason.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>TacticalValidationResult</c>.</para>
/// <para>When to use: As the result of every battle order check that gives a reason.</para>
/// <para>Expected outcome: <see cref="Valid"/> or a refusal whose reason is the text shown to the side.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reason">The reason for a refusal, or null when the order is allowed.</param>
public readonly record struct BattleCheck(string? Reason)
{
    /// <summary>Gets the answer of an allowed order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalValidResult</c>.</para>
    /// <para>When to use: When a check passes.</para>
    /// <para>Expected outcome: A check without a reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static BattleCheck Valid => default;

    /// <summary>Gets a value saying whether the order is allowed.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the check as the reference's <c>valid</c> field.</para>
    /// <para>When to use: When a caller branches on the answer.</para>
    /// <para>Expected outcome: True when there is no reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsValid => Reason is null;

    /// <summary>Gives the answer of a refused order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalInvalidResult</c>.</para>
    /// <para>When to use: When a check fails.</para>
    /// <para>Expected outcome: A check with the reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The text shown to the side.</param>
    public static BattleCheck Invalid(string reason) => new(reason);
}
