using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests which columns a recorded frame may lack or hold when it is restored.</summary>
/// <remarks>
/// <para>Purpose: Proves that a frame written before the stand-in mark restores with the mark off, and that any other difference in columns still refuses the frame.</para>
/// <para>When to use: Run it after a change to <c>StateFrames</c> or to the columns of a frame table.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StateFrameColumnsTests : IDisposable
{
    /// <summary>The folder of one test.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>The map of the frames.</summary>
    private readonly GameMap _map = StoredStates.Map("caribbean");

    /// <summary>Deletes the folder.</summary>
    public void Dispose() => _folder.Dispose();

    /// <summary>Takes a frame of a state with a stand-in seat, as a JSON object.</summary>
    private JsonObject FrameOfAStandInState()
    {
        MatchState state = StoredStates.TwoSeats();
        state = state with { Seats = state.Seats.SetItem(1, state.Seats[1] with { IsStandIn = true }) };
        using MatchFile file = MatchFile.Create(_folder.Path, TimeProvider.System);
        MatchTables.Initialize(file, _map);
        MatchTables.Replace(file, _map, state);
        byte[] bytes = [];
        file.InTransaction(transaction => bytes = StateFrames.Read(file.Connection, transaction));
        return JsonNode.Parse(bytes)!.AsObject();
    }

    /// <summary>Removes one column, and its cell in every row, from a table of a frame.</summary>
    private static void DropColumn(JsonObject frame, string table, string column)
    {
        JsonObject node = frame[table]!.AsObject();
        JsonArray columns = node["columns"]!.AsArray();
        int index = columns.Select(item => item!.GetValue<string>()).ToList().IndexOf(column);
        columns.RemoveAt(index);
        foreach (JsonNode? row in node["rows"]!.AsArray())
        {
            row!.AsArray().RemoveAt(index);
        }
    }

    /// <summary>Restores a frame object.</summary>
    private MatchState Restore(JsonObject frame)
    {
        using JsonDocument document = JsonDocument.Parse(frame.ToJsonString());
        return StateFrames.Restore(document, _map);
    }

    /// <summary>A frame with the stand-in mark restores it.</summary>
    [Fact]
    public void AFrameWithTheMarkRestoresIt() => Assert.True(Restore(FrameOfAStandInState()).Seats[1].IsStandIn);

    /// <summary>A frame without the mark restores with the mark off.</summary>
    [Fact]
    public void AFrameWithoutTheMarkRestoresItOff()
    {
        JsonObject frame = FrameOfAStandInState();
        DropColumn(frame, "seats", "stand_in");

        Assert.False(Restore(frame).Seats[1].IsStandIn);
    }

    /// <summary>A frame without the mark still restores every seat.</summary>
    [Fact]
    public void AFrameWithoutTheMarkRestoresEverySeat()
    {
        JsonObject frame = FrameOfAStandInState();
        DropColumn(frame, "seats", "stand_in");

        Assert.Equal(2, Restore(frame).Seats.Length);
    }

    /// <summary>A frame restores the steps that a unit has lost.</summary>
    [Fact]
    public void AFrameWithStepsLostRestoresThem()
    {
        JsonObject frame = FrameOfAStandInState();
        SetStepsLost(frame, 2);

        Assert.Equal(2, Restore(frame).Units[0].StepsLost);
    }

    /// <summary>A frame from before the steps were stored restores every unit whole.</summary>
    [Fact]
    public void AFrameWithoutStepsLostRestoresEveryUnitWhole()
    {
        JsonObject frame = FrameOfAStandInState();
        DropColumn(frame, "units", "steps_lost");

        Assert.All(Restore(frame).Units, unit => Assert.Equal(0, unit.StepsLost));
    }

    /// <summary>Sets the steps lost of the first unit of a frame.</summary>
    private static void SetStepsLost(JsonObject frame, int steps)
    {
        JsonObject units = frame["units"]!.AsObject();
        int index = units["columns"]!.AsArray().Select(item => item!.GetValue<string>()).ToList().IndexOf("steps_lost");
        units["rows"]!.AsArray()[0]!.AsArray()[index] = steps;
    }

    /// <summary>A frame that lacks another column is refused.</summary>
    [Fact]
    public void AFrameThatLacksAnotherColumnIsRefused()
    {
        JsonObject frame = FrameOfAStandInState();
        DropColumn(frame, "seats", "was_human");

        Assert.Throws<MatchStorageException>(() => Restore(frame));
    }

    /// <summary>A frame with a column that the table does not have is refused.</summary>
    [Fact]
    public void AFrameWithAnUnknownColumnIsRefused()
    {
        JsonObject frame = FrameOfAStandInState();
        frame["seats"]!["columns"]!.AsArray().Add("invented");
        foreach (JsonNode? row in frame["seats"]!["rows"]!.AsArray())
        {
            row!.AsArray().Add(0);
        }

        Assert.Throws<MatchStorageException>(() => Restore(frame));
    }

    /// <summary>A frame that names a column twice is refused.</summary>
    [Fact]
    public void AFrameThatNamesAColumnTwiceIsRefused()
    {
        JsonObject frame = FrameOfAStandInState();
        frame["seats"]!["columns"]!.AsArray()[0] = "seat_order";

        Assert.Throws<MatchStorageException>(() => Restore(frame));
    }
}
