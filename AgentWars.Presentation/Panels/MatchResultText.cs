using System.Collections.Immutable;

namespace AgentWars.Presentation.Panels;

/// <summary>The words of the result screen's Result section.</summary>
/// <remarks>
/// <para>Purpose: Holds what the new-game screen shows for a finished match: the heading, the turn and date line, and the result line.</para>
/// <para>When to use: Returned by <see cref="MatchResults.Build"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Heading">The sentence of <see cref="EndDialogs.MatchOver"/>.</param>
/// <param name="DateLine">"Turn N · date", or "Turn N" when there is no date.</param>
/// <param name="Line">The result line as runs, empty when the match has none.</param>
public sealed record MatchResultText(string Heading, string DateLine, ImmutableArray<ResultRun> Line);
