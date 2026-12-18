using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Selection;

namespace AgentWars.Presentation.Panels;

/// <summary>What the selection panel needs to describe a selection inside a battle.</summary>
/// <remarks>
/// <para>Purpose: A battle has no world map or match view of its own, so the panel reads the battle as the rules see it, its board and the drafts of the beat.</para>
/// <para>When to use: Build one each time the selection, the battle, the drafts or the aim changes, and pass it to <see cref="SelectionPanelModel.ForBattle"/>.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BattleSelectionInput
{
    /// <summary>The battle as the rules see it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the hex codes of the battle's footprint and the terrain of each hex.</para>
    /// <para>When to use: When building the panel.</para>
    /// <para>Expected outcome: A planning object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattlePlanning Planning { get; init; }

    /// <summary>The units on the battle's board.</summary>
    /// <remarks>
    /// <para>Purpose: The selected stand-in IDs are looked up here.</para>
    /// <para>When to use: When building the panel.</para>
    /// <para>Expected outcome: A board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required IUnitBoard Board { get; init; }

    /// <summary>The selected units.</summary>
    /// <remarks>
    /// <para>Purpose: What the panel describes.</para>
    /// <para>When to use: When building the panel.</para>
    /// <para>Expected outcome: A selection of stand-in IDs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required UnitSelection Selection { get; init; }

    /// <summary>The orders of the beat that Ready would send.</summary>
    /// <remarks>
    /// <para>Purpose: Each row shows its unit's order.</para>
    /// <para>When to use: When building the panel.</para>
    /// <para>Expected outcome: The drafts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleDrafts Drafts { get; init; }

    /// <summary>The aim that is on.</summary>
    /// <remarks>
    /// <para>Purpose: Decides the hint and the border.</para>
    /// <para>When to use: When building the panel.</para>
    /// <para>Expected outcome: <see cref="AimMode.None"/> when no aim is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AimMode Aim { get; init; } = AimMode.None;

    /// <summary>Whether a beat plays back.</summary>
    /// <remarks>
    /// <para>Purpose: Orders are off during a playback, and the hint says so.</para>
    /// <para>When to use: When building the panel.</para>
    /// <para>Expected outcome: True while a playback runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PlaybackRunning { get; init; }
}
