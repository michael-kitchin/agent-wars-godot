using System.Collections.Immutable;

namespace AgentWars.Core.Replies;

/// <summary>Counts the refused rows of a reply by cause, for the log.</summary>
/// <remarks>
/// <para>Purpose: A refusal's own text can quote what the model wrote, such as a memory key or a unit ID it made up, and the log must hold no model text. This gives the causes in fixed words, so a reader of the log can still see why rows were refused.</para>
/// <para>When to use: Once for each finished consultation, on the reasons that the reply's outcome lists.</para>
/// <para>Expected outcome: A short text made only of the words in <see cref="Causes"/> and numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class RefusalCounts
{
    /// <summary>The word for a reason that no other cause matches.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the counts adding up to the number of reasons.</para>
    /// <para>When to use: By <see cref="CauseOf"/>.</para>
    /// <para>Expected outcome: <c>other</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Other = "other";

    /// <summary>The causes, each with the words that mark it in a reason.</summary>
    /// <remarks>
    /// <para>Purpose: The reasons are texts copied from the reference, so their fixed words are the only sign of the cause. The first row that matches wins, which puts the row kinds (memory to standing order) before the causes that any row can have. A boarding row of any cause counts as boarding, so a reader of the log can see whether a commander tried to move units by sea.</para>
    /// <para>When to use: By <see cref="CauseOf"/> and <see cref="Text"/>.</para>
    /// <para>Expected outcome: In the order the log lists them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<(string Cause, ImmutableArray<string> Marks)> Causes =
    [
        ("memory", ["Memory ", "memoryUpdates ", "memory_"]),
        ("operation", ["operations ", "campaignTarget ", "posture ", "holdAutomaticFireAgainst"]),
        ("agreement", ["agreementDecisions "]),
        ("production", ["production"]),
        ("air", ["Air strike ", "Air drop ", "Air unit ", "Ferry ", "ferryOrders ", "airStrikes ", "airDrops ", "air can move at most", "Duplicate air ", "Duplicate strike ", "Duplicate ferry "]),
        ("missile", ["missileLaunches ", "Missiles cannot", "Duplicate missile ", "from the missile"]),
        ("boarding", ["mbark", "transport_move ", "board", "cargo", "Sealift "]),
        ("standing order", ["assign_order ", "cancel_order ", "standing order", "Patrol waypoint ", "March ", "Defend requires"]),
        ("duplicate", ["Duplicate "]),
        ("malformed", ["entry dropped", "unknown action", "expected ", "requires "]),
        ("not yours", ["only its own side's units"]),
        ("unknown unit", ["nit not found"]),
        ("unknown hex", ["not on this map", "not on map", "could not be resolved"]),
        ("out of range", ["out of range", "out_of_range"]),
        ("too far", ["Invalid distance", "can move at most"]),
    ];

    /// <summary>Writes the counts.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the log one text for the whole reply.</para>
    /// <para>When to use: When a consultation finishes.</para>
    /// <para>Expected outcome: A text such as <c>duplicate 2, out of range 1</c>, or <c>none</c>. It never holds any part of a reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reasons">The reasons of the refused rows.</param>
    public static string Text(ImmutableArray<string> reasons)
    {
        if (reasons.IsDefaultOrEmpty)
        {
            return "none";
        }

        ILookup<string, string> byCause = reasons.ToLookup(CauseOf, StringComparer.Ordinal);
        return string.Join(", ", Causes.Select(row => row.Cause).Append(Other).Where(byCause.Contains).Select(cause => FormattableString.Invariant($"{cause} {byCause[cause].Count()}")));
    }

    /// <summary>Finds the cause of one reason.</summary>
    /// <remarks>
    /// <para>Purpose: Maps a reason to one of the fixed words.</para>
    /// <para>When to use: By <see cref="Text"/>.</para>
    /// <para>Expected outcome: The first cause whose mark the reason holds, or <see cref="Other"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    private static string CauseOf(string reason) =>
        Causes.FirstOrDefault(row => row.Marks.Any(mark => reason.Contains(mark, StringComparison.Ordinal))).Cause ?? Other;
}
