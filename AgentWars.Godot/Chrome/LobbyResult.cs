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
        section.AddChild(Muted(result.DateLine));
        if (!result.Line.IsDefaultOrEmpty)
        {
            HFlowContainer line = FlagWords.Flow();
            foreach (ResultRun run in result.Line)
            {
                if (run.Seat is { } seat)
                {
                    FlagWords.AddSide(line, seat.Number, run.Text, false);
                }
                else
                {
                    FlagWords.AddWords(line, run.Text, false, false);
                }
            }

            section.AddChild(line);
        }

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 0);
        box.AddChild(Padded(section));
        box.AddChild(Rule());
        return box;
    }
}
