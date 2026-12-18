namespace AgentWars.Host.Recording;

/// <summary>The type names of the events that the recorder writes.</summary>
/// <remarks>
/// <para>Purpose: Names that the reference has too are the reference's. The others follow the same form.</para>
/// <para>When to use: When an event is recorded or read.</para>
/// <para>Expected outcome: Frozen names, because files hold them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RecordTypes
{
    /// <summary>A new match began.</summary>
    /// <remarks>
    /// <para>Purpose: Names the first event of a new match's file.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>match_started</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MatchStarted = "match_started";

    /// <summary>A saved match was opened again.</summary>
    /// <remarks>
    /// <para>Purpose: Marks where a load went on from the file.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>match_loaded</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MatchLoaded = "match_loaded";

    /// <summary>A seat committed its orders.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what each seat ordered.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>orders_committed</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OrdersCommitted = "orders_committed";

    /// <summary>The strategic turn resolved.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the whole playback with its dice.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>strategic_resolution</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StrategicResolution = "strategic_resolution";

    /// <summary>What one seat was shown of the resolved turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each seat's own playback and report.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>seat_playback</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SeatPlayback = "seat_playback";

    /// <summary>A tactical battle opened.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the start of a battle.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>battle_started</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BattleStarted = "battle_started";

    /// <summary>A seat was handed to an AI commander while the match waited.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps who stopped playing, and when.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>seat_handed_over</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SeatHandedOver = "seat_handed_over";

    /// <summary>A model run's summary.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what a consultation cost and how it ended, with no prompt or reply.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>consultation</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Consultation = "consultation";

    /// <summary>A record that could not be written.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the place of a record that must not be written, such as an exchange that still held the key.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>record_failed</c>, as the storage's own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RecordFailed = "record_failed";

    /// <summary>The sight lines one AI seat drew at the start of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what each AI seat could see at planning time, whoever watched.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>sight_cues</c>, with the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SightCues = "sight_cues";

    /// <summary>A request and reply, kept only in full-detail mode.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every prompt and reply of a full-detail match, with the key taken out.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>consultation_exchange</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ConsultationExchange = "consultation_exchange";

    /// <summary>The random draws since the last step, kept only in full-detail mode.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a step be played again with the same dice.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>random_draws</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RandomDraws = "random_draws";

    /// <summary>A match ended by its victory rule.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the result with each seat's place and tally.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>match_ended</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MatchEnded = "match_ended";

    /// <summary>The orders of one party for one beat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what each party ordered in a beat.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>tactical_orders_committed</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TacticalOrdersCommitted = "tactical_orders_committed";

    /// <summary>A beat resolved.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the beat's playback with its dice.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>tactical_resolution</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TacticalResolution = "tactical_resolution";

    /// <summary>A battle ended.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the reason and the destroyed parents.</para>
    /// <para>When to use: When it is written or searched for.</para>
    /// <para>Expected outcome: <c>battle_ended</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BattleEnded = "battle_ended";
}
