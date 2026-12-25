using System.Collections.Immutable;
using AgentWars.Presentation.Forms;
using Godot;

namespace AgentWars.Godot.Chrome.Forms;

/// <summary>A container that lays labels and controls out in aligned columns.</summary>
/// <remarks>
/// <para>Purpose: Applies <see cref="FormColumnLayout"/> to real controls: each control column is as wide as its widest item, controls of one kind share one width, labels are left-aligned and wrap, and a label's first line is level with its control's text.</para>
/// <para>When to use: A dialog, popover or panel that has more than one row of labeled controls adds each row through <see cref="AddPair"/>, <see cref="AddSelfLabelled"/>, <see cref="AddNote"/> or <see cref="AddWide"/>, and puts the form under the chrome's theme.</para>
/// <para>Expected outcome: The form's minimum size is its comfortable width, capped by the window, and its rows' height at the width it has. With <see cref="FillsParent"/> it is its fully shrunk width instead, and the parent's width decides the columns. Call <see cref="Refit"/> after a list's items or a note's text change.</para>
/// <para>Exceptions: Outside the tree the form measures nothing, because the chrome's fonts come from the theme above it. It sizes itself again when it enters the tree.</para>
/// </remarks>
internal sealed partial class FormColumns : Container
{
    private readonly List<FormPair> _entries = [];
    private float _reportedHeight;
    private Viewport? _watched;

    /// <summary>How many label and control pairs one row holds: 1 or 2.</summary>
    public int PairsPerRow { get; init; } = 1;

    /// <summary>The gaps and limits of the columns.</summary>
    public FormLayoutRules Rules { get; init; } = FormLayoutRules.Standard;

    /// <summary>The gap between rows.</summary>
    public float RowGap { get; init; } = 8f;

    /// <summary>The least height of a row of pairs.</summary>
    public float RowMinHeight { get; init; }

    /// <summary>The room that the comfortable width leaves free in the window.</summary>
    public float ViewportMargin { get; init; } = 64f;

    /// <summary>Whether the parent sets the form's width, as in a column that another layout sizes.</summary>
    public bool FillsParent { get; init; }

    /// <summary>Whether a long check box label wraps inside its column.</summary>
    public bool WrapChecks { get; init; }

    /// <summary>Adds a label and its control as one pair.</summary>
    /// <remarks>
    /// <para>Purpose: The ordinary row of a form.</para>
    /// <para>When to use: For every labeled control. Style the label before the call, because only its wrapping and alignment are set here.</para>
    /// <para>Expected outcome: Both become children. A list is set to clip its text, so that it can shrink. A value never wraps and ends in an ellipsis.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The label.</param>
    /// <param name="control">The control.</param>
    /// <param name="kind">What the control is.</param>
    public FormPair AddPair(Label label, Control control, FieldKind kind)
    {
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.HorizontalAlignment = HorizontalAlignment.Left;
        label.VerticalAlignment = VerticalAlignment.Top;
        label.SizeFlagsHorizontal = SizeFlags.Fill;
        label.ClipText = false;
        control.SizeFlagsHorizontal = SizeFlags.Fill;
        if (control is OptionButton { } list && kind == FieldKind.List)
        {
            list.ClipText = true;
            list.FitToLongestItem = false;
            list.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        }

        // The value, not its row's label, keeps to one line: an autowrapped value would report almost no width and a height that depends on its column.
        if (control is Label value && kind == FieldKind.Value)
        {
            value.AutowrapMode = TextServer.AutowrapMode.Off;
            value.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            value.HorizontalAlignment = HorizontalAlignment.Left;
        }

        AddChild(label);
        AddChild(control);
        control.VisibilityChanged += Refit;
        return Register(new FormPair(FormRole.Pair, control, c => AddChild(c)) { Label = label, Kind = kind });
    }

    /// <summary>Adds a check box that carries its own text.</summary>
    /// <remarks>
    /// <para>Purpose: Such a check has no label in the label column and needs no word such as On after the box, because its own text is its label.</para>
    /// <para>When to use: For a check box whose text is its label.</para>
    /// <para>Expected outcome: Boxes stand two to a row in paired columns, each left-aligned in its column, with the second column at the form's own second column. An odd last box stands alone in the first column.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="check">The check box, or a row that holds the check box and a small tag beside it.</param>
    public void AddSelfLabelled(Control check) => AddWhole(FormRole.Check, check, WrapChecks ? (check as CheckBox)?.Text : null);

    /// <summary>Adds a muted wrapping line under a field.</summary>
    /// <remarks>
    /// <para>Purpose: Notes run from the control column to the form's right edge.</para>
    /// <para>When to use: For a note, status or description that belongs to the field above.</para>
    /// <para>Expected outcome: It wraps to that width and counts only while visible. It never widens the form.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="note">The note.</param>
    public void AddNote(Label note)
    {
        note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        note.HorizontalAlignment = HorizontalAlignment.Left;
        AddWhole(FormRole.Note, note);
    }

    /// <summary>Adds a control that spans the whole form and ends the current row.</summary>
    /// <remarks>
    /// <para>Purpose: Section titles, rules and blocks that are not a pair.</para>
    /// <para>When to use: For anything that is not a pair, a check or a note.</para>
    /// <para>Expected outcome: The control gets the full width and its own minimum height.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="control">The control.</param>
    public void AddWide(Control control) => AddWhole(FormRole.Wide, control);

    /// <summary>Ends a row that holds fewer pairs than <see cref="PairsPerRow"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Lets one pair stand alone in a form of two pairs per row.</para>
    /// <para>When to use: After the pair.</para>
    /// <para>Expected outcome: The next pair starts a new row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void EndRow() => Register(new FormPair(FormRole.EndRow, null, c => AddChild(c)));

    /// <summary>Measures and places the children again.</summary>
    /// <remarks>
    /// <para>Purpose: A list that refills its items keeps its minimum size, because its text is clipped, so the form must be told.</para>
    /// <para>When to use: After a list's items or a note's text change.</para>
    /// <para>Expected outcome: The form's minimum size and the placement are redone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Refit()
    {
        UpdateMinimumSize();
        QueueSort();
    }

    /// <summary>Removes and frees every child and forgets every entry.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a screen rebuild its rows in the same form.</para>
    /// <para>When to use: Before filling the form again.</para>
    /// <para>Expected outcome: An empty form.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        _entries.Clear();
        this.FreeChildren();

        Refit();
    }

    /// <inheritdoc />
    public override Vector2 _GetMinimumSize()
    {
        if (!IsInsideTree())
        {
            return Vector2.Zero;
        }

        if (FillsParent)
        {
            FormPlan shrunk = Solve(0f, 0f);
            return new Vector2(shrunk.Width, Size.X >= shrunk.Width ? Solve(Size.X, Size.X).Height : shrunk.Height);
        }

        // A wide wrapping row, such as the About sentence, measures at the width the form really has, so it reserves no lines that it does not use.
        FormPlan comfortable = Solve(Math.Max(0f, GetViewportRect().Size.X - ViewportMargin), Math.Max(CustomMinimumSize.X, Size.X));
        return new Vector2(comfortable.Width, comfortable.Height);
    }

    /// <inheritdoc />
    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            Sort();
        }
        else if (what == NotificationPostEnterTree)
        {
            // The comfortable width is capped by the window, so a resize needs a new measure.
            _watched = GetViewport();
            _watched.SizeChanged += Refit;
            Refit();
        }
        else if (what == NotificationExitTree && _watched is not null)
        {
            _watched.SizeChanged -= Refit;
            _watched = null;
        }
        else if (what == NotificationThemeChanged)
        {
            Refit();
        }
    }

    private FormPair Register(FormPair entry)
    {
        _entries.Add(entry);
        return entry;
    }

    private void AddWhole(FormRole role, Control control, string? fullText = null)
    {
        AddChild(control);
        control.VisibilityChanged += Refit;
        Register(new FormPair(role, control, c => AddChild(c)) { FullText = fullText });
    }

    private void Sort()
    {
        if (!IsInsideTree())
        {
            return;
        }

        FormPlan plan = Solve(Size.X > 0f ? Size.X : null, Size.X);
        float y = 0f;
        for (int i = 0; i < plan.Lines.Count; i++)
        {
            foreach (FormPair item in plan.Lines[i])
            {
                PlaceItem(item, plan, y + plan.Offsets[i]);
            }

            y += plan.Heights[i] + RowGap;
        }

        // The height depends on the width that the parent gave, as an autowrapped label's does, so a change of it is reported.
        if (Math.Abs(plan.Height - _reportedHeight) > 0.5f)
        {
            _reportedHeight = plan.Height;
            UpdateMinimumSize();
        }
    }

    private void PlaceItem(FormPair item, FormPlan plan, float y)
    {
        FormPairColumn first = plan.Layout.Pairs[0];
        Control control = item.Control!;
        float height = control.GetCombinedMinimumSize().Y;
        switch (item.Role)
        {
            case FormRole.Pair:
                FormPairColumn column = plan.Layout.Pairs[item.Slot];
                FormRowPlace place = plan.Layout.Rows[item.Row];
                float lineHeight = LabelMeasure.LineHeightOf(item.Label!);
                FitChildInRect(item.Label!, new Rect2(column.LabelX, y + place.LabelTop, column.LabelWidth, Math.Max(1, place.LabelLines) * lineHeight));
                FitChildInRect(control, new Rect2(column.ControlX, y, place.ControlWidth, height));
                float alignedHeight = (item.AlignTo ?? control).GetCombinedMinimumSize().Y;
                PlaceBeside(item.Lead, column.LeadX, y, alignedHeight);
                PlaceBeside(item.Tag, column.TagX, y, alignedHeight);
                break;
            case FormRole.Check:
                float boxX = item.Slot == 0 ? first.LabelX : plan.Checks!.SecondX;
                if (item.Wrapped is { } wrapped && control is CheckBox box && box.Text != wrapped)
                {
                    box.Text = wrapped;
                    box.AddThemeConstantOverride("check_v_offset", item.BoxOffset);
                    height = box.GetCombinedMinimumSize().Y;
                }

                FitChildInRect(control, new Rect2(boxX, y, control.GetCombinedMinimumSize().X, height));
                break;
            case FormRole.Note:
                FitChildInRect(control, new Rect2(first.ControlX, y, Math.Max(1f, plan.Width - first.ControlX), plan.NoteHeight(item)));
                break;
            default:
                FitChildInRect(control, new Rect2(0f, y, plan.WideWidth, height));
                break;
        }
    }

    private void PlaceBeside(Control? side, float x, float y, float rowHeight)
    {
        if (side is { Visible: true })
        {
            Vector2 size = side.GetCombinedMinimumSize();
            FitChildInRect(side, new Rect2(x, y + Math.Max(0f, (rowHeight - size.Y) / 2f), size.X, size.Y));
        }
    }

    private FormPlan Solve(float? available, float outerWidth)
    {
        List<List<FormPair>> lines = BuildLines();
        List<FormRowSize> sizes = [];
        List<Label?> labels = [];
        foreach (FormPair item in lines.SelectMany(line => line))
        {
            if (item.Role == FormRole.Pair)
            {
                item.Row = sizes.Count;
                sizes.Add(MeasureRow(item));
                labels.Add(item.Label);
            }
        }

        FormLayout layout = FormColumnLayout.Solve(new FormInput(sizes.ToImmutableArray(), PairsPerRow, available, Rules), new LabelMeasure(labels));
        return new FormPlan(lines, layout, RowGap, RowMinHeight, outerWidth, CheckColumnsOf(lines, layout));
    }

    // Self-labelled boxes stand two to a row. The second column lines up with the form's own second column, or with its control column when the form has one pair per row.
    private FormCheckColumns? CheckColumnsOf(List<List<FormPair>> lines, FormLayout layout)
    {
        List<FormPair> boxes = lines.Where(line => line[0].Role == FormRole.Check).SelectMany(line => line).ToList();
        if (boxes.Count == 0)
        {
            return null;
        }

        float boundary = PairsPerRow == 2 ? layout.Pairs[1].LabelX : layout.Pairs[0].ControlX;
        foreach (FormPair box in boxes)
        {
            CheckWrap.Measure(box, boundary, layout.Width);
        }

        float Widest(int slot) => boxes.Where(box => box.Slot == slot)
            .Select(box => box.Wrapped is null ? box.Control!.GetCombinedMinimumSize().X : box.WrappedWidth).DefaultIfEmpty(0f).Max();
        return FormCheckColumns.Solve(boundary, Widest(0), Widest(1));
    }

    private static FormRowSize MeasureRow(FormPair item)
    {
        Control control = item.Control!;
        return new FormRowSize(item.Slot, item.Kind, LabelMeasure.NaturalWidth(item.Label!), FieldWidths.Natural(control, item.Kind),
            (item.AlignTo ?? control).GetCombinedMinimumSize().Y)
        {
            LeadWidth = item.Lead is { Visible: true } lead ? lead.GetCombinedMinimumSize().X : 0f,
            TagWidth = item.Tag is { Visible: true } tag ? tag.GetCombinedMinimumSize().X : 0f,
        };
    }

    private List<List<FormPair>> BuildLines()
    {
        List<List<FormPair>> lines = [];
        List<FormPair>? open = null;
        List<FormPair>? openChecks = null;
        foreach (FormPair entry in _entries)
        {
            if (entry.Role == FormRole.EndRow)
            {
                open = null;
                openChecks = null;
                continue;
            }

            bool visible = entry.Control!.Visible;
            SyncVisibility(entry, visible);
            if (!visible)
            {
                continue;
            }

            if (entry.Role == FormRole.Check)
            {
                open = null;
                if (openChecks is null || openChecks.Count >= 2)
                {
                    openChecks = [];
                    lines.Add(openChecks);
                }

                entry.Slot = openChecks.Count;
                openChecks.Add(entry);
                continue;
            }

            openChecks = null;
            if (entry.Role != FormRole.Pair)
            {
                open = null;
                lines.Add([entry]);
                continue;
            }

            if (open is null || open.Count >= PairsPerRow)
            {
                open = [];
                lines.Add(open);
            }

            entry.Slot = open.Count;
            open.Add(entry);
        }

        return lines;
    }

    private static void SyncVisibility(FormPair entry, bool visible)
    {
        foreach (Control? part in new[] { entry.Label, entry.Lead, entry.Tag })
        {
            if (part is not null && part.Visible != visible)
            {
                part.Visible = visible;
            }
        }
    }
}
