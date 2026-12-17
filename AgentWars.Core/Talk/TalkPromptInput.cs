using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Talk;

/// <summary>One side that a seat may write to, when it may not write to every side.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>messagePartner</c> field of the reference's talk prompt input, which is one side because the reference has one human.</para>
/// <para>When to use: In a match where the AI seats may write only to humans.</para>
/// <para>Expected outcome: The partner's label and code.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">The partner's home region name.</param>
/// <param name="Code">The partner's side code.</param>
public sealed record TalkPartner(string Label, string Code);

/// <summary>Everything the two texts of a talk prompt are written from.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>TalkPromptInput</c> of the reference, without its battle fields, so that both texts come from one value that tests can build by hand.</para>
/// <para>When to use: By <see cref="TalkPromptReader"/>, which fills it, and by <see cref="TalkPromptText"/> and <see cref="TalkSystemText"/>, which read it.</para>
/// <para>Expected outcome: An immutable value. A null agreement list means the agreements section is not shown, and a null text means that section is left out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record TalkPromptInput
{
    /// <summary>The seat's home region name.</summary>
    /// <remarks>
    /// <para>Purpose: The first sentence of the system text names the commander by it.</para>
    /// <para>When to use: By <see cref="TalkSystemText"/>.</para>
    /// <para>Expected outcome: The display name of the home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string OwnSideLabel { get; init; }

    /// <summary>The turn of the talk.</summary>
    /// <remarks>
    /// <para>Purpose: Dates the situation.</para>
    /// <para>When to use: By the situation text and the log line of a talk.</para>
    /// <para>Expected outcome: The turn that has not resolved yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int TurnNumber { get; init; }

    /// <summary>Every side of the match, with the seat's stance toward it and the record of the war with it.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the Sides table.</para>
    /// <para>When to use: By the situation text.</para>
    /// <para>Expected outcome: One row for each seat, the own side included.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<TalkSide> Sides { get; init; }

    /// <summary>The strategy text of the seat's newest note.</summary>
    /// <remarks>
    /// <para>Purpose: Reminds the commander of its own plan.</para>
    /// <para>When to use: By the situation text.</para>
    /// <para>Expected outcome: Null when there is no note or its text is blank.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? LastStrategy { get; init; }

    /// <summary>The recent turn notes section.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what happened, above all the losses.</para>
    /// <para>When to use: By the situation text.</para>
    /// <para>Expected outcome: An empty text when there are no notes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string RecentTurnsSection { get; init; }

    /// <summary>The message threads with the sides the seat may write to.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what was said.</para>
    /// <para>When to use: By the situation text.</para>
    /// <para>Expected outcome: One thread for each such side, also when nothing was said.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<TalkThread> Threads { get; init; }

    /// <summary>The seat's agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what the seat has agreed to.</para>
    /// <para>When to use: By the situation text.</para>
    /// <para>Expected outcome: Null while agreements are not shown, which leaves the section out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<AgreementView>? Agreements { get; init; }

    /// <summary>The kinds that may be recorded now.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the rules, the reply shape and the schema.</para>
    /// <para>When to use: By both texts and by the talk request.</para>
    /// <para>Expected outcome: Empty when agreements are off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<AgreementKind> AgreementKinds { get; init; }

    /// <summary>The sides the seat may write to, while those are not all the other sides.</summary>
    /// <remarks>
    /// <para>Purpose: The system text names them, so that a commander does not write to a side that it cannot reach.</para>
    /// <para>When to use: By <see cref="TalkSystemText"/>.</para>
    /// <para>Expected outcome: The active humans in seat order while AI messages are off. Empty while the seat may write to every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<TalkPartner> MessagePartners { get; init; }

    /// <summary>The limits section.</summary>
    /// <remarks>
    /// <para>Purpose: Tells how many agreements of each kind the seat may hold.</para>
    /// <para>When to use: By both texts.</para>
    /// <para>Expected outcome: Null when agreements are not shown or the limits cannot be read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? AgreementLimitsText { get; init; }

    /// <summary>The standings body.</summary>
    /// <remarks>
    /// <para>Purpose: Shows who leads.</para>
    /// <para>When to use: By both texts.</para>
    /// <para>Expected outcome: Null when there are no standings to show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? StandingsText { get; init; }

    /// <summary>The holding automatic fire paragraph.</summary>
    /// <remarks>
    /// <para>Purpose: Reminds the seat toward whom it holds fire.</para>
    /// <para>When to use: By the situation text.</para>
    /// <para>Expected outcome: Null when it holds fire toward nobody.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? HoldFireText { get; init; }

    /// <summary>The broadcasts section.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the public propaganda of the last turns.</para>
    /// <para>When to use: By the situation text.</para>
    /// <para>Expected outcome: Null when there was none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? Broadcasts { get; init; }

    /// <summary>The battle the talk is inside, or null on the world map.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the <c>battle</c> field of the reference's input: the beat, the opponent and the truce text.</para>
    /// <para>When to use: By both texts, which write their battle forms when it is set.</para>
    /// <para>Expected outcome: Null on the world map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TalkBattleInput? Battle { get; init; }
}

/// <summary>What a talk prompt knows of the battle it is inside.</summary>
/// <remarks>
/// <para>Purpose: The battle heading, the fighting line, the line that limits messages to the opponent, and the truce section are written from it.</para>
/// <para>When to use: In <see cref="TalkPromptInput.Battle"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="BeatNumber">The beat that is planned.</param>
/// <param name="OpponentLabel">The opponent's home region name, or null against the neutral garrison and a party that left.</param>
/// <param name="OpponentCode">The opponent's code while it may be written to, or null.</param>
/// <param name="TruceText">The agreements and last-beat text, or null.</param>
/// <param name="AgreementsShown">Whether the battle shows the commander's agreements.</param>
/// <param name="PromisesAllowed">Whether the match lets a commander promise to hold fire, which the talk rules of the battle say.</param>
public sealed record TalkBattleInput(int BeatNumber, string? OpponentLabel, string? OpponentCode, string? TruceText, bool AgreementsShown, bool PromisesAllowed);

/// <summary>What the talk prompt reader returns for one seat.</summary>
/// <remarks>
/// <para>Purpose: Ports the three parts of the reference's <c>readTalkPromptInput</c> result.</para>
/// <para>When to use: By the talk request, which needs the input and the sides the seat may write to.</para>
/// <para>Expected outcome: The input, the seats the seat may write to in roster order, and their codes in the same order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that talks.</param>
/// <param name="Input">The prompt input.</param>
/// <param name="Addressable">The active seats that the seat may write to. Public is never one of them.</param>
/// <param name="SideCodes">The codes of those seats.</param>
public sealed record TalkPromptRead(SeatId Seat, TalkPromptInput Input, ImmutableArray<SeatId> Addressable, ImmutableArray<string> SideCodes);
