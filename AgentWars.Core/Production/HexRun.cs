using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Production;

/// <summary>One line of a queue as it is worked on.</summary>
/// <remarks>
/// <para>Purpose: Lets the loop change a count in place.</para>
/// <para>When to use: By the build loop.</para>
/// <para>Expected outcome: An immutable value that the loop replaces.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Item">The item.</param>
/// <param name="Count">How many are left.</param>
internal readonly record struct HexRunEntry(QueueItem Item, int Count);

/// <summary>The working data of one hex.</summary>
/// <remarks>
/// <para>Purpose: Collects what the build loop changes for the hex.</para>
/// <para>When to use: By the build loop and the step that settles a hex.</para>
/// <para>Expected outcome: A mutable object that lives for one hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HexRun
{
    /// <summary>Starts the working data of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the queue and the kept item.</para>
    /// <para>When to use: At the start of the build loop.</para>
    /// <para>Expected outcome: Working data equal to what the hex had.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="production">What the hex had in production.</param>
    /// <param name="points">The points available.</param>
    /// <param name="fortifiableLeft">The cells that can still be fortified.</param>
    public HexRun(HexProduction production, int points, int fortifiableLeft)
    {
        Queue = [.. production.Queue.Select(entry => new HexRunEntry(entry.Item, entry.Count))];
        Keep = production.KeepBuilding;
        Points = points;
        FortifiableLeft = fortifiableLeft;
    }

    /// <summary>The entries still to build.</summary>
    /// <remarks>
    /// <para>Purpose: The queue as the loop works on it.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: The entries in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<HexRunEntry> Queue { get; }

    /// <summary>The kept item.</summary>
    /// <remarks>
    /// <para>Purpose: Refills the queue, and is cleared when the hex cannot build it.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: The item or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public QueueItem? Keep { get; set; }

    /// <summary>The points left.</summary>
    /// <remarks>
    /// <para>Purpose: Goes down as items are built.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: A number that is not negative.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Points { get; set; }

    /// <summary>The cells that can still be fortified.</summary>
    /// <remarks>
    /// <para>Purpose: Limits fortifications.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: A number that is not negative.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int FortifiableLeft { get; set; }

    /// <summary>The cells to fortify.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the fortifications that were paid for.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: A number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Fortifications { get; set; }

    /// <summary>The credits to add.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the credits that were paid for.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: A number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Credits { get; set; }

    /// <summary>The unit types to build, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes the new units.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: One entry for each unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<UnitType> Spawned { get; } = [];

    /// <summary>The last item that was used up.</summary>
    /// <remarks>
    /// <para>Purpose: Confirms the kept item when the queue ends empty.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: The item or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public QueueItem? LastDepleted { get; set; }

    /// <summary>Whether a fortification found no cell left.</summary>
    /// <remarks>
    /// <para>Purpose: Pauses the queue.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: True after such a step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FortificationPaused { get; set; }

    /// <summary>The unit type whose cap stopped the loop.</summary>
    /// <remarks>
    /// <para>Purpose: Pauses the queue.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: The type or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public UnitType? CapBlocked { get; set; }
}
