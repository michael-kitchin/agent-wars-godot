using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Charts;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Relations;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>How the AI commanders see one side: a spoke graph and a card of rows.</summary>
/// <remarks>
/// <para>Purpose: The subject sits at the hub and each reporter on a ring around it. A line's color is the stance, its width grows with trust, and a dash marks a report that is old or missing. Under it, a row for each reporter gives the stance, trust, threat, hexes taken and the turn of the report. The rules and words come from Presentation.</para>
/// <para>When to use: One for each side that a commander reports on, in the Relationships block.</para>
/// <para>Expected outcome: Redrawn with <see cref="Fill"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class RelationshipStackView : VBoxContainer
{
    /// <summary>The distance, in pixels, from the hub to each reporter's node.</summary>
    private const float SpokeRadius = 58f;

    /// <summary>The radius, in pixels, of the subject's circle at the hub.</summary>
    private const float HubRadius = 14f;

    /// <summary>The radius, in pixels, of each reporter's circle, which is also its hover distance less two pixels.</summary>
    private const float NodeRadius = 11f;

    /// <summary>The spoke graph under the heading.</summary>
    private readonly SpokeGraph _graph = new();

    /// <summary>The row card: six columns of headings, then one row for each reporter.</summary>
    private readonly GridContainer _card = new() { Columns = 6 };

    /// <summary>The stack's heading, which names the subject or says it is the viewer's side.</summary>
    private readonly Label _heading = new();

    /// <summary>Builds an empty stack.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the heading, the graph and the card.</para>
    /// <para>When to use: Once for each subject.</para>
    /// <para>Expected outcome: No rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RelationshipStackView()
    {
        _heading.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        _heading.AddThemeFontSizeOverride("font_size", 14);
        _card.AddThemeConstantOverride("h_separation", 12);
        _card.AddThemeConstantOverride("v_separation", 3);

        // The reference centers the heading, the graph and the card in the stack.
        _heading.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _card.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        AddChild(_heading);
        AddChild(_graph);
        AddChild(_card);
    }

    /// <summary>The shared tooltip.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the spoke sentence.</para>
    /// <para>When to use: Set once by the dialog.</para>
    /// <para>Expected outcome: Null shows none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ChartTooltip? Tooltip { get => _graph.Tooltip; set => _graph.Tooltip = value; }

    /// <summary>The control whose coordinates the tooltip uses.</summary>
    /// <remarks>
    /// <para>Purpose: Places the tooltip.</para>
    /// <para>When to use: Set once by the dialog.</para>
    /// <para>Expected outcome: Null shows none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Control? Host { get => _graph.Host; set => _graph.Host = value; }

    /// <summary>Shows the stack of one subject.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the graph and the card from the snapshot.</para>
    /// <para>When to use: When the dialog opens or refreshes.</para>
    /// <para>Expected outcome: A row for each reporter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="snapshot">The snapshot.</param>
    /// <param name="subject">The side reported on.</param>
    /// <param name="subjectIsViewer">Whether it is the viewer's own side.</param>
    public void Fill(ChartsSnapshot snapshot, ChartSeat subject, bool subjectIsViewer)
    {
        ImmutableArray<RelationshipRow> rows = RelationshipRules.Rows(snapshot, subject.Seat);
        string NameOf(SeatId seat) => snapshot.Seats.FirstOrDefault(candidate => candidate.Seat == seat)?.Name ?? "Side " + seat.Number;
        _heading.Text = ChartsText.StackHeading(subject.Name, subjectIsViewer);
        _graph.Show(subject.Seat, rows, NameOf);
        _card.FreeChildren();

        foreach (string heading in ChartsText.RowCardHeadings)
        {
            Label label = Cell(heading, ChromeColors.MutedText);
            if (heading == "Taken")
            {
                label.SetTip(ChartsText.TakenTip);
            }

            _card.AddChild(label);
        }

        foreach (RelationshipRow row in rows)
        {
            _card.AddChild(Cell(NameOf(row.Reporter), ChromeColors.Text));
            _card.AddChild(Pill(row));
            _card.AddChild(new ScoreBar { Value = row.Trust, CustomMinimumSize = new Vector2(54f, 16f) });
            _card.AddChild(new ScoreBar { Value = row.Threat, CustomMinimumSize = new Vector2(54f, 16f) });
            _card.AddChild(Cell(ChartsText.Taken(row), ChromeColors.Text));
            _card.AddChild(Cell(ChartsText.AsOf(row), row.Age == ReportAge.Old ? ChromeColors.ErrorText : ChromeColors.Text));
        }

        if (rows.IsEmpty)
        {
            _card.AddChild(Cell(ChartsText.NoReporterOnSide, ChromeColors.MutedText));
        }
    }

    /// <summary>Builds one text cell of the row card.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every heading and value of the card the same 12-point text.</para>
    /// <para>When to use: For each heading and text value of the card.</para>
    /// <para>Expected outcome: A label in the given color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="color">The text color.</param>
    /// <returns>The label.</returns>
    private static Label Cell(string text, RgbColor color)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(color));
        return label;
    }

    /// <summary>Builds the stance pill of a reporter's row.</summary>
    /// <remarks>
    /// <para>Purpose: A reported stance is a rounded pill filled with its color and dark text. A missing report is a muted outline with muted text.</para>
    /// <para>When to use: For the Stance column of each row.</para>
    /// <para>Expected outcome: A pill holding the Presentation's stance text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The reporter's row.</param>
    /// <returns>The pill.</returns>
    private static PanelContainer Pill(RelationshipRow row)
    {
        var pill = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        Color fill = row.Stance is { } stance && row.Age != ReportAge.None ? ChromeTheme.ToColor(ChartColors.StanceColor(stance)) : new Color(0f, 0f, 0f, 0f);
        var box = new StyleBoxFlat { BgColor = fill, ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 1, ContentMarginBottom = 1 };
        box.SetCornerRadiusAll(8);
        if (row.Age == ReportAge.None)
        {
            box.BorderColor = ChromeTheme.ToColor(ChromeColors.MutedText);
            box.SetBorderWidthAll(1);
        }

        pill.AddThemeStyleboxOverride("panel", box);
        Label text = Cell(ChartsText.StancePill(row), row.Age == ReportAge.None ? ChromeColors.MutedText : new RgbColor(0x10, 0x16, 0x1D));
        pill.AddChild(text);
        return pill;
    }

    /// <summary>A bar and a number for a score.</summary>
    /// <remarks>
    /// <para>Purpose: Shows trust or threat from 0 to the highest score. A missing score is a dashed empty bar.</para>
    /// <para>When to use: In the row card.</para>
    /// <para>Expected outcome: A small drawn control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed partial class ScoreBar : Control
    {
        /// <summary>The score shown, or null when the reporter gave none.</summary>
        /// <remarks>
        /// <para>Purpose: Sets the bar's length against the highest relationship score and the number beside it.</para>
        /// <para>When to use: Set once when the card is built.</para>
        /// <para>Expected outcome: A filled bar and number, or a dashed empty bar and a dash when null.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public int? Value { get; init; }

        public override void _Draw()
        {
            Font font = GetThemeDefaultFont();
            var track = new Rect2(0f, 5f, 32f, 6f);
            Color muted = ChromeTheme.ToColor(ChromeColors.MutedText);
            if (Value is { } value)
            {
                DrawRect(track, ChromeTheme.ToColor(ChromeColors.Divider));
                DrawRect(new Rect2(track.Position, new Vector2(track.Size.X * Math.Clamp(value, 0, AgentWars.Core.Diplomacy.RelationshipScores.Max) / AgentWars.Core.Diplomacy.RelationshipScores.Max, track.Size.Y)), ChromeTheme.ToColor(ChromeColors.Accent));
                DrawString(font, new Vector2(36f, 13f), value.ToString(System.Globalization.CultureInfo.InvariantCulture), HorizontalAlignment.Left, -1f, 12, ChromeTheme.ToColor(ChromeColors.Text));
            }
            else
            {
                DrawDashedLine(new Vector2(0f, 8f), new Vector2(32f, 8f), muted, 1f, 3f);
                DrawString(font, new Vector2(36f, 13f), "–", HorizontalAlignment.Left, -1f, 12, muted);
            }
        }
    }

    /// <summary>The spoke graph.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the hub, the ring and the lines, and shows the sentence of the node under the pointer.</para>
    /// <para>When to use: Inside a <see cref="RelationshipStackView"/>.</para>
    /// <para>Expected outcome: A fixed-size control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed partial class SpokeGraph : Control
    {
        /// <summary>The side at the hub.</summary>
        private SeatId _subject;

        /// <summary>The reporters' rows, one spoke each, in ring order.</summary>
        private ImmutableArray<RelationshipRow> _rows = [];

        /// <summary>Names a reporter in the hover sentence.</summary>
        private Func<SeatId, string> _nameOf = seat => "Side " + seat.Number;

        /// <summary>The shared tooltip that shows a spoke's sentence.</summary>
        /// <remarks>
        /// <para>Purpose: Where the hover text of a reporter's node appears.</para>
        /// <para>When to use: Set through the stack's own property.</para>
        /// <para>Expected outcome: Null shows no tooltip.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public ChartTooltip? Tooltip { get; set; }

        /// <summary>The control whose coordinates the tooltip uses.</summary>
        /// <remarks>
        /// <para>Purpose: Places the tooltip beside the pointer inside the dialog.</para>
        /// <para>When to use: Set through the stack's own property.</para>
        /// <para>Expected outcome: Null shows no tooltip.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public Control? Host { get; set; }

        /// <summary>Builds an empty graph that takes the pointer.</summary>
        /// <remarks>
        /// <para>Purpose: Sizes the control to fit the ring and its nodes, and hides the tooltip when the pointer leaves.</para>
        /// <para>When to use: Once for each stack.</para>
        /// <para>Expected outcome: A square graph with no spokes.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public SpokeGraph()
        {
            float side = (SpokeRadius + NodeRadius + 6f) * 2f;
            CustomMinimumSize = new Vector2(side, side);
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
            MouseFilter = MouseFilterEnum.Stop;
            MouseExited += () => Tooltip?.Hide();
        }

        /// <summary>Shows the spokes of one subject.</summary>
        /// <remarks>
        /// <para>Purpose: Replaces the subject, the rows and the namer, and redraws.</para>
        /// <para>When to use: From the stack's fill.</para>
        /// <para>Expected outcome: The graph redraws with one spoke for each row.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="subject">The side at the hub.</param>
        /// <param name="rows">The reporters' rows.</param>
        /// <param name="nameOf">Names a reporter.</param>
        public void Show(SeatId subject, ImmutableArray<RelationshipRow> rows, Func<SeatId, string> nameOf)
        {
            _subject = subject;
            _rows = rows;
            _nameOf = nameOf;
            QueueRedraw();
        }

        public override void _Draw()
        {
            Vector2 center = Size / 2f;
            ImmutableArray<SpokePoint> points = RelationshipRules.SpokePositions(_rows.Length, SpokeRadius);
            Font font = GetThemeDefaultFont();
            for (int index = 0; index < _rows.Length; index++)
            {
                RelationshipRow row = _rows[index];
                Vector2 at = center + new Vector2((float)points[index].X, (float)points[index].Y);
                Color line = row.Stance is { } stance && row.Age != ReportAge.None ? ChromeTheme.ToColor(ChartColors.StanceColor(stance)) : ChromeTheme.ToColor(ChromeColors.MutedText);
                float width = row.Trust is { } trust ? 1f + 1.5f * trust : 1f;
                if (row.Age == ReportAge.Fresh)
                {
                    DrawLine(center, at, line, width, true);
                }
                else
                {
                    DrawDashedLine(center, at, line, width, 4f);
                }
            }

            DrawCircle(center, HubRadius, ChromeTheme.ToColor(SeatPalettes.Of(_subject).Bar));
            DrawString(font, center + new Vector2(-HubRadius, 4f), _subject.Number.ToString(System.Globalization.CultureInfo.InvariantCulture), HorizontalAlignment.Center, HubRadius * 2f, 12, Colors.White);
            for (int index = 0; index < _rows.Length; index++)
            {
                Vector2 at = center + new Vector2((float)points[index].X, (float)points[index].Y);
                SeatId reporter = _rows[index].Reporter;
                DrawCircle(at, NodeRadius, ChromeTheme.ToColor(SeatPalettes.Of(reporter).Bar));
                if (_rows[index].Age == ReportAge.None)
                {
                    DrawArc(at, NodeRadius, 0f, Mathf.Tau, 24, ChromeTheme.ToColor(ChromeColors.MutedText), 1f);
                }

                DrawString(font, at + new Vector2(-NodeRadius, 4f), reporter.Number.ToString(System.Globalization.CultureInfo.InvariantCulture), HorizontalAlignment.Center, NodeRadius * 2f, 11, Colors.White);
            }
        }

        public override void _GuiInput(InputEvent @event)
        {
            if (@event is not InputEventMouseMotion motion || Tooltip is null || Host is null)
            {
                return;
            }

            Vector2 center = Size / 2f;
            ImmutableArray<SpokePoint> points = RelationshipRules.SpokePositions(_rows.Length, SpokeRadius);
            for (int index = 0; index < _rows.Length; index++)
            {
                if ((center + new Vector2((float)points[index].X, (float)points[index].Y)).DistanceTo(motion.Position) <= NodeRadius + 2f)
                {
                    Tooltip.ShowAt(ChartsText.SpokeSentence(_nameOf(_rows[index].Reporter), _rows[index]), [], null, GetGlobalMousePosition() - Host.GetGlobalPosition(), Host.Size);
                    return;
                }
            }

            Tooltip.Hide();
        }
    }
}
