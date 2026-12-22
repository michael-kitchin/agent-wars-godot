using AgentWars.Core.Battles;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests how the options of several humans and the stand-in marks are stored.</summary>
/// <remarks>
/// <para>Purpose: Proves that every value of each new option survives a write and a read, that a missing key reads as its default, and that a value that is not an option refuses the file.</para>
/// <para>When to use: Run it after a change to the human options, the beat limit of battles between humans or the stand-in marks.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HumanOptionsStorageTests : IDisposable
{
    /// <summary>The folder of one test.</summary>
    private readonly TemporaryFolder _folder = new();

    /// <summary>The map of the samples.</summary>
    private readonly GameMap _map = StoredStates.Map("caribbean");

    /// <summary>Deletes the folder.</summary>
    public void Dispose() => _folder.Dispose();

    /// <summary>Writes a state and reads it back.</summary>
    private MatchState RoundTrip(MatchState state) => StoredStates.RoundTrip(_map, state);

    /// <summary>Writes a state to a file, changes one stored value and returns the file.</summary>
    private string FileWithKey(string key, string? value)
    {
        string path;
        using (MatchFile file = MatchFile.Create(_folder.Path, TimeProvider.System))
        {
            path = file.FilePath;
            MatchTables.Initialize(file, _map);
            MatchTables.Replace(file, _map, StoredStates.TwoSeats());
        }

        using var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadWrite));
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = value is null ? "DELETE FROM game_config WHERE key = $key" : "UPDATE game_config SET value = $value WHERE key = $key";
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$value", value ?? string.Empty);
        command.ExecuteNonQuery();
        return path;
    }

    /// <summary>Each offered turn timer survives a write and a read.</summary>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(15)]
    public void AnOfferedTurnTimerSurvives(int minutes)
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Settings = state.Settings with { Humans = state.Settings.Humans with { TurnTimerMinutes = minutes } } });

        Assert.Equal(minutes, read.Settings.Humans.TurnTimerMinutes);
    }

    /// <summary>No timer survives a write and a read.</summary>
    [Fact]
    public void NoTurnTimerSurvives()
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Settings = state.Settings with { Humans = state.Settings.Humans with { TurnTimerMinutes = null } } });

        Assert.Null(read.Settings.Humans.TurnTimerMinutes);
    }

    /// <summary>The value ask-the-host of the drop option survives.</summary>
    [Fact]
    public void AskHostSurvives()
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PlayerDrops = PlayerDrops.AskHost } } });

        Assert.Equal(PlayerDrops.AskHost, read.Settings.Humans.PlayerDrops);
    }

    /// <summary>The value standing-orders of the drop option survives.</summary>
    [Fact]
    public void StandingOrdersSurvive()
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PlayerDrops = PlayerDrops.StandingOrders } } });

        Assert.Equal(PlayerDrops.StandingOrders, read.Settings.Humans.PlayerDrops);
    }

    /// <summary>The value all-human-only of the pause option survives.</summary>
    [Fact]
    public void AllHumanOnlySurvives()
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PauseOnDisconnect = PauseOnDisconnect.AllHumanOnly } } });

        Assert.Equal(PauseOnDisconnect.AllHumanOnly, read.Settings.Humans.PauseOnDisconnect);
    }

    /// <summary>The value any-match of the pause option survives.</summary>
    [Fact]
    public void AnyMatchSurvives()
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Settings = state.Settings with { Humans = state.Settings.Humans with { PauseOnDisconnect = PauseOnDisconnect.AnyMatch } } });

        Assert.Equal(PauseOnDisconnect.AnyMatch, read.Settings.Humans.PauseOnDisconnect);
    }

    /// <summary>The value every-side of what a knocked-out player sees survives.</summary>
    [Fact]
    public void EverySideSurvives()
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Settings = state.Settings with { Humans = state.Settings.Humans with { KnockedOutSee = KnockedOutSee.EverySide } } });

        Assert.Equal(KnockedOutSee.EverySide, read.Settings.Humans.KnockedOutSee);
    }

    /// <summary>The value own-view of what a knocked-out player sees survives.</summary>
    [Fact]
    public void OwnViewSurvives()
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Settings = state.Settings with { Humans = state.Settings.Humans with { KnockedOutSee = KnockedOutSee.OwnView } } });

        Assert.Equal(KnockedOutSee.OwnView, read.Settings.Humans.KnockedOutSee);
    }

    /// <summary>Each offered beat limit between humans survives.</summary>
    [Theory]
    [InlineData(20)]
    [InlineData(30)]
    [InlineData(40)]
    [InlineData(50)]
    [InlineData(100)]
    public void AnOfferedHumanBeatLimitSurvives(int beats)
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Settings = state.Settings with { Battles = state.Settings.Battles with { HumanBeatLimit = beats } } });

        Assert.Equal(beats, read.Settings.Battles.HumanBeatLimit);
    }

    /// <summary>No beat limit between humans survives.</summary>
    [Fact]
    public void NoHumanBeatLimitSurvives()
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Settings = state.Settings with { Battles = state.Settings.Battles with { HumanBeatLimit = null } } });

        Assert.Null(read.Settings.Battles.HumanBeatLimit);
    }

    /// <summary>A file without the human beat limit reads it as 50, and not as no limit.</summary>
    [Fact]
    public void AMissingHumanBeatLimitReadsAsFifty()
    {
        string path = FileWithKey("human_beat_limit", null);

        Assert.Equal(50, MatchStateReader.Read(path, _map).Settings.Battles.HumanBeatLimit);
    }

    /// <summary>A file without the other four keys reads the default options.</summary>
    [Fact]
    public void MissingHumanOptionsReadAsTheDefaults()
    {
        string path = FileWithKey("turn_timer_minutes", null);
        using (var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadWrite)))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "DELETE FROM game_config WHERE key IN ('player_drops', 'pause_on_disconnect', 'knocked_out_see')";
            command.ExecuteNonQuery();
        }

        Assert.Equal(HumanSettings.Default, MatchStateReader.Read(path, _map).Settings.Humans);
    }

    /// <summary>A timer that is not offered refuses the file.</summary>
    [Fact]
    public void ATimerThatIsNotOfferedRefusesTheFile()
    {
        string path = FileWithKey("turn_timer_minutes", "7");

        Assert.Contains("turn_timer_minutes", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, _map)).Message, StringComparison.Ordinal);
    }

    /// <summary>A drop option that is not a choice refuses the file.</summary>
    [Fact]
    public void ADropOptionThatIsNotAChoiceRefusesTheFile()
    {
        string path = FileWithKey("player_drops", "wait");

        Assert.Contains("player_drops", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, _map)).Message, StringComparison.Ordinal);
    }

    /// <summary>A pause option that is not a choice refuses the file.</summary>
    [Fact]
    public void APauseOptionThatIsNotAChoiceRefusesTheFile()
    {
        string path = FileWithKey("pause_on_disconnect", "never");

        Assert.Contains("pause_on_disconnect", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, _map)).Message, StringComparison.Ordinal);
    }

    /// <summary>A view option that is not a choice refuses the file.</summary>
    [Fact]
    public void AViewOptionThatIsNotAChoiceRefusesTheFile()
    {
        string path = FileWithKey("knocked_out_see", "all");

        Assert.Contains("knocked_out_see", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, _map)).Message, StringComparison.Ordinal);
    }

    /// <summary>A beat limit that is not offered refuses the file.</summary>
    [Fact]
    public void ABeatLimitThatIsNotOfferedRefusesTheFile()
    {
        string path = FileWithKey("human_beat_limit", "35");

        Assert.Contains("human_beat_limit", Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, _map)).Message, StringComparison.Ordinal);
    }

    /// <summary>A stand-in seat survives a write and a read.</summary>
    [Fact]
    public void AStandInSeatSurvives()
    {
        MatchState state = StoredStates.TwoSeats();

        MatchState read = RoundTrip(state with { Seats = state.Seats.SetItem(1, state.Seats[1] with { IsStandIn = true }) });

        Assert.True(read.Seats[1].IsStandIn);
    }

    /// <summary>A seat that the stand-in does not play survives as such.</summary>
    [Fact]
    public void AnOrdinarySeatIsNotMarkedAfterARoundTrip()
    {
        MatchState read = RoundTrip(StoredStates.TwoSeats());

        Assert.DoesNotContain(read.Seats, seat => seat.IsStandIn);
    }

    /// <summary>A message from the stand-in keeps its mark.</summary>
    [Fact]
    public void AMessageFromTheStandInKeepsItsMark()
    {
        MatchState state = StoredStates.TwoSeats();
        var message = new SideMessage(1, state.Seats[1].Id, state.Seats[0].Id, "Hello.", 1, false) { FromStandIn = true };

        MatchState read = RoundTrip(state with { Diplomacy = new MatchDiplomacy { Messages = [message] } });

        Assert.Equal((true, false), (read.Diplomacy.Messages[0].FromStandIn, read.Diplomacy.Messages[0].ToStandIn));
    }

    /// <summary>A message to the stand-in keeps its mark.</summary>
    [Fact]
    public void AMessageToTheStandInKeepsItsMark()
    {
        MatchState state = StoredStates.TwoSeats();
        var message = new SideMessage(1, state.Seats[0].Id, state.Seats[1].Id, "Hello.", 1, false) { ToStandIn = true };

        MatchState read = RoundTrip(state with { Diplomacy = new MatchDiplomacy { Messages = [message] } });

        Assert.Equal((false, true), (read.Diplomacy.Messages[0].FromStandIn, read.Diplomacy.Messages[0].ToStandIn));
    }

    /// <summary>A stored stand-in mark on a human seat refuses the file.</summary>
    [Fact]
    public void AStandInMarkOnAHumanSeatRefusesTheFile()
    {
        string path = FileWithKey("turn_timer_minutes", "off");
        using (var connection = new SqliteConnection(MatchFile.ConnectionString(path, SqliteOpenMode.ReadWrite)))
        {
            connection.Open();
            using SqliteCommand command = connection.CreateCommand();
            command.CommandText = "UPDATE seats SET stand_in = 1 WHERE kind = 'human'";
            command.ExecuteNonQuery();
        }

        Assert.Throws<MatchStorageException>(() => MatchStateReader.Read(path, _map));
    }
}
