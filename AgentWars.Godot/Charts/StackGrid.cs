using AgentWars.Presentation.Charts;
using Godot;

namespace AgentWars.Godot.Charts;

/// <summary>Lays out the relationship stacks in equal columns that fill the row.</summary>
/// <remarks>
/// <para>Purpose: The owner asked for the stacks centered in equal-sized columns across the charts dialog's width, as the reference spreads them over its row. A narrow dialog wraps them into more rows.</para>
/// <para>When to use: As the parent of the relationship stacks.</para>
/// <para>Expected outcome: <see cref="ChartsLayout.StackColumns"/> columns of one width, each stack centered in its column and at the top of its row.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class StackGrid : Container
{
    /// <summary>The room between two columns, and between two rows.</summary>
    private const float Gap = 16f;

    /// <summary>The column count of the last layout, so a new minimum size is asked for only when it changes.</summary>
    private int _columns;

    /// <summary>Gives the smallest size that holds the stacks in the columns that the current width allows.</summary>
    /// <remarks>
    /// <para>Purpose: The row grows by a row of stacks when they wrap.</para>
    /// <para>When to use: By the engine.</para>
    /// <para>Expected outcome: The widest stack's width, and the height of the rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The size.</returns>
    public override Vector2 _GetMinimumSize()
    {
        List<Control> stacks = Stacks();
        if (stacks.Count == 0)
        {
            return Vector2.Zero;
        }

        float widest = stacks.Max(stack => stack.GetCombinedMinimumSize().X);
        int columns = ChartsLayout.StackColumns(Size.X, widest, Gap, stacks.Count);
        return new Vector2(widest, RowHeights(stacks, columns).Sum() + (Gap * (RowCount(stacks.Count, columns) - 1)));
    }

    /// <summary>Places the stacks when the row is sorted.</summary>
    /// <remarks>
    /// <para>Purpose: Equal columns over the whole width, each stack centered in its own.</para>
    /// <para>When to use: By the engine.</para>
    /// <para>Expected outcome: Each stack at its smallest size in its cell. A change of width that changes the column count asks for a new minimum size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="what">The notification.</param>
    public override void _Notification(int what)
    {
        if (what != NotificationSortChildren)
        {
            return;
        }

        List<Control> stacks = Stacks();
        if (stacks.Count == 0)
        {
            return;
        }

        float widest = stacks.Max(stack => stack.GetCombinedMinimumSize().X);
        int columns = ChartsLayout.StackColumns(Size.X, widest, Gap, stacks.Count);
        float cell = Math.Max(widest, (Size.X - (Gap * (columns - 1))) / columns);
        float[] heights = RowHeights(stacks, columns);
        float top = 0f;
        for (int index = 0; index < stacks.Count; index++)
        {
            int row = index / columns;
            if (index > 0 && index % columns == 0)
            {
                top += heights[row - 1] + Gap;
            }

            Vector2 size = stacks[index].GetCombinedMinimumSize();
            float left = ((index % columns) * (cell + Gap)) + ((cell - size.X) / 2f);
            FitChildInRect(stacks[index], new Rect2(new Vector2(left, top), size));
        }

        // The column count follows the width, and the height follows the column count, so a change asks for a new minimum size once.
        if (columns != _columns)
        {
            _columns = columns;
            UpdateMinimumSize();
        }
    }

    /// <summary>Gives the visible stacks in order.</summary>
    /// <returns>The stacks.</returns>
    private List<Control> Stacks() => [.. GetChildren().OfType<Control>().Where(child => child.Visible)];

    /// <summary>Gives the height of each row: its tallest stack.</summary>
    /// <param name="stacks">The stacks.</param>
    /// <param name="columns">The column count.</param>
    /// <returns>One height for each row.</returns>
    private static float[] RowHeights(List<Control> stacks, int columns)
    {
        var heights = new float[RowCount(stacks.Count, columns)];
        for (int index = 0; index < stacks.Count; index++)
        {
            heights[index / columns] = Math.Max(heights[index / columns], stacks[index].GetCombinedMinimumSize().Y);
        }

        return heights;
    }

    /// <summary>Gives how many rows the stacks take.</summary>
    /// <param name="count">The count of stacks.</param>
    /// <param name="columns">The column count.</param>
    /// <returns>The rows.</returns>
    private static int RowCount(int count, int columns) => (count + columns - 1) / columns;
}
