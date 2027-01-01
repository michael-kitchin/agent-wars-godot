using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Board;

/// <summary>Tests the lights and smoke of merged blocks and heaps.</summary>
/// <remarks>
/// <para>Purpose: Proves that merged blocks carry the lights, that smoke rises from merged heaps and that nothing changes at step 1.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class MergedLightTests(MapFixture maps)
{
    /// <summary>At most six lights stand on the tallest high merged blocks, and a block that becomes a heap passes its light on.</summary>
    [Fact]
    public void TheTallestHighMergedBlocksCarryTheLights()
    {
        var city = new MergedSamples(maps, "western_europe");
        MergedCities merged = MergedCities.Prepare(city.Surface, city.Spots);
        bool passed = false;
        foreach (int step in CityMergeScale.Steps.Skip(1))
        {
            foreach (HexCell hex in city.Hexes)
            {
                int cities = city.Map.Hexes[hex].Infrastructure.UrbanCells;
                foreach (int lost in (int[])[0, cities / 3])
                {
                    HintSpot[] high = [.. merged.Blocks(step, hex, lost).Standing.Where(block => block.Variant == HintMeshData.SteppedVariant)];
                    ImmutableArray<CityLight> lights = merged.Lights(step, hex, lost);

                    Assert.Equal(Math.Min(CityLightLook.MostPerHex, high.Length), lights.Length);
                    Assert.All(lights, light => Assert.Contains(light.Block!, high));
                    Assert.All(lights, light => Assert.Equal((light.Block!.Point.X, light.Block.Point.Z, light.Block.Scale * light.Block.Height), (light.X, light.Z, light.Top)));
                    Assert.Equal(high.Select(block => block.Scale).OrderDescending().Take(CityLightLook.MostPerHex), lights.Select(light => light.Top));
                    passed |= lost > 0 && high.Length >= CityLightLook.MostPerHex && !merged.Lights(step, hex, 0).Select(light => light.Block!.Point).SequenceEqual(lights.Select(light => light.Block!.Point));
                }
            }
        }

        Assert.True(passed);
    }

    /// <summary>Step 1 gives the same plumes as before, and every hex that smokes there smokes at every step, with the same plumes while it has no merged heap.</summary>
    [Fact]
    public void SmokeRisesAtEveryStep()
    {
        var city = new MergedSamples(maps, "western_europe");
        MergedCities merged = MergedCities.Prepare(city.Surface, city.Spots);
        (int kept, int grown) = (0, 0);
        foreach (HexCell hex in city.Hexes.Where((_, index) => index % 5 == 0))
        {
            int cities = city.Map.Hexes[hex].Infrastructure.UrbanCells;
            foreach (int lost in new[] { 1, (cities + 1) / 2, cities }.Distinct())
            {
                MapBoard board = BoardOf(city.Map, Damage(city.Map, hex, lost));
                ImmutableArray<SmokePlume> close = SmokeSources.ForBoard(board, city.Spots, city.Surface);

                Assert.Equal(close, SmokeSources.ForBoard(board, city.Spots, city.Surface, 1, merged));
                foreach (int step in CityMergeScale.Steps.Skip(1))
                {
                    ImmutableArray<SmokePlume> plumes = SmokeSources.ForBoard(board, city.Spots, city.Surface, step, merged);

                    Assert.Equal(close.IsEmpty, plumes.IsEmpty);
                    if (merged.Blocks(step, hex, lost).Fallen.IsEmpty)
                    {
                        Assert.Equal(close, plumes);
                        kept++;
                    }
                    else
                    {
                        Assert.InRange(plumes.Length, 1, CityMergeScale.PlumesPerHex(step));
                        Assert.All(plumes, plume => Assert.Equal(CityMergeScale.Growth(step), plume.Growth));
                        grown++;
                    }
                }
            }
        }

        Assert.True(kept > 0 && grown > 0);
    }

    /// <summary>A heap that smokes keeps its plume where it is when another city is lost.</summary>
    [Fact]
    public void AMergedPlumeStaysWithItsHeap()
    {
        var city = new MergedSamples(maps, "western_europe");
        MergedCities merged = MergedCities.Prepare(city.Surface, city.Spots);
        HexCell hex = city.Hexes.OrderByDescending(item => city.Map.Hexes[item].Infrastructure.UrbanCells).First();
        int cities = city.Map.Hexes[hex].Infrastructure.UrbanCells;
        for (int lost = cities / 4; lost < cities; lost++)
        {
            ImmutableArray<SmokePlume> before = SmokeSources.ForBoard(BoardOf(city.Map, Damage(city.Map, hex, lost)), city.Spots, city.Surface, 2, merged);
            ImmutableArray<SmokePlume> after = SmokeSources.ForBoard(BoardOf(city.Map, Damage(city.Map, hex, lost + 1)), city.Spots, city.Surface, 2, merged);

            // A plume's seed belongs to its group, so the same seed has to be at the same place.
            Assert.All(after, plume => Assert.All(before.Where(other => other.Seed == plume.Seed), other => Assert.Equal((other.X, other.Z), (plume.X, plume.Z))));
        }
    }

    /// <summary>Gives the damage of a hex that lost some of its cities.</summary>
    /// <param name="map">The map.</param>
    /// <param name="hex">The hex.</param>
    /// <param name="lost">The cities lost.</param>
    private static HexDamage Damage(GameMap map, HexCell hex, int lost)
    {
        HexInfrastructure start = map.Hexes[hex].Infrastructure;
        return new HexDamage(hex, start with { UrbanCells = start.UrbanCells - lost });
    }

    /// <summary>Gives the opening board of a match without fog where one hex is damaged.</summary>
    /// <param name="map">The map.</param>
    /// <param name="damage">The damage.</param>
    private static MapBoard BoardOf(GameMap map, HexDamage damage)
    {
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        return MapBoard.Create(map, view with { Damage = [damage] }, new SeatId(1));
    }
}
