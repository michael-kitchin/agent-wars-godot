using System.Collections.Immutable;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Forces;

/// <summary>What the Forces tab's own controls have chosen.</summary>
/// <remarks>
/// <para>Purpose: Keeps the filter, the search text, the sort and the folded groups.</para>
/// <para>When to use: The tab's host keeps one for the match and replaces it with each change.</para>
/// <para>Expected outcome: Immutable. Every group starts open.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Filter">The chosen filter.</param>
/// <param name="Search">The search text.</param>
/// <param name="Sort">The sort.</param>
/// <param name="Folded">The unit types whose groups are folded.</param>
public sealed record ForcesTabState(ForcesFilter Filter, string Search, ForcesSort Sort, ImmutableHashSet<UnitType> Folded)
{
    /// <summary>The state at the start.</summary>
    /// <remarks>
    /// <para>Purpose: A starting value.</para>
    /// <para>When to use: When the host is made.</para>
    /// <para>Expected outcome: All, no search, sorted by type, nothing folded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ForcesTabState Start { get; } = new(ForcesFilter.All, string.Empty, ForcesSort.Type, []);

    /// <summary>Chooses a filter.</summary>
    /// <remarks>
    /// <para>Purpose: One filter is chosen at a time.</para>
    /// <para>When to use: When a filter button is pressed.</para>
    /// <para>Expected outcome: The state with that filter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="filter">The filter.</param>
    public ForcesTabState Choose(ForcesFilter filter) => this with { Filter = filter };

    /// <summary>Sets the search text.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps rows whose name or hex code holds the text.</para>
    /// <para>When to use: When the search field changes.</para>
    /// <para>Expected outcome: The state with that text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    public ForcesTabState Searching(string text) => this with { Search = text ?? string.Empty };

    /// <summary>Chooses a sort.</summary>
    /// <remarks>
    /// <para>Purpose: Orders the rows inside each group.</para>
    /// <para>When to use: When the sort button changes.</para>
    /// <para>Expected outcome: The state with that sort.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sort">The sort.</param>
    public ForcesTabState Sorting(ForcesSort sort) => this with { Sort = sort };

    /// <summary>Folds or unfolds a group.</summary>
    /// <remarks>
    /// <para>Purpose: A header press folds an open group and opens a folded one.</para>
    /// <para>When to use: When a group header is pressed.</para>
    /// <para>Expected outcome: The type is in the folded set exactly when it was not before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The group's unit type.</param>
    public ForcesTabState Toggle(UnitType type)
    {
        ImmutableHashSet<UnitType> unfolded = Folded.Remove(type);
        return this with { Folded = ReferenceEquals(unfolded, Folded) ? Folded.Add(type) : unfolded };
    }
}
