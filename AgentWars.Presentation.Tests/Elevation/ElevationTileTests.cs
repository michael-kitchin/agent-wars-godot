using AgentWars.Presentation.Elevation;

namespace AgentWars.Presentation.Tests.Elevation;

/// <summary>Tests tile decoding and addresses.</summary>
/// <remarks>
/// <para>Purpose: Proves that C# reads the layout that <c>elevation_tiles.py</c> writes, using the same hand-checked bytes as the Python test.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ElevationTileTests
{
    /// <summary>The bytes from the Python test decode to its heights and mask.</summary>
    /// <remarks>
    /// <para>Purpose: Heights 5, -3 and 7 near the corner, with water at pixels 0, 7 and 8, as the Python test builds them.</para>
    /// <para>When to use: Run after a change to either side of the layout.</para>
    /// <para>Expected outcome: The decoded values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HandCheckedBytesDecodeToTheirHeights()
    {
        byte[] payload = new byte[ElevationTile.PayloadLength];
        payload[0] = 5;
        payload[1] = 0xF8;
        payload[65536 + 1] = 0xFF;
        payload[2] = 3;
        payload[256] = 2;
        payload[257] = 0xF9;
        payload[65536 + 257] = 0xFF;
        payload[512] = 0xF9;
        payload[65536 + 512] = 0xFF;
        payload[131072] = 0x81;
        payload[131073] = 0x80;
        ElevationTile tile = ElevationTile.Decode(payload);
        Assert.Equal(5, tile.HeightAt(0, 0));
        Assert.Equal(-3, tile.HeightAt(1, 0));
        Assert.Equal(0, tile.HeightAt(2, 0));
        Assert.Equal(7, tile.HeightAt(0, 1));
        Assert.Equal(0, tile.HeightAt(1, 1));
        Assert.Equal(0, tile.HeightAt(0, 2));
        Assert.True(tile.IsWaterAt(0, 0));
        Assert.True(tile.IsWaterAt(7, 0));
        Assert.True(tile.IsWaterAt(8, 0));
        Assert.False(tile.IsWaterAt(1, 0));
        Assert.False(tile.IsWaterAt(9, 0));
    }

    /// <summary>The extremes survive a round trip through the test encoder.</summary>
    /// <remarks>
    /// <para>Purpose: Heights of -32,768 and 32,767 next to each other wrap in the deltas and must unwrap.</para>
    /// <para>When to use: Run after a change to decoding.</para>
    /// <para>Expected outcome: The same heights and mask.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ExtremesRoundTrip()
    {
        static int Height(int column, int row) => (column + row) % 3 == 0 ? -32768 : ((column * 7) + row) % 2 == 0 ? 32767 : -120;
        static bool Water(int column, int row) => (column ^ row) % 5 == 0;
        ElevationTile tile = ElevationTile.Decode(TestPackBuilder.Encode(Height, Water));
        for (int row = 0; row < 256; row += 3)
        {
            for (int column = 0; column < 256; column += 5)
            {
                Assert.Equal(Height(column, row), tile.HeightAt(column, row));
                Assert.Equal(Water(column, row), tile.IsWaterAt(column, row));
            }
        }
    }

    /// <summary>A payload of another length is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A short or long payload would decode to garbage.</para>
    /// <para>When to use: Run after a change to decoding.</para>
    /// <para>Expected outcome: An <see cref="InvalidDataException"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ShortPayloadIsRefused() => Assert.Throws<InvalidDataException>(() => ElevationTile.Decode(new byte[100]));

    /// <summary>Partition keys match the Python cases.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases of <c>test_tile_partitions.py</c>.</para>
    /// <para>When to use: Run after a change to the partition rule.</para>
    /// <para>Expected outcome: The same keys as <c>ancestor_key</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="zoom">The zoom.</param>
    /// <param name="column">The column.</param>
    /// <param name="row">The row.</param>
    /// <param name="expected">The partition key.</param>
    [Theory]
    [InlineData(9, 243, 157, "z5_x15_y9")]
    [InlineData(6, 30, 19, "z3_x3_y2")]
    [InlineData(4, 8, 5, "z0_x0_y0")]
    [InlineData(0, 1, 0, "z0_x1_y0")]
    [InlineData(8, 0, 10, "z5_x0_y1")]
    public void PartitionKeysMatchThePipeline(int zoom, int column, int row, string expected) =>
        Assert.Equal(expected, new TileAddress(zoom, column, row).PartitionKey());

    /// <summary>Bad addresses are refused and the text form round trips.</summary>
    /// <remarks>
    /// <para>Purpose: A negative index and zoom 10 have no partition.</para>
    /// <para>When to use: Run after a change to addresses.</para>
    /// <para>Expected outcome: Exceptions for bad values, and <c>6/31/20</c> for the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BadAddressesAreRefusedAndTextRoundTrips()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileAddress(6, -1, 0).PartitionKey());
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileAddress(10, 0, 0).PartitionKey());
        Assert.Equal("6/31/20", new TileAddress(6, 31, 20).ToString());
        Assert.Equal(new TileAddress(6, 31, 20), TileAddress.Parse("6/31/20"));
        Assert.Throws<InvalidDataException>(() => TileAddress.Parse("6/31"));
    }
}
