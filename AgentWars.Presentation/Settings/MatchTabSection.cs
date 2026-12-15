using System.Collections.Immutable;

namespace AgentWars.Presentation.Settings;

/// <summary>One titled group of rows on the Match tab.</summary>
/// <remarks>
/// <para>Purpose: Groups the rows as the new-game screen's Forces and Game Options do.</para>
/// <para>When to use: Made by <see cref="MatchTabModel"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Title">The group's title, in capitals.</param>
/// <param name="Rows">The rows in order.</param>
public sealed record MatchTabSection(string Title, ImmutableArray<MatchTabRow> Rows);
