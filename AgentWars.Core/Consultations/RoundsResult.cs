namespace AgentWars.Core.Consultations;

/// <summary>How the rounds of a consultation ended.</summary>
/// <remarks>
/// <para>Purpose: Tells the consultation whether it has a final reply, failed or ran out of budget.</para>
/// <para>When to use: Returned by the tool loop and its final round.</para>
/// <para>Expected outcome: Exactly one of a reply, an error or an exhausted budget.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Content">The final reply text, or null.</param>
/// <param name="AfterRoundCap">Whether the reply came from the final round after the tool-round limit.</param>
/// <param name="Error">The reason of a failure, or null.</param>
internal sealed record RoundsResult(string? Content, bool AfterRoundCap, string? Error)
{
    /// <summary>Whether the budget ran out with no orders.</summary>
    /// <remarks>
    /// <para>Purpose: Such a consultation counts as held, with an empty plan, and does not count as failed.</para>
    /// <para>When to use: After the rounds.</para>
    /// <para>Expected outcome: True when there is neither a reply nor an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Exhausted => Content is null && Error is null;

    /// <summary>Makes the result of a final reply.</summary>
    /// <remarks>
    /// <para>Purpose: Names the case.</para>
    /// <para>When to use: When the model gave its orders.</para>
    /// <para>Expected outcome: A result with the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The text of the reply.</param>
    /// <param name="afterRoundCap">Whether it came from the final round.</param>
    public static RoundsResult Final(string content, bool afterRoundCap) => new(content, afterRoundCap, null);

    /// <summary>Makes the result of a failure.</summary>
    /// <remarks>
    /// <para>Purpose: Names the case.</para>
    /// <para>When to use: When a call failed, the time ran out or the caller canceled.</para>
    /// <para>Expected outcome: A result with the error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="error">The reason.</param>
    public static RoundsResult Fail(string error) => new(null, false, error);

    /// <summary>Makes the result of an exhausted budget.</summary>
    /// <remarks>
    /// <para>Purpose: Names the case.</para>
    /// <para>When to use: When the final round gave no orders.</para>
    /// <para>Expected outcome: A result with neither a reply nor an error.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static RoundsResult OutOfBudget() => new(null, false, null);
}
