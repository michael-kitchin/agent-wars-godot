using Godot;

namespace AgentWars.Godot;

/// <summary>Small helpers for Godot nodes that more than one screen needs.</summary>
/// <remarks>
/// <para>Purpose: Holds the one way to empty a node, so that no screen writes the remove-and-free loop again.</para>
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
}
