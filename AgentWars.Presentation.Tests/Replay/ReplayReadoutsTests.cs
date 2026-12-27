using AgentWars.Core.Maps;
using AgentWars.Core.Recordings;
using AgentWars.Core.Tests.RecordedReplay.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Compares the top bar of a replay with what the Electron game shows on the same turns.</summary>
/// <remarks>
/// <para>Purpose: The two games are filmed side by side, so the date, Production and Forces must read the same. Forces leaves mercenaries out, which only the recording names.</para>
/// <para>When to use: With the presentation tests, on both committed extracts.</para>
/// <para>Expected outcome: Passing tests.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplayReadoutsTests
{
    /// <summary>The bar that Electron 3.10.3 showed on each turn of the match without fog, read from its window.</summary>
    private static readonly string[] FogOff =
    [
        "October, Year 1 2,492 20/288", "November, Year 1 2,560 31/288", "December, Year 1 2,849 62/288", "January, Year 1 2,815 82/288",
        "February, Year 1 2,930 89/288", "March, Year 1 2,959 95/288", "April, Year 1 3,024 106/288", "May, Year 1 3,041 106/288",
        "June, Year 1 3,067 106/288", "July, Year 1 3,046 99/288", "August, Year 1 3,018 107/288", "September, Year 1 3,107 100/288",
        "October, Year 2 2,711 84/216", "November, Year 2 2,747 87/216", "December, Year 2 2,765 84/216",
    ];

    /// <summary>The bar that Electron 3.10.3 showed on each turn of the match with fog, read from its window.</summary>
    private static readonly string[] FogOn =
    [
        "November, Year 1 2,492 20/288", "December, Year 1 2,513 47/288", "January, Year 1 2,642 63/288", "February, Year 1 2,729 74/288",
        "March, Year 1 2,830 95/288", "April, Year 1 2,898 97/288", "May, Year 1 2,983 109/288", "June, Year 1 3,056 118/288",
        "July, Year 1 3,051 128/288", "August, Year 1 3,112 132/288", "September, Year 1 3,014 138/288", "October, Year 1 2,963 133/288",
        "November, Year 2 3,030 134/288", "December, Year 2 3,058 132/288",
    ];

    /// <summary>Every turn shows Electron's date, Production, Forces and cap.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the count without mercenaries, the damage in Production, the cap that leaves out a side that is out, and the calendar.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The same texts on all 29 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The extract.</param>
    [Theory]
    [InlineData("fog-off")]
    [InlineData("fog-on")]
    public void TheBarReadsAsInElectron(string name)
    {
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "global");
        using var folder = new TemporaryFolder();
        MatchRecording recording = MatchRecording.Open(ReplayExtract.Write(name, folder.Path), CancellationToken.None);
        var frames = new ReplayFrames(recording, map);
        List<string> shown = [];
        for (int step = 0; step < recording.Turns.Length; step++)
        {
            ReplayFrame frame = frames.Read(step);
            TopBarModel bar = TopBarModel.Create(map, frame.View, [], null, null).WithMercenaries(map, frame.View, null, frame.Mercenaries);
            shown.Add($"{bar.Date} {bar.Readouts[0].Value[2..]} {bar.Readouts[1].Value}{bar.Readouts[1].Suffix}");
        }

        Assert.Equal(name == "fog-off" ? FogOff : FogOn, shown);
    }
}
