namespace HexToy.Logic;

/// <summary>How far a board survey has got.</summary>
/// <remarks>
/// <para>Purpose: Carries progress from the worker thread to whoever displays it, as an immutable value that is safe to hand across threads.</para>
/// <para>When to use: Passed to the report callback of <see cref="BoardSurvey.Run"/> once for each hex.</para>
/// <para>Expected outcome: An immutable value; the final report has both counts equal.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Completed">How many hexes have been surveyed so far.</param>
/// <param name="Total">How many hexes the survey will cover in all.</param>
public readonly record struct SurveyProgress(int Completed, int Total);
