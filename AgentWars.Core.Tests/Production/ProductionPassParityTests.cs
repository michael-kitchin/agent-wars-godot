using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Production;

/// <summary>Checks one control pass and one production pass against the 40 exported passes.</summary>
/// <remarks>
/// <para>Purpose: Each exported case puts units, queues and points on random hexes of a match, then runs the reference's control and production passes. The port must give the same control changes, units with IDs and display numbers, queues, points, fortified cells, credits and pauses.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All 40 cases agree.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ProductionPassParityTests
{
    /// <summary>Plays all 40 exported passes.</summary>
    /// <remarks>
    /// <para>Purpose: Compares everything the two passes can change.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference in any case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AllExportedPassesAgree()
    {
        IReadOnlyList<GoldenCase> passes = StrategicRulesGolden.Passes();
        Assert.Equal(40, passes.Count);
        foreach (GoldenCase recorded in passes)
        {
            Compare(recorded);
        }
    }

    /// <summary>Compares one exported pass.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the state before the passes, runs both and compares the result with the export.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: Equal values, or a failure that names the case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="recorded">The exported case.</param>
    private static void Compare(GoldenCase recorded)
    {
        JsonElement spec = recorded.Args[0];
        GameMap map = RecordedStates.MapOf(spec.GetProperty("mapId").GetString() ?? string.Empty);
        string[] homes = [.. spec.GetProperty("homes").EnumerateArray().Select(home => home.GetString() ?? string.Empty)];
        SeatKind[] kinds = [.. spec.GetProperty("kinds").EnumerateArray().Select(kind => kind.GetString() == "human" ? SeatKind.Human : SeatKind.Ai)];
        string[] names = [.. kinds.Select((_, index) => index == 0 ? "human" : index == 1 ? "opponent" : $"opponent{index}")];
        var settings = new MatchSettings(Enum.Parse<GameSize>(spec.GetProperty("size").GetString() ?? string.Empty, true), new VictorySettings(VictoryRule.LastSideStanding, null), spec.GetProperty("fog").GetBoolean());
        SeatRequest[] requests = [.. kinds.Select((kind, index) => new SeatRequest(kind, map.Homes.First(home => home.Id == homes[index] || home.DisplayName == homes[index]).Id, kind == SeatKind.Ai ? DoctrineChoice.Random : DoctrineChoice.Balanced))];
        MatchState start = MatchSetup.Create(map, new NewMatchRequest(settings, [.. requests], (uint)recorded.Number(1)), new SeededRandomSources());
        JsonElement result = recorded.Answer;
        MatchState before = StateBefore(start, names, result.GetProperty("before"));

        var traversed = new Dictionary<Owner, ImmutableSortedSet<HexCell>>();
        foreach (JsonElement row in result.GetProperty("traversed").EnumerateArray())
        {
            traversed[OwnerOf(before, names, row[0].GetString())] = [.. row[1].EnumerateArray().Select(hex => HexCell.Parse(hex.GetString() ?? string.Empty))];
        }

        (MatchState controlled, ImmutableArray<ControlChange> changes) = ControlResolution.Resolve(before, traversed);
        (MatchState after, ImmutableArray<ProductionReport> reports) = ProductionPass.Run(map, controlled, new SeededRandomSources(), System.Collections.Immutable.ImmutableDictionary<HexCell, int>.Empty);
        string label = $"{spec.GetProperty("mapId").GetString()} pass {recorded.Number(2)}";
        JsonElement expected = result.GetProperty("after");

        string[] wantedChanges = [.. result.GetProperty("transitions").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString() ?? "-"}|{row[2].GetString()}")];
        string[] gotChanges = [.. changes.Select(change => $"{change.Cell}|{(change.From is { } from ? NameOf(before, names, from) : "-")}|{NameOf(before, names, change.To)}")];
        Assert.True(wantedChanges.Order(StringComparer.Ordinal).SequenceEqual(gotChanges.Order(StringComparer.Ordinal)), $"{label}: control changes");

        Assert.Equal(Rows(expected.GetProperty("units"), row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetInt32()}|{row[4].GetInt32()}|{row[5].GetInt32()}"),
            (string[])[.. after.Units.Select(unit => $"{unit.Id}|{NameOf(after, names, unit.Owner)}|{unit.Cell}|{unit.DisplayOrder}|{unit.FormedTurn}|{(unit.IsMercenary ? 1 : 0)}").Order(StringComparer.Ordinal)]);
        Assert.Equal(Rows(expected.GetProperty("control"), row => $"{row[0].GetString()}|{row[1].GetString()}"),
            (string[])[.. after.Control.Select(pair => $"{pair.Key}|{NameOf(after, names, pair.Value)}").Order(StringComparer.Ordinal)]);
        Assert.Equal([.. expected.GetProperty("queues").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetInt32()}")],
            [.. after.Production.SelectMany(pair => pair.Value.Queue.Select(entry => $"{pair.Key}|{BuildRules.ItemName(entry.Item)}|{entry.Count}"))]);
        Assert.Equal([.. expected.GetProperty("progress").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetInt32()}|{row[2].GetInt32()}|{row[3].GetString() ?? "-"}")],
            [.. after.Production.Where(pair => pair.Value.StoredPoints > 0 || pair.Value.KeepBuilding is not null)
                .Select(pair => $"{pair.Key}|{pair.Value.StoredPoints}|{(pair.Value.KeepBuilding is null ? 0 : 1)}|{(pair.Value.KeepBuilding is { } keep ? BuildRules.ItemName(keep) : "-")}")]);
        Assert.Equal([.. expected.GetProperty("fortifiedCells").EnumerateArray().Select(cell => cell.GetString() ?? string.Empty).Order(StringComparer.Ordinal)],
            [.. after.FortifiedCells.Values.SelectMany(cells => cells).Select(cell => cell.ToString()).Order(StringComparer.Ordinal)]);
        Assert.Equal([.. expected.GetProperty("fortified").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetInt32()}")],
            [.. after.FortifiedCells.Select(pair => $"{pair.Key}|{pair.Value.Count}")]);
        foreach (MatchSeat seat in after.Seats)
        {
            string name = names[after.Seats.IndexOf(seat)];
            int wanted = expected.GetProperty("credits").EnumerateArray().Where(row => row[0].GetString() == name).Select(row => row[1].GetInt32()).FirstOrDefault();
            Assert.True(wanted == seat.Credits, $"{label}: credits of {name}");
        }

        CompareReports(result, reports, names, label);
    }

    /// <summary>Compares the reports of the seats.</summary>
    /// <remarks>
    /// <para>Purpose: Checks units built, caps reached, fortifications, credits and new pauses.</para>
    /// <para>When to use: By <see cref="Compare"/>.</para>
    /// <para>Expected outcome: Equal values for every seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The exported result.</param>
    /// <param name="reports">The reports of the port.</param>
    /// <param name="names">The reference's seat names.</param>
    /// <param name="label">A label for failures.</param>
    private static void CompareReports(JsonElement result, ImmutableArray<ProductionReport> reports, string[] names, string label)
    {
        Assert.Equal(names.Length, reports.Length);
        for (int index = 0; index < reports.Length; index++)
        {
            ProductionReport report = reports[index];
            string name = names[index];
            JsonElement deployed = result.GetProperty("deployed").EnumerateArray().First(row => row[0].GetString() == name)[1];
            Assert.Equal(
                [.. deployed.EnumerateObject().Select(property => $"{property.Name}={property.Value.GetInt32()}").Order(StringComparer.Ordinal)],
                [.. report.Built.Select(pair => $"{pair.Key.ToString().ToLowerInvariant()}={pair.Value}").Order(StringComparer.Ordinal)]);
            Assert.Equal(
                [.. result.GetProperty("capsReached").EnumerateArray().First(row => row[0].GetString() == name)[1].EnumerateArray().Select(type => type.GetString() ?? string.Empty)],
                [.. report.CapReached.Select(type => type.ToString().ToLowerInvariant())]);
            Assert.True(NumberFor(result, "fortificationsBuilt", name) == report.Fortifications, $"{label}: fortifications of {name}");
            Assert.True(NumberFor(result, "creditsAdded", name) == report.CreditsAdded, $"{label}: credits added for {name}");
            string[] wanted = [.. result.GetProperty("paused").EnumerateArray().Where(row => row[0].GetString() == name)
                .SelectMany(row => row[1].EnumerateArray().Select(pause => $"{pause.GetProperty("h3Index").GetString()}|{string.Join(',', pause.GetProperty("reasons").EnumerateArray().Select(reason => reason.GetString()))}"))];
            string[] got = [.. report.NewlyPaused.Select(pause => $"{pause.Cell}|{string.Join(',', pause.Reasons.Select(ReasonName))}")];
            Assert.Equal(wanted, got);
        }
    }

    /// <summary>Reads a number that the export lists only for seats where it is above zero.</summary>
    /// <remarks>
    /// <para>Purpose: Treats a missing seat as 0.</para>
    /// <para>When to use: By <see cref="CompareReports"/>.</para>
    /// <para>Expected outcome: The number or 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The exported result.</param>
    /// <param name="property">The property name.</param>
    /// <param name="name">The reference's seat name.</param>
    private static int NumberFor(JsonElement result, string property, string name) =>
        result.GetProperty(property).EnumerateArray().Where(row => row[0].GetString() == name).Select(row => row[1].GetInt32()).FirstOrDefault();

    /// <summary>Names a pause reason as the reference does.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the test compare reasons by text.</para>
    /// <para>When to use: By <see cref="CompareReports"/>.</para>
    /// <para>Expected outcome: occupation, allCellsFortified or unitCap.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    private static string ReasonName(QueuePauseReason reason) => reason switch
    {
        QueuePauseReason.Occupation => "occupation",
        QueuePauseReason.AllCellsFortified => "allCellsFortified",
        _ => "unitCap",
    };

    /// <summary>Reads rows of a table of the export as sorted text.</summary>
    /// <remarks>
    /// <para>Purpose: Compares tables that are sets and not lists.</para>
    /// <para>When to use: By <see cref="Compare"/>.</para>
    /// <para>Expected outcome: The rows in text order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="table">The table.</param>
    /// <param name="format">How to write a row.</param>
    private static string[] Rows(JsonElement table, Func<JsonElement, string> format) => [.. table.EnumerateArray().Select(format).Order(StringComparer.Ordinal)];

    /// <summary>Finds the owner for a reference name.</summary>
    /// <remarks>
    /// <para>Purpose: Maps human, opponent and neutral to owners.</para>
    /// <para>When to use: When the export names a player.</para>
    /// <para>Expected outcome: The owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="names">The reference's seat names.</param>
    /// <param name="name">The name.</param>
    private static Owner OwnerOf(MatchState state, string[] names, string? name) =>
        name == "neutral" ? Owner.Neutral : Owner.Of(state.Seats[Array.IndexOf(names, name)].Id);

    /// <summary>Finds the reference name of an owner.</summary>
    /// <remarks>
    /// <para>Purpose: The reverse of <see cref="OwnerOf"/>.</para>
    /// <para>When to use: When the test writes an owner as text.</para>
    /// <para>Expected outcome: The name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match state.</param>
    /// <param name="names">The reference's seat names.</param>
    /// <param name="owner">The owner.</param>
    private static string NameOf(MatchState state, string[] names, Owner owner) =>
        owner.Seat is { } seat ? names[state.Seats.ToList().FindIndex(candidate => candidate.Id == seat)] : "neutral";

    /// <summary>Builds the state that the export read before the passes.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the units, control, queues, points, fortified cells and credits of a new match, and sets the unit counters to the highest number used by each seat and type.</para>
    /// <para>When to use: By <see cref="Compare"/>.</para>
    /// <para>Expected outcome: A state equal to the reference's database before the passes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="start">A new match with the same seats.</param>
    /// <param name="names">The reference's seat names.</param>
    /// <param name="before">The exported state before the passes.</param>
    private static MatchState StateBefore(MatchState start, string[] names, JsonElement before)
    {
        ImmutableArray<MatchUnit> units =
        [
            .. before.GetProperty("units").EnumerateArray().Select(row =>
            {
                UnitId id = UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit " + row[0]);
                HexCell cell = HexCell.Parse(row[2].GetString() ?? string.Empty);
                return new MatchUnit(id, OwnerOf(start, names, row[1].GetString()), cell, new UnitOrigin(cell, null, AgentWars.Core.Terrain.TerrainKind.Plains, false), row[3].GetInt32())
                {
                    FormedTurn = row[4].GetInt32(),
                    IsMercenary = row[5].GetInt32() == 1,
                };
            }),
        ];
        ImmutableArray<MatchSeat> seats =
        [
            .. start.Seats.Select((seat, index) => seat with
            {
                Credits = before.GetProperty("credits").EnumerateArray().Where(row => row[0].GetString() == names[index]).Select(row => row[1].GetInt32()).FirstOrDefault(),
                Sequences = units.Where(unit => unit.Id.Side == seat.Code).GroupBy(unit => unit.Type)
                    .ToImmutableSortedDictionary(group => group.Key, group => new UnitSequence(group.Max(unit => unit.Id.Ordinal), group.Max(unit => unit.Id.Ordinal))),
            }),
        ];
        Assert.Equal(0, before.GetProperty("fortifiedCells").GetArrayLength());
        Dictionary<HexCell, List<QueueEntry>> queues = [];
        foreach (JsonElement row in before.GetProperty("queues").EnumerateArray())
        {
            HexCell cell = HexCell.Parse(row[0].GetString() ?? string.Empty);
            queues.TryAdd(cell, []);
            queues[cell].Add(new QueueEntry(ItemOf(row[1].GetString()), row[2].GetInt32()));
        }

        MatchState state = start with
        {
            TurnNumber = before.GetProperty("turn").GetInt32(),
            Seats = seats,
            Units = units,
            Control = before.GetProperty("control").EnumerateArray().ToImmutableSortedDictionary(row => HexCell.Parse(row[0].GetString() ?? string.Empty), row => OwnerOf(start, names, row[1].GetString())),
            Production = ImmutableSortedDictionary<HexCell, HexProduction>.Empty,
        };
        foreach (JsonElement row in before.GetProperty("progress").EnumerateArray())
        {
            HexCell cell = HexCell.Parse(row[0].GetString() ?? string.Empty);
            state = state.WithProduction(cell, new HexProduction([.. queues.GetValueOrDefault(cell) ?? []], row[1].GetInt32(), row[2].GetInt32() == 1 ? ItemOf(row[3].GetString()) : null));
            queues.Remove(cell);
        }

        foreach ((HexCell cell, List<QueueEntry> entries) in queues)
        {
            state = state.WithProduction(cell, new HexProduction([.. entries], 0, null));
        }

        return state;
    }

    /// <summary>Reads a queue item from the reference's name.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the export's item names to the enumeration.</para>
    /// <para>When to use: When the export lists a queue entry.</para>
    /// <para>Expected outcome: The item.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for an unknown name.</para>
    /// </remarks>
    /// <param name="name">The reference's name.</param>
    private static QueueItem ItemOf(string? name)
    {
        foreach (QueueItem item in Enum.GetValues<QueueItem>())
        {
            if (string.Equals(BuildRules.ItemName(item), name, StringComparison.Ordinal))
            {
                return item;
            }
        }

        throw new InvalidDataException("Bad item " + name);
    }
}
