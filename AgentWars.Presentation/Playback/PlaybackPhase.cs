using AgentWars.Core.Turns;

namespace AgentWars.Presentation.Playback;

/// <summary>The start of every stage of one turn's playback.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's <c>resolutionPlaybackPhase.ts</c> and <c>resolutionPlaybackTiming.ts</c>, with sight cues left out and the missile stage added in front. Each stage that has something to show lasts <see cref="StageMs"/>, and one with nothing to show lasts no time.</para>
/// <para>When to use: Built once per playback by <see cref="PlaybackScript"/>, and read by it for every moment.</para>
/// <para>Expected outcome: Start times that never decrease, in the order missiles, air outbound, air combat, air casualties, air return, ranged combat, ranged casualties, movement, melee combat, melee casualties.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlaybackPhase
{
    /// <summary>How long one stage lasts, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>RESOLUTION_STAGE_MS</c>.</para>
    /// <para>When to use: By every timing rule of the playback.</para>
    /// <para>Expected outcome: 1,500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double StageMs = 1500;

    /// <summary>Works out the stages of a playback.</summary>
    /// <remarks>
    /// <para>Purpose: A stage has time only when the playback has rows for it.</para>
    /// <para>When to use: At the start of a playback.</para>
    /// <para>Expected outcome: A phase whose <see cref="TotalMs"/> is zero when nothing happens.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the playback is null.</para>
    /// </remarks>
    /// <param name="playback">What the seat may watch of the turn.</param>
    public PlaybackPhase(TurnPlayback playback)
    {
        ArgumentNullException.ThrowIfNull(playback);
        double clock = 0;
        MissileStart = clock;
        clock += Length(!playback.Launches.IsDefaultOrEmpty);
        AirOutboundStart = clock;
        clock += Length(!playback.Flights.IsDefaultOrEmpty);
        AirCombatStart = clock;
        clock += Length(!playback.AirDice.IsDefaultOrEmpty);
        AirCasualtyStart = clock;
        clock += Length(HasLoss(playback, PlaybackStage.Air));
        AirReturnStart = clock;
        clock += Length(playback.Flights.Any(flight => flight.Returns));
        RangedCombatStart = clock;
        clock += Length(!playback.Shots.IsDefaultOrEmpty || !playback.RangedDice.IsDefaultOrEmpty);
        RangedCasualtyStart = clock;
        clock += Length(HasLoss(playback, PlaybackStage.Ranged));
        MovementStart = clock;
        clock += Length(!playback.Moves.IsDefaultOrEmpty);
        MeleeCombatStart = clock;
        clock += Length(!playback.MeleeDice.IsDefaultOrEmpty);
        MeleeCasualtyStart = clock;
        clock += Length(HasLoss(playback, PlaybackStage.Melee));
        TotalMs = clock;
    }

    /// <summary>When the missile stage starts.</summary>
    /// <remarks>
    /// <para>Purpose: Launches fly and land in this stage, and their losses stand until it ends.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: Always 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MissileStart { get; }

    /// <summary>When air units fly out.</summary>
    /// <remarks>
    /// <para>Purpose: Start of the outbound flights.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: A time in milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double AirOutboundStart { get; }

    /// <summary>When air combat shows.</summary>
    /// <remarks>
    /// <para>Purpose: Start of the air combat marks and dice.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: A time in milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double AirCombatStart { get; }

    /// <summary>When air casualties show.</summary>
    /// <remarks>
    /// <para>Purpose: Start of the loss marks of air units.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: A time in milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double AirCasualtyStart { get; }

    /// <summary>When surviving air units fly home.</summary>
    /// <remarks>
    /// <para>Purpose: Start of the return flights.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: A time in milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double AirReturnStart { get; }

    /// <summary>When ranged combat shows.</summary>
    /// <remarks>
    /// <para>Purpose: Start of the shot lines and ranged dice. Also the end of the air stages.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: A time in milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double RangedCombatStart { get; }

    /// <summary>When ranged casualties show.</summary>
    /// <remarks>
    /// <para>Purpose: Start of the loss marks of ranged fire.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: A time in milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double RangedCasualtyStart { get; }

    /// <summary>When units glide.</summary>
    /// <remarks>
    /// <para>Purpose: Start of the movement stage.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: A time in milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MovementStart { get; }

    /// <summary>When melee combat shows.</summary>
    /// <remarks>
    /// <para>Purpose: Start of the melee marks and dice. Also the end of movement.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: A time in milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MeleeCombatStart { get; }

    /// <summary>When melee casualties show.</summary>
    /// <remarks>
    /// <para>Purpose: Start of the loss marks of melee and of losses after the last combat step.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: A time in milliseconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MeleeCasualtyStart { get; }

    /// <summary>When the last stage ends.</summary>
    /// <remarks>
    /// <para>Purpose: The end of the stages. Dice chips may outlast it.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: Zero when the playback has nothing to show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double TotalMs { get; }

    /// <summary>When missile losses stand until.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the missile stage.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: The start of the air outbound stage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MissileEnd => AirOutboundStart;

    /// <summary>When air units are home again.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the air stages.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: The start of ranged combat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double AirEnd => RangedCombatStart;

    /// <summary>When movement ends.</summary>
    /// <remarks>
    /// <para>Purpose: Units that changed without a move row switch then.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: The start of melee combat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double MovementEnd => MeleeCombatStart;

    /// <summary>When a loss of a stage stops being drawn.</summary>
    /// <remarks>
    /// <para>Purpose: A lost unit stands until the casualty time of its stage ends.</para>
    /// <para>When to use: By the script.</para>
    /// <para>Expected outcome: The end of the stage's casualty time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stage">The stage of the loss.</param>
    public double LossEnd(PlaybackStage stage) => stage switch
    {
        PlaybackStage.Missiles => MissileEnd,
        PlaybackStage.Air => AirReturnStart,
        PlaybackStage.Ranged => MovementStart,
        PlaybackStage.Movement => MovementEnd,
        _ => TotalMs,
    };

    /// <summary>Gives how far a stage has run.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>progressAtStage</c>.</para>
    /// <para>When to use: For anything that glides or draws in over a stage.</para>
    /// <para>Expected outcome: 0 before the stage, 1 after it, and a fraction inside it. A stage of no length gives 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="elapsed">The time since the playback started.</param>
    /// <param name="start">The stage's start.</param>
    /// <param name="end">The stage's end.</param>
    public static double Progress(double elapsed, double start, double end)
    {
        if (elapsed < start)
        {
            return 0;
        }

        return end <= start || elapsed >= end ? 1 : (elapsed - start) / (end - start);
    }

    /// <summary>Gives the length of a stage.</summary>
    /// <remarks>
    /// <para>Purpose: A stage with nothing to show takes no time.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: 0 or <see cref="StageMs"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="has">Whether the stage has something to show.</param>
    private static double Length(bool has) => has ? StageMs : 0;

    /// <summary>Tells whether a stage has a loss.</summary>
    /// <remarks>
    /// <para>Purpose: Casualty time exists only for stages that lose units.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: True when a loss row names the stage. Melee also takes the losses after the last combat step, which carry that stage.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playback">The playback.</param>
    /// <param name="stage">The stage.</param>
    private static bool HasLoss(TurnPlayback playback, PlaybackStage stage) => playback.Losses.Any(loss => loss.Stage == stage);
}
