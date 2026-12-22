using System.Collections.Immutable;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Panels;

/// <summary>What the client knows about one AI seat's commander at the end of a match.</summary>
/// <remarks>
/// <para>Purpose: The standings write the commander line from it. A live match and a replay both make it, so the rows do not care where the facts came from.</para>
/// <para>When to use: In the list that <see cref="MatchResults.Build"/> takes.</para>
/// <para>Expected outcome: An immutable value. A seat with no entry shows no commander line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The AI seat.</param>
/// <param name="CostUsd">What its model cost, in US dollars.</param>
/// <param name="Consultations">How many consultations finished.</param>
/// <param name="ThinkTime">How long its model spent thinking.</param>
public sealed record StandingCommander(SeatId Seat, double CostUsd, int Consultations, TimeSpan ThinkTime)
{
    /// <summary>The model's label, or null when no model led the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Names the model in the summary.</para>
    /// <para>When to use: By the standings.</para>
    /// <para>Expected outcome: The label from the model list, or the ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? ModelLabel { get; init; }

    /// <summary>The reasoning effort, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Printed after the model's name.</para>
    /// <para>When to use: By the standings.</para>
    /// <para>Expected outcome: Null when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Effort { get; init; }

    /// <summary>Whether the built-in commander played the seat.</summary>
    /// <remarks>
    /// <para>Purpose: With no model, tells the port's built-in commander from an Electron seat on standing orders.</para>
    /// <para>When to use: By the standings, when there is no model.</para>
    /// <para>Expected outcome: True reads "Built-in commander", false reads "No model · standing orders only".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool BuiltIn { get; init; }

    /// <summary>Makes the facts of a recorded commander.</summary>
    /// <remarks>
    /// <para>Purpose: A recording has no model list, so the recorded model ID is the label, and a seat with no model reads "No model · standing orders only" because the Electron game ran standing orders for it.</para>
    /// <para>When to use: When the replay shows the result of a finished recording.</para>
    /// <para>Expected outcome: A value that is not built-in.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null commander.</para>
    /// </remarks>
    /// <param name="recorded">The recorded commander.</param>
    public static StandingCommander From(RecordedCommander recorded)
    {
        ArgumentNullException.ThrowIfNull(recorded);
        return new StandingCommander(recorded.Seat, recorded.CostUsd, recorded.Consultations, recorded.ThinkTime)
        {
            ModelLabel = recorded.ModelId,
            Effort = recorded.Effort,
        };
    }

    /// <summary>Makes the standings' commanders from the commander cards.</summary>
    /// <remarks>
    /// <para>Purpose: A match played here and a match joined from another computer keep the same cards, the second from the host's status of every commander, so both end with every commander's model, consultations, thinking time and cost.</para>
    /// <para>When to use: When a finished match's result is built.</para>
    /// <para>Expected outcome: One entry for each card. A card with no model is marked built-in.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
    /// </remarks>
    /// <param name="cards">The cards.</param>
    /// <param name="labelOf">Gives the label of a model from its identifier, or null when unknown.</param>
    /// <param name="effortOf">Gives the reasoning effort of a seat, or null when not known on this computer.</param>
    public static ImmutableArray<StandingCommander> FromCards(IEnumerable<CommanderCard> cards, Func<string, string?> labelOf, Func<SeatId, string?> effortOf)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(labelOf);
        ArgumentNullException.ThrowIfNull(effortOf);
        return [.. cards.Select(card => new StandingCommander(card.Seat, card.CostUsd, card.Consultations, card.ThinkTime)
        {
            ModelLabel = card.Model is { } id ? labelOf(id) ?? id : null,
            Effort = card.Model is null ? null : effortOf(card.Seat),
            BuiltIn = card.Model is null,
        })];
    }
}
