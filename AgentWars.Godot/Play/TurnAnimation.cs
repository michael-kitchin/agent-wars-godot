using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;

namespace AgentWars.Godot.Play;

/// <summary>One resolved turn that plays on the map.</summary>
/// <remarks>
/// <para>Purpose: Holds a running <see cref="PlaybackScript"/> with the board it starts from and its clock, and hands each moment to the map and the dice chips. A match and a replay play their turns the same way, so both use this.</para>
/// <para>When to use: Made when a playback starts, advanced every frame, and stopped when it is over or abandoned.</para>
/// <para>Expected outcome: The map's coins, lines and marks and the chips move through the stages of the script. The animation decides nothing about them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TurnAnimation
{
    /// <summary>The map that draws the moments.</summary>
    private readonly IPlaybackMap _map;

    /// <summary>The layer for dice chips.</summary>
    private readonly DiceChipLayer _chips;

    /// <summary>The script that runs.</summary>
    private readonly PlaybackScript _script;

    /// <summary>The board that the script starts from, which the map still shows.</summary>
    private readonly IUnitBoard _start;

    /// <summary>The time into the playback, in milliseconds.</summary>
    private double _elapsedMs;

    /// <summary>Creates an animation.</summary>
    /// <remarks>
    /// <para>Purpose: Joins a script to the map and the chip layer.</para>
    /// <para>When to use: When a playback starts.</para>
    /// <para>Expected outcome: An animation at time 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map that draws the moments.</param>
    /// <param name="chips">The dice chip layer.</param>
    /// <param name="script">The script to run.</param>
    /// <param name="start">The board that the script starts from.</param>
    /// <param name="sights">The turn's sight lines, or null. A live match has none.</param>
    public TurnAnimation(IPlaybackMap map, DiceChipLayer chips, PlaybackScript script, IUnitBoard start, SightLines? sights = null)
    {
        if (sights is { IsEmpty: false })
        {
            map.PrepareSights(sights);
        }

        map.PreparePlayback(script);
        _map = map;
        _chips = chips;
        _script = script;
        _start = start;
    }

    /// <summary>Advances the playback and shows its moment.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the clock and hands the moment to the layers.</para>
    /// <para>When to use: Every frame while the animation runs.</para>
    /// <para>Expected outcome: The moment is on the map and the chips. Nothing is drawn for the moment in which the script finishes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    /// <returns>True when the playback is over. The caller then calls <see cref="Stop"/> and shows the board that follows.</returns>
    public bool Advance(double delta)
    {
        _elapsedMs += delta * 1000.0;
        PlaybackMoment moment = _script.At(_elapsedMs);
        if (moment.IsFinished)
        {
            return true;
        }

        _map.ShowMoment(_start, moment);
        _chips.Show(moment.Chips, _map.PieceBottomOf, _map.IsMirrored);
        return false;
    }

    /// <summary>Clears the playback from the map and the chips.</summary>
    /// <remarks>
    /// <para>Purpose: Ends the animation, whether it finished or was abandoned.</para>
    /// <para>When to use: When the playback is over, and when a replay leaves a turn that plays.</para>
    /// <para>Expected outcome: No playback marks, lines or chips are left.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop()
    {
        _map.EndPlayback();
        _chips.Clear();
    }
}
