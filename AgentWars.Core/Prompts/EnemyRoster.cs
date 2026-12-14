using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Storage;

namespace AgentWars.Core.Prompts;

/// <summary>Writes the line of enemy units under Unit Roster.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>observedEnemyGroups</c> and <c>buildEnemyUnitsPromptLine</c>: the units of each other active side that the seat sees, then Neutral's.</para>
/// <para>When to use: Once for each situation message.</para>
/// <para>Expected outcome: A line that names each side with units in view, or the sentence that none is in view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class EnemyRoster
{
    /// <summary>The line when no enemy unit is in view.</summary>
    public const string NoneInView = "Enemy units (currently observed): none. Enemy units may be out of view; actively scout to reacquire contact.";

    /// <summary>Writes the line.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the visible units of each other active seat in roster order, with the units of Neutral last.</para>
    /// <para>When to use: By the consultation prompt.</para>
    /// <para>Expected outcome: The line, with its groups joined by a semicolon.</para>
    /// <para>Exceptions: An argument null exception when the view is missing.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static string Line(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        string Summary(State.MatchUnit unit) => $"{unit.Id} ({StoredText.Of(unit.Type)}) at {view.Codes.Code(unit.Cell)}";
        List<(string Name, string Roster)> groups = [];
        foreach (State.MatchSeat seat in view.State.Seats.Where(seat => seat.Id != view.Seat && seat.IsActive))
        {
            groups.Add((seat.Home.DisplayName, string.Join("; ", view.Units.Where(unit => unit.Owner == State.Owner.Of(seat.Id)).Select(Summary))));
        }

        string neutral = string.Join("; ", view.Units.Where(unit => unit.Owner == State.Owner.Neutral).Select(Summary));
        if (neutral.Length > 0)
        {
            groups.Add(("Neutral", neutral));
        }

        ImmutableArray<(string Name, string Roster)> present = [.. groups.Where(group => group.Roster.Length > 0)];
        return present.IsEmpty ? NoneInView : $"Enemy units (currently observed): {string.Join("; ", present.Select(group => $"{group.Name}: {group.Roster}"))}";
    }
}
