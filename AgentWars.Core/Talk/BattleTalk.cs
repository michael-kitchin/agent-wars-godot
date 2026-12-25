using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Talk;

/// <summary>The small rules of talk inside a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>battleTalkGate.ts</c>, <c>battleOpponentSeat.ts</c> and <c>battleTruceText.ts</c>: whether a battle allows talk, whom a commander may write to, and the text of its agreements and last beat.</para>
/// <para>When to use: By the battle forms of the talk prompt and of the orders Messages section.</para>
/// <para>Expected outcome: Plain values. Nothing changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleTalk
{
    /// <summary>Tells whether talk is on in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: In the mode that lets every side write, a battle talks. In the human-only mode a battle talks only when the human is one of its parties. With messages off it never does.</para>
    /// <para>When to use: Before a battle's talk round.</para>
    /// <para>Expected outcome: True when talk is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mode">The match's message mode.</param>
    /// <param name="battle">The battle that is on, or null.</param>
    /// <param name="human">The seat of the active human, or null.</param>
    public static bool IsEnabled(SideMessageMode mode, Battle? battle, SeatId? human)
    {
        GameLog.Trace("Reading whether a battle talks in mode {0}", mode);
        return mode switch
        {
            SideMessageMode.All => true,
            SideMessageMode.Off => false,
            _ => battle is not null && human is { } seat && (battle.Parties.Lead.Seat == seat || battle.Parties.Opposing.Seat == seat),
        };
    }

    /// <summary>Tells whether the commanders of a battle may talk, reading the match's seats.</summary>
    /// <remarks>
    /// <para>Purpose: The reference reads the one human seat of its match. Here a party counts as the human when its seat is a human seat or one that the stand-in plays for a person.</para>
    /// <para>When to use: When the prompt of a battle consultation is written.</para>
    /// <para>Expected outcome: Always true in mode all, always false in mode off, and in human-only mode true when a party is a human seat.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The match state, with the talk mode in its settings.</param>
    /// <param name="battle">The battle.</param>
    public static bool IsEnabled(MatchState state, Battle battle)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        SideMessageMode mode = DiplomacyGates.Mode(state, true);
        SeatId? human = state.Seats.FirstOrDefault(seat => seat.CountsAsHuman && seat.IsActive && (battle.Parties.Lead.Seat == seat.Id || battle.Parties.Opposing.Seat == seat.Id))?.Id;
        return IsEnabled(mode, battle, human);
    }

    /// <summary>Words the battle part of the message rules for a prompt.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's battle truce flag needs a commander who may leave and talk, and its agreement flag follows the match's allowances.</para>
    /// <para>When to use: When the system prompt of a battle consultation or talk is written.</para>
    /// <para>Expected outcome: The wording flags.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="battle">The battle.</param>
    public static Prompts.BattleTalkWording Wording(MatchState state, Battle battle)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(battle);
        return new Prompts.BattleTalkWording(battle.Parties.Shape == BattleShape.TwoParty && IsEnabled(state, battle), DiplomacyGates.AgreementsEnabled(state, true));
    }

    /// <summary>Names the seat that a commander of a battle may write to.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>battleOpponentSeatId</c>: the other party that is a seat. A human party is a seat here too, a corrected rule: the reference stores no seat for it, so its AI commander talked to nobody in a battle against a human, and the owner asked for an AI commander to write to the human it fights, as it does on the world map (December 24, 2026).</para>
    /// <para>When to use: By the battle's talk prompt and its recipient list.</para>
    /// <para>Expected outcome: The other party, human or AI, or null against the neutral garrison and when the commander is no party.</para>
    /// <para>Exceptions: An argument null exception when the battle is missing.</para>
    /// </remarks>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="battle">The battle.</param>
    public static SeatId? OpponentSeat(SeatId seat, Battle battle)
    {
        ArgumentNullException.ThrowIfNull(battle);
        GameLog.Trace("Finding the opponent of {0} in battle {1}", seat, battle.Id);
        return new[] { battle.Parties.Lead.Seat, battle.Parties.Opposing.Seat }.FirstOrDefault(party => party is { } found && found != seat);
    }

    /// <summary>Writes the agreements and last-beat text of a battle between two commanders.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildBattleTruceText</c>: the commander's own agreements with the side it fights, shown for reference, and the game's count of the attack shots of the last beat. Agreements come first and one blank line apart.</para>
    /// <para>When to use: By the Messages section of the orders and the talk prompt of a battle.</para>
    /// <para>Expected outcome: The text, or null when there is nothing to show.</para>
    /// <para>Exceptions: An argument null exception when the facts are missing.</para>
    /// </remarks>
    /// <param name="facts">What the text reads.</param>
    public static string? TruceText(BattleTruceFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        GameLog.Trace("Writing the truce text against {0}", facts.OpponentCode);
        List<string> parts = [];
        if (facts.Agreements is { } views)
        {
            parts.Add(AgreementPart(facts, views));
        }

        if (facts.Activity is { } activity)
        {
            parts.Add(LastBeatPart(facts, activity));
        }

        return parts.Count > 0 ? string.Join("\n\n", parts) : null;
    }

    /// <summary>Writes the part about the commander's agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Says there is none, or lists them with the reminder that they cannot change in a battle.</para>
    /// <para>When to use: By <see cref="TruceText"/>.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">What the text reads.</param>
    /// <param name="views">The agreements with the opponent.</param>
    private static string AgreementPart(BattleTruceFacts facts, ImmutableArray<AgreementView> views)
    {
        string opponent = $"{facts.OpponentLabel} ({facts.OpponentCode})";
        return views.IsEmpty
            ? $"You have no agreement on record with {opponent}."
            : string.Join('\n', $"Your agreements with {opponent}, shown for reference:", AgreementLines.Format(views), "These are your own records. You cannot make or change an agreement during a battle, and hex codes inside an agreement are world-map codes, not codes of this battle.");
    }

    /// <summary>Writes the part about the last beat's shots.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the count from the side the commander is on.</para>
    /// <para>When to use: By <see cref="TruceText"/>.</para>
    /// <para>Expected outcome: One sentence group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">What the text reads.</param>
    /// <param name="activity">The last beat's activity.</param>
    private static string LastBeatPart(BattleTruceFacts facts, BeatActivity activity)
    {
        int yours = facts.OwnIsLead ? activity.LeadShots : activity.OpposingShots;
        int theirs = facts.OwnIsLead ? activity.OpposingShots : activity.LeadShots;
        string melee = activity.MeleeFought ? "Units of both sides fought in melee." : "There was no melee.";
        return $"Last beat, counted by the game: {facts.OpponentCode} fired {Shots(theirs)}, and you fired {Shots(yours)}. {melee}";
    }

    /// <summary>Writes a count of attack shots.</summary>
    /// <remarks>
    /// <para>Purpose: One is singular and every other count, zero included, is plural.</para>
    /// <para>When to use: By <see cref="LastBeatPart"/>.</para>
    /// <para>Expected outcome: The count with its noun.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The shots.</param>
    private static string Shots(int count) => count == 1 ? "1 attack shot" : string.Create(CultureInfo.InvariantCulture, $"{count} attack shots");
}

/// <summary>What the truce text of a battle reads.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>BattleTruceTextArgs</c>.</para>
/// <para>When to use: Passed to <see cref="BattleTalk.TruceText"/>.</para>
/// <para>Expected outcome: A value that never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BattleTruceFacts
{
    /// <summary>Gets the opponent's home region name.</summary>
    /// <remarks>The label that the agreement lines use.</remarks>
    public required string OpponentLabel { get; init; }

    /// <summary>Gets the opponent's side code.</summary>
    /// <remarks>The code that names the opponent in the text.</remarks>
    public required string OpponentCode { get; init; }

    /// <summary>Gets the commander's agreements with the opponent, or null to show none.</summary>
    /// <remarks>An empty list says that there is no agreement on record.</remarks>
    public ImmutableArray<AgreementView>? Agreements { get; init; }

    /// <summary>Gets the last beat's activity, or null before the second beat.</summary>
    /// <remarks>Null shows no count.</remarks>
    public BeatActivity? Activity { get; init; }

    /// <summary>Gets whether the commander leads the battle.</summary>
    /// <remarks>The count reads from the lead's side when true.</remarks>
    public required bool OwnIsLead { get; init; }
}
