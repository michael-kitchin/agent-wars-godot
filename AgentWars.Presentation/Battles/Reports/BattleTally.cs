using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.State;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Battles.Reports;

/// <summary>Counts what a battle cost each side, as the client sees the beats arrive.</summary>
/// <remarks>
/// <para>Purpose: A party sees the whole battle, so the numbers are exact when it saw every beat. The tally records that it did not (it joined at a beat above 1 or missed a beat) so the summary never claims more than it knows. Nothing here is sent to or kept by the host.</para>
/// <para>When to use: Feed it each battle view with <see cref="Saw"/> and each played beat with <see cref="Fought"/>.</para>
/// <para>Expected outcome: An immutable value. A slot edit repeats a beat with no playback and changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BattleTally
{
    /// <summary>A tally with nothing counted.</summary>
    /// <remarks>
    /// <para>Purpose: The start of each battle.</para>
    /// <para>When to use: When a battle opens.</para>
    /// <para>Expected outcome: No beats and no losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static BattleTally Empty { get; } = new();

    /// <summary>The first beat that the client saw, or 0 when it saw none.</summary>
    /// <remarks>
    /// <para>Purpose: A first view above beat 1 means the earlier beats are unknown.</para>
    /// <para>When to use: By the summary.</para>
    /// <para>Expected outcome: A beat number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int FirstSeen { get; init; }

    /// <summary>The newest beat that the client saw.</summary>
    /// <remarks>
    /// <para>Purpose: Gives "Beats fought" when no playback was seen.</para>
    /// <para>When to use: By the summary.</para>
    /// <para>Expected outcome: A beat number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int LastSeen { get; init; }

    /// <summary>The highest beat whose playback the client saw.</summary>
    /// <remarks>
    /// <para>Purpose: That many beats were fought.</para>
    /// <para>When to use: By the summary.</para>
    /// <para>Expected outcome: A beat number, 0 when none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int LastPlayed { get; init; }

    /// <summary>Whether the client missed a beat or joined late.</summary>
    /// <remarks>
    /// <para>Purpose: The summary then says since which beat it counts.</para>
    /// <para>When to use: By the summary.</para>
    /// <para>Expected outcome: True after a first view above beat 1 or a jump of more than one beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Incomplete { get; init; }

    /// <summary>The sub-units each side lost.</summary>
    /// <remarks>
    /// <para>Purpose: The distinct units removed by any cause.</para>
    /// <para>When to use: By the summary.</para>
    /// <para>Expected outcome: A count for each owner that lost one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<Owner, ImmutableHashSet<SubUnitId>> Lost { get; init; } = ImmutableDictionary<Owner, ImmutableHashSet<SubUnitId>>.Empty;

    /// <summary>The enemy sub-units each side destroyed.</summary>
    /// <remarks>
    /// <para>Purpose: The distinct victims named in a kill list, counted for the owner of their killers.</para>
    /// <para>When to use: By the summary.</para>
    /// <para>Expected outcome: A set for each owner that destroyed one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableDictionary<Owner, ImmutableHashSet<SubUnitId>> Destroyed { get; init; } = ImmutableDictionary<Owner, ImmutableHashSet<SubUnitId>>.Empty;

    /// <summary>Notes that a battle view arrived.</summary>
    /// <remarks>
    /// <para>Purpose: Finds out whether the client has seen every beat.</para>
    /// <para>When to use: For each battle view, also for a repeated beat.</para>
    /// <para>Expected outcome: The same tally for a repeated or older beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The view's beat.</param>
    public BattleTally Saw(int beat)
    {
        if (LastSeen == 0)
        {
            return this with { FirstSeen = beat, LastSeen = beat, Incomplete = beat > 1 };
        }

        return beat <= LastSeen ? this : this with { LastSeen = beat, Incomplete = Incomplete || beat > LastSeen + 1 };
    }

    /// <summary>Counts a beat that played.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the beat's losses and kills. Cargo that sank with its ship counts as lost, and as destroyed only when a kill row names it.</para>
    /// <para>When to use: When a beat's playback arrives, with the view that the beat was played from.</para>
    /// <para>Expected outcome: The new tally. A beat that was counted already changes nothing.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="before">The view that the beat was played from.</param>
    /// <param name="playback">What the beat did.</param>
    public BattleTally Fought(BattleView before, BeatPlayback playback)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(playback);
        if (before.Beat <= LastPlayed)
        {
            return this;
        }

        Dictionary<SubUnitId, Owner> owners = [];
        foreach (BattleUnitView row in before.Units)
        {
            if (SubUnitId.TryParse(row.Id) is { } id)
            {
                owners[id] = row.Owner;
            }
        }

        ImmutableDictionary<Owner, ImmutableHashSet<SubUnitId>> lost = Lost;
        foreach (SubUnit unit in playback.AirRemoved.Concat(playback.RangedRemoved).Concat(playback.MeleeRemoved))
        {
            owners[unit.Id] = unit.Owner;
            lost = lost.SetItem(unit.Owner, lost.GetValueOrDefault(unit.Owner, []).Add(unit.Id));
        }

        // Cargo that was aboard a lost ship was lost with it.
        foreach (BattleUnitView row in before.Units)
        {
            if (SubUnitId.TryParse(row.Id) is { } id && SubUnitId.TryParse(row.EmbarkedOn) is { } carrier && lost.GetValueOrDefault(row.Owner, []).Contains(carrier))
            {
                lost = lost.SetItem(row.Owner, lost[row.Owner].Add(id));
            }
        }

        ImmutableDictionary<Owner, ImmutableHashSet<SubUnitId>> destroyed = Destroyed;
        foreach (BattleKill kill in playback.KillsByDirectFire.Concat(playback.KillsByReturnFire).Concat(playback.KillsByAirStrike).Concat(playback.KillsByMelee))
        {
            if (!kill.Killers.IsDefaultOrEmpty && owners.TryGetValue(kill.Killers[0], out Owner killer))
            {
                destroyed = destroyed.SetItem(killer, destroyed.GetValueOrDefault(killer, []).Add(kill.Victim));
            }
        }

        return this with { LastPlayed = before.Beat, LastSeen = Math.Max(LastSeen, before.Beat), Lost = lost, Destroyed = destroyed };
    }
}
