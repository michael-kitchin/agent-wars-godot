using System.Collections.Immutable;
using AgentWars.Presentation.Forms;

namespace AgentWars.Presentation.Tests.Forms;

/// <summary>Checks the model that lays out labels and controls in columns.</summary>
/// <remarks>
/// <para>Purpose: Proves the widths and offsets of <see cref="FormColumnLayout"/> with plain arithmetic, so that no font or window is needed.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Columns share widths by kind, labels wrap and rebalance as the rules say, and bad input is refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FormColumnLayoutTests
{
    private const float Tolerance = 0.01f;

    private static FormRowSize Pair(FieldKind kind, float label, float control, int pair = 0, float height = 30f) =>
        new(pair, kind, label, control, height);

    private static FormLayout Solve(int pairsPerRow, float? available, params FormRowSize[] rows) =>
        FormColumnLayout.Solve(new FormInput(rows.ToImmutableArray(), pairsPerRow, available, FormLayoutRules.Standard), new FakeMeasure(rows));

    /// <summary>One pair per row with no limit.</summary>
    /// <remarks>
    /// <para>Purpose: The label column is the widest label and each kind takes its widest control.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both lists are 150 wide, both text fields fill the column at 150 too, and the controls start one gap after the labels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KindsShareTheirWidestWidth()
    {
        FormLayout layout = Solve(1, null,
            Pair(FieldKind.List, 100, 120), Pair(FieldKind.List, 150, 150), Pair(FieldKind.Text, 80, 90), Pair(FieldKind.Text, 60, 70));

        Assert.Equal(150f, layout.Pairs[0].LabelWidth, Tolerance);
        Assert.Equal(160f, layout.Pairs[0].ControlX, Tolerance);
        Assert.All(layout.Rows.Take(2), r => Assert.Equal(150f, r.ControlWidth, Tolerance));
        Assert.All(layout.Rows.Skip(2), r => Assert.Equal(150f, r.ControlWidth, Tolerance));
        Assert.Equal(310f, layout.Width, Tolerance);
    }

    /// <summary>A list beside a wider composite row.</summary>
    /// <remarks>
    /// <para>Purpose: A drop-down list fills the control column, as a text field does, so that it ends where the widest row ends.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both lists are as wide as the composite row, which is the widest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ListsFillTheColumnOfAWiderRow()
    {
        FormLayout layout = Solve(1, null, Pair(FieldKind.Other, 80, 230), Pair(FieldKind.List, 80, 120), Pair(FieldKind.List, 80, 140));

        Assert.Equal(230f, layout.Rows[1].ControlWidth, Tolerance);
        Assert.Equal(230f, layout.Rows[2].ControlWidth, Tolerance);
    }

    /// <summary>A form that asks for its lists to fill the room it has.</summary>
    /// <remarks>
    /// <para>Purpose: A narrow form in a wide dialog gives its spare width to the lists, and a form that does not ask keeps their width.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The lists end at the available width, and the same rows with the standard rules stay as wide as their widest list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ListsTakeTheSpareRoomWhenAsked()
    {
        FormRowSize[] rows = [Pair(FieldKind.List, 80, 90), Pair(FieldKind.List, 100, 90)];
        FormInput asking = new(rows.ToImmutableArray(), 1, 400f, new FormLayoutRules { ListsFillRoom = true });
        FormInput standard = asking with { Rules = FormLayoutRules.Standard };

        FormLayout filled = FormColumnLayout.Solve(asking, new FakeMeasure(rows));
        FormLayout kept = FormColumnLayout.Solve(standard, new FakeMeasure(rows));

        Assert.All(filled.Rows, r => Assert.Equal(400f - filled.Pairs[0].ControlX, r.ControlWidth, Tolerance));
        Assert.All(kept.Rows, r => Assert.Equal(90f, r.ControlWidth, Tolerance));
    }

    /// <summary>A form of narrow lists gives each list half its widest item's width.</summary>
    /// <remarks>
    /// <para>Purpose: The match options keep their lists narrow, and the form is narrower by the same amount.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The lists are half as wide in both pair columns, a text field keeps its width, and the form loses the difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NarrowListsTakeHalfTheirWidth()
    {
        FormRowSize[] rows = [Pair(FieldKind.List, 80, 200), Pair(FieldKind.List, 80, 120, 1), Pair(FieldKind.Text, 80, 150)];
        FormInput narrow = new(rows.ToImmutableArray(), 2, null, FormLayoutRules.NarrowLists);

        FormLayout halved = FormColumnLayout.Solve(narrow, new FakeMeasure(rows));
        FormLayout kept = FormColumnLayout.Solve(narrow with { Rules = FormLayoutRules.Standard }, new FakeMeasure(rows));

        Assert.Equal(100f, halved.Rows[0].ControlWidth, Tolerance);
        Assert.Equal(100f, halved.Rows[1].ControlWidth, Tolerance);
        Assert.Equal(150f, halved.Rows[2].ControlWidth, Tolerance);
        Assert.Equal(200f, kept.Rows[1].ControlWidth, Tolerance);
        Assert.True(halved.Width < kept.Width);
    }

    /// <summary>A label wider than the cap wraps.</summary>
    /// <remarks>
    /// <para>Purpose: Long labels never push the control column past the cap.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The label column is the cap, the label takes two lines, the row grows, and a one-line label sits level with a 30 px control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALongLabelWrapsAtTheCap()
    {
        FormLayout layout = Solve(1, null, Pair(FieldKind.Text, 400, 100), Pair(FieldKind.Text, 50, 100));

        Assert.Equal(220f, layout.Pairs[0].LabelWidth, Tolerance);
        Assert.Equal(2, layout.Rows[0].LabelLines);
        Assert.Equal((30f - 17f) / 2f, layout.Rows[0].LabelTop, Tolerance);
        Assert.Equal(Math.Max(30f, layout.Rows[0].LabelTop + 34f), layout.Rows[0].Height, Tolerance);
        Assert.Equal(1, layout.Rows[1].LabelLines);
    }

    /// <summary>The form is wider than the room.</summary>
    /// <remarks>
    /// <para>Purpose: Labels shrink to their floor first, and controls only then, and never below the shrink limit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A little excess takes label width only. A large one takes the labels to the floor and the controls to 70 percent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LabelsShrinkBeforeControls()
    {
        FormRowSize row = Pair(FieldKind.List, 200, 200, height: 60f);
        FormRowSize shortLabel = Pair(FieldKind.List, 72, 200, height: 60f);

        FormLayout a = Solve(1, 400f, row, shortLabel);
        Assert.Equal(190f, a.Pairs[0].LabelWidth, Tolerance);
        Assert.Equal(200f, a.Pairs[0].KindWidths[FieldKind.List], Tolerance);

        FormLayout b = Solve(1, 100f, row, shortLabel);
        Assert.Equal(72f, b.Pairs[0].LabelWidth, Tolerance);
        Assert.Equal(140f, b.Pairs[0].KindWidths[FieldKind.List], Tolerance);
        Assert.True(b.Width > 100f);
    }

    /// <summary>A label would wrap taller than its control.</summary>
    /// <remarks>
    /// <para>Purpose: The label column takes room from the controls until the label fits on one line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The label ends at its natural 100, the control gives up 20, and no control is below its floor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALabelTakesRoomFromItsControls()
    {
        FormLayout layout = Solve(1, 290f, Pair(FieldKind.List, 100, 200));

        Assert.Equal(100f, layout.Pairs[0].LabelWidth, Tolerance);
        Assert.Equal(1, layout.Rows[0].LabelLines);
        Assert.InRange(layout.Pairs[0].KindWidths[FieldKind.List], 140f, 181f);
        Assert.True(layout.Width <= 290.01f);
    }

    /// <summary>Two pairs per row.</summary>
    /// <remarks>
    /// <para>Purpose: Each pair column has its own labels, the second starts after the first with the pair gap, and the lists of both columns share the widest list's width, because like controls are one width in a form.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every list is 150 wide, and the second column begins at the first's right edge plus 18.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PairColumnsShareTheWidthsOfTheirKinds()
    {
        FormLayout layout = Solve(2, null,
            Pair(FieldKind.List, 100, 150, 0), Pair(FieldKind.List, 60, 80, 1), Pair(FieldKind.List, 90, 120, 0), Pair(FieldKind.List, 70, 100, 1));

        Assert.Equal(100f, layout.Pairs[0].LabelWidth, Tolerance);
        Assert.Equal(70f, layout.Pairs[1].LabelWidth, Tolerance);
        Assert.All(layout.Rows, r => Assert.Equal(150f, r.ControlWidth, Tolerance));
        Assert.Equal(150f, layout.Pairs[1].ControlColumnWidth, Tolerance);
        Assert.Equal(layout.Pairs[0].Right + 18f, layout.Pairs[1].LeadX, Tolerance);
        Assert.Equal(layout.Pairs[1].Right, layout.Width, Tolerance);
    }

    /// <summary>Two pairs per row, where a wide text field stands in the first column.</summary>
    /// <remarks>
    /// <para>Purpose: The Game Options case. A wide text field must not stretch the lists of its own column past the lists of the other column.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The text field fills its column at 200, and every list in both columns is 120 wide, the widest list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWideFieldLeavesTheListsOfBothColumnsAlike()
    {
        FormLayout layout = Solve(2, null,
            Pair(FieldKind.Text, 70, 200, 0), Pair(FieldKind.List, 70, 120, 0), Pair(FieldKind.List, 90, 90, 1), Pair(FieldKind.List, 80, 110, 0), Pair(FieldKind.List, 90, 95, 1));

        Assert.Equal(200f, layout.Rows[0].ControlWidth, Tolerance);
        Assert.All(layout.Rows.Skip(1), r => Assert.Equal(120f, r.ControlWidth, Tolerance));
    }

    /// <summary>Two pairs per row in too little room, where one label takes room from its own controls.</summary>
    /// <remarks>
    /// <para>Purpose: Balancing a long label may narrow one column's lists. The lists of both columns then keep the narrower width, so they stay alike and the form still fits.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Every list has the same width, and the form is no wider than the room.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ListsStayAlikeWhenALabelTakesRoom()
    {
        FormLayout layout = Solve(2, 520f,
            Pair(FieldKind.List, 200, 120, 0), Pair(FieldKind.List, 80, 120, 1));

        Assert.Equal(layout.Rows[0].ControlWidth, layout.Rows[1].ControlWidth, Tolerance);
        Assert.True(layout.Width <= 520f + Tolerance);
    }

    /// <summary>A check with its own text.</summary>
    /// <remarks>
    /// <para>Purpose: It stands in the control column with no label and keeps its width.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No label lines, no effect on the kind widths, a form width that only a longer check changes, and a refusal for pair 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASelfLabelledCheckStandsInTheControlColumn()
    {
        FormRowSize Check(float width) => new(0, FieldKind.Check, 0, width, 24) { IsSelfLabelled = true };
        FormRowSize[] shortCheck = [Pair(FieldKind.List, 100, 150, 0), Pair(FieldKind.List, 80, 120, 1), Check(100)];
        FormLayout fits = Solve(2, null, shortCheck);
        FormLayout without = Solve(2, null, shortCheck[0], shortCheck[1]);

        Assert.Equal(0, fits.Rows[2].LabelLines);
        Assert.Equal(without.Width, fits.Width, Tolerance);
        Assert.Equal(without.Pairs[0].KindWidths.Count, fits.Pairs[0].KindWidths.Count);

        FormLayout longer = Solve(2, null, shortCheck[0], shortCheck[1], Check(600));
        Assert.Equal(fits.Pairs[0].ControlX + 600f, longer.Width, Tolerance);

        FormRowSize bad = new(1, FieldKind.Check, 0, 50, 24) { IsSelfLabelled = true };
        Assert.Throws<ArgumentOutOfRangeException>(() => Solve(2, null, bad));
    }

    /// <summary>Leads and tags.</summary>
    /// <remarks>
    /// <para>Purpose: The label and control columns move by the widest lead and tag on every row, including rows that have none.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Label at lead plus side gap, control after label, tag, the side gap and the gap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LeadsAndTagsMoveEveryRow()
    {
        FormLayout layout = Solve(1, null,
            Pair(FieldKind.List, 100, 150) with { LeadWidth = 20 }, Pair(FieldKind.List, 90, 150), Pair(FieldKind.List, 80, 150) with { TagWidth = 30 });

        Assert.Equal(26f, layout.Pairs[0].LabelX, Tolerance);
        Assert.Equal(132f, layout.Pairs[0].TagX, Tolerance);
        Assert.Equal(26f + 100f + 6f + 30f + 10f, layout.Pairs[0].ControlX, Tolerance);
    }

    /// <summary>A read-only value shares its column with lists that shrink.</summary>
    /// <remarks>
    /// <para>Purpose: Read-only text has no box to match, so it takes the whole control column and is not cut while there is room.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The lists shrink with the room, and the value is as wide as the list column, which is wider than its own shrunk kind width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AValueTakesTheWholeControlColumn()
    {
        FormLayout layout = Solve(1, 70f + 10f + 160f,
            Pair(FieldKind.Value, 60, 100, height: 20f), Pair(FieldKind.List, 70, 200));

        Assert.Equal(160f, layout.Pairs[0].KindWidths[FieldKind.List], Tolerance);
        Assert.Equal(80f, layout.Pairs[0].KindWidths[FieldKind.Value], Tolerance);
        Assert.Equal(160f, layout.Rows[0].ControlWidth, Tolerance);
        Assert.Equal(160f, layout.Rows[1].ControlWidth, Tolerance);
    }

    /// <summary>Bad input.</summary>
    /// <remarks>
    /// <para>Purpose: The essential refusals, and the empty form.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Three pairs per row, and pair 1 in a one-pair form, throw. No rows give width 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadInputIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Solve(3, null, Pair(FieldKind.List, 10, 10)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Solve(1, null, Pair(FieldKind.List, 10, 10, 1)));
        FormLayout empty = Solve(1, null);
        Assert.Equal(0f, empty.Width);
        Assert.Empty(empty.Rows);
    }

    private sealed class FakeMeasure(IReadOnlyList<FormRowSize> rows) : ILabelMeasure
    {
        public int LinesAt(int row, float width) => rows[row].IsSelfLabelled ? 0 : Math.Max(1, (int)Math.Ceiling(rows[row].LabelWidth / width));

        public float LineHeight(int row) => 17f;
    }
}
