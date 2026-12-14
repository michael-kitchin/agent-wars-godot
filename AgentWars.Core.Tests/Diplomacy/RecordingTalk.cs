using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>A match in which one commander talks on turn 5.</summary>
/// <remarks>
/// <para>Purpose: Ports the setup of <c>sideAgreementTalkPersistence.test.ts</c>: one human and two AI seats, the entries of a reply applied one reply after another.</para>
/// <para>When to use: Make one for each test.</para>
/// <para>Expected outcome: The state after each reply, and the changes recorded so far.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class RecordingTalk
{
    /// <summary>The human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Names seat 1.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SeatId Human { get; } = new(1);

    /// <summary>The commander that talks.</summary>
    /// <remarks>
    /// <para>Purpose: Names seat 2.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SeatId Own { get; } = new(2);

    /// <summary>The other AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Names seat 3.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: Seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static SeatId Other { get; } = new(3);

    /// <summary>The match as it stands.</summary>
    /// <remarks>
    /// <para>Purpose: Changes with each reply.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A match on turn 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchState State { get; set; }

    /// <summary>Every change recorded so far.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test read the previous status of each.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The changes in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<AgreementRecorded> Recorded { get; } = [];

    /// <summary>The hex codes of the map.</summary>
    /// <remarks>
    /// <para>Purpose: Zones are given as codes.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The codes of western Europe.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapCodes Codes { get; }

    /// <summary>Starts a talk.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a match with the seats and sets it to turn 5.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A talk with no agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RecordingTalk()
    {
        State = DiplomacyMatches.Match(SeatKind.Human, SeatKind.Ai, SeatKind.Ai) with { TurnNumber = 5 };
        Codes = MapCodes.For(StoredStates.Map("western_europe"));
    }

    /// <summary>Two cells of the map that have codes.</summary>
    /// <remarks>
    /// <para>Purpose: The zone cases need real codes.</para>
    /// <para>When to use: By the zone cases.</para>
    /// <para>Expected outcome: The first two land cells in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static (HexCell First, HexCell Second) Cells()
    {
        HexCell[] cells = [.. StoredStates.Map("western_europe").Hexes.Keys.Order().Take(2)];
        return (cells[0], cells[1]);
    }

    /// <summary>Builds one entry.</summary>
    /// <remarks>
    /// <para>Purpose: Starts from a new active non-aggression entry with the other AI seat that ends on turn 8.</para>
    /// <para>When to use: In every test.</para>
    /// <para>Expected outcome: An entry that each test changes with <c>with</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static OfferedAgreement Entry() => new()
    {
        Id = 0,
        With = Other,
        Kind = AgreementKind.NonAggression,
        Terms = "No strikes.",
        ZoneCodes = [],
        EndTurn = 8,
        Status = AgreementStatus.Active,
        Intent = AgreementIntent.Keep,
        Reason = "Quiet.",
    };

    /// <summary>Builds entries that differ only in their terms.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the room with one side without sending an entry twice.</para>
    /// <para>When to use: In the per-side limit cases.</para>
    /// <para>Expected outcome: <paramref name="count"/> entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">How many.</param>
    public static OfferedAgreement[] Distinct(int count) => [.. Enumerable.Range(1, count).Select(index => Entry() with { Terms = $"Term {index}." })];

    /// <summary>Records the entries of a reply.</summary>
    /// <remarks>
    /// <para>Purpose: Applies them for the commander and keeps the new state and the changes.</para>
    /// <para>When to use: In every test.</para>
    /// <para>Expected outcome: The result, with the state already stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entries">The entries.</param>
    /// <param name="limits">The limits, or null for none.</param>
    /// <param name="sources">The random sources.</param>
    public AgreementRecordResult Persist(IReadOnlyList<OfferedAgreement> entries, AgreementLimitSet? limits = null, IRandomSources? sources = null)
    {
        AgreementRecordResult result = AgreementRecording.Record(State, Codes, Own, entries, limits, sources ?? new CountingSources(0));
        State = result.State;
        Recorded.AddRange(result.Recorded);
        return result;
    }

    /// <summary>Lists the commander's agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Reads them in number order.</para>
    /// <para>When to use: After a reply.</para>
    /// <para>Expected outcome: The agreements.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SideAgreement> Rows() => AgreementRecords.ForSeat(State.Diplomacy, Own);

    /// <summary>Lists the commander's agreements as short facts.</summary>
    /// <remarks>
    /// <para>Purpose: One line of kind, partner and status for each.</para>
    /// <para>When to use: After a reply.</para>
    /// <para>Expected outcome: The lines in number order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string[] Lines() => [.. Rows().Select(row => $"{AgreementNames.Of(row.Kind)} {row.Counterpart} {AgreementNames.Of(row.Status)}")];

    /// <summary>Takes a seat out of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the seat as knocked out on the current turn.</para>
    /// <para>When to use: When a case needs a partner that left.</para>
    /// <para>Expected outcome: Nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void KnockOut(SeatId seat) => State = DiplomacyMatches.KnockOut(State, seat);

    /// <summary>Builds the limits of this match for the given choices.</summary>
    /// <remarks>
    /// <para>Purpose: A commander here has two other sides. Unlimited for every kind not named.</para>
    /// <para>When to use: In the limit cases.</para>
    /// <para>Expected outcome: The caps and the one-per-side kinds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options with the choices.</param>
    public static AgreementLimitSet LimitsFor(AgreementOptions options) => new(AgreementCapRules.Caps(options, 2), AgreementCapRules.OnePerSideKinds(options));

    /// <summary>The limits under which non-aggression is exclusive.</summary>
    /// <remarks>
    /// <para>Purpose: Used by most limit cases.</para>
    /// <para>When to use: In the limit cases.</para>
    /// <para>Expected outcome: Limits with one partner for non-aggression and unlimited for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static AgreementLimitSet ExclusivePacts { get; } = LimitsFor(AgreementOptionsText.UnlimitedOptions with { NonAggression = AgreementAllowance.Exclusive });
}
