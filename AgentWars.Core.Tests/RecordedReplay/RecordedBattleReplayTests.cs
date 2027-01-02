using System.Text.Json;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.RecordedReplay.Support;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.RecordedReplay;

/// <summary>Reads every battle of the committed extracts of two real recordings with the battle reader.</summary>
/// <remarks>
/// <para>Purpose: Real battles hold what a made-up one does not, such as fortifications, air moves and cargo.</para>
/// <para>When to use: Run it after a change to how battles are read.</para>
/// <para>Expected outcome: Every beat of every battle converts, and the board has the units that the extract lists.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedBattleReplayTests
{
    /// <summary>The global map, on which both recordings were played.</summary>
    /// <remarks>
    /// <para>Purpose: The reader checks every battle against its map.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: The map, loaded once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly GameMap Map = GameMapLoader.Load(PackFolder.Root(), "global");

    /// <summary>Converts each beat of each battle.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the reader takes what the Electron game wrote.</para>
    /// <para>When to use: Run it after a change to how battles are read.</para>
    /// <para>Expected outcome: The boards and playbacks of ten battles.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The extract.</param>
    [Theory]
    [InlineData("fog-off")]
    [InlineData("fog-on")]
    public void EveryBeatOfEveryBattleConverts(string name)
    {
        IReadOnlyList<RecordedBattle> battles = name == "fog-off" ? RecordedBattles.FogOff() : RecordedBattles.FogOn();

        Assert.Equal(10, battles.Count);
        foreach (RecordedBattle battle in battles)
        {
            JsonElement start = battle.Result.GetProperty("start").GetProperty("snapshot");
            BattleView board = RecordedBattleExtract.Board(start, null, Map);
            Assert.Equal(start.GetProperty("subUnits").GetArrayLength(), board.Units.Length);
            foreach (JsonElement beat in battle.Result.GetProperty("beats").EnumerateArray())
            {
                Assert.Equal(board.Beat, beat.GetProperty("beat").GetInt32());
                var playback = RecordedBattleExtract.Playback(beat, board, Map);
                Assert.Equal(
                    beat.GetProperty("moves").GetArrayLength() + beat.GetProperty("humanMoves").GetArrayLength(),
                    playback.LeadMoves.Length + playback.OpposingMoves.Length);
                JsonElement after = beat.GetProperty("after");
                board = RecordedBattleExtract.Board(start, after, Map);
                Assert.Equal(
                    after.GetProperty("subUnits").EnumerateArray().Select(row => row[0].GetString() + "@" + row[4].GetString()),
                    board.Units.Select(unit => unit.Id + "@" + unit.Cell));
            }
        }
    }
}
