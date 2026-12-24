using AgentWars.Host.Clients;

namespace AgentWars.Godot.Battles;

/// <summary>What <see cref="BattleOthers"/> works with.</summary>
/// <remarks>
/// <para>Purpose: Groups the parts of the battle host that the others' handler reads, so that its constructor takes one argument.</para>
/// <para>When to use: By <see cref="BattleHost"/> when it makes the handler.</para>
/// <para>Expected outcome: Every member is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BattleOthersParts
{
    /// <summary>The parts of the battle host.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="BattleOthers"/> its host.</para>
    /// <para>When to use: Set when <see cref="BattleHost"/> builds the handler.</para>
    /// <para>Expected outcome: The host's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleHostParts Host { get; init; }

    /// <summary>The battle world.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="BattleOthers"/> its world.</para>
    /// <para>When to use: Set when <see cref="BattleHost"/> builds the handler.</para>
    /// <para>Expected outcome: The host's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleWorld World { get; init; }

    /// <summary>Opens a held battle to watch.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="BattleOthers"/> its watching.</para>
    /// <para>When to use: Set when <see cref="BattleHost"/> builds the handler.</para>
    /// <para>Expected outcome: The host's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleWatching Watching { get; init; }

    /// <summary>The desk that holds the drafts of a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="BattleOthers"/> its desk.</para>
    /// <para>When to use: Set when <see cref="BattleHost"/> builds the handler.</para>
    /// <para>Expected outcome: The host's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BeatDesk Desk { get; init; }

    /// <summary>The player's own battle.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="BattleOthers"/> its human.</para>
    /// <para>When to use: Set when <see cref="BattleHost"/> builds the handler.</para>
    /// <para>Expected outcome: The host's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required HumanBattle Human { get; init; }

    /// <summary>The battles that arrived and are held.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="BattleOthers"/> its items.</para>
    /// <para>When to use: Set when <see cref="BattleHost"/> builds the handler.</para>
    /// <para>Expected outcome: The host's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required List<BattleArrived> Items { get; init; }

    /// <summary>What the host lets this ask of it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <see cref="BattleOthers"/> its links.</para>
    /// <para>When to use: Set when <see cref="BattleHost"/> builds the handler.</para>
    /// <para>Expected outcome: The host's own object, never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required BattleOthersLinks Links { get; init; }
}
