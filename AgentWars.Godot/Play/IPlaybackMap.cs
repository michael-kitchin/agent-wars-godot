using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>What a turn animation needs from a map.</summary>
/// <remarks>
/// <para>Purpose: The world map and the battle scene both draw the moments of a <see cref="PlaybackScript"/>, so <see cref="TurnAnimation"/> asks for these six things and no more.</para>
/// <para>When to use: Implemented by <see cref="MatchMap"/> and by the battle scene.</para>
/// <para>Expected outcome: A map that prepares a script's lines, draws each moment from the board it started on and puts the dice chips over the coins.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal interface IPlaybackMap
{
    /// <summary>Prepares the lines and marks of a script.</summary>
    /// <remarks>
    /// <para>Purpose: The playback layer builds its meshes once, before the first moment.</para>
    /// <para>When to use: When a playback starts.</para>
    /// <para>Expected outcome: The layer holds the script's lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="script">The script that will run.</param>
    void PreparePlayback(PlaybackScript script);

    /// <summary>Prepares the sight lines of a turn.</summary>
    /// <remarks>
    /// <para>Purpose: The sight layer builds its lines once, before the first moment.</para>
    /// <para>When to use: When a playback with sight lines starts.</para>
    /// <para>Expected outcome: The layer holds the lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lines">The lines.</param>
    void PrepareSights(SightLines lines);

    /// <summary>Draws one moment of a playback.</summary>
    /// <remarks>
    /// <para>Purpose: Moves the coins, lines, wrecks and sight lines to the moment.</para>
    /// <para>When to use: Each frame of a playback.</para>
    /// <para>Expected outcome: The map shows the moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The board that the script started from.</param>
    /// <param name="moment">The moment to show.</param>
    void ShowMoment(IUnitBoard before, PlaybackMoment moment);

    /// <summary>Clears what a playback drew.</summary>
    /// <remarks>
    /// <para>Purpose: Leaves the map as the board shows it.</para>
    /// <para>When to use: When a playback ends or is abandoned.</para>
    /// <para>Expected outcome: No line, wreck or sight line is left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    void EndPlayback();

    /// <summary>Gives the screen point under the piece of a cell.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the dice chips hang under the pieces.</para>
    /// <para>When to use: Each frame of a playback.</para>
    /// <para>Expected outcome: The point, or null when the cell is off screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The cell.</param>
    Vector2? PieceBottomOf(HexCell cell);

    /// <summary>Tells whether a side's coins are drawn mirrored.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the chips follow the coin's side.</para>
    /// <para>When to use: Each frame of a playback.</para>
    /// <para>Expected outcome: True for a side that the board mirrors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The side.</param>
    bool IsMirrored(Owner owner);
}
