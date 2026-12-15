using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Presentation.Commanders;

/// <summary>Turns the model list into the items of the popover.</summary>
/// <remarks>
/// <para>Purpose: The model list with its order and labels, "— Select model —" first, and the reasoning list of a model with "Model default" first, as the reference draws them (openRouterModelDisplay, reasoningEffortSelect and commanderPopover).</para>
/// <para>When to use: When the popover opens or the list is refreshed.</para>
/// <para>Expected outcome: Pure functions of the core's model records.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ModelChoices
{
    /// <summary>Makes the model list.</summary>
    /// <remarks>
    /// <para>Purpose: The items of the model drop-down.</para>
    /// <para>When to use: When the popover opens or the list is refreshed.</para>
    /// <para>Expected outcome: "— Select model —" first, then every model in the order given, and the chosen ID last when the list does not hold it, labelled by the ID alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="models">The models, already ordered by name.</param>
    /// <param name="chosenId">The model that the row holds, or null.</param>
    /// <returns>The items.</returns>
    public static ImmutableArray<ModelChoice> List(IEnumerable<OpenRouterModel> models, string? chosenId)
    {
        ArgumentNullException.ThrowIfNull(models);
        List<ModelChoice> items = [new ModelChoice(string.Empty, CommanderTexts.SelectModel), .. models.Select(model => new ModelChoice(model.Id, Label(model)))];
        if (!string.IsNullOrEmpty(chosenId) && !items.Any(item => string.Equals(item.Id, chosenId, StringComparison.Ordinal)))
        {
            items.Add(new ModelChoice(chosenId, chosenId));
        }

        return [.. items];
    }

    /// <summary>Labels a model.</summary>
    /// <remarks>
    /// <para>Purpose: The name and a suffix such as " [$1.25/M, reasoning: Low/Med/High*]".</para>
    /// <para>When to use: For each item of the list.</para>
    /// <para>Expected outcome: The name, or the ID without one, and the suffix when there is anything to say.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <returns>The label.</returns>
    public static string Label(OpenRouterModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return (model.Name ?? model.Id) + Suffix(model);
    }

    /// <summary>Gives the suffix of a model's label.</summary>
    /// <remarks>
    /// <para>Purpose: The price per million tokens, the prompt and the reply together, and what the model offers for reasoning.</para>
    /// <para>When to use: By <see cref="Label"/>.</para>
    /// <para>Expected outcome: An empty text, or " [" with the parts joined by ", " and "]".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <returns>The suffix.</returns>
    public static string Suffix(OpenRouterModel model)
    {
        List<string> parts = [];
        double? prompt = Price(model.PromptPrice);
        double? completion = Price(model.CompletionPrice);
        if (prompt is not null || completion is not null)
        {
            double perMillion = ((prompt ?? 0) + (completion ?? 0)) * 1_000_000;
            if (double.IsFinite(perMillion))
            {
                // JavaScript's Math.round takes a half to positive infinity.
                double cents = Math.Floor((perMillion * 100) + 0.5) / 100;
                parts.Add("$" + cents.ToString("F2", CultureInfo.InvariantCulture) + "/M");
            }
        }

        if (ReasoningPart(model) is { } reasoning)
        {
            parts.Add(reasoning);
        }

        return parts.Count == 0 ? string.Empty : $" [{string.Join(", ", parts)}]";
    }

    /// <summary>Makes the reasoning list of a model.</summary>
    /// <remarks>
    /// <para>Purpose: The levels the model offers, the default marked, and "Model default" first when the model has no default level. The list is disabled with fewer than two levels.</para>
    /// <para>When to use: When a model is shown or changed.</para>
    /// <para>Expected outcome: The selected value is the requested effort when the model offers it, else the model's default, else the empty value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null when it is not listed.</param>
    /// <param name="chosen">The effort that the row holds, or null.</param>
    /// <returns>The list.</returns>
    public static EffortChoices Efforts(OpenRouterModel? model, string? chosen)
    {
        ImmutableArray<string> efforts = ReasoningEfforts.Selectable(model);
        string? defaultEffort = ReasoningEfforts.Default(model);
        List<EffortChoice> items = [];
        if (efforts.Length == 0 || defaultEffort is null)
        {
            items.Add(new EffortChoice(string.Empty, "Model default"));
        }

        items.AddRange(efforts.Select(effort => new EffortChoice(effort, CommanderTexts.CapitalEffort(effort) + (string.Equals(effort, defaultEffort, StringComparison.Ordinal) ? " (default)" : string.Empty))));
        string selected = ReasoningEfforts.Requested(model, chosen) ?? defaultEffort ?? string.Empty;
        return new EffortChoices([.. items], selected, ReasoningEfforts.IsSelectable(model));
    }

    /// <summary>Reads a price.</summary>
    /// <remarks>
    /// <para>Purpose: Prices come as text, and a blank or unreadable one is no price.</para>
    /// <para>When to use: By <see cref="Suffix"/>.</para>
    /// <para>Expected outcome: The number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static double? Price(string? text) =>
        !string.IsNullOrWhiteSpace(text) && double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value) && double.IsFinite(value) ? value : null;

    /// <summary>Describes the reasoning part of a label.</summary>
    /// <remarks>
    /// <para>Purpose: "reasoning: Low/Med/High*" for a model with levels, "reasoning: default" or the default level for one without.</para>
    /// <para>When to use: By <see cref="Suffix"/>.</para>
    /// <para>Expected outcome: The part, or null when the model reasons by default in no way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    private static string? ReasoningPart(OpenRouterModel model)
    {
        ImmutableArray<string> efforts = ReasoningEfforts.Selectable(model);
        if (efforts.Length > 0)
        {
            string? defaultEffort = ReasoningEfforts.Default(model);
            IEnumerable<string> labels = ReasoningEfforts.SortAscending(efforts).Select(effort => CommanderTexts.ShortEffort(effort) + (string.Equals(effort, defaultEffort, StringComparison.Ordinal) ? "*" : string.Empty));
            return "reasoning: " + string.Join('/', labels);
        }

        ModelReasoning? reasoning = model.Reasoning;
        if (reasoning?.DefaultEnabled != true && reasoning?.Mandatory != true)
        {
            return null;
        }

        string effort = reasoning.DefaultEffort?.Trim() ?? string.Empty;
        return effort.Length > 0 ? "reasoning: " + effort : "reasoning: default";
    }
}
