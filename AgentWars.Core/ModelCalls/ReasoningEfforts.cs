using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>The reasoning efforts that a request can name.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>openRouterReasoningEffort.ts</c> without the labels for the screen. An effort is text and not an enum, because the reference also sends an effort that only the model's own list names.</para>
/// <para>When to use: When resolving a request profile.</para>
/// <para>Expected outcome: The same choices as the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ReasoningEfforts
{
    /// <summary>The efforts that OpenRouter's gateway knows, from the highest to the lowest.</summary>
    /// <remarks>
    /// <para>Purpose: The list for a model that offers every effort, and the order for showing them.</para>
    /// <para>When to use: By <see cref="Selectable"/> and <see cref="SortAscending"/>.</para>
    /// <para>Expected outcome: Seven texts. A model may list others, which are sent too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly ImmutableArray<string> Known = ["max", "xhigh", "high", "medium", "low", "minimal", "none"];

    /// <summary>Lists the efforts that a model offers.</summary>
    /// <remarks>
    /// <para>Purpose: A null <c>supported_efforts</c> offers every known effort, and a missing one offers none. <c>none</c> is left out when reasoning is mandatory.</para>
    /// <para>When to use: Before choosing an effort for a request.</para>
    /// <para>Expected outcome: The offered efforts, in the order of the model's list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    public static ImmutableArray<string> Selectable(OpenRouterModel? model)
    {
        GameLog.Trace("Listing selectable efforts for {0}", model?.Id);
        ModelReasoning? reasoning = model?.Reasoning;
        if (reasoning is null)
        {
            return [];
        }

        ImmutableArray<string> source = reasoning.OffersEveryEffort ? Known : reasoning.SupportedEfforts;
        return reasoning.Mandatory == true ? [.. source.Where(e => !string.Equals(e, "none", StringComparison.Ordinal))] : source;
    }

    /// <summary>Gives the effort that a model uses by default, when the seat can choose it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>resolveDefaultReasoningEffort</c>.</para>
    /// <para>When to use: To show or log what the model does without a choice.</para>
    /// <para>Expected outcome: The default effort when it is offered, otherwise null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    public static string? Default(OpenRouterModel? model)
    {
        GameLog.Trace("Resolving the default effort for {0}", model?.Id);
        string? effort = model?.Reasoning?.DefaultEffort;
        return effort is not null && Selectable(model).Contains(effort, StringComparer.Ordinal) ? effort : null;
    }

    /// <summary>Gives the effort that the seat chose, when the model offers it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>resolveRequestedReasoningEffort</c>. This is the effort that a request sends.</para>
    /// <para>When to use: When building a request.</para>
    /// <para>Expected outcome: The trimmed choice when offered, otherwise null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    /// <param name="chosen">The seat's choice, or null for none.</param>
    public static string? Requested(OpenRouterModel? model, string? chosen)
    {
        GameLog.Trace("Resolving the requested effort for {0}", model?.Id);
        string trimmed = (chosen ?? string.Empty).Trim();
        return trimmed.Length > 0 && Selectable(model).Contains(trimmed, StringComparer.Ordinal) ? trimmed : null;
    }

    /// <summary>Gives the effort that the model will use: the choice, or else its default.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>resolveEffectiveReasoningEffort</c>.</para>
    /// <para>When to use: To log what a call will do.</para>
    /// <para>Expected outcome: An effort, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    /// <param name="chosen">The seat's choice, or null for none.</param>
    public static string? Effective(OpenRouterModel? model, string? chosen) => Requested(model, chosen) ?? Default(model);

    /// <summary>Whether a person could pick between at least two efforts.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>isReasoningEffortSelectable</c>.</para>
    /// <para>When to use: When deciding whether to offer a choice.</para>
    /// <para>Expected outcome: True when two or more efforts are offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    public static bool IsSelectable(OpenRouterModel? model) => Selectable(model).Length >= 2;

    /// <summary>Sorts efforts from the lowest to the highest.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>sortReasoningEffortsAscending</c>. An effort that is not known sorts last, in a stable order.</para>
    /// <para>When to use: When listing efforts.</para>
    /// <para>Expected outcome: The sorted efforts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="efforts">The efforts.</param>
    public static ImmutableArray<string> SortAscending(IEnumerable<string> efforts) =>
        [.. efforts.OrderByDescending(e => Known.IndexOf(e, StringComparer.Ordinal))];
}
