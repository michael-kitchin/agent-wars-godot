using System.Collections.Immutable;

namespace AgentWars.Core.Diplomacy;

/// <summary>Everything that sides said to each other and what they felt about each other.</summary>
/// <remarks>
/// <para>Purpose: Holds the sent messages, the unsent drafts and the stances of the match. It is deliberately outside the commander's memory, because a consultation that ends puts back its whole copy of that memory and would undo what others stored meanwhile.</para>
/// <para>When to use: In <see cref="State.MatchState.Diplomacy"/>. Change it only through <see cref="MessageRules"/> and <see cref="StanceRules"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record MatchDiplomacy
{
    /// <summary>A match in which nobody has said anything.</summary>
    /// <remarks>
    /// <para>Purpose: The starting value.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: No messages, drafts or stances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static MatchDiplomacy Empty { get; } = new();

    /// <summary>The messages that went out, oldest first.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the thread of every pair of sides and the Public channel.</para>
    /// <para>When to use: Read by the rules, the views and the prompts.</para>
    /// <para>Expected outcome: In the order of their numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SideMessage> Messages { get; init; } = [];

    /// <summary>The drafts that are written but not sent.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what each player still holds back until the turn resolves.</para>
    /// <para>When to use: Read by the rules and the views of the sender.</para>
    /// <para>Expected outcome: In the order in which they were written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<MessageDraft> Drafts { get; init; } = [];

    /// <summary>The stances of the sides, by side and then by the side they are toward.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what each commander recorded about the others.</para>
    /// <para>When to use: Read by the rules and the prompts of the commander itself.</para>
    /// <para>Expected outcome: Sorted by the number of the side and then of the other side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SideStance> Stances { get; init; } = [];

    /// <summary>The agreements that commanders recorded.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the rows of <c>side_agreements</c>, in the order they were recorded.</para>
    /// <para>When to use: Read by the ledger, the prompts and the limits.</para>
    /// <para>Expected outcome: Empty at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SideAgreement> Agreements { get; init; } = [];

    /// <summary>What each commander was last told about entries it could not record.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the <c>side_agreement_limit_note_*</c> rows of <c>game_config</c>, at most one for each seat.</para>
    /// <para>When to use: Read by the next prompt of the seat, which shows the note once.</para>
    /// <para>Expected outcome: Empty at the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<AgreementLimitNote> LimitNotes { get; init; } = [];
}
