using Godot;

namespace AgentWars.Godot;

/// <summary>Small helpers for Godot nodes that more than one screen needs.</summary>
/// <remarks>
/// <para>Purpose: Holds the one way to empty a node, so that no screen writes the remove-and-free loop again, and the one test of whether a node is on its way out.</para>
/// <para>When to use: Call the members on any <see cref="Node"/> in place of a hand-written loop.</para>
/// <para>Expected outcome: The node behaves the same as the loop it replaces.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class NodeHelpers
{
    /// <summary>Removes every child of a node and queues each for freeing.</summary>
    /// <remarks>
    /// <para>Purpose: Empties a container before it is filled again. The children leave the tree at once, so the node's own child count is zero when the call returns, and the nodes are freed at the end of the frame.</para>
    /// <para>When to use: When a list, a table or a panel rebuilds its rows.</para>
    /// <para>Expected outcome: The node has no children. A node that already has none is left as it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node to empty.</param>
    public static void FreeChildren(this Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>Tells whether a node, or one of its ancestors, is queued for freeing.</summary>
    /// <remarks>
    /// <para>Purpose: A node leaves the tree at the end of the frame in which it was queued, and its parent cannot take a child while it removes it. A handler that a leaving node raises, such as a field's focus loss, must not add nodes there at once.</para>
    /// <para>When to use: In a handler that a node may raise while it is freed.</para>
    /// <para>Expected outcome: The node itself when it is queued, an ancestor when one is, or null when neither is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="node">The node.</param>
    public static Node? LeavingNode(this Node node)
    {
        for (Node? at = node; at is not null; at = at.GetParent())
        {
            if (at.IsQueuedForDeletion())
            {
                return at;
            }
        }

        return null;
    }
}
