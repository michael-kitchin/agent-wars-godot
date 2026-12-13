using System.Collections.Frozen;
using System.Security.Cryptography;
using System.Text;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Maps;

/// <summary>Tests the codes of the hexes against the reference's.</summary>
/// <remarks>
/// <para>Purpose: The reference computed these codes with h3-js. The table here is its output, checked by a hash over every line.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HexCodesTests
{
    /// <summary>The characters of a code, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Letters come before digits, so the lines are put in code order by position and not by character value.</para>
    /// <para>When to use: By the test below.</para>
    /// <para>Expected outcome: Thirty-six characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    /// <summary>The cases of the reference: the first, second, 101st and last code and the hash.</summary>
    /// <remarks>
    /// <para>Purpose: Values taken from the reference at its tag.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: Two maps.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string, int, string, string, string, string, string> Cases => new()
    {
        { "global", 842, "81033ffffffffff AA", "8100fffffffffff AB", "81213ffffffffff C2", "81f2bffffffffff XN", "4a68a94f57bfc65b8893ab839faa78ad5034c9dd6944d2a3daa4719ddb9f7751" },
        { "western_europe", 272, "831f25fffffffff AA", "831f24fffffffff AB", "83194bfffffffff C2", "83395cfffffffff HT", "2d9f913e240f8c994b6354346aab531af6bec3148e7a2c76d5bb09383de6d1ee" },
    };

    /// <summary>The codes match the reference's for the first, second, 101st and last hex and for the whole table.</summary>
    /// <remarks>
    /// <para>Purpose: A different sort or alphabet would change the hash.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed lines and the hash are equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map.</param>
    /// <param name="count">The number of hexes.</param>
    /// <param name="first">The first line.</param>
    /// <param name="second">The second line.</param>
    /// <param name="hundredAndFirst">The 101st line.</param>
    /// <param name="last">The last line.</param>
    /// <param name="hash">The SHA-256 of all lines, joined with a newline.</param>
    [Theory]
    [MemberData(nameof(Cases))]
    public void TheCodesMatchTheReference(string mapId, int count, string first, string second, string hundredAndFirst, string last, string hash)
    {
        GameMap map = RecordedStates.MapOf(mapId);

        FrozenDictionary<HexCell, string> codes = HexCodes.For(map);

        string[] lines = [.. codes.OrderBy(pair => Alphabet.IndexOf(pair.Value[0], StringComparison.Ordinal) * Alphabet.Length + Alphabet.IndexOf(pair.Value[1], StringComparison.Ordinal)).Select(pair => $"{pair.Key} {pair.Value}")];
        Assert.Equal(count, lines.Length);
        Assert.Equal([first, second, hundredAndFirst, last], [lines[0], lines[1], lines[100], lines[^1]]);
        Assert.Equal(hash, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', lines)))));
    }
}
