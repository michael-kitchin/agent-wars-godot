using AgentWars.Core.Text;

namespace AgentWars.Core.Tests.Text;

/// <summary>Tests <see cref="PlainNumber"/>.</summary>
/// <remarks>
/// <para>Purpose: Options accept an offered number only as plain digits.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: "30" reads, and every other spelling or an unoffered number does not.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlainNumberTests
{
    /// <summary>Only the plain digits of an offered number read.</summary>
    /// <param name="text">The text.</param>
    /// <param name="read">Whether it reads.</param>
    [Theory]
    [InlineData("30", true)]
    [InlineData("20", true)]
    [InlineData("030", false)]
    [InlineData("+30", false)]
    [InlineData(" 30", false)]
    [InlineData("30.0", false)]
    [InlineData("-1", false)]
    [InlineData("31", false)]
    [InlineData("", false)]
    public void OnlyPlainDigitsOfAnOfferedNumberRead(string text, bool read)
    {
        Assert.Equal(read, PlainNumber.TryRead(text, number => number is 20 or 30, out int value));
        Assert.Equal(read ? int.Parse(text, System.Globalization.CultureInfo.InvariantCulture) : 0, value);
    }
}
