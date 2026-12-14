using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Talk;

/// <summary>The one side that a seat may write to, when it may write to no other.</summary>
/// <remarks>
/// <para>Purpose: Ports the <c>messagePartner</c> field of the reference's talk prompt input.</para>
/// <para>When to use: In a match where only humans talk with the AI seats and one human is left.</para>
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
/// <param name="OwnSideLabel">The seat's home region name.</param>
/// <param name="TurnNumber">The turn of the talk.</param>
/// <param name="Sides">Every side of the match, with the seat's stance toward it and the record of the war with it.</param>
/// <param name="LastStrategy">The strategy text of the seat's newest note, or null.</param>
/// <param name="RecentTurnsSection">The recent turn notes section, or an empty text.</param>
/// <param name="Threads">The message threads with the sides the seat may write to.</param>
/// <param name="Agreements">The seat's agreements, or null while agreements are not shown.</param>
/// <param name="AgreementKinds">The kinds that may be recorded now, which is empty when agreements are off.</param>
/// <param name="MessagePartner">The one side the seat may write to, or null.</param>
/// <param name="AgreementLimitsText">The limits section, or null.</param>
/// <param name="StandingsText">The standings body, or null.</param>
/// <param name="HoldFireText">The holding automatic fire paragraph, or null.</param>
/// <param name="Broadcasts">The broadcasts section, or null.</param>
public sealed record TalkPromptInput(
    string OwnSideLabel,
    int TurnNumber,
    ImmutableArray<TalkSide> Sides,
    string? LastStrategy,
    string RecentTurnsSection,
    ImmutableArray<TalkThread> Threads,
    ImmutableArray<AgreementView>? Agreements,
    ImmutableArray<AgreementKind> AgreementKinds,
    TalkPartner? MessagePartner,
    string? AgreementLimitsText,
    string? StandingsText,
    string? HoldFireText,
    string? Broadcasts);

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
