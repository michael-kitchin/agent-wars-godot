namespace AgentWars.Host.Commanders;

/// <summary>The sentences that the activity log shows when planning stops.</summary>
/// <remarks>
/// <para>Purpose: The reference writes one ordinary line, and only when the stop ended a call.</para>
/// <para>When to use: By the session when Stop, a change of a commander or a cancel ends a consultation.</para>
/// <para>Expected outcome: The reference's sentences.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class StopSentences
{
    /// <summary>Planning was turned off.</summary>
    public const string StopTurnedOff = "Opponent planning stopped: Stop was turned off.";

    /// <summary>A model, a key, an effort or a provider changed.</summary>
    public const string ModelChanged = "Opponent planning stopped: the model changed.";

    /// <summary>One commander was cancelled.</summary>
    public const string Cancelled = "Opponent planning stopped.";
}
