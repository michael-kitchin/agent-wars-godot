using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;

namespace AgentWars.Core.Battles.Offers;

/// <summary>Works out who may fight a battle before melee, when a turn is paused.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's pause in the ready step, <c>aiOnlyBattleOffer.ts</c> and <c>meleeInterceptCandidates.ts</c>, with the offers of several human seats. A hex is probed by placing its battle, which draws from its own streams, so that the offer lists only hexes where a battle can start.</para>
/// <para>When to use: By the host, between <see cref="StrategicTurn.ResolveToMelee"/> and <see cref="StrategicTurn.Finish"/>.</para>
/// <para>Expected outcome: With battles off nothing is probed and nothing is offered. Each hex is probed once, in candidate order, whichever seats it is offered to.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleOffers
{
    /// <summary>The text of a refusal when no decision is pending.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By the host and tests.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NothingPending = "No melee intercept decision is pending.";

    /// <summary>The text of a refusal when the turn changed.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By the host and tests.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TurnChanged = "Turn state changed while resolving melee intercept.";

    /// <summary>The text of a refusal when a fight names no hex.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By the host and tests.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoHexChosen = "Fight requires a selected melee hex.";

    /// <summary>The text of a refusal when the hex is not offered.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's wording.</para>
    /// <para>When to use: By the host and tests.</para>
    /// <para>Expected outcome: Fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotACandidate = "Selected hex is not a current melee candidate.";

    /// <summary>Works out the offers of a paused turn.</summary>
    /// <remarks>
    /// <para>Purpose: With a human seat still playing, each such seat is offered the contested hexes it sees where it meets exactly one other owner the setting allows, and where a battle can be placed. With none playing, the AI-only setting may choose one hex of two active AI sides.</para>
    /// <para>When to use: Once after <see cref="StrategicTurn.ResolveToMelee"/>.</para>
    /// <para>Expected outcome: The offers. Placement draws appear in the random sources, in candidate order, as the reference's probes do. A seat that does not offer battles is probed and given no offered hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="paused">The paused turn.</param>
    /// <param name="settings">The battle options of the match.</param>
    /// <param name="random">The random sources, where the probes open their streams.</param>
    public static BattleOfferSet For(GameMap map, PausedTurn paused, BattleSettings settings, IRandomSources random)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(paused);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(random);
        MatchState state = paused.StateAtMelee;
        MatchSeat[] playing = [.. state.Seats.Where(seat => seat.CountsAsHuman && seat.IsActive)];
        GameLog.Debug("Offering battles to {0} human seats among {1} candidates", playing.Length, paused.Candidates.Length);
        if (playing.Length > 0)
        {
            return settings.WithHumans == HumanBattles.Off ? Empty : new BattleOfferSet(HumanOffers(map, paused, settings, playing, random), null);
        }

        return settings.AiOnly == AiOnlyBattles.None ? Empty : new BattleOfferSet([], AiOnlyOffers(map, paused, settings, random));
    }

    /// <summary>Checks a seat's answer to the offers.</summary>
    /// <remarks>
    /// <para>Purpose: The checks of the reference's resolve step: the turn, the phase, and that a chosen hex is one that was offered.</para>
    /// <para>When to use: By the host, before it finishes the paused turn.</para>
    /// <para>Expected outcome: The refusal text, or null when the answer may be applied.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="paused">The paused turn, or null when none is pending.</param>
    /// <param name="turn">The turn the host is in.</param>
    /// <param name="phase">The phase the host is in.</param>
    /// <param name="offered">The hexes offered to the answering seat.</param>
    /// <param name="chosen">The hex chosen to fight, or null for Ignore.</param>
    public static string? Refusal(PausedTurn? paused, int turn, MatchPhase phase, IReadOnlyCollection<HexCell> offered, HexCell? chosen)
    {
        ArgumentNullException.ThrowIfNull(offered);
        if (paused is null || paused.Finished)
        {
            return NothingPending;
        }

        if (phase != MatchPhase.Resolving || turn != paused.TurnNumber)
        {
            return TurnChanged;
        }

        return chosen is { } hex && !offered.Contains(hex) ? NotACandidate : null;
    }

    /// <summary>Adds the offered hexes to what a seat sees.</summary>
    /// <remarks>
    /// <para>Purpose: Ported from <c>mergeMeleeCandidateHexesIntoHumanFogSnapshot</c>. While offers are open, a seat's view holds its own offered hexes as visible and explored, so that it can see what it is asked about. No other seat's view changes.</para>
    /// <para>When to use: When the view of an offered seat is built during the pause.</para>
    /// <para>Expected outcome: The same perspective when nothing is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="offered">The hexes offered to that seat.</param>
    public static SeatPerspective Widen(SeatPerspective view, IReadOnlyCollection<HexCell> offered)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(offered);
        if (offered.Count == 0)
        {
            return view;
        }

        return view with { Visible = view.Visible.Union(offered).ToFrozenSet(), Explored = view.Explored.Union(offered).ToFrozenSet() };
    }

    private static BattleOfferSet Empty { get; } = new([], null);

    private static ImmutableArray<SeatOffer> HumanOffers(GameMap map, PausedTurn paused, BattleSettings settings, MatchSeat[] playing, IRandomSources random)
    {
        MatchState state = paused.StateAtMelee;
        Dictionary<SeatId, SeatPerspective> views = playing.ToDictionary(seat => seat.Id, seat => SeatPerspective.For(map, state, seat.Id));
        ImmutableArray<MeleeCandidate> Seen(SeatId seat) => [.. paused.Candidates.Where(candidate => views[seat].Visible.Contains(candidate.Cell))];
        HashSet<HexCell> probed = [.. paused.Candidates.Where(candidate => playing.Any(seat => Seen(seat.Id).Contains(candidate) && CanFight(state, settings, seat.Id, candidate))
            && Probe(map, state, candidate.Cell, random)).Select(candidate => candidate.Cell)];
        return
        [
            .. playing.Select(seat => new SeatOffer(seat.Id, [.. Seen(seat.Id).Select(candidate => new OfferRow(candidate, seat.OffersBattles && CanFight(state, settings, seat.Id, candidate) && probed.Contains(candidate.Cell)))])),
        ];
    }

    private static bool CanFight(MatchState state, BattleSettings settings, SeatId seat, MeleeCandidate candidate)
    {
        if (candidate.Parties.Length != 2 || !candidate.Parties.Any(party => party.Owner == Owner.Of(seat)))
        {
            return false;
        }

        Owner other = candidate.Parties.First(party => party.Owner != Owner.Of(seat)).Owner;
        return settings.WithHumans == HumanBattles.Every || !state.CountsAsHuman(other);
    }

    private static bool Probe(GameMap map, MatchState state, HexCell cell, IRandomSources random) =>
        Battles.Start.BattleStart.Place(map, state, cell, new BattleId("melee-intercept-entry-probe|" + cell), random, true).Battle is not null;

    private static AiOnlyOffer AiOnlyOffers(GameMap map, PausedTurn paused, BattleSettings settings, IRandomSources random)
    {
        MatchState state = paused.StateAtMelee;
        MeleeCandidate[] twoAi = [.. paused.Candidates.Where(candidate => candidate.Parties.Length == 2 && candidate.Parties.All(party => IsActiveAi(state, party.Owner)))];
        HashSet<HexCell> placeable = [.. twoAi.Where(candidate => Probe(map, state, candidate.Cell, random)).Select(candidate => candidate.Cell)];
        AiOnlyBattleRow[] rows =
        [
            .. twoAi.Where(candidate => placeable.Contains(candidate.Cell)).Select(candidate => new AiOnlyBattleRow(
                candidate.Cell.ToString(),
                [.. candidate.Parties.Select(party => new AiOnlyBattleSide(party.Owner, BattleRanges.SubUnitCountForOwner(state.Settings, state.Units.Where(unit => unit.Cell == candidate.Cell), party.Owner)))])),
        ];
        string? chosen = AiOnlyBattleChoice.Select(settings.AiOnly, state.Seed, state.TurnNumber, rows);
        HexCell? chosenCell = chosen is null ? null : HexCell.Parse(chosen);
        return new AiOnlyOffer([.. paused.Candidates.Select(candidate => new OfferRow(candidate, candidate.Cell == chosenCell))], chosenCell);
    }

    private static bool IsActiveAi(MatchState state, Owner owner) =>
        owner.Seat is { } seat && state.Seats.Any(candidate => candidate.Id == seat && candidate.Kind == SeatKind.Ai && !candidate.IsStandIn && candidate.IsActive);
}
