using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Movement;

/// <summary>The cells a mover may march over, in the order of the battle's footprint.</summary>
/// <remarks>
/// <para>Purpose: The reference's march set, a JavaScript set whose order is the footprint order with the origin added last. The searches walk it in that order, so a hash set would change a result.</para>
/// <para>When to use: Build it with <see cref="ForMover"/> once for a mover, and pass it to the march searches.</para>
/// <para>Expected outcome: Distinct cells in order, with constant-time membership.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MarchSet
{
    /// <summary>The members for lookups.</summary>
    /// <remarks>
    /// <para>Purpose: Constant-time membership.</para>
    /// <para>When to use: By <see cref="Contains"/> only.</para>
    /// <para>Expected outcome: The same cells as <see cref="Cells"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<HexCell> _members;

    /// <summary>Creates a march set from cells in order.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the first place of each cell.</para>
    /// <para>When to use: In tests, and through <see cref="ForMover"/>.</para>
    /// <para>Expected outcome: A set that lists each cell once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The cells, possibly with repeats.</param>
    public MarchSet(IEnumerable<HexCell> cells)
    {
        ArgumentNullException.ThrowIfNull(cells);
        _members = [];
        ImmutableArray<HexCell>.Builder ordered = ImmutableArray.CreateBuilder<HexCell>();
        foreach (HexCell cell in cells)
        {
            if (_members.Add(cell))
            {
                ordered.Add(cell);
            }
        }

        Cells = ordered.ToImmutable();
    }

    /// <summary>Gets the cells in order.</summary>
    /// <remarks>
    /// <para>Purpose: The iteration order of the reference's set.</para>
    /// <para>When to use: When a search walks every cell.</para>
    /// <para>Expected outcome: Each cell once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Cells { get; }

    /// <summary>Tells whether the set holds a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Membership for the neighbor lookups.</para>
    /// <para>When to use: In the searches.</para>
    /// <para>Expected outcome: True for a member.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    public bool Contains(HexCell cell) => _members.Contains(cell);

    /// <summary>Tells whether another side's fortification blocks a cell for a mover.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>isCellBlockedByFortification</c>: a fortified cell stops everyone but its owner.</para>
    /// <para>When to use: By <see cref="ForMover"/> and the ferry checks.</para>
    /// <para>Expected outcome: True when the cell has an owner who is not the mover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="mover">The mover's owner.</param>
    public static bool BlockedByFortification(Battle battle, HexCell cell, Owner mover)
    {
        ArgumentNullException.ThrowIfNull(battle);
        return battle.FortificationOwners.TryGetValue(cell, out Owner owner) && owner != mover;
    }

    /// <summary>Builds the cells a mover may march over.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>tacticalMarchSetForMover</c>: the footprint without the cells another side fortified, and the origin always.</para>
    /// <para>When to use: At the start of a march check or search.</para>
    /// <para>Expected outcome: The footprint in order, then the origin when it was dropped or is outside.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="battle">The battle.</param>
    /// <param name="footprint">The cells of the battle area, in order.</param>
    /// <param name="mover">The mover's owner.</param>
    /// <param name="origin">The cell the mover stands on, or null.</param>
    public static MarchSet ForMover(Battle battle, IEnumerable<HexCell> footprint, Owner mover, HexCell? origin)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(footprint);
        GameLog.Trace("Building the march set of {0} in battle {1}", mover, battle.Id);
        IEnumerable<HexCell> open = footprint.Where(cell => !BlockedByFortification(battle, cell, mover));
        return new MarchSet(origin is { } start ? open.Append(start) : open);
    }
}
