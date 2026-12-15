using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Commanders;

/// <summary>The commanders of the last started game, and the model picked last.</summary>
/// <remarks>
/// <para>Purpose: The commander popover copies from the last game, and a new row starts with the model that was picked last in any popover (the reference's setSelectedModel). Both are kept between runs in the settings file under <c>[commanders]</c>, as one text.</para>
/// <para>When to use: The client reads the text at its start and writes it when a game starts or a model is picked.</para>
/// <para>Expected outcome: A text of lines with tabs, written with <c>\n</c> and read back to an equal value. No line holds a key.</para>
/// <para>Exceptions: None. A text that cannot be read gives an empty value.</para>
/// </remarks>
/// <param name="Rows">The commanders, in row order.</param>
/// <param name="LastModelId">The model picked last, or null.</param>
public sealed record LastGameCommanders(ImmutableArray<RememberedCommander> Rows, string? LastModelId)
{
    /// <summary>The value of a client that has played nothing.</summary>
    /// <remarks>
    /// <para>Purpose: No rows and no model.</para>
    /// <para>When to use: When the settings file has none.</para>
    /// <para>Expected outcome: The same value each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static LastGameCommanders Empty { get; } = new([], null);

    /// <summary>Whether a game was started before.</summary>
    /// <remarks>
    /// <para>Purpose: The copy button says "No previous game" until one was.</para>
    /// <para>When to use: When the copy button is drawn.</para>
    /// <para>Expected outcome: True when there is at least one row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasPreviousGame => !Rows.IsDefaultOrEmpty;

    /// <summary>Takes the commanders of a match that is starting.</summary>
    /// <remarks>
    /// <para>Purpose: The reference remembers the AI rows of the last match so that the next game can copy them.</para>
    /// <para>When to use: When a match has started from the new-game screen.</para>
    /// <para>Expected outcome: One row for each AI row, and the first model chosen among them, else the model kept before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The choices the match started with.</param>
    public static LastGameCommanders From(Lobby.LobbyModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        ImmutableArray<RememberedCommander> rows = [.. Enumerable.Range(0, model.Rows.Length)
            .Where(index => model.Rows[index].Kind == SeatKind.Ai)
            .Select(index => new RememberedCommander(model.CommanderAt(index), model.CommanderAt(index).HasKey))];
        string? chosen = rows.Select(row => row.Choice.ModelId).FirstOrDefault(id => !string.IsNullOrWhiteSpace(id));
        return new LastGameCommanders(rows, chosen ?? model.LastGame.LastModelId);
    }

    /// <summary>Writes the value as text.</summary>
    /// <remarks>
    /// <para>Purpose: One value for the settings file.</para>
    /// <para>When to use: When a game starts or a model is picked.</para>
    /// <para>Expected outcome: A line "model", a tab and the ID, then one line "row" for each commander with the model, effort, sort, doctrine, nickname and a 0 or 1 for the key flag, separated by tabs. Lines end with <c>\n</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The text.</returns>
    public string ToText()
    {
        List<string> lines = [];
        if (!string.IsNullOrEmpty(LastModelId))
        {
            lines.Add("model\t" + Clean(LastModelId));
        }

        foreach (RememberedCommander row in Rows.IsDefault ? [] : Rows)
        {
            CommanderChoice choice = row.Choice;
            lines.Add(string.Join('\t', "row", Clean(choice.ModelId), Clean(choice.Effort), ProviderRouting.NameOf(choice.Sort), choice.Doctrine.ToString(), Clean(choice.Nickname), row.UsedRememberedKey ? "1" : "0"));
        }

        return string.Join('\n', lines);
    }

    /// <summary>Reads a value from text.</summary>
    /// <remarks>
    /// <para>Purpose: The reverse of <see cref="ToText"/>.</para>
    /// <para>When to use: When the client starts.</para>
    /// <para>Expected outcome: The value, with a line that cannot be read skipped and an unknown sort or doctrine replaced by the default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    /// <returns>The value.</returns>
    public static LastGameCommanders Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Empty;
        }

        string? lastModel = null;
        List<RememberedCommander> rows = [];
        foreach (string line in text.Split('\n'))
        {
            string[] fields = line.TrimEnd('\r').Split('\t');
            if (fields is ["model", var model])
            {
                lastModel = model.Length > 0 ? model : null;
            }
            else if (fields is ["row", var modelId, var effort, var sort, var doctrine, var nickname, var used])
            {
                rows.Add(new RememberedCommander(
                    new CommanderChoice(
                        modelId.Length > 0 ? modelId : null,
                        effort.Length > 0 ? effort : null,
                        ProviderRouting.Parse(sort),
                        Enum.TryParse(doctrine, out DoctrineChoice parsed) && Enum.IsDefined(parsed) ? parsed : DoctrineChoice.Balanced,
                        nickname),
                    string.Equals(used, "1", StringComparison.Ordinal)));
            }
        }

        return new LastGameCommanders([.. rows], lastModel);
    }

    /// <summary>Takes away what would break the line format.</summary>
    /// <remarks>
    /// <para>Purpose: A tab or a line end in a field would split the line.</para>
    /// <para>When to use: When a field is written.</para>
    /// <para>Expected outcome: The text with tabs and line ends replaced by spaces.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="field">The field, or null.</param>
    private static string Clean(string? field) => (field ?? string.Empty).Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' ');
}
