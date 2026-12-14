using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>Records the agreement entries of one commander's reply.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>persistTalkAgreements</c>. The order matters: changes to agreements the commander already holds come first, then the limits choose among the new entries with one draw, then the new entries are stored one after another.</para>
/// <para>When to use: When a commander's reply has been parsed and its messages stored.</para>
/// <para>Expected outcome: A new state, the counts, the entries that the limits refused, and the changes in the order they were made.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementRecording
{
    /// <summary>Records the entries of one reply.</summary>
    /// <remarks>
    /// <para>Purpose: A new entry equal to an open one counts as a change of it, an active agreement never goes back to proposed, and the game closes an agreement that a newer one replaces. With limits the draw is made exactly once, even when nothing has to be left out; without limits nothing is drawn.</para>
    /// <para>When to use: After the messages of a reply are stored.</para>
    /// <para>Expected outcome: The result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="codes">The hex codes of the map, for zones.</param>
    /// <param name="seat">The commander.</param>
    /// <param name="entries">The agreement entries of its reply.</param>
    /// <param name="limits">The limits read once for the round, or null for none.</param>
    /// <param name="random">The random sources, for the one draw.</param>
    public static AgreementRecordResult Record(MatchState state, MapCodes codes, SeatId seat, IReadOnlyList<OfferedAgreement> entries, AgreementLimitSet? limits, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(codes);
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(random);
        GameLog.Debug("Recording {0} agreement entries of {1} on turn {2}", entries.Count, seat, state.TurnNumber);
        var session = new Session(state, ZoneCodeTranslator.For(codes), seat, limits);
        return session.Run(entries, random);
    }

    /// <summary>The work of one reply.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the diplomacy as it changes while the entries are applied one after another, as the stored table did.</para>
    /// <para>When to use: By <see cref="Record"/>.</para>
    /// <para>Expected outcome: Used once and dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed class Session
    {
        /// <summary>One part of the session: state.</summary>
        /// <remarks>
        /// <para>Purpose: Holds a value of the session.</para>
        /// <para>When to use: Inside the session.</para>
        /// <para>Expected outcome: Set at the start or changed by the entries.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private MatchState _state;

        /// <summary>One part of the session: translator.</summary>
        /// <remarks>
        /// <para>Purpose: Holds a value of the session.</para>
        /// <para>When to use: Inside the session.</para>
        /// <para>Expected outcome: Set at the start or changed by the entries.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private ZoneCodeTranslator _translator;

        /// <summary>One part of the session: seat.</summary>
        /// <remarks>
        /// <para>Purpose: Holds a value of the session.</para>
        /// <para>When to use: Inside the session.</para>
        /// <para>Expected outcome: Set at the start or changed by the entries.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private SeatId _seat;

        /// <summary>One part of the session: limits.</summary>
        /// <remarks>
        /// <para>Purpose: Holds a value of the session.</para>
        /// <para>When to use: Inside the session.</para>
        /// <para>Expected outcome: Set at the start or changed by the entries.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private AgreementLimitSet? _limits;

        /// <summary>One part of the session: diplomacy.</summary>
        /// <remarks>
        /// <para>Purpose: Holds a value of the session.</para>
        /// <para>When to use: Inside the session.</para>
        /// <para>Expected outcome: Set at the start or changed by the entries.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private MatchDiplomacy _diplomacy;

        /// <summary>One part of the session: active.</summary>
        /// <remarks>
        /// <para>Purpose: Holds a value of the session.</para>
        /// <para>When to use: Inside the session.</para>
        /// <para>Expected outcome: Set at the start or changed by the entries.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private HashSet<SeatId> _active;

        /// <summary>One part of the session: recorded.</summary>
        /// <remarks>
        /// <para>Purpose: Holds a value of the session.</para>
        /// <para>When to use: Inside the session.</para>
        /// <para>Expected outcome: Set at the start or changed by the entries.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<AgreementRecorded> _recorded = [];

        /// <summary>One part of the session: stored.</summary>
        /// <remarks>
        /// <para>Purpose: Holds a value of the session.</para>
        /// <para>When to use: Inside the session.</para>
        /// <para>Expected outcome: Set at the start or changed by the entries.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private int _stored;

        /// <summary>One part of the session: dropped.</summary>
        /// <remarks>
        /// <para>Purpose: Holds a value of the session.</para>
        /// <para>When to use: Inside the session.</para>
        /// <para>Expected outcome: Set at the start or changed by the entries.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private int _dropped;

        /// <summary>Starts a session.</summary>
        /// <remarks>
        /// <para>Purpose: Reads the active seats once.</para>
        /// <para>When to use: From <see cref="Record"/>.</para>
        /// <para>Expected outcome: A session at the match as it stands.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="state">The match.</param>
        /// <param name="translator">The zone translator.</param>
        /// <param name="seat">The commander.</param>
        /// <param name="limits">The limits, or null.</param>
        public Session(MatchState state, ZoneCodeTranslator translator, SeatId seat, AgreementLimitSet? limits)
        {
            _state = state;
            _translator = translator;
            _seat = seat;
            _limits = limits;
            _diplomacy = state.Diplomacy;
            _active = [.. state.Seats.Where(row => row.IsActive).Select(row => row.Id)];
        }

        /// <summary>The current turn.</summary>
        /// <remarks>
        /// <para>Purpose: Reads the turn of the match.</para>
        /// <para>When to use: By the steps below.</para>
        /// <para>Expected outcome: The turn number.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private int Turn => _state.TurnNumber;

        /// <summary>Applies the entries.</summary>
        /// <remarks>
        /// <para>Purpose: Changes first, then the choice, then the new entries.</para>
        /// <para>When to use: From <see cref="Record"/>.</para>
        /// <para>Expected outcome: The result.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="entries">The entries.</param>
        /// <param name="random">The random sources.</param>
        public AgreementRecordResult Run(IReadOnlyList<OfferedAgreement> entries, IRandomSources random)
        {
            foreach (OfferedAgreement entry in entries.Where(entry => entry.Id != 0))
            {
                ImmutableArray<HexCell>? zone = ZoneOf(entry);
                Count(zone is { } cells && ApplyToExisting(AgreementRecords.Find(_diplomacy, entry.Id), entry, cells));
            }

            HashSet<int> overLimits = IndexesOverLimits(entries, random);
            List<NotRecordedAgreement> refused = [];
            for (int index = 0; index < entries.Count; index++)
            {
                OfferedAgreement entry = entries[index];
                if (entry.Id != 0)
                {
                    continue;
                }

                if (_limits is not null && overLimits.Contains(index))
                {
                    int cap = _limits.Caps.For(entry.Kind);
                    refused.Add(new NotRecordedAgreement(cap <= 0 ? NotRecordedCause.KindUnavailable : NotRecordedCause.OverLimit, entry.Kind, entry.With, cap));
                    Count(false);
                    continue;
                }

                ImmutableArray<HexCell>? zone = ZoneOf(entry);
                Count(zone is { } cells && StoreNew(entry, cells));
            }

            ImmutableArray<NotRecordedAgreement> notRecorded = refused.Count > 0 ? [.. ExplainedByKindLimit(refused)] : [];
            return new AgreementRecordResult(_state with { Diplomacy = _diplomacy }, _stored, _dropped, notRecorded, [.. _recorded]);
        }

        /// <summary>Counts one entry.</summary>
        /// <remarks>
        /// <para>Purpose: Adds to the stored or the dropped count.</para>
        /// <para>When to use: After each entry.</para>
        /// <para>Expected outcome: One of the counts goes up by one.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="stored">Whether the entry was stored.</param>
        private void Count(bool stored)
        {
            if (stored)
            {
                _stored++;
            }
            else
            {
                _dropped++;
            }
        }

        /// <summary>Reads the zone of an entry.</summary>
        /// <remarks>
        /// <para>Purpose: Only a no-entry zone has hexes, and it needs at least one.</para>
        /// <para>When to use: Before an entry is applied.</para>
        /// <para>Expected outcome: The cells, an empty list for other kinds, or null when a zone has no usable hex.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="entry">The entry.</param>
        private ImmutableArray<HexCell>? ZoneOf(OfferedAgreement entry)
        {
            if (entry.Kind != AgreementKind.NoEntryZone)
            {
                return [];
            }

            ImmutableArray<HexCell> cells = AgreementZoneCodes.ToCells(entry.ZoneCodes, _translator).Cells;
            return cells.Length > 0 ? cells : null;
        }

        /// <summary>Lists the open agreements of the commander.</summary>
        /// <remarks>
        /// <para>Purpose: Uses the standing, so an agreement with a side that left is not open.</para>
        /// <para>When to use: Whenever room or a duplicate is checked.</para>
        /// <para>Expected outcome: The open agreements in number order.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        private List<SideAgreement> OpenRows() =>
        [.. AgreementRecords.ForSeat(_diplomacy, _seat).Where(row => AgreementRules.IsOpen(AgreementRules.Standing(row.Status, row.EndTurn, Turn, _active.Contains(row.Counterpart))))];

        /// <summary>Finds an open agreement that an entry repeats.</summary>
        /// <remarks>
        /// <para>Purpose: Same partner, kind, third side, zone and terms, ignoring case.</para>
        /// <para>When to use: Before a new entry is stored.</para>
        /// <para>Expected outcome: The agreement, or null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="entry">The entry.</param>
        /// <param name="zone">The zone of the entry.</param>
        private SideAgreement? FindOpenDuplicate(OfferedAgreement entry, ImmutableArray<HexCell> zone)
        {
            string terms = entry.Terms.ToLowerInvariant();
            return OpenRows().FirstOrDefault(row =>
                row.Counterpart == entry.With
                && row.Kind == entry.Kind
                && row.Against == entry.Against
                && string.Equals(row.Terms.ToLowerInvariant(), terms, StringComparison.Ordinal)
                && row.Zone.SequenceEqual(zone));
        }

        /// <summary>Applies an entry to an agreement the commander holds.</summary>
        /// <remarks>
        /// <para>Purpose: Refuses an agreement of another seat, another partner or kind, a closed one, and an end turn in the past. An active agreement stays active when the entry only proposes it.</para>
        /// <para>When to use: For entries with a number, and for repeats.</para>
        /// <para>Expected outcome: True when the agreement was written, even if nothing changed.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="existing">The agreement, or null.</param>
        /// <param name="entry">The entry.</param>
        /// <param name="zone">The zone of the entry.</param>
        private bool ApplyToExisting(SideAgreement? existing, OfferedAgreement entry, ImmutableArray<HexCell> zone)
        {
            if (existing is null || existing.Seat != _seat || existing.Counterpart != entry.With || existing.Kind != entry.Kind)
            {
                return false;
            }

            AgreementStanding standing = AgreementRules.Standing(existing.Status, existing.EndTurn, Turn, _active.Contains(existing.Counterpart));
            int? endTurn = AgreementRules.ResolveEndTurn(existing.StartTurn, Turn, entry.EndTurn);
            if (!AgreementRules.IsOpen(standing) || endTurn is not { } last)
            {
                return false;
            }

            AgreementStatus status = existing.Status == AgreementStatus.Active && entry.Status == AgreementStatus.Proposed ? existing.Status : entry.Status;
            var update = new AgreementUpdate
            {
                Id = existing.Id,
                Terms = entry.Terms,
                Zone = zone,
                EndTurn = last,
                Status = status,
                Intent = entry.Intent,
                Reason = entry.Reason,
                TurnNumber = Turn,
            };
            AgreementUpdateResult? written = AgreementRecords.Update(_diplomacy, update);
            if (written is null)
            {
                return false;
            }

            _diplomacy = written.Diplomacy;
            if (written.Changed)
            {
                _recorded.Add(new AgreementRecorded(written.Agreement, written.PreviousStatus));
            }

            return true;
        }

        /// <summary>Says whether an entry may start a new agreement.</summary>
        /// <remarks>
        /// <para>Purpose: The partner and any third side must be in the match, and the status must be proposed or active.</para>
        /// <para>When to use: Before a new entry is stored or counted.</para>
        /// <para>Expected outcome: True when it may start.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="entry">The entry.</param>
        private bool MayStart(OfferedAgreement entry) =>
            _active.Contains(entry.With) && (entry.Against is not { } third || _active.Contains(third)) && entry.Status is AgreementStatus.Proposed or AgreementStatus.Active;

        /// <summary>Finds the new entries that the limits refuse.</summary>
        /// <remarks>
        /// <para>Purpose: Reads what the commander holds, asks <see cref="NewAgreementChoice"/> which entries to allow with one draw, and returns the rest.</para>
        /// <para>When to use: After the changes are applied.</para>
        /// <para>Expected outcome: The positions that are over the limits. With no limits, none, and nothing is drawn.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="entries">The entries.</param>
        /// <param name="random">The random sources.</param>
        private HashSet<int> IndexesOverLimits(IReadOnlyList<OfferedAgreement> entries, IRandomSources random)
        {
            if (_limits is null)
            {
                return new HashSet<int>();
            }

            Dictionary<AgreementKind, IReadOnlySet<SeatId>> held = [];
            Dictionary<SeatId, int> openCounts = [];
            foreach (SideAgreement row in OpenRows())
            {
                held[row.Kind] = new HashSet<SeatId>(held.TryGetValue(row.Kind, out IReadOnlySet<SeatId>? before) ? before : []) { row.Counterpart };
                openCounts[row.Counterpart] = openCounts.GetValueOrDefault(row.Counterpart) + 1;
            }

            List<NewAgreementRequest> requests = [];
            for (int index = 0; index < entries.Count; index++)
            {
                OfferedAgreement entry = entries[index];
                if (entry.Id != 0 || ZoneOf(entry) is not { } zone || !MayStart(entry) || AgreementRules.ResolveEndTurn(Turn, Turn, entry.EndTurn) is null)
                {
                    continue;
                }

                string identity = string.Join('\u001f', entry.Against?.ToString() ?? string.Empty, entry.Terms.ToLowerInvariant(), string.Join(',', zone.Select(cell => cell.ToString())));
                requests.Add(new NewAgreementRequest(index, entry.Kind, entry.With, identity, FindOpenDuplicate(entry, zone) is not null));
            }

            IRandomSource source = random.Open(new RandomSequence(RandomPurpose.AgreementLimits, null));
            IReadOnlySet<int> allowed = NewAgreementChoice.Choose(requests, held, openCounts, _limits, source.NextDouble);
            return requests.Select(request => request.Index).Where(index => !allowed.Contains(index)).ToHashSet();
        }

        /// <summary>Stores one new entry.</summary>
        /// <remarks>
        /// <para>Purpose: A repeat of an open agreement is applied to it. Otherwise the agreement is inserted, unless the partner has no room left, and under one-per-side the older agreements of that kind with the partner are ended by the game.</para>
        /// <para>When to use: For each new entry that the limits allow.</para>
        /// <para>Expected outcome: True when stored or applied.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="entry">The entry.</param>
        /// <param name="zone">The zone of the entry.</param>
        private bool StoreNew(OfferedAgreement entry, ImmutableArray<HexCell> zone)
        {
            if (!MayStart(entry))
            {
                return false;
            }

            if (FindOpenDuplicate(entry, zone) is { } duplicate)
            {
                return ApplyToExisting(duplicate, entry, zone);
            }

            int? endTurn = AgreementRules.ResolveEndTurn(Turn, Turn, entry.EndTurn);
            List<SideAgreement> withSide = [.. OpenRows().Where(row => row.Counterpart == entry.With)];
            List<SideAgreement> replaced = _limits is { } limits && limits.OnePerSideKinds.Contains(entry.Kind) ? [.. withSide.Where(row => row.Kind == entry.Kind)] : [];
            if (endTurn is not { } last || withSide.Count - replaced.Count >= AgreementLimits.MaxOpenPerSide)
            {
                return false;
            }

            var offered = new SideAgreement(0, _seat, entry.With, entry.Kind, Turn, last)
            {
                Terms = entry.Terms,
                Zone = zone,
                Against = entry.Against,
                Status = entry.Status,
                Intent = entry.Intent,
                Reason = entry.Reason,
            };
            (_diplomacy, SideAgreement row) = AgreementRecords.Insert(_diplomacy, offered);
            _recorded.Add(new AgreementRecorded(row, null));
            foreach (SideAgreement older in replaced)
            {
                (MatchDiplomacy ended, bool changed) = AgreementGameClose.End(_diplomacy, older, Turn, AgreementCloseCause.Replaced);
                _diplomacy = ended;
                if (changed)
                {
                    _recorded.Add(new AgreementRecorded(AgreementRecords.Find(_diplomacy, older.Id)!, older.Status));
                }
            }

            return true;
        }

        /// <summary>Keeps the refusals that a kind limit explains.</summary>
        /// <remarks>
        /// <para>Purpose: A room refusal for one partner is not shown as a kind limit unless the kind is really full with that many partners.</para>
        /// <para>When to use: At the end of the reply.</para>
        /// <para>Expected outcome: The refusals worth telling the commander about, in order.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="refused">All refusals.</param>
        private IEnumerable<NotRecordedAgreement> ExplainedByKindLimit(List<NotRecordedAgreement> refused)
        {
            List<SideAgreement> open = OpenRows();
            return refused.Where(entry => entry.Cause == NotRecordedCause.KindUnavailable || open.Where(row => row.Kind == entry.Kind).Select(row => row.Counterpart).Distinct().Count() >= entry.Cap);
        }
    }
}
