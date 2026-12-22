using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Lobby;

/// <summary>One row of the Load panel.</summary>
/// <remarks>
/// <para>Purpose: Holds the two lines of a saved match: its heading and its detail.</para>
/// <para>When to use: Made by <see cref="SavedMatchRows.Rows"/>.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Index">The place of the file in the list given to <see cref="SavedMatchRows.Rows"/>.</param>
/// <param name="Heading">The map and the turn.</param>
/// <param name="Detail">When it was saved, who plays, and whether it is finished.</param>
public sealed record SavedMatchRow(int Index, string Heading, string Detail);

/// <summary>Words the rows of the Load panel and the Continue button.</summary>
/// <remarks>
/// <para>Purpose: Every sentence of the saved-match list is decided here, with the time fixed by the caller so that tests can set it.</para>
/// <para>When to use: When the Load panel opens or the title screen shows.</para>
/// <para>Expected outcome: Rows with a heading and a detail, and the sentence for an empty list.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SavedMatchRows
{
    /// <summary>The sentence for a list with no saved match.</summary>
    public const string Empty = "No saved matches yet.";

    /// <summary>Builds the rows.</summary>
    /// <remarks>
    /// <para>Purpose: The heading is "{Map} · turn {N}" and the detail "{when} · {who}", ending in " · Finished" for a finished match.</para>
    /// <para>When to use: When the Load panel opens.</para>
    /// <para>Expected outcome: One row for each file, in the order given. "{when}" is Now under a minute, the time of day today, Yesterday, or a date such as Dec 8, all in the offset of <paramref name="now"/>. "{who}" is solo for one person, "{h} humans, {a} AI" for several, and observed for none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="files">The files, newest first.</param>
    /// <param name="now">The present, in the offset that decides today and yesterday.</param>
    public static ImmutableArray<SavedMatchRow> Rows(IReadOnlyList<SavedMatchFileInput> files, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(files);
        return
        [
            .. files.Select((file, index) => new SavedMatchRow(
                index,
                string.Create(CultureInfo.InvariantCulture, $"{file.MapName} · turn {file.Turn}"),
                string.Create(CultureInfo.InvariantCulture, $"{When(file.SavedAt, now)} · {Who(file)}{(file.IsFinished ? " · Finished" : string.Empty)}"))),
        ];
    }

    /// <summary>Makes the Continue entry of the title screen from the newest unfinished file.</summary>
    /// <remarks>
    /// <para>Purpose: The caption of Continue needs the map, the turn and the save time.</para>
    /// <para>When to use: When the title screen shows and a file was found.</para>
    /// <para>Expected outcome: The entry for <see cref="TitleModel.EntriesFor"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="file">The file that Continue opens.</param>
    public static ContinueEntry ContinueOf(SavedMatchFileInput file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return new ContinueEntry(file.MapName, file.Turn, file.SavedAt);
    }

    /// <summary>Says when a file was saved.</summary>
    private static string When(DateTimeOffset saved, DateTimeOffset now)
    {
        DateTimeOffset local = saved.ToOffset(now.Offset);
        if (now - saved < TimeSpan.FromMinutes(1))
        {
            return "Now";
        }

        if (local.Date == now.Date)
        {
            return local.ToString("h:mm tt", CultureInfo.InvariantCulture);
        }

        return local.Date == now.Date.AddDays(-1) ? "Yesterday" : local.ToString("MMM d", CultureInfo.InvariantCulture);
    }

    /// <summary>Says who plays.</summary>
    private static string Who(SavedMatchFileInput file) => file.HumanSeats switch
    {
        0 => "observed",
        1 => "solo",
        _ => string.Create(CultureInfo.InvariantCulture, $"{file.HumanSeats} humans, {file.AiSeats} AI"),
    };
}
