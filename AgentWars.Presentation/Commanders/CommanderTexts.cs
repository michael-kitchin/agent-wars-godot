using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Commanders;

/// <summary>The words of the commander popover and of a row's commander button.</summary>
/// <remarks>
/// <para>Purpose: Labels, tips, choices and the button's summary, letter for letter from the reference (commanderPopoverLabels, commanderSummary, openRouterProviderSort, doctrineDescriptions and sideNicknames).</para>
/// <para>When to use: By the popover and the new-game screen.</para>
/// <para>Expected outcome: Constants, small lists and pure functions.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CommanderTexts
{
    /// <summary>The label of the nickname field.</summary>
    public const string NicknameLabel = "Nickname";

    /// <summary>The label of the key field.</summary>
    public const string ApiKeyLabel = "API key";

    /// <summary>The label of the model list.</summary>
    public const string ModelLabel = "Model";

    /// <summary>The label of the reasoning list, which also sets the width of every label.</summary>
    public const string ReasoningLabel = "Reasoning";

    /// <summary>The label of the provider list.</summary>
    public const string ProviderLabel = "Provider";

    /// <summary>The label of the doctrine list.</summary>
    public const string DoctrineLabel = "Doctrine";

    /// <summary>The tip of the nickname field.</summary>
    public const string NicknameTip = "The name shown for this side during a match. It starts as the short home name and resets when this side's home changes.";

    /// <summary>The tip of the key field.</summary>
    public const string ApiKeyTip = "Enter the OpenRouter key for this opponent. Click away or press Enter to keep it. Clear the field and leave it to forget this opponent's key.";

    /// <summary>The tip of the refresh button.</summary>
    public const string RefreshModelsTip = "Load the model list again. If that fails, the message appears in the AI activity log.";

    /// <summary>The first item of the model list.</summary>
    public const string SelectModel = "— Select model —";

    /// <summary>The summary of a commander with no model.</summary>
    public const string NoModelSummary = "No model · standing orders only";

    /// <summary>The summary of a seat that the built-in commander played.</summary>
    /// <remarks>
    /// <para>Purpose: The end-of-match standings name the scripted commander. The reference has none, so this is a deviation the user chose.</para>
    /// <para>When to use: In a standings row for an AI seat with no model that the port played.</para>
    /// <para>Expected outcome: "Built-in commander".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BuiltInSummary = "Built-in commander";

    /// <summary>The text of a row's button while it has no model.</summary>
    public const string NoModelButton = "Select Model";

    /// <summary>The most characters of a nickname.</summary>
    public const int NicknameMaxLength = Nicknames.MaxLength;

    /// <summary>The provider choices in the order of the list.</summary>
    public static ImmutableArray<ProviderSort> ProviderSorts { get; } = [ProviderSort.Throughput, ProviderSort.Price, ProviderSort.Latency, ProviderSort.Nitro];

    /// <summary>The doctrine choices in the order of the list.</summary>
    public static ImmutableArray<DoctrineChoice> Doctrines { get; } = [DoctrineChoice.Aggressive, DoctrineChoice.Balanced, DoctrineChoice.Cautious, DoctrineChoice.Random];

    /// <summary>Names a provider choice.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's labels.</para>
    /// <para>When to use: For the provider list.</para>
    /// <para>Expected outcome: Highest Throughput, Lowest Price, Lowest Latency or Priority Service (Nitro).</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sort">The choice.</param>
    /// <returns>The label.</returns>
    public static string ProviderName(ProviderSort sort) => sort switch
    {
        ProviderSort.Price => "Lowest Price",
        ProviderSort.Latency => "Lowest Latency",
        ProviderSort.Nitro => "Priority Service (Nitro)",
        _ => "Highest Throughput",
    };

    /// <summary>Names a doctrine choice.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's labels.</para>
    /// <para>When to use: For the doctrine list and the button.</para>
    /// <para>Expected outcome: Aggressive, Balanced, Cautious or Random.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choice">The choice.</param>
    /// <returns>The label.</returns>
    public static string DoctrineName(DoctrineChoice choice) => choice switch
    {
        DoctrineChoice.Aggressive => "Aggressive",
        DoctrineChoice.Cautious => "Cautious",
        DoctrineChoice.Random => "Random",
        _ => "Balanced",
    };

    /// <summary>Describes a doctrine choice.</summary>
    /// <remarks>
    /// <para>Purpose: The popover shows the description under the doctrine list.</para>
    /// <para>When to use: When the doctrine is shown or changed.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choice">The choice.</param>
    /// <returns>The sentence.</returns>
    public static string DoctrineDescription(DoctrineChoice choice) => choice switch
    {
        DoctrineChoice.Aggressive => "Attacks early, accepts losses, and strikes cities it does not plan to hold.",
        DoctrineChoice.Cautious => "Guards its home, fights only at an advantage, and grows its forces before attacking.",
        DoctrineChoice.Random => "Draws Aggressive, Balanced, or Cautious when the game starts. The draw is revealed when the game ends.",
        _ => "Uses speed and surprise, attacks weak points, and avoids the enemy's strengths.",
    };

    /// <summary>Gives the text to show in the nickname field.</summary>
    /// <remarks>
    /// <para>Purpose: A cleaned nickname, or the default when it is empty or the same as the default.</para>
    /// <para>When to use: When the popover opens and when the field is left.</para>
    /// <para>Expected outcome: Never an empty text unless the default is empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">What the field holds.</param>
    /// <param name="defaultNickname">The side's default, the short home name.</param>
    /// <returns>The text to show.</returns>
    public static string NicknameField(string? value, string defaultNickname)
    {
        string cleaned = Nicknames.Normalize(value);
        return cleaned.Length == 0 || string.Equals(cleaned, Nicknames.Normalize(defaultNickname), StringComparison.Ordinal) ? defaultNickname : cleaned;
    }

    /// <summary>Capitalises the first letter of a reasoning effort.</summary>
    /// <remarks>
    /// <para>Purpose: The list shows "High" for "high".</para>
    /// <para>When to use: For effort labels.</para>
    /// <para>Expected outcome: The effort with its first letter in upper case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="effort">The effort.</param>
    /// <returns>The label.</returns>
    public static string CapitalEffort(string effort) => effort.Length == 0 ? effort : char.ToUpperInvariant(effort[0]) + effort[1..];

    /// <summary>Shortens a reasoning effort.</summary>
    /// <remarks>
    /// <para>Purpose: The model list's suffix writes "Med" and "Min".</para>
    /// <para>When to use: For the model labels.</para>
    /// <para>Expected outcome: None, Min, Low, Med, High, Xhigh or Max, or the capitalised effort when it is not one of them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="effort">The effort.</param>
    /// <returns>The short label.</returns>
    public static string ShortEffort(string effort) => effort switch
    {
        "none" => "None",
        "minimal" => "Min",
        "low" => "Low",
        "medium" => "Med",
        "high" => "High",
        "xhigh" => "Xhigh",
        "max" => "Max",
        _ => CapitalEffort(effort),
    };

    /// <summary>Gives the model name that a button shows.</summary>
    /// <remarks>
    /// <para>Purpose: Drops the price suffix and the provider prefix: "OpenAI: GPT X [$1.00/M]" is "GPT X".</para>
    /// <para>When to use: By <see cref="Summary"/>.</para>
    /// <para>Expected outcome: An empty text for no label and for "No model".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelLabel">The model's label in the list.</param>
    /// <returns>The name.</returns>
    public static string ModelDisplayName(string? modelLabel)
    {
        if (string.IsNullOrWhiteSpace(modelLabel))
        {
            return string.Empty;
        }

        int bracket = modelLabel.IndexOf(" [", StringComparison.Ordinal);
        string name = (bracket >= 0 ? modelLabel[..bracket] : modelLabel).Trim();
        if (name.Length == 0 || string.Equals(name, "No model", StringComparison.Ordinal))
        {
            return string.Empty;
        }

        int colon = name.IndexOf(": ", StringComparison.Ordinal);
        return (colon >= 0 ? name[(colon + 2)..] : name).Trim();
    }

    /// <summary>Summarises a commander.</summary>
    /// <remarks>
    /// <para>Purpose: "GPT X · High · Aggressive", or "No model · standing orders only". A Random doctrine reads "Random, drew Cautious" once the draw is known. A null doctrine choice leaves the doctrine part out.</para>
    /// <para>When to use: For a row's button, the commander cards and the end-of-match standings.</para>
    /// <para>Expected outcome: The summary text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelLabel">The model's label in the list, or null.</param>
    /// <param name="effort">The reasoning effort, or null.</param>
    /// <param name="doctrine">The doctrine choice, or null when it is not known.</param>
    /// <param name="revealed">The doctrine that Random drew, or null.</param>
    /// <returns>The summary.</returns>
    public static string Summary(string? modelLabel, string? effort, DoctrineChoice? doctrine, Doctrine? revealed = null)
    {
        string name = ModelDisplayName(modelLabel);
        if (name.Length == 0)
        {
            return NoModelSummary;
        }

        List<string> parts = [name];
        if (effort?.Trim() is { Length: > 0 } trimmed)
        {
            parts.Add(CapitalEffort(trimmed));
        }

        if (doctrine is { } choice)
        {
            parts.Add(choice == DoctrineChoice.Random && revealed is { } drawn ? $"Random, drew {DoctrineName(Enum.Parse<DoctrineChoice>(drawn.ToString()))}" : DoctrineName(choice));
        }

        return string.Join(" · ", parts);
    }

    /// <summary>Gives the text of a row's commander button.</summary>
    /// <remarks>
    /// <para>Purpose: "Select Model" while no model is chosen, and the summary after.</para>
    /// <para>When to use: When a row is drawn.</para>
    /// <para>Expected outcome: The button's text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="modelLabel">The model's label in the list, or null.</param>
    /// <param name="effort">The reasoning effort, or null.</param>
    /// <param name="doctrine">The doctrine choice.</param>
    /// <param name="revealed">The doctrine that Random drew, or null.</param>
    /// <returns>The text.</returns>
    public static string ButtonText(string? modelLabel, string? effort, DoctrineChoice doctrine, Doctrine? revealed = null)
    {
        string summary = Summary(modelLabel, effort, doctrine, revealed);
        return string.Equals(summary, NoModelSummary, StringComparison.Ordinal) ? NoModelButton : summary;
    }
}
