using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Terrain;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Writes a global match file in which seat 1 holds 40 build hexes, for timing a build edit of many hexes.</summary>
/// <remarks>
/// <para>Purpose: A fresh match gives a seat too few build hexes to time an edit of many of them. This test writes one with 40 into the folder that <c>AGENT_WARS_SAMPLE_BUILDS</c> names. Without the variable it is skipped, so no test run writes outside its own temporary folders.</para>
/// <para>When to use: By hand with the variable set, before a run of the client's <c>buildtime=</c> option.</para>
/// <para>Expected outcome: <c>build-forty.sqlite</c>, a global match with fog of war off. Seat 1 is a person and controls 40 hexes with urban cells, its own at the start included, each with a queue of two infantry. Seat 2 is a scripted AI. No side loses a hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SampleBuildMatchTests
{
    private const int BuildHexes = 40;

    /// <summary>Writes the sample file and reads it back.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: By hand with the variable set.</para>
    /// <para>Expected outcome: The file reads back as a match in which seat 1 controls the 40 hexes, all of which can build infantry, and some but not all armor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task WritesTheSampleFile()
    {
        string? target = Environment.GetEnvironmentVariable("AGENT_WARS_SAMPLE_BUILDS");
        Assert.SkipUnless(!string.IsNullOrEmpty(target), "AGENT_WARS_SAMPLE_BUILDS names no folder.");
        Directory.CreateDirectory(target!);
        CancellationToken cancel = TestContext.Current.CancellationToken;
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "global");
        MatchState opening = new HostedMatch(map, SessionTestHarness.SeatsFor("HA"), 1, new SeededRandomSources()).State;
        (MatchState staged, HexCell[] hexes) = Staged(map, opening);
        MatchDatabase database = await MatchDatabase.CreateAsync(target!, map, cancel);
        database.Store(staged);
        await database.DisposeAsync();
        string file = Path.Combine(target!, "build-forty.sqlite");
        File.Copy(database.FilePath, file, true);
        File.Delete(database.FilePath);

        using var temporary = new TemporaryFolder();
        string copy = Path.Combine(temporary.Path, "read-back.sqlite");
        File.Copy(file, copy);
        (MatchDatabase opened, MatchState read) = await MatchDatabase.OpenAsync(copy, map, cancel);
        await opened.DisposeAsync();
        Owner mine = Owner.Of(read.Seats[0].Id);
        Assert.All(hexes, hex => Assert.Equal(mine, read.Control[hex]));
    }

    // Gives seat 1 further urban hexes that no seat holds, in cell order, until it holds 40, and queues infantry on each.
    private static (MatchState State, HexCell[] Hexes) Staged(GameMap map, MatchState opening)
    {
        Owner mine = Owner.Of(opening.Seats[0].Id);
        MatchState state = opening with { Settings = opening.Settings with { FogOfWar = false } };
        bool Urban(HexCell cell) => state.Infrastructure.TryGetValue(cell, out HexInfrastructure infra) && infra.UrbanCells > 0;
        HexCell[] held = [.. state.Control.Where(pair => pair.Value == mine && Urban(pair.Key)).Select(pair => pair.Key).Order()];
        HexCell[] added =
        [
            .. map.Hexes.Keys.Where(cell => Urban(cell) && map.Hexes[cell].Role != HexRole.NeutralBorder && !(state.Control.TryGetValue(cell, out Owner owner) && owner.Seat is not null))
                .Order()
                .Take(BuildHexes - held.Length),
        ];
        HexCell[] hexes = [.. held, .. added];
        Assert.Equal(BuildHexes, hexes.Length);
        foreach (HexCell hex in hexes)
        {
            state = state with { Control = state.Control.SetItem(hex, mine) };
            state = state.WithProduction(hex, new HexProduction([new QueueEntry(QueueItem.Infantry, 2)], 0, null));
        }

        Assert.All(hexes, hex => Assert.Contains(QueueItem.Infantry, BuildRules.AvailableItems(map, state, hex)));
        int armor = hexes.Count(hex => BuildRules.AvailableItems(map, state, hex).Contains(QueueItem.Armor));
        Assert.InRange(armor, 1, BuildHexes - 1);
        return (state, hexes);
    }
}
