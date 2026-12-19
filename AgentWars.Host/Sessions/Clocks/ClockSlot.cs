namespace AgentWars.Host.Sessions.Clocks;

/// <summary>Which of the session's countdowns an event belongs to.</summary>
/// <remarks>
/// <para>Purpose: The session runs several countdowns at once on its own clock, and an elapsed event must find the one that made it.</para>
/// <para>When to use: In <see cref="ClockElapsed"/> and when a <see cref="SessionClock"/> is made.</para>
/// <para>Expected outcome: One value for each countdown.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal enum ClockSlot
{
    /// <summary>The time to plan a turn.</summary>
    Turn,

    /// <summary>The wait for every player's playback before the turn clock starts.</summary>
    PlaybackWait,

    /// <summary>The five seconds in which seats answer for their draft orders after the turn clock ran out.</summary>
    TurnDrafts,

    /// <summary>The time to order a beat.</summary>
    Beat,

    /// <summary>The five seconds in which parties answer for their draft orders after the beat clock ran out.</summary>
    BeatDrafts,

    /// <summary>The time to answer a battle offer.</summary>
    Offer,

    /// <summary>The two minutes after a question about a dropped player opened, before other seated players may answer it on a dedicated host.</summary>
    AnswerWindow,
}
