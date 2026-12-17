using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds wrapping lines of words and flagged side names.</summary>
/// <remarks>
/// <para>Purpose: The chat history, the staged lines and the result line each mix words with a side's numbered flag and name, and must wrap at a word. This holds the parts they share.</para>
/// <para>When to use: Make a flow with <see cref="Flow"/>, then add sides and words in reading order.</para>
/// <para>Expected outcome: Plain labels only. A text is never read as markup.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FlagWords
{
    /// <summary>Makes a flow that wraps its parts.</summary>
    /// <remarks>
    /// <para>Purpose: The container for one line of words and names.</para>
    /// <para>When to use: Before adding sides and words.</para>
    /// <para>Expected outcome: A flow that fills its row, with 4 px between parts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HFlowContainer Flow()
    {
        var flow = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Pass };
        flow.AddThemeConstantOverride("h_separation", 4);
        flow.AddThemeConstantOverride("v_separation", 1);
        return flow;
    }

    /// <summary>Adds a side's flag and name.</summary>
    /// <remarks>
    /// <para>Purpose: Every name carries its numbered flag.</para>
    /// <para>When to use: Where a side is named.</para>
    /// <para>Expected outcome: A pair that wraps as one part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flow">The flow.</param>
    /// <param name="seatNumber">The seat's number, for the flag.</param>
    /// <param name="name">The side's name.</param>
    /// <param name="bold">Whether to draw the name in semibold.</param>
    public static void AddSide(HFlowContainer flow, int seatNumber, string name, bool bold)
    {
        var pair = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        pair.AddThemeConstantOverride("separation", 4);
        var badge = new SeatBadge();
        badge.Show(seatNumber);
        pair.AddChild(badge);
        pair.AddChild(Word(name, bold, false));
        flow.AddChild(pair);
    }

    /// <summary>Adds words, one label for each.</summary>
    /// <remarks>
    /// <para>Purpose: A flow breaks only between its parts, so each word is a part. A text that begins without a space belongs to the part before it, so a comma or a full stop stays next to the name it follows.</para>
    /// <para>When to use: For the words between and after names.</para>
    /// <para>Expected outcome: One label for each word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flow">The flow.</param>
    /// <param name="text">The words.</param>
    /// <param name="bold">Whether to draw them in semibold.</param>
    /// <param name="muted">Whether to draw them in the muted color.</param>
    public static void AddWords(HFlowContainer flow, string text, bool bold, bool muted)
    {
        string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int at = 0; at < words.Length; at++)
        {
            bool glued = at == 0 && text.Length > 0 && text[0] != ' ' && flow.GetChildCount() > 0 && flow.GetChild(flow.GetChildCount() - 1) is HBoxContainer;
            if (glued)
            {
                ((HBoxContainer)flow.GetChild(flow.GetChildCount() - 1)).AddChild(Word(words[at], bold, muted));
            }
            else
            {
                flow.AddChild(Word(words[at], bold, muted));
            }
        }
    }

    /// <summary>Adds the runs of a sentence.</summary>
    /// <remarks>
    /// <para>Purpose: A sentence of words and named sides is added the same way everywhere: a run with a seat is a flagged name, any other run is words.</para>
    /// <para>When to use: For the result line and the knockout line.</para>
    /// <para>Expected outcome: The parts are in the flow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flow">The flow.</param>
    /// <param name="runs">The runs.</param>
    /// <param name="muted">Whether the words are muted.</param>
    public static void AddRuns(HFlowContainer flow, IEnumerable<AgentWars.Presentation.Panels.ResultRun> runs, bool muted)
    {
        foreach (AgentWars.Presentation.Panels.ResultRun run in runs)
        {
            if (run.Seat is { } seat)
            {
                AddSide(flow, seat.Number, run.Text, false);
            }
            else
            {
                AddWords(flow, run.Text, false, muted);
            }
        }
    }

    /// <summary>Makes a label of one word.</summary>
    /// <remarks>
    /// <para>Purpose: The smallest part of a flow.</para>
    /// <para>When to use: By <see cref="AddSide"/> and <see cref="AddWords"/>.</para>
    /// <para>Expected outcome: A label that takes no mouse input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The word.</param>
    /// <param name="bold">Whether to draw it in semibold.</param>
    /// <param name="muted">Whether to draw it in the muted color.</param>
    private static Label Word(string text, bool bold, bool muted)
    {
        var label = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (bold)
        {
            label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        }

        if (muted)
        {
            label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(AgentWars.Presentation.Style.ChromeColors.MutedText));
        }

        return label;
    }
}
