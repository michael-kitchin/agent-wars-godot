namespace AgentWars.Core.State;

/// <summary>The options of a match that matter when several people play it.</summary>
/// <remarks>
/// <para>Purpose: Keeps the turn timer, what happens when a player drops, when the match pauses and what a knocked-out player sees with the other options of the match.</para>
/// <para>When to use: In <see cref="MatchSettings.Humans"/>.</para>
/// <para>Expected outcome: <see cref="Default"/> for a match that names none, which changes nothing for a match with one person.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnTimerMinutes">The minutes of a turn, or null for no timer.</param>
/// <param name="PlayerDrops">What the host does when a player drops.</param>
/// <param name="PauseOnDisconnect">Which matches pause when nobody is connected.</param>
/// <param name="KnockedOutSee">What a knocked-out human may watch.</param>
public sealed record HumanSettings(int? TurnTimerMinutes, PlayerDrops PlayerDrops, PauseOnDisconnect PauseOnDisconnect, KnockedOutSee KnockedOutSee)
{
    /// <summary>The turn lengths that the host offers, in minutes.</summary>
    /// <remarks>
    /// <para>Purpose: Names the only values that a request, a console option or a file may hold.</para>
    /// <para>When to use: By <see cref="IsOffered"/> and by the screens that list the choices.</para>
    /// <para>Expected outcome: 2, 3, 5, 10 and 15.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<int> OfferedTurnTimers { get; } = [2, 3, 5, 10, 15];

    /// <summary>The options of a match with no timer, which keeps the standing orders of a dropped seat and pauses a match nobody is in.</summary>
    /// <remarks>
    /// <para>Purpose: What a match has when its creator named nothing, and what a match file without the new keys reads as.</para>
    /// <para>When to use: As the default of <see cref="MatchSettings.Humans"/>.</para>
    /// <para>Expected outcome: No timer, standing orders, any match and the fallen side's own view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HumanSettings Default { get; } = new(null, PlayerDrops.StandingOrders, PauseOnDisconnect.AnyMatch, KnockedOutSee.OwnView);

    /// <summary>Tells whether a turn length is one of the offered lengths.</summary>
    /// <remarks>
    /// <para>Purpose: Lets every gate refuse a number that is not offered.</para>
    /// <para>When to use: Before a timer is accepted.</para>
    /// <para>Expected outcome: True for a listed number of minutes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="minutes">The minutes to check.</param>
    public static bool IsOffered(int minutes) => OfferedTurnTimers.Contains(minutes);
}
