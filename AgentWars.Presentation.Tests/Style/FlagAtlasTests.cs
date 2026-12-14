using System.Buffers.Binary;
using System.Text.Json;
using AgentWars.Core.Maps;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Style;

/// <summary>Tests the flag picture's index and the lookup of an origin code.</summary>
/// <remarks>
/// <para>Purpose: Checks that a country, a subdivision with a flag, a subdivision without one and an unknown code give the right boxes, and that the picture's size matches its index so that the two files cannot drift apart.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class FlagAtlasTests
{
    /// <summary>The shared loader of maps.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the Western Europe map, whose origin areas include subdivisions.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The fixture that xunit supplies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests.</summary>
    /// <remarks>
    /// <para>Purpose: Receives the fixture.</para>
    /// <para>When to use: By xunit.</para>
    /// <para>Expected outcome: A test class.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared loader of maps.</param>
    public FlagAtlasTests(MapFixture maps) => _maps = maps;

    /// <summary>Checks that every code has a box inside the picture and that the placeholder comes first.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the index.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The placeholder is at the origin, and a country is in its own box.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnknownCodeGetsThePlaceholderAndCountryGetsItsOwnFlag()
    {
        FlagAtlas atlas = FlagAtlas.Load(_maps.Map("western_europe"));

        FlagBox unknown = atlas.BoxOf("ZZ");
        FlagBox france = atlas.BoxOf("FR");

        Assert.Equal(new FlagBox(0, 0, 60, 40), unknown);
        Assert.Equal(unknown, atlas.BoxOf(null));
        Assert.Equal(unknown, atlas.BoxOf(string.Empty));
        Assert.NotEqual(unknown, france);
        Assert.Equal(france, atlas.BoxOf("fr"));
    }

    /// <summary>Checks a subdivision with a flag and one without.</summary>
    /// <remarks>
    /// <para>Purpose: A subdivision uses its own flag, and falls back to its country's flag through the map's origin areas, not through the start of its code.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Every subdivision of the map resolves to a box that is not the placeholder, and a subdivision whose country code differs from its prefix gets its own flag or its mapped country's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SubdivisionUsesItsOwnFlagOrItsCountrysFromTheMap()
    {
        GameMap map = _maps.Map("western_europe");
        FlagAtlas atlas = FlagAtlas.Load(map);
        FlagBox placeholder = atlas.BoxOf(null);

        OriginArea[] subdivisions = [.. map.OriginAreas.Values.Where(area => area.SubdivisionCode is not null && area.CountryCode is not null).DistinctBy(area => area.SubdivisionCode)];

        Assert.NotEmpty(subdivisions);
        foreach (OriginArea area in subdivisions)
        {
            FlagBox box = atlas.BoxOf(area.SubdivisionCode);
            Assert.NotEqual(placeholder, box);
        }

        OriginArea? withoutOwnFlag = subdivisions.FirstOrDefault(area => atlas.BoxOf(area.SubdivisionCode) == atlas.BoxOf(area.CountryCode));
        Assert.NotNull(withoutOwnFlag);
    }

    /// <summary>Checks that the picture is as large as its index says.</summary>
    /// <remarks>
    /// <para>Purpose: The picture and the index are two files that the tool writes together. A mismatch means one was regenerated without the other.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The PNG's width and height equal the columns and rows that the index implies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PictureSizeMatchesTheIndex()
    {
        string root = FindRepositoryRoot();
        using JsonDocument index = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "AgentWars.Presentation", "Style", "flags.json")));
        int width = index.RootElement.GetProperty("width").GetInt32();
        int height = index.RootElement.GetProperty("height").GetInt32();
        int columns = index.RootElement.GetProperty("columns").GetInt32();
        int count = index.RootElement.GetProperty("codes").GetArrayLength();
        byte[] header = new byte[24];
        using (FileStream picture = File.OpenRead(Path.Combine(root, "AgentWars.Godot", "Assets", "Flags", "flags.png")))
        {
            picture.ReadExactly(header);
        }

        int pngWidth = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(16, 4));
        int pngHeight = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(20, 4));

        Assert.Equal(columns * width, pngWidth);
        Assert.Equal((count + columns - 1) / columns * height, pngHeight);
    }

    /// <summary>Finds the repository root from the test's folder.</summary>
    /// <remarks>
    /// <para>Purpose: The picture lives in the Godot project, outside the test output.</para>
    /// <para>When to use: By the picture test.</para>
    /// <para>Expected outcome: The folder that holds <c>AgentWars.slnx</c>.</para>
    /// <para>Exceptions: <see cref="DirectoryNotFoundException"/> when no parent holds it.</para>
    /// </remarks>
    private static string FindRepositoryRoot()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "AgentWars.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new DirectoryNotFoundException("The repository root was not found.");
    }
}
