namespace AgentWars.Core.Views;

/// <summary>What one viewer is shown of the battle in progress.</summary>
/// <remarks>
/// <para>Purpose: A party and a watcher who sees the hex get the view. A watcher who does not gets only the notice.</para>
/// <para>When to use: Returned by <see cref="BattleViews.For"/>.</para>
/// <para>Expected outcome: Exactly one of the two is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The whole battle, or null.</param>
/// <param name="Notice">That a battle is fought, or null when the viewer has the view.</param>
public sealed record BattleSight(BattleView? View, BattleNotice? Notice)
{
    /// <summary>Tells whether the viewer sees the battle itself.</summary>
    public bool Sees => View is not null;
}
