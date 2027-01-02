using AgentWars.Core.Logging;
using AgentWars.Godot.Battles;
using AgentWars.Godot.Replay;
using AgentWars.Presentation.Replay;

namespace AgentWars.Godot.Play;

/// <summary>How playback opens over a live battle and goes back to it.</summary>
/// <remarks>
/// <para>Purpose: The live scene stays as it is until playback's first picture is ready, and comes back with its camera, selection and drafts.</para>
/// <para>When to use: By <see cref="LiveReplay"/>, which tells it the battle that it was opened over.</para>
/// <para>Expected outcome: The screen does not jump, and a scene that cannot be made leaves the live battle untouched.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="world">The world map, which is under the battle.</param>
/// <param name="stage">Gives the playback's stage of past battles, which it makes on the first use.</param>
/// <param name="begin">Opens playback on the first step.</param>
/// <param name="failed">Gives up when the first step's scene cannot be made.</param>
internal sealed class ReplayOverBattle(MatchMap world, Func<PastBattleStage> stage, Action<ReplayFrame> begin, Action failed)
{
    /// <summary>The wait for the past scene that takes the live battle's place.</summary>
    private Task? _cover;

    /// <summary>The first step, which waits for its scene.</summary>
    private ReplayFrame? _covering;

    /// <summary>The stage that loads the first step's scene.</summary>
    private PastBattleStage? _past;

    /// <summary>Gets or sets the live battle that playback was opened over, or null on the world map.</summary>
    public BattlePause? Inside { get; set; }

    /// <summary>Opens the first step on the screen, loading a past scene first when it is a beat of a live battle.</summary>
    /// <remarks>
    /// <para>Purpose: The live battle is set aside only when what takes its place is there.</para>
    /// <para>When to use: When the first step has been read.</para>
    /// <para>Expected outcome: Playback begins at once, or a scene is loading and <see cref="Advance"/> begins it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="frame">The first step.</param>
    /// <returns>Whether a scene is loading first.</returns>
    public bool Enter(ReplayFrame frame)
    {
        if (Inside is not { } battle || !frame.Step.IsBeat || frame.Battle is not { } beat)
        {
            SetAside();
            begin(frame);
            return false;
        }

        // The world map is still covered, so its camera can go home unseen. Turns then show from where the player looked before the battle.
        if (battle.HomeView is { } home)
        {
            world.Viewpoint.Restore(home);
        }

        var pose = battle.Pose;
        bool sameBattle = string.Equals(battle.OnScreen?.Id, beat.View.Id, StringComparison.Ordinal);
        _past = stage();
        _covering = frame;
        _cover = _past.ShowAsync(beat, StepDirector.WorldOf(frame), StageEntry.Cut, map =>
        {
            battle.Suspend();
            if (sameBattle && pose is { } live)
            {
                map.Viewpoint.Restore(live);
            }
        });
        return true;
    }

    /// <summary>Moves the wait for the past scene on, and begins playback or gives up when it ends.</summary>
    /// <param name="delta">The seconds since the last frame.</param>
    public void Advance(double delta)
    {
        _past!.Advance(delta);
        if (_cover is not { IsCompleted: true } cover)
        {
            return;
        }

        if (cover.IsCompletedSuccessfully && _covering is { } frame)
        {
            begin(frame);
            return;
        }

        GameLog.Info("The scene of a past battle could not be made, so playback did not open");
        failed();
    }

    /// <summary>Brings the live battle back after the world map is as it was.</summary>
    /// <remarks>
    /// <para>Purpose: The battle's camera, selection and drafts return, and the press that left playback does not leave a watched battle.</para>
    /// <para>When to use: While playback closes, before what waited is handed back.</para>
    /// <para>Expected outcome: The live battle is on screen, or nothing when playback was opened on the world map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Return()
    {
        _cover = null;
        _covering = null;
        if (Inside is not { } battle)
        {
            return;
        }

        Inside = null;
        battle.Resume();
        battle.EscapeUsed();
    }

    /// <summary>Sets a live battle aside for a first step that is a turn.</summary>
    private void SetAside()
    {
        if (Inside is not { Suspended: false } battle)
        {
            return;
        }

        var home = battle.HomeView;
        battle.Suspend();
        if (home is { } view)
        {
            world.Viewpoint.Restore(view);
        }
    }
}
