using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Production;

/// <summary>What one seat built in the pass.</summary>
/// <remarks>
/// <para>Purpose: Becomes the seat's report.</para>
/// <para>When to use: By the run.</para>
/// <para>Expected outcome: A mutable object that lives for one pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ProductionTally
{
    /// <summary>Units built by type.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the built units.</para>
    /// <para>When to use: By the spawn step.</para>
    /// <para>Expected outcome: One entry for each type built.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Dictionary<UnitType, int> Built { get; } = [];

    /// <summary>Types stopped by a cap.</summary>
    /// <remarks>
    /// <para>Purpose: Reports the caps that were reached.</para>
    /// <para>When to use: By the build loop.</para>
    /// <para>Expected outcome: A set of types.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HashSet<UnitType> Caps { get; } = [];

    /// <summary>Cells fortified.</summary>
    /// <remarks>
    /// <para>Purpose: Counts fortifications.</para>
    /// <para>When to use: When a hex fortifies.</para>
    /// <para>Expected outcome: A number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Fortifications { get; set; }

    /// <summary>Credits added.</summary>
    /// <remarks>
    /// <para>Purpose: Counts credits.</para>
    /// <para>When to use: When a hex adds credits.</para>
    /// <para>Expected outcome: A number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Credits { get; set; }

    /// <summary>The queues that paused.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes the new pause list and the seat's paused queues.</para>
    /// <para>When to use: When a queue pauses.</para>
    /// <para>Expected outcome: One entry for each paused hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public List<QueuePause> Pauses { get; } = [];
}
