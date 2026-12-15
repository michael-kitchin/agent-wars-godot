namespace AgentWars.Presentation.Reports;

/// <summary>Writes the sentence about fights that a seat did not see.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>formatUnknownBattleAnnouncement</c>. The host sends only continent names, and the client words them.</para>
/// <para>When to use: When the turn summary of a seat is written, with <see cref="AgentWars.Core.Turns.TurnPlayback.UnseenBattles"/>.</para>
/// <para>Expected outcome: Null when no fight went unseen, otherwise Electron's sentence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UnknownBattleSentence
{
    /// <summary>Words the continents of the unseen fights.</summary>
    /// <remarks>
    /// <para>Purpose: "Unknown battle observed in Africa, Europe." or the sentence for an unidentified continent.</para>
    /// <para>When to use: Once for each turn.</para>
    /// <para>Expected outcome: Trimmed unique names, sorted A to Z, joined by a comma and a space. Blank names are dropped, and nothing but blank names gives the unidentified-continent sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="continents">The names that the host sent.</param>
    public static string? Of(IReadOnlyCollection<string> continents)
    {
        ArgumentNullException.ThrowIfNull(continents);
        if (continents.Count == 0)
        {
            return null;
        }

        string[] names = [.. continents.Select(name => name.Trim()).Where(name => name.Length > 0).Distinct(StringComparer.Ordinal).Order(StringComparer.InvariantCulture)];
        return names.Length == 0 ? "Unknown battle observed in an unidentified continent." : $"Unknown battle observed in {string.Join(", ", names)}.";
    }
}
