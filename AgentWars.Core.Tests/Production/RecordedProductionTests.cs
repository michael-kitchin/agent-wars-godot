using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Movement;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Production;

/// <summary>Checks control and production against the 27 recorded turns.</summary>
/// <remarks>
/// <para>Purpose: Each recorded turn gives the units left after combat and movement, the moves, and the production before the turn. The port must reach the recorded control changes, new units, queues, points and fortified cells. A seat that was knocked out that turn is left out, because its knockout comes later in the turn, and mercenaries and credits are compared with the hire rules.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All 14 and 13 turns agree.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedProductionTests
{
    /// <summary>The names of the two recordings.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the test for each recording.</para>
    /// <para>When to use: By xUnit.</para>
    /// <para>Expected outcome: Two names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> Recordings => ["fog-off", "fog-on"];

    /// <summary>Plays control and production for every turn of a recording.</summary>
    /// <remarks>
    /// <para>Purpose: Compares control changes, new units with IDs and display numbers, queues, points and fortified cells.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference in any turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The recording.</param>
    [Theory]
    [MemberData(nameof(Recordings))]
    public void EveryRecordedTurnAgrees(string name)
    {
        IReadOnlyList<RecordedTurn> turns = name == "fog-off" ? RecordedMatches.FogOff() : RecordedMatches.FogOn();
        List<string> differences = [];
        foreach (RecordedTurn turn in turns)
        {
            differences.AddRange(CompareTurn(turn).Select(text => $"turn {turn.Turn}: {text}"));
        }

        Assert.Equal(name == "fog-off" ? 14 : 13, turns.Count);
        Assert.Equal(name == "fog-off" ? 165 : 146, turns.Sum(turn => turn.Result.GetProperty("transitions").GetArrayLength()));
        Assert.Equal(name == "fog-off" ? 237 : 330, turns.Sum(turn => turn.Result.GetProperty("formed").GetArrayLength()));
        Assert.Equal(name == "fog-off" ? 79 : 84, turns.Sum(turn => turn.Result.GetProperty("formed").EnumerateArray().Count(row => row[4].GetInt32() == 1)));
        Assert.True(differences.Count == 0, $"{name}: {differences.Count} differences. First: " + string.Join("; ", differences.Take(6)));
    }

    /// <summary>Plays one recorded turn and lists what differs.</summary>
    /// <remarks>
    /// <para>Purpose: Sets up the state after combat and movement, runs control and production, and compares.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: An empty list when the port agrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The recorded turn.</param>
    private static List<string> CompareTurn(RecordedTurn turn)
    {
        JsonElement result = turn.Result;
        GameMap map = RecordedStates.MapOf(turn.Match.GetProperty("mapId").GetString() ?? string.Empty);
        MatchState start = RecordedStates.Start(turn);
        Dictionary<string, Owner> owners = turn.Match.GetProperty("seats").EnumerateArray().Select((seat, index) => (Name: seat[0].GetString() ?? string.Empty, Owner: Owner.Of(start.Seats[index].Id)))
            .ToDictionary(pair => pair.Name, pair => pair.Owner);
        owners["neutral"] = Owner.Neutral;
        Dictionary<UnitId, JsonElement> before = result.GetProperty("units").EnumerateArray().ToDictionary(row => UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit"));
        MatchState state = Setup(turn, start, owners, before);
        MatchState planned = state with { Units = [.. before.Values.Select(row => Unit(row, owners, before))] };
        UnitMove[] moves = [.. result.GetProperty("moves").EnumerateArray().Select(row => new UnitMove(UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit"), Cell(row[3])))];
        IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> traversed = Traversal.Collect(map.Hexes.Keys.ToHashSet(), planned.Units, moves);
        (MatchState controlled, ImmutableArray<ControlChange> changes) = ControlResolution.Resolve(state, traversed);
        (MatchState produced, _) = ProductionPass.Run(map, controlled, new SeededRandomSources(), System.Collections.Immutable.ImmutableDictionary<HexCell, int>.Empty);
        MatchState after = PayAndHire(turn, map, produced, owners, before);

        HashSet<Owner> knocked = [.. result.GetProperty("knockedOut").EnumerateArray().Select(seat => owners[seat.GetString() ?? string.Empty])];
        HashSet<HexCell> knockedHexes = [.. after.Control.Where(pair => knocked.Contains(pair.Value)).Select(pair => pair.Key), .. state.Control.Where(pair => knocked.Contains(pair.Value)).Select(pair => pair.Key)];
        List<string> differences = [];
        Check(differences, "control changes", [.. result.GetProperty("transitions").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString() ?? "-"}|{row[2].GetString()}")],
            [.. changes.Select(change => $"{change.Cell}|{(change.From is { } from ? NameOf(owners, from) : "-")}|{NameOf(owners, change.To)}")]);
        string[] wantedQueues = [.. result.GetProperty("queuesAfter").EnumerateArray().Where(row => !knockedHexes.Contains(Cell(row[0]))).Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetInt32()}")];
        string[] gotQueues = [.. after.Production.Where(pair => !knockedHexes.Contains(pair.Key)).SelectMany(pair => pair.Value.Queue.Select(entry => $"{pair.Key}|{BuildRules.ItemName(entry.Item)}|{entry.Count}"))];
        Check(differences, "queues", wantedQueues, gotQueues);
        string[] wantedPoints = [.. result.GetProperty("progressAfter").EnumerateArray().Where(row => !knockedHexes.Contains(Cell(row[0]))).Select(row => $"{row[0].GetString()}|{row[1].GetInt32()}|{row[2].GetInt32()}|{row[3].GetString() ?? "-"}")];
        string[] gotPoints = [.. after.Production.Where(pair => !knockedHexes.Contains(pair.Key) && (pair.Value.StoredPoints > 0 || pair.Value.KeepBuilding is not null))
            .Select(pair => $"{pair.Key}|{pair.Value.StoredPoints}|{(pair.Value.KeepBuilding is null ? 0 : 1)}|{(pair.Value.KeepBuilding is { } keep ? BuildRules.ItemName(keep) : "-")}")];
        Check(differences, "points", wantedPoints, gotPoints);
        int strategic = map.Profile.Resolutions.Strategic;
        Check(differences, "fortified cells",
            [.. result.GetProperty("fortifiedAfter").EnumerateArray().Select(cell => Cell(cell)).Where(cell => !knockedHexes.Contains(HexGrid.Parent(cell, strategic))).Select(cell => cell.ToString())],
            [.. after.FortifiedCells.Where(pair => !knockedHexes.Contains(pair.Key)).SelectMany(pair => pair.Value).Select(cell => cell.ToString())]);
        HashSet<SideCode> knockedCodes = [.. after.Seats.Where(seat => knocked.Contains(Owner.Of(seat.Id))).Select(seat => seat.Code)];
        Check(differences, "new units",
            [.. result.GetProperty("formed").EnumerateArray().Where(row => !knockedCodes.Contains((UnitId.TryParse(row[0].GetString()) ?? default).Side)).Select(row => $"{row[0].GetString()}|{row[2].GetString()}|{row[3].GetInt32()}|{row[4].GetInt32()}")],
            [.. after.Units.Where(unit => !before.ContainsKey(unit.Id) && !knockedCodes.Contains(unit.Id.Side)).Select(unit => $"{unit.Id}|{unit.Cell}|{unit.DisplayOrder}|{(unit.IsMercenary ? 1 : 0)}")]);
        string[] seatNames = [.. turn.Match.GetProperty("seats").EnumerateArray().Select(seat => seat[0].GetString() ?? string.Empty)];
        Dictionary<string, int> credits = result.GetProperty("creditsAfter").EnumerateArray().ToDictionary(row => row[0].GetString() ?? string.Empty, row => row[1].GetInt32());
        Check(differences, "credits",
            [.. after.Seats.Select((seat, index) => (seat, name: seatNames[index])).Where(pair => pair.seat.IsActive && !knocked.Contains(Owner.Of(pair.seat.Id))).Select(pair => $"{pair.name}|{credits.GetValueOrDefault(pair.name)}")],
            [.. after.Seats.Select((seat, index) => (seat, name: seatNames[index])).Where(pair => pair.seat.IsActive && !knocked.Contains(Owner.Of(pair.seat.Id))).Select(pair => $"{pair.name}|{pair.seat.Credits}")]);
        return differences;
    }

    /// <summary>Compares two lists as sets of text.</summary>
    /// <remarks>
    /// <para>Purpose: Adds a difference with the first rows that are missing or extra.</para>
    /// <para>When to use: By <see cref="CompareTurn"/>.</para>
    /// <para>Expected outcome: Nothing added when the lists hold the same rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list of differences.</param>
    /// <param name="label">What is compared.</param>
    /// <param name="wanted">The recorded rows.</param>
    /// <param name="got">The rows of the port.</param>
    /// <summary>Runs payroll and the hires on a state after production.</summary>
    /// <remarks>
    /// <para>Purpose: Doubles the upkeep of advanced units because both recorded matches had the tech bonus on, takes the intel from before the turn so that a raise can check its hex, shuffles the recorded order of placing with the hire seed, and fills it.</para>
    /// <para>When to use: By the comparison of a recorded turn.</para>
    /// <para>Expected outcome: The state after the hires.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The recorded turn.</param>
    /// <param name="map">The map.</param>
    /// <param name="produced">The state after production.</param>
    /// <param name="owners">The owner of each seat name.</param>
    /// <param name="before">The recorded units before the turn.</param>
    internal static MatchState PayAndHire(RecordedTurn turn, GameMap map, MatchState produced, Dictionary<string, Owner> owners, Dictionary<UnitId, JsonElement> before)
    {
        HashSet<UnitId> advanced = [.. before.Where(pair => pair.Value[6].GetInt32() == 1).Select(pair => pair.Key)];
        (MatchState paid, _) = Payroll.Run(map, produced, new SeededRandomSources(), unit => MercenaryPrices.Upkeep(PlainSettings.Off, unit.Type, advanced.Contains(unit.Id)));
        MatchState withIntel = RecordedStates.WithIntel(turn, paid, turn.HexIntelBefore, RecordedStates.UnitIntelBefore(turn));
        List<SeatHireOrder> placed = [];
        Dictionary<SeatId, int> numbers = [];
        foreach (JsonElement row in turn.Result.GetProperty("hireOrders").EnumerateArray())
        {
            SeatId seat = owners[row[0].GetString() ?? string.Empty].Seat ?? throw new InvalidDataException("Bad seat");
            numbers[seat] = numbers.GetValueOrDefault(seat) + 1;
            bool raise = row[1].GetString() == "raise";
            placed.Add(new SeatHireOrder(seat, new HireOrder(numbers[seat], raise ? HireKind.Raise : HireKind.Rehire, Cell(row[2]), Enum.Parse<UnitType>(row[3].GetString() ?? string.Empty, true), row[4].GetInt32(), row[6].GetInt32(), raise ? null : UnitId.TryParse(row[5].GetString()))));
        }

        IReadOnlyList<SeatHireOrder> active = [.. placed.Where(order => withIntel.Seats.First(seat => seat.Id == order.Seat).IsActive)];
        SeatHireOrder[] shuffled = Payroll.Shuffle(active, HireFilling.ShuffleSeed(withIntel), new SeededRandomSources());
        return HireFilling.FillOrdered(map, withIntel, shuffled).State;
    }

    /// <summary>Compares two lists of rows without their order.</summary>
    /// <remarks>
    /// <para>Purpose: Names the first rows that are missing or extra, so a failure can be read.</para>
    /// <para>When to use: By the recorded turn cases, once for each field.</para>
    /// <para>Expected outcome: One line in the list when the rows or their number differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="differences">The list to add to.</param>
    /// <param name="label">The field that is compared.</param>
    /// <param name="wanted">The recorded rows.</param>
    /// <param name="got">The rows of the port.</param>
    private static void Check(List<string> differences, string label, string[] wanted, string[] got)
    {
        string[] missing = [.. wanted.Except(got, StringComparer.Ordinal).Take(3)];
        string[] extra = [.. got.Except(wanted, StringComparer.Ordinal).Take(3)];
        if (missing.Length > 0 || extra.Length > 0 || wanted.Length != got.Length)
        {
            differences.Add($"{label}: wanted {wanted.Length}, got {got.Length}, missing [{string.Join(", ", missing)}], extra [{string.Join(", ", extra)}]");
        }
    }

    /// <summary>Reads a hex from a JSON text.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the calls short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The JSON value.</param>
    internal static HexCell Cell(JsonElement value) => HexCell.Parse(value.GetString() ?? string.Empty);

    /// <summary>Writes an owner with the name the recording uses.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the test compare owners by text.</para>
    /// <para>When to use: By <see cref="CompareTurn"/>.</para>
    /// <para>Expected outcome: The recording's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owners">The owners by name.</param>
    /// <param name="owner">The owner.</param>
    private static string NameOf(Dictionary<string, Owner> owners, Owner owner) => owners.First(pair => pair.Value == owner).Key;

    /// <summary>Makes a unit from a row of the recorded units.</summary>
    /// <remarks>
    /// <para>Purpose: Takes the display number, the formed turn and the mercenary flag from the recorded row.</para>
    /// <para>When to use: When the test builds units.</para>
    /// <para>Expected outcome: The unit, with a placeholder origin.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The recorded row.</param>
    /// <param name="owners">The owners by name.</param>
    /// <param name="before">The recorded rows by unit ID.</param>
    internal static MatchUnit Unit(JsonElement row, Dictionary<string, Owner> owners, Dictionary<UnitId, JsonElement> before)
    {
        UnitId id = UnitId.TryParse(row[0].GetString()) ?? throw new InvalidDataException("Bad unit");
        JsonElement recorded = before[id];
        HexCell cell = Cell(row[2]);
        return new MatchUnit(id, owners[row[1].GetString() ?? string.Empty], cell, new UnitOrigin(cell, null, AgentWars.Core.Terrain.TerrainKind.Plains, false), recorded[3].GetInt32())
        {
            FormedTurn = recorded[4].GetInt32(),
            IsMercenary = recorded[5].GetInt32() == 1,
        };
    }

    /// <summary>Builds the state after combat and movement.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the units that were left on their hexes, the control and production from before the turn, the damaged hexes, the fortified cells that survived combat, the credits and the unit counters.</para>
    /// <para>When to use: By <see cref="CompareTurn"/>.</para>
    /// <para>Expected outcome: The state that the reference had when it resolved control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The recorded turn.</param>
    /// <param name="start">A new match with the same seats.</param>
    /// <param name="owners">The owners by name.</param>
    /// <param name="before">The recorded rows by unit ID.</param>
    internal static MatchState Setup(RecordedTurn turn, MatchState start, Dictionary<string, Owner> owners, Dictionary<UnitId, JsonElement> before)
    {
        JsonElement result = turn.Result;
        GameMap map = RecordedStates.MapOf(turn.Match.GetProperty("mapId").GetString() ?? string.Empty);
        string[] seatNames = [.. turn.Match.GetProperty("seats").EnumerateArray().Select(seat => seat[0].GetString() ?? string.Empty)];
        ImmutableArray<MatchUnit> units = [.. result.GetProperty("occupants").EnumerateArray().Select(row => Unit(row, owners, before))];
        ImmutableArray<MatchSeat> seats =
        [
            .. start.Seats.Select((seat, index) => seat with
            {
                Knockout = result.GetProperty("outBefore").EnumerateArray().Any(out1 => out1.GetString() == seatNames[index]) ? new SeatKnockout(1, null, []) : null,
                Credits = result.GetProperty("creditsBefore").EnumerateArray().Where(row => row[0].GetString() == seatNames[index]).Select(row => row[1].GetInt32()).FirstOrDefault(),
                Sequences = result.GetProperty("sequences").EnumerateArray().Where(row => row[0].GetString() == seatNames[index])
                    .ToImmutableSortedDictionary(row => Enum.Parse<UnitType>(row[1].GetString() ?? string.Empty, true), row => new UnitSequence(row[2].GetInt32(), row[3].GetInt32())),
            }),
        ];
        HashSet<string> survived = [.. result.GetProperty("fortifiedAfter").EnumerateArray().Select(cell => cell.GetString() ?? string.Empty)];
        int strategic = map.Profile.Resolutions.Strategic;
        MatchState state = start with
        {
            TurnNumber = turn.Turn,
            Seats = seats,
            Units = units,
            Control = result.GetProperty("control").EnumerateArray().ToImmutableSortedDictionary(row => Cell(row[0]), row => owners[row[1].GetString() ?? string.Empty]),
            FortifiedCells = result.GetProperty("fortifiedBefore").EnumerateArray().Where(cell => survived.Contains(cell.GetString() ?? string.Empty)).Select(Cell)
                .GroupBy(cell => HexGrid.Parent(cell, strategic)).ToImmutableSortedDictionary(group => group.Key, group => group.ToImmutableSortedSet()),
        };
        foreach (JsonElement row in result.GetProperty("damaged").EnumerateArray())
        {
            state = state with { Infrastructure = state.Infrastructure.SetItem(Cell(row[0]), new HexInfrastructure(row[1].GetInt32(), row[2].GetInt32(), row[3].GetInt32())) };
        }

        Dictionary<HexCell, List<QueueEntry>> queues = [];
        foreach (JsonElement row in result.GetProperty("queuesBefore").EnumerateArray())
        {
            queues.TryAdd(Cell(row[0]), []);
            queues[Cell(row[0])].Add(new QueueEntry(ItemOf(row[1].GetString()), row[2].GetInt32()));
        }

        foreach (JsonElement row in result.GetProperty("progressBefore").EnumerateArray())
        {
            HexCell cell = Cell(row[0]);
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
    /// <para>Purpose: Maps the recording's item names to the enumeration.</para>
    /// <para>When to use: When a recorded queue is read.</para>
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
