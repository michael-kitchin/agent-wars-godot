using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Tests.RecordedReplay.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the frame that is made from the facts of one turn.</summary>
/// <remarks>
/// <para>Purpose: Proves a script exists only when a view before and a playback exist, and that the viewer and observing choices reach the boards.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayFrameBuilderTests
{
    /// <summary>The map of the recorded extract.</summary>
    private static readonly Lazy<GameMap> Global = new(() => GameMapLoader.Load(PackFolder.Root(), "global"));

    /// <summary>Reads the second turn of a recorded extract, which has a view before and a playback.</summary>
    internal static RecordingTurn SecondTurn()
    {
        using var folder = new TemporaryFolder();
        MatchRecording recording = MatchRecording.Open(ReplayExtract.Write("fog-off", folder.Path), CancellationToken.None);
        recording.CheckMap(Global.Value);
        return recording.ReadTurn(1, Global.Value);
    }

    /// <summary>Makes the input of a turn.</summary>
    internal static ReplayFrameInput InputOf(RecordingTurn turn) => new()
    {
        Map = Global.Value,
        Step = new AgentWars.Core.Timelines.TimelineStep(turn.TurnNumber, null, 0),
        View = turn.View,
        ViewBefore = turn.ViewBefore,
        Playback = turn.Playback,
        Sights = turn.Sights,
        LostHexes = turn.LostHexes,
        Mercenaries = turn.Mercenaries,
        Observing = true,
    };

    /// <summary>A frame with a view before and a playback has a script and a start board.</summary>
    [Fact]
    public void AFrameWithAViewBeforeAndAPlaybackHasAScript()
    {
        ReplayFrame frame = ReplayFrameBuilder.Build(InputOf(SecondTurn()));

        Assert.NotNull(frame.Script);
        Assert.NotNull(frame.StartBoard);
        Assert.Equal(SecondTurn().TurnNumber, frame.TurnNumber);
    }

    /// <summary>Without a view before, or without a playback, the frame has no script.</summary>
    [Fact]
    public void WithoutAViewBeforeOrAPlaybackThereIsNoScript()
    {
        RecordingTurn turn = SecondTurn();

        ReplayFrame noBefore = ReplayFrameBuilder.Build(InputOf(turn) with { ViewBefore = null });
        ReplayFrame noPlayback = ReplayFrameBuilder.Build(InputOf(turn) with { Playback = null });

        Assert.Null(noBefore.Script);
        Assert.Null(noBefore.StartBoard);
        Assert.Null(noPlayback.Script);
        Assert.NotNull(noPlayback.StartBoard);
    }
}
