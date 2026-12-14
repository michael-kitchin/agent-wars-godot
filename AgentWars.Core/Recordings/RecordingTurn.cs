using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Recordings;

/// <summary>One recorded turn, ready to show.</summary>
/// <remarks>
/// <para>Purpose: Holds the view of every side for the turn and the view of the turn before, from which an animation into this turn starts.</para>
/// <para>When to use: Returned by <see cref="MatchRecording.ReadTurn"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn number of the step.</param>
/// <param name="View">The view of every side that the step shows. A turn with a battle shows its first snapshot, except the last turn, which shows its newest.</param>
/// <param name="ViewBefore">The view of the turn before, as it ended, or null on the first step and when the turn before cannot be read.</param>
/// <param name="Playback">The playback that leads into this turn, or null on the first step and when no result of the turn before can be read.</param>
/// <param name="Sights">The sight lines at the start of that animation, which are not part of <see cref="TurnPlayback"/> because the host sends that type.</param>
public sealed record RecordingTurn(int TurnNumber, MatchView View, MatchView? ViewBefore, TurnPlayback? Playback, ImmutableArray<SightBeam> Sights)
{
    /// <summary>Gets the hexes that a person lost without a fight.</summary>
    /// <remarks>
    /// <para>Purpose: The Electron game marks them in the melee stage. The host does not name them, so they travel beside the playback.</para>
    /// <para>When to use: When the animation into this turn is built.</para>
    /// <para>Expected outcome: Empty when the file names none, which is always so in a match of AI seats only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> LostHexes { get; init; } = [];

    /// <summary>Gets the hired units of every side.</summary>
    /// <remarks>
    /// <para>Purpose: The top bar's Forces count leaves mercenaries out, the coins of hired units show a money mark, and a <see cref="MatchView"/> does not say which units of other owners were hired.</para>
    /// <para>When to use: When the top bar or a board shows either view.</para>
    /// <para>Expected outcome: The IDs of the mercenaries in <see cref="View"/> and <see cref="ViewBefore"/>, empty when nobody hired any.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<UnitId> Mercenaries { get; init; } = [];
}
