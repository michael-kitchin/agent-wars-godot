using AgentWars.Core.Maps;
using AgentWars.Presentation.Elevation;

namespace AgentWars.Presentation.Tests.Elevation;

/// <summary>Tests opening an elevation pack.</summary>
/// <remarks>
/// <para>Purpose: Proves stored, ocean and uncovered tiles, the schema and map checks, and the locator, with packs written to a temporary folder.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ElevationPackTests
{
    /// <summary>Writes a small pack, runs a check on it, and deletes it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test's setup and cleanup in one place.</para>
    /// <para>When to use: By every test here.</para>
    /// <para>Expected outcome: The check runs against a pack with tile 3/2/1 stored and 3/0/0 ocean.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="check">The assertions, given the folder.</param>
    /// <param name="schema">The schema to write.</param>
    /// <param name="mapId">The map ID to write.</param>
    private static void WithPack(Action<string> check, string schema = "1.0.0", string mapId = "test_map")
    {
        string root = TestPackBuilder.NewFolder();
        try
        {
            var tiles = new Dictionary<string, byte[]> { ["3/2/1"] = TestPackBuilder.Encode((c, r) => c + (r * 2), (c, _) => c == 9) };
            TestPackBuilder.Write(root, mapId, (3, 3), tiles, ["3/0/0"], schema);
            check(root);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>Stored, ocean and uncovered tiles come back as each should.</summary>
    /// <remarks>
    /// <para>Purpose: The three answers of <see cref="ElevationPack.TileAt"/>.</para>
    /// <para>When to use: Run after a change to the pack.</para>
    /// <para>Expected outcome: A decoded tile, the shared sea tile and null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StoredOceanAndUncoveredTilesAreTold()
    {
        WithPack(root =>
        {
            using ElevationPack pack = ElevationPack.Open(root, "test_map");
            ElevationTile stored = pack.TileAt(new TileAddress(3, 2, 1))!;
            Assert.Equal(5 + 14, stored.HeightAt(5, 7));
            Assert.True(stored.IsWaterAt(9, 3));
            Assert.Same(stored, pack.TileAt(new TileAddress(3, 2, 1)));
            Assert.Same(ElevationTile.Ocean, pack.TileAt(new TileAddress(3, 0, 0)));
            Assert.Equal(0, ElevationTile.Ocean.HeightAt(10, 10));
            Assert.True(ElevationTile.Ocean.IsWaterAt(255, 255));
            Assert.Null(pack.TileAt(new TileAddress(3, 5, 5)));
        });
    }

    /// <summary>A wrong schema and a wrong map are refused with the map named.</summary>
    /// <remarks>
    /// <para>Purpose: A pack for another map or a newer schema must not be drawn.</para>
    /// <para>When to use: Run after a change to opening.</para>
    /// <para>Expected outcome: Messages that name the map and leave the full path out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WrongSchemaAndWrongMapAreRefused()
    {
        WithPack(root =>
        {
            InvalidDataException error = Assert.Throws<InvalidDataException>(() => ElevationPack.Open(root, "test_map"));
            Assert.Contains("2.0.0", error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(root, error.Message, StringComparison.Ordinal);
        }, schema: "2.0.0");
        WithPack(root =>
        {
            Directory.Move(Path.Combine(root, "elevation", "test_map"), Path.Combine(root, "elevation", "other_map"));
            InvalidDataException error = Assert.Throws<InvalidDataException>(() => ElevationPack.Open(root, "other_map"));
            Assert.Contains("other_map", error.Message, StringComparison.Ordinal);
            Assert.Contains("test_map", error.Message, StringComparison.Ordinal);
            Assert.DoesNotContain(root, error.Message, StringComparison.Ordinal);
            Assert.Throws<InvalidDataException>(() => ElevationPack.Open(root, "missing_map"));
        });
    }

    /// <summary>A member of the wrong length is refused when it is read.</summary>
    /// <remarks>
    /// <para>Purpose: A damaged zip must not decode to garbage.</para>
    /// <para>When to use: Run after a change to reading.</para>
    /// <para>Expected outcome: An <see cref="InvalidDataException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShortMemberIsRefused()
    {
        string root = TestPackBuilder.NewFolder();
        try
        {
            TestPackBuilder.Write(root, "test_map", (3, 3), new Dictionary<string, byte[]> { ["3/2/1"] = new byte[50] }, []);
            using ElevationPack pack = ElevationPack.Open(root, "test_map");
            Assert.Throws<InvalidDataException>(() => pack.TileAt(new TileAddress(3, 2, 1)));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>The locator walks up and says what is missing.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the repository's pack folder from a test folder, and fails clearly from an unrelated one.</para>
    /// <para>When to use: Run after a change to the locator.</para>
    /// <para>Expected outcome: The path of <c>data/generated</c>, or a <see cref="DirectoryNotFoundException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LocatorWalksUpOrExplains()
    {
        string found = PackFolderLocator.Find(["C:\\nowhere-that-exists", AppContext.BaseDirectory]);
        Assert.True(File.Exists(Path.Combine(found, "SHA256SUMS")));
        string empty = TestPackBuilder.NewFolder();
        try
        {
            DirectoryNotFoundException error = Assert.Throws<DirectoryNotFoundException>(() => PackFolderLocator.Find([empty]));
            Assert.Contains("SHA256SUMS", error.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(empty, true);
        }
    }
}
