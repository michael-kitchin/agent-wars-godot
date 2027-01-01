using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Lays out a popup at its final width before anything measures its height.</summary>
/// <remarks>
/// <para>Purpose: A text that fits its content, such as a <see cref="ReportBody"/>, takes its minimum height from its current width. Before its containers have sized it, each word wraps onto its own line, so a popup opens many times too tall and shrinks a frame later. Containers also keep a cached minimum size.</para>
/// <para>When to use: After a popup's content or width changed, and before its size is set, in the same frame.</para>
/// <para>Expected outcome: The panel's minimum size is that of its text at the given width.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PanelMeasure
{
    /// <summary>The height the panel has while it is measured, so that nothing in it needs a scroll bar.</summary>
    private const float MeasuringHeight = 5000f;

    /// <summary>The passes over the tree. Two reach the text that is nested in rows.</summary>
    private const int Passes = 2;

    /// <summary>Sizes the panel to the width, then sorts its containers and drops the cached minimum sizes.</summary>
    /// <remarks>
    /// <para>Purpose: The caller reads the true minimum height in the same frame.</para>
    /// <para>When to use: By a popup that is about to take its size. The caller sets the final size in the same frame, so nothing is drawn at the measuring height.</para>
    /// <para>Expected outcome: Each control in the panel has its final width.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="panel">The panel, in the scene tree.</param>
    /// <param name="width">The panel's final width.</param>
    public static void Settle(Control panel, float width)
    {
        panel.Size = new Vector2(width, MeasuringHeight);
        for (int pass = 0; pass < Passes; pass++)
        {
            Sort(panel);
            Forget(panel);
        }
    }

    /// <summary>Tells every container, from the top, to place its children now.</summary>
    private static void Sort(Node node)
    {
        if (node is Container container)
        {
            container.Notification((int)Container.NotificationSortChildren);
        }

        foreach (Node child in node.GetChildren())
        {
            Sort(child);
        }
    }

    /// <summary>Drops the cached minimum size of every control, from the top.</summary>
    private static void Forget(Node node)
    {
        if (node is Control control)
        {
            control.UpdateMinimumSize();
        }

        foreach (Node child in node.GetChildren())
        {
            Forget(child);
        }
    }
}
