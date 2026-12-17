using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;
using static AgentWars.Godot.Chrome.LobbyParts;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds the standings of a finished match.</summary>
/// <remarks>
/// <para>Purpose: Paints the rows and the total of <see cref="MatchResultText"/> as the reference's game-over standings do, with the seat's numbered flag in place of its dot.</para>
/// <para>When to use: By <see cref="LobbyResult"/> and by the replay's result panel.</para>
/// <para>Expected outcome: A box of rows 10 px apart, then the total line. Every control ignores the mouse, so a panel over the map lets the map pan under it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class StandingsList
{
    /// <summary>The width of the place column.</summary>
    private const float PlaceWidth = 20f;

    /// <summary>Builds the standings.</summary>
    /// <remarks>
    /// <para>Purpose: One row for each seat and the model cost under them.</para>
    /// <para>When to use: When the result has rows.</para>
    /// <para>Expected outcome: A box, or an empty box when there are no rows.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null result.</para>
    /// </remarks>
    /// <param name="result">The result's words.</param>
    public static VBoxContainer Build(MatchResultText result)
    {
        ArgumentNullException.ThrowIfNull(result);
        var box = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        box.AddThemeConstantOverride("separation", 10);
        foreach (StandingRow row in result.Rows)
        {
            box.AddChild(RowOf(row));
        }

        if (!result.Rows.IsDefaultOrEmpty)
        {
            box.AddChild(TotalOf(result.TotalCost));
        }

        return box;
    }

    /// <summary>Builds one row.</summary>
    /// <remarks>
    /// <para>Purpose: The place, the flag and a body with the title line, the commander line and the knockout line.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A row aligned to the top, with 8 px between its columns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static HBoxContainer RowOf(StandingRow row)
    {
        var line = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        line.AddThemeConstantOverride("separation", 8);
        line.AddChild(new Label { Text = row.PlaceText, CustomMinimumSize = new Vector2(PlaceWidth, 0f), VerticalAlignment = VerticalAlignment.Top, MouseFilter = Control.MouseFilterEnum.Ignore });
        var badge = new SeatBadge { MouseFilter = Control.MouseFilterEnum.Ignore };
        badge.Show(row.Seat.Number);
        badge.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        var flag = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        flag.AddThemeConstantOverride("margin_top", 5);
        flag.AddChild(badge);
        line.AddChild(flag);

        var body = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        body.AddThemeConstantOverride("separation", 2);
        body.AddChild(TitleOf(row));
        if (row.CommanderLine is { } commander)
        {
            body.AddChild(Wrapped(commander));
        }

        if (!row.KnockedOutBy.IsDefaultOrEmpty)
        {
            body.AddChild(KnockoutOf(row));
        }

        line.AddChild(body);
        return line;
    }

    /// <summary>Builds the title line.</summary>
    /// <remarks>
    /// <para>Purpose: The name in semibold at the left and the status at the right end, muted but at the body's size as in the reference. A long name is clipped so it cannot push the status out of the panel.</para>
    /// <para>When to use: By <see cref="RowOf"/>.</para>
    /// <para>Expected outcome: A row of two labels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static HBoxContainer TitleOf(StandingRow row)
    {
        var title = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        title.AddThemeConstantOverride("separation", 8);
        var name = new Label { Text = row.Name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, CustomMinimumSize = new Vector2(40f, 0f), MouseFilter = Control.MouseFilterEnum.Ignore };
        name.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        title.AddChild(name);
        var status = new Label { Text = row.Status, MouseFilter = Control.MouseFilterEnum.Ignore };
        status.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        title.AddChild(status);
        return title;
    }

    /// <summary>Builds a muted line that wraps.</summary>
    /// <remarks>
    /// <para>Purpose: The commander line is long and may need more than one line.</para>
    /// <para>When to use: By <see cref="RowOf"/>.</para>
    /// <para>Expected outcome: A muted 12 px label that wraps at words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static Label Wrapped(string text)
    {
        Label label = Muted(text);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        label.CustomMinimumSize = new Vector2(40f, 0f);
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        return label;
    }

    /// <summary>Builds the knockout line.</summary>
    /// <remarks>
    /// <para>Purpose: "Knocked out by" with the credited side's flag, muted and 12 px.</para>
    /// <para>When to use: By <see cref="RowOf"/>.</para>
    /// <para>Expected outcome: A flow of words and a flagged name, all muted at 12 px as in the reference, with the flag unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static HFlowContainer KnockoutOf(StandingRow row)
    {
        HFlowContainer flow = FlagWords.Flow();
        flow.MouseFilter = Control.MouseFilterEnum.Ignore;
        FlagWords.AddRuns(flow, row.KnockedOutBy, true);
        MuteWords(flow);
        return flow;
    }

    /// <summary>Mutes and shrinks every word under a node.</summary>
    /// <remarks>
    /// <para>Purpose: The flow's words come at the body's size and a side's name is unmuted, while the reference's knockout line is muted 12 px text throughout, names included.</para>
    /// <para>When to use: By <see cref="KnockoutOf"/>, after the runs are added.</para>
    /// <para>Expected outcome: Every label under the node, except a seat's flag, is muted and 12 px.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node whose labels change.</param>
    private static void MuteWords(Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is Label word and not SeatBadge)
            {
                word.AddThemeFontSizeOverride("font_size", 12);
                word.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            }

            MuteWords(child);
        }
    }

    /// <summary>Builds the total line.</summary>
    /// <remarks>
    /// <para>Purpose: "Model cost this match" at the left and the sum at the right, 12 px below the rows.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: A muted 12 px line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cost">The total as dollars.</param>
    private static MarginContainer TotalOf(string cost)
    {
        var margin = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        margin.AddThemeConstantOverride("margin_top", 2);
        var line = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        Label label = Muted(StandingTexts.TotalLabel);
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        label.MouseFilter = Control.MouseFilterEnum.Ignore;
        Label value = Muted(cost);
        value.MouseFilter = Control.MouseFilterEnum.Ignore;
        line.AddChild(label);
        line.AddChild(value);
        margin.AddChild(line);
        return margin;
    }
}
