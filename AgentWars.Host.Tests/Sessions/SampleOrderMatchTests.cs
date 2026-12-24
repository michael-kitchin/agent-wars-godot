using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Writes a match file with a fleet, an armor unit facing an enemy, and a missile, for the documentation pictures.</summary>
/// <remarks>
/// <para>Purpose: The pictures of a sealift stack, a second ranged-attack step and a missile launch need units that a fresh match does not hold in range: a ship that carries ground units, a visible enemy beside an armor unit, and a missile with a target. This test writes one match with all three into the folder that <c>AGENT_WARS_SAMPLE_ORDERS</c> names. Without the variable it is skipped, so no test run writes outside its own temporary folders.</para>
/// <para>When to use: The picture tool runs it by name. Open the file with the client's <c>load=</c> option.</para>
/// <para>Expected outcome: <c>world-orders.sqlite</c>, a Western Europe match with fog of war off. Seat 1 is a person. Near its first unit stand a ship with two infantry on a coast hex, an armor unit beside one enemy infantry unit, and a lone missile with an enemy infantry unit four hexes away.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SampleOrderMatchTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private const int MissileDistance = 4;

    /// <summary>Writes the sample file.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: By hand with the variable set.</para>
    /// <para>Expected outcome: The file reads back as a match with the three scenes on land hexes that no other unit holds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task WritesTheSampleFile()
    {
        string? target = Environment.GetEnvironmentVariable("AGENT_WARS_SAMPLE_ORDERS");
        Assert.SkipUnless(!string.IsNullOrEmpty(target), "AGENT_WARS_SAMPLE_ORDERS names no folder.");
        Directory.CreateDirectory(target!);
        MatchState opening = new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("HAAA"), 1, new SeededRandomSources()).State;
        MatchDatabase database = await MatchDatabase.CreateAsync(target!, maps.Map, TestContext.Current.CancellationToken);
        database.Store(Staged(opening));
        await database.DisposeAsync();
        File.Copy(database.FilePath, Path.Combine(target!, "world-orders.sqlite"), true);
        File.Delete(database.FilePath);
    }

    // Puts the three scenes on free land hexes around the first seat's first unit.
    private MatchState Staged(MatchState opening)
    {
        Owner mine = Owner.Of(opening.Seats[0].Id);
        HexCell home = opening.Units.First(unit => unit.Owner == mine).Cell;
        var taken = opening.Units.Select(unit => unit.Cell).ToHashSet();
        HexCell[] free = [.. Enumerable.Range(1, 6).SelectMany(ring => HexGrid.Disk(home, ring).Except(HexGrid.Disk(home, ring - 1))).Where(cell => IsLand(cell) && !taken.Contains(cell))];
        HexCell coast = free.First(cell => maps.Map.Hexes[cell].HasSeaAccess);
        HexCell armor = free.First(cell => cell != coast && Neighbors(cell, free, coast).Length > 0);
        HexCell enemy = Neighbors(armor, free, coast)[0];
        HexCell missile = free.First(cell => new[] { coast, armor, enemy }.All(used => used != cell) && Beyond(cell, free, MissileDistance, [coast, armor, enemy]).Length > 0);
        HexCell far = Beyond(missile, free, MissileDistance, [coast, armor, enemy])[0];

        MatchState state = opening with { Settings = opening.Settings with { FogOfWar = false } };
        state = Add(state, coast, 1, UnitType.Naval, UnitType.Infantry, UnitType.Infantry);
        state = Add(state, armor, 1, UnitType.Armor);
        state = Add(state, enemy, 2, UnitType.Infantry);
        state = Add(state, missile, 1, UnitType.Missile);
        return Add(state, far, 2, UnitType.Infantry);
    }

    private bool IsLand(HexCell cell) => maps.Map.Hexes.TryGetValue(cell, out StrategicHex? row) && row.Terrain != TerrainKind.Water;

    // The free hexes next to a hex that are not the reserved one.
    private static HexCell[] Neighbors(HexCell cell, HexCell[] free, HexCell reserved) => [.. HexGrid.Disk(cell, 1).Where(next => next != cell && next != reserved && free.Contains(next))];

    // The free hexes at exactly the distance from a hex, apart from those already used.
    private static HexCell[] Beyond(HexCell cell, HexCell[] free, int distance, HexCell[] used) =>
        [.. HexGrid.Disk(cell, distance).Except(HexGrid.Disk(cell, distance - 1)).Where(next => free.Contains(next) && !used.Contains(next))];

    // Adds one unit of each kind to a hex for a seat, numbered after the units that stand.
    private static MatchState Add(MatchState state, HexCell hex, int seat, params UnitType[] types)
    {
        int next = state.Units.Length + 200;
        Owner owner = Owner.Of(state.Seats[seat - 1].Id);
        SideCode side = state.Seats[seat - 1].Code;
        MatchUnit[] units = [.. types.Select((type, index) => new MatchUnit(new UnitId(side, type, next + index), owner, hex, new UnitOrigin(hex, null, TerrainKind.Plains, false), next + index))];
        return state with { Units = [.. state.Units, .. units] };
    }
}
