namespace HexToy.Client;

/// <summary>What the status panel should say about the background survey.</summary>
/// <remarks>
/// <para>Purpose: Carries the survey's text and running flag from <see cref="SurveyRunner"/> to the panel in one immutable value.</para>
/// <para>When to use: Raised by <see cref="SurveyRunner.StatusChanged"/> on the main thread.</para>
/// <para>Expected outcome: An immutable value; the panel shows the text and labels its button by the flag.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The sentence to show, such as the progress or the final outcome.</param>
/// <param name="IsRunning">Whether a survey is running, so the button should offer to cancel it.</param>
public readonly record struct SurveyStatus(string Text, bool IsRunning);
