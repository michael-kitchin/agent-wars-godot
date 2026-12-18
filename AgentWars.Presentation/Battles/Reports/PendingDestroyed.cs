using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.State;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Battles.Reports;

/// <summary>Keeps the strategic units that a battle destroyed until a turn's report can name them.</summary>
/// <remarks>
/// <para>Purpose: A battle's end notice lists the strategic units that it destroyed, and the turn's report says so in each owner's section. After a Fight battle the report of that turn is still held, so the list joins it. After a battle from a marker it waits for the next turn's report.</para>
/// <para>When to use: One for a match. Add the notice's list when a battle ends, and take it when a turn's report is built.</para>
/// <para>Expected outcome: A list is used once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PendingDestroyed
{
    private ImmutableArray<(Owner Owner, string Line)> _lines = [];

    /// <summary>Adds the units that a battle destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: Words them as the turn report does, with one line for each owner.</para>
    /// <para>When to use: When a battle's end notice arrives.</para>
    /// <para>Expected outcome: The lines wait until <see cref="Take"/>. A later battle adds to them.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null list.</para>
    /// </remarks>
    /// <param name="units">The units that the notice names, which may be empty.</param>
    public void Add(IEnumerable<DestroyedBattleUnit> units)
    {
        ArgumentNullException.ThrowIfNull(units);
        _lines = [.. _lines, .. DestroyedInBattleLine.ByOwner(units)];
    }

    /// <summary>Takes the lines and forgets them.</summary>
    /// <remarks>
    /// <para>Purpose: The report that names them is the only one that does.</para>
    /// <para>When to use: When a turn's report is built.</para>
    /// <para>Expected outcome: The lines so far, and then nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<(Owner Owner, string Line)> Take()
    {
        ImmutableArray<(Owner Owner, string Line)> taken = _lines;
        _lines = [];
        return taken;
    }
}
