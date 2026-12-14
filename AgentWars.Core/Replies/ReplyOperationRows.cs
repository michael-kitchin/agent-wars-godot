using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Operations;

namespace AgentWars.Core.Replies;

/// <summary>Reads the <c>operations</c> list and the <c>holdAutomaticFireAgainst</c> field.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>operationCommandParsing.ts</c> and <c>holdAutomaticFireAgainstParsing.ts</c>.</para>
/// <para>When to use: By <see cref="ReplyReader"/>.</para>
/// <para>Expected outcome: The commands or the choice, and the reasons for what was refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ReplyOperationRows
{
    /// <summary>The reason for an operations entry that fits none of the three forms.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text, which shows the model the forms of a launch by option, a launch by objective and a cancel.</para>
    /// <para>When to use: When an entry of the operations list cannot be read.</para>
    /// <para>Expected outcome: The text that the entry was dropped and what was expected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string EntryDrop = "operations entry dropped: expected {\"action\":\"launch\",\"option\":\"<letter>\"}, {\"action\":\"launch\",\"objective\":\"<hex code>\",\"method\":\"land\"|\"sea\"|\"air\"}, or {\"action\":\"cancel\",\"id\":\"<operation id>\"}.";
    /// <summary>The reason for a held fire field that is not a list of side codes.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text for a field that is not an array, or an array with an entry that is not text.</para>
    /// <para>When to use: By <see cref="Hold"/>.</para>
    /// <para>Expected outcome: The text that holdAutomaticFireAgainst was dropped because a list of side codes was expected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string NotAList = "holdAutomaticFireAgainst dropped: expected a list of side codes.";
    /// <summary>The reason for a held fire list that mixes <c>none</c> with side codes.</summary>
    /// <remarks>
    /// <para>Purpose: <c>none</c> clears the list, so it cannot also name sides.</para>
    /// <para>When to use: By <see cref="Hold"/>.</para>
    /// <para>Expected outcome: The text that holdAutomaticFireAgainst was dropped because none cannot be combined with side codes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string MixedClear = "holdAutomaticFireAgainst dropped: \"none\" cannot be combined with side codes.";

    /// <summary>Reads the operation commands.</summary>
    /// <remarks>
    /// <para>Purpose: A launch names an offered option letter, or an objective with a method. A cancel names an operation. Only the first launch of a reply is kept.</para>
    /// <para>When to use: Once for each reply that is not a battle.</para>
    /// <para>Expected outcome: The commands and the reasons. A missing field and an empty list give neither.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The field as written, or null when absent.</param>
    /// <param name="present">True when the field was in the reply.</param>
    public static (ImmutableArray<OperationCommand> Commands, ImmutableArray<string> Drops) Operations(JsonNode? raw, bool present)
    {
        if (!present || (raw is JsonArray { Count: 0 }))
        {
            return ([], []);
        }

        if (raw is not JsonArray array)
        {
            return ([], ["operations dropped: expected an array."]);
        }

        ImmutableArray<OperationCommand>.Builder commands = ImmutableArray.CreateBuilder<OperationCommand>();
        ImmutableArray<string>.Builder drops = ImmutableArray.CreateBuilder<string>();
        bool launched = false;
        foreach (JsonNode? entry in array)
        {
            OperationCommand? command = ReadEntry(entry);
            if (command is null)
            {
                drops.Add(EntryDrop);
            }
            else if (command is not OperationCommand.Cancel && launched)
            {
                drops.Add("operations entry dropped: one launch per turn.");
            }
            else
            {
                launched |= command is not OperationCommand.Cancel;
                commands.Add(command);
            }
        }

        return (commands.ToImmutable(), drops.ToImmutable());
    }

    /// <summary>Reads the held automatic fire choice.</summary>
    /// <remarks>
    /// <para>Purpose: A list of side codes replaces the stored list, and <c>["none"]</c> clears it. An empty list keeps the stored list, because a model that follows a schema often sends an empty list for every optional field.</para>
    /// <para>When to use: Once for each reply.</para>
    /// <para>Expected outcome: The choice, or null, and a reason when the field was refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="raw">The field as written, or null.</param>
    public static (HoldChoice? Choice, ImmutableArray<string> Drops) Hold(JsonNode? raw)
    {
        if (raw is null)
        {
            return (null, []);
        }

        if (raw is not JsonArray array)
        {
            return (null, [NotAList]);
        }

        if (array.Count == 0)
        {
            return (null, []);
        }

        string[] entries = [.. array.Select(item => JsValues.Text(item) is { } text ? ReplyJsonText.JsTrim(text).ToLowerInvariant() : string.Empty)];
        if (entries.Contains(string.Empty))
        {
            return (null, [NotAList]);
        }

        if (entries.All(entry => entry == "none"))
        {
            return (new HoldChoice.Clear(), []);
        }

        return entries.Contains("none") ? (null, [MixedClear]) : (new HoldChoice.Replace([.. entries.Distinct(StringComparer.Ordinal)]), []);
    }

    /// <summary>Reads one entry of the operations list.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts an entry by its <c>action</c> into a launch or a cancel. A cancel needs a non-empty <c>id</c>.</para>
    /// <para>When to use: By <see cref="Operations"/>, once for each entry.</para>
    /// <para>Expected outcome: The command, or null when the entry is not an object, has another action or lacks what the action needs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="entry">The entry as written.</param>
    private static OperationCommand? ReadEntry(JsonNode? entry)
    {
        if (entry is not JsonObject record)
        {
            return null;
        }

        string? action = JsValues.Text(record["action"]);
        if (action == "launch")
        {
            return ReadLaunch(record);
        }

        if (action == "cancel")
        {
            string id = JsValues.Trimmed(record["id"]);
            return id.Length == 0 ? null : new OperationCommand.Cancel(id);
        }

        return null;
    }

    /// <summary>Reads a launch entry.</summary>
    /// <remarks>
    /// <para>Purpose: A launch is either an option letter from the offered table, or an objective code with a method of land, sea or air. A non-empty option that is not a letter wins over the objective and is refused.</para>
    /// <para>When to use: By <see cref="ReadEntry"/> for an entry whose action is <c>launch</c>.</para>
    /// <para>Expected outcome: A launch by option or by objective, or null when neither form is complete.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="record">The entry as written.</param>
    private static OperationCommand? ReadLaunch(JsonObject record)
    {
        string? optionText = JsValues.Text(record["option"]);
        string option = optionText is null ? string.Empty : ReplyJsonText.JsTrim(optionText).ToUpperInvariant();
        if (OperationRules.OptionLetters.Contains(option))
        {
            return new OperationCommand.LaunchOption(option);
        }

        if (optionText is not null && ReplyJsonText.JsTrim(optionText).Length > 0)
        {
            return null;
        }

        string objective = JsValues.Trimmed(record["objective"]).ToUpperInvariant();
        if (!Briefings.MapCodes.HasCodeShape(objective))
        {
            return null;
        }

        OperationChoiceMethod? method = JsValues.Text(record["method"]) switch
        {
            "land" => OperationChoiceMethod.Land,
            "sea" => OperationChoiceMethod.Sea,
            "air" => OperationChoiceMethod.Air,
            _ => null,
        };
        return method is { } found ? new OperationCommand.LaunchObjective(objective, found) : null;
    }
}
