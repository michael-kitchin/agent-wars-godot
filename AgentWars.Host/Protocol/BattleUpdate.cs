using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Views;

namespace AgentWars.Host.Protocol;

/// <summary>What a client is told of the battle in progress.</summary>
/// <remarks>
/// <para>Purpose: Sent when a battle starts, after each beat and when it ends. A party and a watcher who sees the hex get the view and the beat's playback. Any other watcher gets only the notice, and the end gets a notice with <see cref="BattleNotice.Ended"/> set.</para>
/// <para>When to use: By the host, for each client that has a role, by <see cref="BattleViews"/>.</para>
/// <para>Expected outcome: A view or a notice. A playback comes only with a view or with the end of a battle that the viewer saw.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The whole battle, or null.</param>
/// <param name="Notice">That a battle is fought or has ended, or null when the viewer has the view.</param>
/// <param name="Playback">The beat that was just played, or null.</param>
public sealed record BattleUpdate(BattleView? View, BattleNotice? Notice, BeatPlayback? Playback) : HostMessage
{
    /// <summary>The battle as it stands after the beat that ended it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference returns the battle after the last beat, so the client no longer works out the units, rubble, airports and fortifications itself.</para>
    /// <para>When to use: Read with an ending notice, together with the playback of the last beat.</para>
    /// <para>Expected outcome: Null for a viewer that did not see the battle and for a battle that was left or ended by the host with no last beat. A watcher's view is cut to its fog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleView? Final { get; init; }
}
