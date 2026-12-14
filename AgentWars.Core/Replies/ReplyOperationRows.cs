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
    private const string EntryDrop = "operations entry dropped: expected {\"action\":\"launch\",\"option\":\"<letter>\"}, {\"action\":\"launch\",\"objective\":\"<hex code>\",\"method\":\"land\"|\"sea\"|\"air\"}, or {\"action\":\"cancel\",\"id\":\"<operation id>\"}.";
    private const string NotAList = "holdAutomaticFireAgainst dropped: expected a list of side codes.";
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
