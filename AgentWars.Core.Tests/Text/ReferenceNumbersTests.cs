using System.Globalization;
using AgentWars.Core.Text;

namespace AgentWars.Core.Tests.Text;

/// <summary>Tests the rounding and the number text against what Node 24 gives.</summary>
/// <remarks>
/// <para>Purpose: Prompts hold numbers that the reference rounded with <c>Math.round</c> and wrote with <c>toFixed</c> and <c>String</c>, and .NET differs on halves, negative zero and the layout of long numbers.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReferenceNumbersTests
{
    /// <summary>Numbers and what Node wrote for them.</summary>
    /// <remarks>
    /// <para>Purpose: Each row holds the number as text, <c>String(v)</c>, <c>toFixed</c> with 0, 1, 2 and 5 decimals, and <c>String(Math.round(v))</c>.</para>
    /// <para>When to use: By the test below.</para>
    /// <para>Expected outcome: Rows that Node 24 produced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (string Number, string Text, string Fixed0, string Fixed1, string Fixed2, string Fixed5, string Rounded)[] Cases =
    [
        ("0", "0", "0", "0.0", "0.00", "0.00000", "0"),
        ("-0", "0", "0", "0.0", "0.00", "0.00000", "0"),
        ("1", "1", "1", "1.0", "1.00", "1.00000", "1"),
        ("5", "5", "5", "5.0", "5.00", "5.00000", "5"),
        ("0.1", "0.1", "0", "0.1", "0.10", "0.10000", "0"),
        ("0.30000000000000004", "0.30000000000000004", "0", "0.3", "0.30", "0.30000", "0"),
        ("100", "100", "100", "100.0", "100.00", "100.00000", "100"),
        ("100000000000000000000", "100000000000000000000", "100000000000000000000", "100000000000000000000.0", "100000000000000000000.00", "100000000000000000000.00000", "100000000000000000000"),
        ("1e+21", "1e+21", "1e+21", "1e+21", "1e+21", "1e+21", "1e+21"),
        ("1.5e+21", "1.5e+21", "1.5e+21", "1.5e+21", "1.5e+21", "1.5e+21", "1.5e+21"),
        ("0.000001", "0.000001", "0", "0.0", "0.00", "0.00000", "0"),
        ("1e-7", "1e-7", "0", "0.0", "0.00", "0.00000", "0"),
        ("1.5e-7", "1.5e-7", "0", "0.0", "0.00", "0.00000", "0"),
        ("123456789012345680000", "123456789012345680000", "123456789012345683968", "123456789012345683968.0", "123456789012345683968.00", "123456789012345683968.00000", "123456789012345680000"),
        ("2.5", "2.5", "3", "2.5", "2.50", "2.50000", "3"),
        ("-2.5", "-2.5", "-3", "-2.5", "-2.50", "-2.50000", "-2"),
        ("0.5", "0.5", "1", "0.5", "0.50", "0.50000", "1"),
        ("0.3333333333333333", "0.3333333333333333", "0", "0.3", "0.33", "0.33333", "0"),
        ("4.35", "4.35", "4", "4.3", "4.35", "4.35000", "4"),
        ("1.005", "1.005", "1", "1.0", "1.00", "1.00500", "1"),
        ("8.345", "8.345", "8", "8.3", "8.35", "8.34500", "8"),
        ("0.125", "0.125", "0", "0.1", "0.13", "0.12500", "0"),
        ("-0.04", "-0.04", "-0", "-0.0", "-0.04", "-0.04000", "0"),
        ("-0.5", "-0.5", "-1", "-0.5", "-0.50", "-0.50000", "0"),
        ("1234.5678", "1234.5678", "1235", "1234.6", "1234.57", "1234.56780", "1235"),
        ("0.000001234", "0.000001234", "0", "0.0", "0.00", "0.00000", "0"),
        ("1e+300", "1e+300", "1e+300", "1e+300", "1e+300", "1e+300", "1e+300"),
        ("-1.25e-10", "-1.25e-10", "-0", "-0.0", "-0.00", "-0.00000", "0"),
        ("5e-324", "5e-324", "0", "0.0", "0.00", "0.00000", "0"),
        ("1.7976931348623157e+308", "1.7976931348623157e+308", "1.7976931348623157e+308", "1.7976931348623157e+308", "1.7976931348623157e+308", "1.7976931348623157e+308", "1.7976931348623157e+308"),
        ("0.49999999999999994", "0.49999999999999994", "0", "0.5", "0.50", "0.50000", "0"),
        ("3", "3", "3", "3.0", "3.00", "3.00000", "3"),
        ("-7", "-7", "-7", "-7.0", "-7.00", "-7.00000", "-7"),
        ("12.3", "12.3", "12", "12.3", "12.30", "12.30000", "12"),
        ("99.995", "99.995", "100", "100.0", "100.00", "99.99500", "100"),
        ("1000000000000000.5", "1000000000000000.5", "1000000000000001", "1000000000000000.5", "1000000000000000.50", "1000000000000000.50000", "1000000000000001"),
        ("123456789.12345679", "123456789.12345679", "123456789", "123456789.1", "123456789.12", "123456789.12346", "123456789"),
        ("0.7999999999999999", "0.7999999999999999", "1", "0.8", "0.80", "0.80000", "1"),
        ("4503599627370498", "4503599627370498", "4503599627370498", "4503599627370498.0", "4503599627370498.00", "4503599627370498.00000", "4503599627370498"),
    ];

    /// <summary>Every case gives the reference's text.</summary>
    /// <remarks>
    /// <para>Purpose: Rounding, fixed decimals and number text in one table.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryCaseMatchesTheReference()
    {
        List<string> differences = [];
        foreach ((string number, string text, string fixed0, string fixed1, string fixed2, string fixed5, string rounded) in Cases)
        {
            double value = number == "-0" ? double.NegativeZero : double.Parse(number, CultureInfo.InvariantCulture);
            string[] got = [ReferenceNumbers.ToText(value), ReferenceNumbers.Fixed(value, 0), ReferenceNumbers.Fixed(value, 1), ReferenceNumbers.Fixed(value, 2), ReferenceNumbers.Fixed(value, 5), ReferenceNumbers.ToText(ReferenceNumbers.Round(value))];
            string[] wanted = [text, fixed0, fixed1, fixed2, fixed5, rounded];
            if (!got.SequenceEqual(wanted, StringComparer.Ordinal))
            {
                differences.Add($"{number}: got [{string.Join(", ", got)}], wanted [{string.Join(", ", wanted)}]");
            }
        }

        Assert.True(differences.Count == 0, string.Join(" || ", differences));
    }

    /// <summary>Halves round toward positive infinity.</summary>
    /// <remarks>
    /// <para>Purpose: The case that <see cref="Math.Round(double)"/> gets wrong.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 2.5 gives 3, -2.5 gives -2, 0.5 gives 1, 1.5 gives 2 and -0.5 gives zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HalvesRoundUp()
    {
        Assert.Equal([3.0, -2.0, 1.0, 2.0, 0.0], [ReferenceNumbers.Round(2.5), ReferenceNumbers.Round(-2.5), ReferenceNumbers.Round(0.5), ReferenceNumbers.Round(1.5), ReferenceNumbers.Round(-0.5)]);
    }

    /// <summary>Text is read as a number the way <c>Number(text)</c> reads it.</summary>
    /// <remarks>
    /// <para>Purpose: A model may write a count as text, and the reference accepts more forms than .NET does. The expected values come from Node 24.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each text gives the number that JavaScript gives, and NaN where JavaScript gives NaN.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    /// <param name="expected">The number.</param>
    [Theory]
    [InlineData("", 0)]
    [InlineData(" 3 ", 3)]
    [InlineData("2.7", 2.7)]
    [InlineData("1e3", 1000)]
    [InlineData("0x10", 16)]
    [InlineData("0XfF", 255)]
    [InlineData("0b101", 5)]
    [InlineData("0o17", 15)]
    [InlineData("017", 17)]
    [InlineData("0x", double.NaN)]
    [InlineData("0xg", double.NaN)]
    [InlineData("0b2", double.NaN)]
    [InlineData("-0x10", double.NaN)]
    [InlineData("3 turns", double.NaN)]
    public void TextIsReadAsJavaScriptReadsIt(string text, double expected) => Assert.Equal(expected, ReferenceNumbers.FromText(text));
}
