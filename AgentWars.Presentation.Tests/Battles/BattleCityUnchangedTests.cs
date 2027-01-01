using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using AgentWars.Core.Geometry;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Battles;

/// <summary>Pins what a battle map draws of its cities.</summary>
/// <remarks>
/// <para>Purpose: Tactical maps stay as they are while the strategic map's cities change, so the placements and the numbers of a battle's city are recorded here. A change that moves any of them fails.</para>
/// <para>When to use: Runs with the presentation tests. The values change only when a battle's city is meant to change.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleCityUnchangedTests
{
    /// <summary>The blocks, heaps, streets, lights and plumes of a battle of cells of one level keep their recorded hashes.</summary>
    /// <param name="level">The level of every cell.</param>
    /// <param name="blocks">The hash of the blocks.</param>
    /// <param name="heaps">The hash of the heaps.</param>
    /// <param name="streets">The hash of the street patch.</param>
    /// <param name="lights">The hash of the lights.</param>
    /// <param name="plumes">The hash of the plumes.</param>
    [Theory]
    [InlineData(
        HintLevel.Low,
        "0398C9176E8263701145E70BA59805C8C82A32D5151F8E6F6EF3D2D5BAE00947",
        "056AC172FDF6985962A5F5F5F9C4C823565C4CB8F43BF1792AD4B01865F75EBA",
        "1475FBF7223491CCE915B7F144532E171E153423971AD541D4DD3285C9665CC3",
        "E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855",
        "65526E097060A0CA54A27A6DFF9617F3D306182823B436CAD1E39CBBDDB98AD4")]
    [InlineData(
        HintLevel.Medium,
        "41EE8443C2F430CDD7D6B918966B0F93C8270A69546B49785DED101375FC15BA",
        "668A88BC55C9D6D4CC712FCCD4B5B61601B3595D411AC8E4BCECDE612EA55875",
        "1475FBF7223491CCE915B7F144532E171E153423971AD541D4DD3285C9665CC3",
        "E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855",
        "47E2DEEEE99CB27AC8F3F6A209746375603B523C3AE0EDF6D7A066D6220DE8FF")]
    [InlineData(
        HintLevel.High,
        "9B35C9BCA582EAA11CE0474526CC3A293A89EBB1B23F606E90392AB46DDF3911",
        "C3172090319F827A8CC18CCFAB616539C27D53004BACA72417FBE78291C679D7",
        "1475FBF7223491CCE915B7F144532E171E153423971AD541D4DD3285C9665CC3",
        "1629C26FFC5EFBC74FCDA51CF1AD5FCA2312B7751ECB29553CC46A0D8BAB32EF",
        "7B2CDDF340FE23B5EC1F144220C352E292A34A8CE7DD14B243BDEDE7686CA00F")]
    public void ABattlesCityKeepsItsPlacements(HintLevel level, string blocks, string heaps, string streets, string lights, string plumes)
    {
        MapSurface surface = BattleSamples.LocalSurface();
        ImmutableDictionary<HexCell, HintLevel> levels = BattleSamples.Cells.ToImmutableDictionary(cell => cell, _ => level);
        ImmutableHashSet<HexCell> named = [];
        BattleView standing = ViewOf(rubble: false);
        BattleView fallen = ViewOf(rubble: true);
        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> standingSpots = BattleGround.UrbanSpots(standing, surface, named, levels);
        ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> fallenSpots = BattleGround.RubbleSpots(fallen, surface, named, levels);
        StreetPatch patch = BattleGround.Streets(standing, surface, named, levels)!;

        var actual = (
            Blocks: Hash(Spots(standingSpots)),
            Heaps: Hash(Spots(fallenSpots)),
            Streets: Hash(Streets(patch)),
            Lights: Hash(BattleCityCluster.Lights(standingSpots).Select(light => Line(light.Cell, light.X, light.Top, light.Z, light.Period, light.Phase))),
            Plumes: Hash(SmokeSources.ForBattle(fallen, surface, fallenSpots).Select(plume => Line(null, plume.X, plume.Z, plume.Base, plume.Seed, plume.Period, plume.Phase))));

        Assert.Equal((blocks, heaps, streets, lights, plumes), actual);
    }

    /// <summary>The numbers that a battle's city is drawn with stay.</summary>
    [Fact]
    public void ABattlesCityKeepsItsNumbers()
    {
        Assert.Equal((6.0, 3.0), (StreetSizes.FullPixels, StreetSizes.GonePixels));
        Assert.Equal(0.216, StreetSizes.BattleSpacingShare, 10);
        Assert.Equal(0.12 * 10.0 / 0.28, HintKinds.BattleBlockScale, 10);
        Assert.Equal(0.4 * 1.15 * 0.12 * 10.0 / 0.28, UrbanHeights.BattleTop, 10);
        Assert.Equal((1.8, 3, 60), (SmokeLook.BattleScale, SmokeLook.PlumesPerCell, SmokeLook.MostBattlePlumes));
        Assert.Equal(3, CityLightLook.BlocksPerBattleLight);
        Assert.Equal((7.0, 8.0), (CityLightLook.FullHexes, CityLightLook.GoneHexes));
        Assert.Equal((12.0, 16.0), (SmokeLook.FullHexes, SmokeLook.GoneHexes));
    }

    /// <summary>The sample battle with every cell urban, standing or in rubble.</summary>
    /// <param name="rubble">Whether every cell lost its city.</param>
    private static BattleView ViewOf(bool rubble)
    {
        BattleView view = BattleSamples.View(1);
        return view with { Cells = [.. view.Cells.Select(cell => cell with { Urban = true, Rubble = rubble })] };
    }

    /// <summary>One line for each spot, the cells in cell order and each cell's spots in their own.</summary>
    /// <param name="spots">The spots of each cell.</param>
    private static IEnumerable<string> Spots(ImmutableDictionary<HexCell, ImmutableArray<HintSpot>> spots) =>
        spots.Keys.Order().SelectMany(cell => spots[cell].Select(spot =>
            Line(cell, spot.Point.X, spot.Point.Z, spot.Yaw, spot.Scale, spot.Height, spot.Width, spot.StretchX, spot.StretchZ, spot.Shade, spot.Variant)));

    /// <summary>One line for each corner and each index of a street patch.</summary>
    /// <param name="patch">The patch.</param>
    private static IEnumerable<string> Streets(StreetPatch patch) =>
        patch.Vertices.Select(vertex => Line(null, vertex.X, vertex.Z, vertex.U, vertex.V, vertex.Lift))
            .Concat(patch.Indices.Select(index => index.ToString(CultureInfo.InvariantCulture)));

    /// <summary>One line of numbers to four decimals, with negative zero written as zero.</summary>
    /// <param name="cell">The cell, or null.</param>
    /// <param name="values">The numbers.</param>
    private static string Line(HexCell? cell, params double[] values) =>
        (cell?.ToString() ?? string.Empty) + " " + string.Join(' ', values.Select(value =>
        {
            double rounded = Math.Round(value, 4);
            return (rounded == 0.0 ? 0.0 : rounded).ToString("F4", CultureInfo.InvariantCulture);
        }));

    /// <summary>The SHA-256 of lines that end in a newline.</summary>
    /// <param name="lines">The lines.</param>
    private static string Hash(IEnumerable<string> lines) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Concat(lines.Select(line => line + "\n")))));
}
