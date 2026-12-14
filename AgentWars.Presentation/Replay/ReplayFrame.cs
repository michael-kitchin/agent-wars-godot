using System.Collections.Immutable;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Replay;

/// <summary>One recorded turn, ready to draw.</summary>
/// <remarks>
/// <para>Purpose: Holds what the client needs for a step: the view for the top bar and the chips, the board for the map, the board that the animation starts from, the animation itself and its sight lines. All of it is made on a worker, so the main thread only shows it.</para>
/// <para>When to use: Returned by <see cref="ReplayFrames.Read"/>.</para>
/// <para>Expected outcome: An immutable value. The script is null when nothing moves, and the start board is null on the first step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The recorded turn.</param>
/// <param name="View">The view of every side after the turn.</param>
/// <param name="Board">The board to show once the turn is on screen.</param>
/// <param name="StartBoard">The board that the animation starts from, which is the newest snapshot of the turn before. Null on the first step.</param>
/// <param name="Script">The animation into the turn, or null when it has nothing to show.</param>
/// <param name="Sights">The sight lines of the turn's first stage.</param>
public sealed record ReplayFrame(int TurnNumber, MatchView View, MapBoard Board, MapBoard? StartBoard, PlaybackScript? Script, SightLines Sights)
{
    /// <summary>The hired units of every side.</summary>
    /// <remarks>
    /// <para>Purpose: The top bar's Forces count leaves them out, as the Electron game does.</para>
    /// <para>When to use: When the top bar shows <see cref="View"/>.</para>
    /// <para>Expected outcome: The IDs of the mercenaries of this turn and the turn before. The boards already mark them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableHashSet<UnitId> Mercenaries { get; init; } = [];
}
