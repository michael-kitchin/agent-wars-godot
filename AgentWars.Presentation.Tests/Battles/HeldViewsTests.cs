using AgentWars.Core.Seats;
using AgentWars.Presentation.Battles;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Tests the queue of views that wait for a battle.</summary>
/// <remarks>
/// <para>Purpose: Proves the replacement rule and the order.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HeldViewsTests
{
    /// <summary>A stand-in for a pending view.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the facts and a name to tell items apart.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: An immutable record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Name">The name of the item.</param>
    /// <param name="Facts">What the rule reads.</param>
    private sealed record Item(string Name, HeldFacts Facts);

    /// <summary>Makes a queue that reads the facts of <see cref="Item"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Short form for the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: An empty queue.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static HeldViews<Item> Queue() => new(item => item.Facts);

    /// <summary>Makes a plain view.</summary>
    /// <remarks>
    /// <para>Purpose: Short form for the tests.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A view with no playback, report or birth.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    /// <param name="turn">The turn.</param>
    /// <param name="seat">The viewer's seat number, or 0 for none.</param>
    private static Item Plain(string name, int turn, int seat = 0) => new(name, new HeldFacts(turn, seat == 0 ? null : new SeatId(seat), true, false));

    /// <summary>A plain view takes the place of a plain view of the same turn and viewer.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlainViewReplacesAPlainViewOfTheSameTurnAndViewer()
    {
        HeldViews<Item> queue = Queue();
        queue.Add(Plain("a", 3, 1));
        queue.Add(Plain("b", 3, 1));

        Assert.Equal(["b"], queue.Drain().Select(item => item.Name));
    }

    /// <summary>A different turn or viewer keeps both.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADifferentTurnOrViewerKeepsBoth()
    {
        HeldViews<Item> queue = Queue();
        queue.Add(Plain("a", 3, 1));
        queue.Add(Plain("b", 4, 1));
        queue.Add(Plain("c", 4, 2));

        Assert.Equal(["a", "b", "c"], queue.Drain().Select(item => item.Name));
    }

    /// <summary>A view with a playback, report or birth is never replaced and never replaces.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AViewWithAPlaybackIsKept()
    {
        HeldViews<Item> queue = Queue();
        Item loud = new("loud", new HeldFacts(3, null, false, false));
        queue.Add(loud);
        queue.Add(Plain("after", 3));
        queue.Add(loud with { Name = "loud2" });

        Assert.Equal(["loud", "after", "loud2"], queue.Drain().Select(item => item.Name));
    }

    /// <summary>A match result comes last and is never replaced.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AResultIsKeptInOrder()
    {
        HeldViews<Item> queue = Queue();
        queue.Add(Plain("a", 3));
        queue.Add(new Item("result", new HeldFacts(3, null, true, true)));
        queue.Add(Plain("late", 3));

        Assert.Equal(["a", "result", "late"], queue.Drain().Select(item => item.Name));
    }

    /// <summary>Draining empties the queue.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a rule of the type.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The test passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DrainingEmptiesTheQueue()
    {
        HeldViews<Item> queue = Queue();
        queue.Add(Plain("a", 1));

        Assert.Equal(1, queue.Count);
        Assert.Single(queue.Drain());
        Assert.Equal(0, queue.Count);
        Assert.Empty(queue.Drain());
    }
}
