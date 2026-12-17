using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Battles;

/// <summary>What the held-view rule needs to know about one pending view.</summary>
/// <remarks>
/// <para>Purpose: Lets <see cref="HeldViews{T}"/> decide without knowing the Godot type that carries a view.</para>
/// <para>When to use: Returned by the function that a <see cref="HeldViews{T}"/> is given.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turn">The turn of the view.</param>
/// <param name="Viewer">The seat that the view is for, or null for an observer who sees every side.</param>
/// <param name="IsPlain">True when the view has no playback, no report and no birth, so that a newer one can stand in for it.</param>
/// <param name="IsResult">True when the item is a match result and not a view of a running turn.</param>
public readonly record struct HeldFacts(int Turn, SeatId? Viewer, bool IsPlain, bool IsResult);

/// <summary>The views and results that arrive while a battle is on screen.</summary>
/// <remarks>
/// <para>Purpose: A turn's view or a match result must not open over a battle, so they wait in order until it closes. A new view takes the place of the one before it only when both are for the same turn and viewer and neither carries a playback, a report or a birth, because those are shown once and must not be lost. A result is never replaced.</para>
/// <para>When to use: The battle host adds each pending view while it is active and drains them when the battle has closed.</para>
/// <para>Expected outcome: Items come out in arrival order, with only the replacements above.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <typeparam name="T">The pending item.</typeparam>
public sealed class HeldViews<T>
{
    /// <summary>The held items and what is known of each.</summary>
    private readonly List<(T Item, HeldFacts Facts)> _held = [];

    /// <summary>Reads the facts of an item.</summary>
    private readonly Func<T, HeldFacts> _facts;

    /// <summary>Makes an empty queue.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the queue its way of reading an item.</para>
    /// <para>When to use: Once for a match.</para>
    /// <para>Expected outcome: An empty queue.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the function is null.</para>
    /// </remarks>
    /// <param name="facts">Reads the facts of an item.</param>
    public HeldViews(Func<T, HeldFacts> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        _facts = facts;
    }

    /// <summary>The number of held items.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host tell whether anything waits.</para>
    /// <para>When to use: At any time.</para>
    /// <para>Expected outcome: 0 when empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Count => _held.Count;

    /// <summary>Holds an item, or lets it take the place of the last one.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the replacement rule of the class.</para>
    /// <para>When to use: For each pending view that arrives while a battle is active.</para>
    /// <para>Expected outcome: The item is last in the queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item.</param>
    public void Add(T item)
    {
        HeldFacts facts = _facts(item);
        if (_held.Count > 0 && _held[^1].Facts is { IsResult: false, IsPlain: true } last && facts is { IsResult: false, IsPlain: true } && last.Turn == facts.Turn && last.Viewer == facts.Viewer)
        {
            _held[^1] = (item, facts);
            return;
        }

        _held.Add((item, facts));
    }

    /// <summary>Takes every held item, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the host what to show when the battle has closed.</para>
    /// <para>When to use: When the last battle has closed.</para>
    /// <para>Expected outcome: The items in arrival order, and an empty queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<T> Drain()
    {
        T[] items = [.. _held.Select(held => held.Item)];
        _held.Clear();
        return items;
    }
}
