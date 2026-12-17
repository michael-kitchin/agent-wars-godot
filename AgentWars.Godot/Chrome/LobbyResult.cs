using AgentWars.Presentation.Panels;
using Godot;
using static AgentWars.Godot.Chrome.LobbyParts;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds the Result section of the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: A finished match shows its turn and date, and how it ended, above the screen's other sections. Each side that the line names carries its numbered flag.</para>
/// <para>When to use: By <see cref="LobbyScreen"/> while it holds a result.</para>
/// <para>Expected outcome: A padded section followed by the same rule as the other sections. A match with no result line shows only the date line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbyResult
{
    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: The RESULT title, the muted date line and the result line as a flow of words and flagged names.</para>
    /// <para>When to use: Each time the screen renders with a result.</para>
    /// <para>Expected outcome: A container that holds the section and its rule.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null result.</para>
    /// </remarks>
    /// <param name="result">The words of the section.</param>
    public static VBoxContainer Build(MatchResultText result)
    {
        ArgumentNullException.ThrowIfNull(result);
        VBoxContainer section = Section("RESULT", 4);
        section.Name = "Result";
        section.AddChild(MutedBody(result.DateLine));
        if (!result.Line.IsDefaultOrEmpty)
        {
            HFlowContainer line = FlagWords.Flow();
            FlagWords.AddRuns(line, result.Line, false);
            section.AddChild(Spaced(line, 8, result.Rows.IsDefaultOrEmpty ? 0 : 12));
        }

        if (!result.Rows.IsDefaultOrEmpty)
        {
            section.AddChild(StandingsList.Build(result));
        }

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 0);
        box.AddChild(Padded(section));
        box.AddChild(Rule());
        return box;
    }

    /// <summary>Puts space above and below a control.</summary>
    /// <remarks>
    /// <para>Purpose: The reference gives the result line 8 px above and 12 px below when the rows follow.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The control inside a margin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="inner">The control.</param>
    /// <param name="above">The space above, in pixels.</param>
    /// <param name="below">The space below, in pixels.</param>
    private static MarginContainer Spaced(Control inner, int above, int below)
    {
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_top", above);
        margin.AddThemeConstantOverride("margin_bottom", below);
        margin.AddChild(inner);
        return margin;
    }
}
