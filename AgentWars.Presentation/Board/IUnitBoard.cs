using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Board;

/// <summary>What the coin layers and the playback script need from a board of units.</summary>
/// <remarks>
/// <para>Purpose: Lets the world map's board and a battle's board feed the same drawing and playback code.</para>
/// <para>When to use: Take it as a parameter wherever only the piles, the viewer and the coin facing matter.</para>
/// <para>Expected outcome: Piles in drawing order, and no hidden state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface IUnitBoard
{
    /// <summary>The seat the board is drawn for, or null for every side.</summary>
    SeatId? Viewer { get; }

    /// <summary>Whether the board is an observer's.</summary>
    bool IsObserving { get; }

    /// <summary>The piles of units, in drawing order.</summary>
    ImmutableArray<UnitPile> Piles { get; }

    /// <summary>Groups of units last seen where they are no longer in sight.</summary>
    ImmutableArray<LastSeenGroup> LastSeen { get; }

    /// <summary>Gives the pile on a cell, or null.</summary>
    /// <param name="cell">The cell.</param>
    UnitPile? PileAt(HexCell cell);

    /// <summary>Tells whether the owner's coins face mirrored, as those of an AI side or of Neutral do.</summary>
    /// <param name="owner">The owner.</param>
    bool IsMirrored(Owner owner);
}
