using System.Collections.Immutable;

namespace AgentWars.Presentation.Tooltips;

/// <summary>The content of a tip, as lines of runs.</summary>
/// <remarks>
/// <para>Purpose: Control tips and hex tooltips share one content type, so one panel draws both.</para>
/// <para>When to use: Return it from a tip provider. A null or empty tip shows nothing.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Lines">The lines, each a list of runs.</param>
public sealed record TipText(ImmutableArray<ImmutableArray<TipRun>> Lines)
{
    /// <summary>Makes a tip of one plain sentence.</summary>
    /// <remarks>
    /// <para>Purpose: Most control tips are one sentence.</para>
    /// <para>When to use: By tip providers.</para>
    /// <para>Expected outcome: A tip of one line, or an empty tip for blank text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The sentence.</param>
    public static TipText Plain(string sentence) =>
        string.IsNullOrWhiteSpace(sentence) ? new TipText([]) : new TipText([[new TipRun(sentence.Trim())]]);

    /// <summary>Makes a tip of lines of runs.</summary>
    /// <remarks>
    /// <para>Purpose: Lists such as a side's unit counts.</para>
    /// <para>When to use: By tip providers.</para>
    /// <para>Expected outcome: A tip with these lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines.</param>
    public static TipText Of(params ImmutableArray<TipRun>[] lines) => new([.. lines]);

    /// <summary>Whether the tip has no words.</summary>
    /// <remarks>
    /// <para>Purpose: An empty tip never opens.</para>
    /// <para>When to use: Before showing.</para>
    /// <para>Expected outcome: True when every run is blank.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => Lines.IsDefaultOrEmpty || Lines.All(line => line.IsDefaultOrEmpty || line.All(run => string.IsNullOrWhiteSpace(run.Text)));

    /// <summary>Joins all the words into one string.</summary>
    /// <remarks>
    /// <para>Purpose: Tests and logs compare the words, not the styles.</para>
    /// <para>When to use: By tests.</para>
    /// <para>Expected outcome: Runs joined with nothing between them, lines with a newline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string PlainText() => string.Join("\n", Lines.Select(line => string.Concat(line.Select(run => run.Text))));
}
