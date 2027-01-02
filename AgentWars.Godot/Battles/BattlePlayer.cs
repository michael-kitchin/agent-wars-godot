using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Logging;
using AgentWars.Core.Turns;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Playback;

namespace AgentWars.Godot.Battles;

/// <summary>Plays one beat's dice and movement on the battle scene.</summary>
/// <remarks>
/// <para>Purpose: Holds the one animation that runs and what follows it, so the host keeps to the sequence and not to the drawing.</para>
/// <para>When to use: One for each battle scene's owner: <see cref="BattleHost"/> and the playback of past battles.</para>
/// <para>Expected outcome: <see cref="Playing"/> is true from <see cref="Start"/> until the animation ends or is stopped. A beat that has nothing to show, or that cannot be scripted, runs its follow-up at once.</para>
/// <para>Exceptions: None; a beat that cannot be scripted is logged and skipped.</para>
/// </remarks>
/// <param name="chips">The layer that the dice show on.</param>
internal sealed class BattlePlayer(DiceChipLayer chips)
{
    /// <summary>The animation that runs.</summary>
    private TurnAnimation? _animation;

    /// <summary>What follows the animation.</summary>
    private Action? _then;

    /// <summary>Tells whether a beat plays.</summary>
    public bool Playing => _animation is not null;

    /// <summary>Starts a beat.</summary>
    /// <remarks>
    /// <para>Purpose: Scripts the beat from the board on screen to the board after it, and starts the animation.</para>
    /// <para>When to use: When a beat arrives with its playback.</para>
    /// <para>Expected outcome: <paramref name="then"/> runs when the animation ends, or at once when there is nothing to play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The battle scene.</param>
    /// <param name="before">The board on screen.</param>
    /// <param name="after">The board that follows the beat.</param>
    /// <param name="playback">The beat's facts.</param>
    /// <param name="beat">The beat that resolved.</param>
    /// <param name="then">What follows.</param>
    public void Start(BattleMap map, BattleUnitBoard before, BattleUnitBoard after, BeatPlayback playback, int beat, Action then)
    {
        try
        {
            TurnPlayback turn = BeatScript.ToTurn(playback, beat, before);
            PlaybackScript script = PlaybackScript.Create(before, after, turn);
            if (script.HasContent)
            {
                _animation = new TurnAnimation(map, chips, script, before);
                _then = then;
                return;
            }
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException or InvalidOperationException)
        {
            GameLog.Error(exception, "A beat could not be played");
        }

        then();
    }

    /// <summary>Advances the animation.</summary>
    /// <remarks>
    /// <para>Purpose: Plays the beat frame by frame.</para>
    /// <para>When to use: Each frame while <see cref="Playing"/>.</para>
    /// <para>Expected outcome: Runs the follow-up once, when the animation ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Advance(double delta)
    {
        if (_animation is null || !_animation.Advance(delta))
        {
            return;
        }

        _animation.Stop();
        _animation = null;
        Action? then = _then;
        _then = null;
        then?.Invoke();
    }

    /// <summary>Stops the animation and drops what follows it.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that closes must not leave marks on the scene.</para>
    /// <para>When to use: When the battle closes.</para>
    /// <para>Expected outcome: <see cref="Playing"/> is false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop()
    {
        _animation?.Stop();
        _animation = null;
        _then = null;
    }
}
