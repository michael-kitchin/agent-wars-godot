using AgentWars.Presentation.Forms;

namespace AgentWars.Presentation.Tests.Forms;

/// <summary>Checks the paired columns of labeled check boxes.</summary>
/// <remarks>
/// <para>Purpose: Proves where the second column of boxes starts and how wide the pair of columns is.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The second column keeps to the form's boundary unless a wide first box would run into it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FormCheckColumnsTests
{
    /// <summary>A wrapped box's mark rises by half the added height.</summary>
    [Theory]
    [InlineData(19, 19, 0)]
    [InlineData(38, 19, -10)]
    [InlineData(57, 19, -19)]
    public void AWrappedMarkStaysWithItsFirstLine(float wrapped, float line, int expected) => Assert.Equal(expected, FormCheckColumns.BoxOffset(wrapped, line));

    /// <summary>Wrapped labels stop before the second column and at the pairs' right edge.</summary>
    [Fact]
    public void WrappedLabelsStayInTheirColumns()
    {
        (float first, float second) = FormCheckColumns.WrapWidths(242f, 452f, 26f);

        Assert.Equal((192f, 184f), (first, second));
    }

    /// <summary>A very narrow column still wraps to a readable width.</summary>
    [Fact]
    public void WrappedWidthsHaveAFloor()
    {
        (float first, float second) = FormCheckColumns.WrapWidths(50f, 90f, 26f);

        Assert.Equal((FormCheckColumns.MinimumWrapWidth, FormCheckColumns.MinimumWrapWidth), (first, second));
    }

    private const float Tolerance = 0.01f;

    /// <summary>The boundary is far enough right.</summary>
    /// <remarks>
    /// <para>Purpose: Boxes line up with the form's own columns when they fit.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The second column starts at the boundary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSecondColumnStartsAtTheBoundaryWhenTheFirstBoxesFit()
    {
        FormCheckColumns columns = FormCheckColumns.Solve(300f, 200f, 150f);

        Assert.Equal(300f, columns.SecondX, Tolerance);
        Assert.Equal(450f, columns.Width, Tolerance);
    }

    /// <summary>A first box is wider than the boundary leaves.</summary>
    /// <remarks>
    /// <para>Purpose: A box never overlaps the next column.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The second column moves right of the widest first box by the least gap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AWideFirstBoxPushesTheSecondColumnRight()
    {
        FormCheckColumns columns = FormCheckColumns.Solve(220f, 260f, 150f);

        Assert.Equal(284f, columns.SecondX, Tolerance);
        Assert.Equal(434f, columns.Width, Tolerance);
    }

    /// <summary>Every row holds one box.</summary>
    /// <remarks>
    /// <para>Purpose: A lone box needs only its own width.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The width is the first box's, and the second column stays at the boundary.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoneBoxNeedsOnlyItsOwnWidth()
    {
        FormCheckColumns columns = FormCheckColumns.Solve(220f, 180f, 0f);

        Assert.Equal(220f, columns.SecondX, Tolerance);
        Assert.Equal(180f, columns.Width, Tolerance);
    }
}
