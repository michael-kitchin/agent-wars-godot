using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;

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
}
