using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Replay;

/// <summary>Turns the facts of a step into the frame that the replay shows.</summary>
/// <remarks>
/// <para>Purpose: The boards before and after, the playback script and the sight lines are made the same way for an Electron recording and for the host's replay of the port's own match.</para>
/// <para>When to use: By a frame source, on a worker.</para>
/// <para>Expected outcome: A frame with a script only when a view before and a playback exist and the script has something to show.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
/// </remarks>
public static class ReplayFrameBuilder
{
    /// <summary>Makes a frame.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the frame's parts.</para>
    /// <para>When to use: For each step that is read.</para>
    /// <para>Expected outcome: The frame of the step.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
    /// </remarks>
    /// <param name="input">The facts of the step.</param>
    public static ReplayFrame Build(ReplayFrameInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        MapBoard board = MapBoard.Create(input.Map, input.View, input.Viewer, input.Observing, input.Mercenaries);
        MapBoard? start = input.ViewBefore is null ? null : MapBoard.Create(input.Map, input.ViewBefore, input.Viewer, input.Observing, input.Mercenaries);
        PlaybackScript? script = null;
        if (start is not null && input.Playback is not null)
        {
            PlaybackScript made = PlaybackScript.Create(start, board, input.Playback, new PlaybackExtras(input.Sights, input.LostHexes));
            script = made.HasContent ? made : null;
        }

        return new ReplayFrame(input.Step, input.View, board, start, script, SightLines.Of(input.Sights)) { Mercenaries = input.Mercenaries, Reports = input.Reports, Births = input.Births, PlaysTurn = input.PlaysTurn, Battle = input.Battle, BattleEnd = input.BattleEnd, OwnBattleEnd = input.OwnBattleEnd };
    }
}
