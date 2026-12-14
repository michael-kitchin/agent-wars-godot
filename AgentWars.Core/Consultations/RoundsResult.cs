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
    public bool Exhausted => Content is null && Error is null;

    public static RoundsResult Final(string content, bool afterRoundCap) => new(content, afterRoundCap, null);

    public static RoundsResult Fail(string error) => new(null, false, error);

    public static RoundsResult OutOfBudget() => new(null, false, null);
}
