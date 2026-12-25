using AgentWars.Presentation.Forms;

namespace AgentWars.Presentation.Tests.Forms;

/// <summary>Checks the word wrap of long form values.</summary>
public sealed class TextLinesTests
{
    private static float Measure(string text) => text.Length;

    /// <summary>Words go on a line while they fit, and a new line starts where the next would not.</summary>
    [Fact]
    public void WordsFillEachLineUpToTheWidth()
    {
        Assert.Equal("one two\nthree\nfour five", TextLines.Break("one two three four five", 9f, Measure));
    }

    /// <summary>A word wider than the width is a line of its own, and spaces collapse.</summary>
    [Fact]
    public void AWordWiderThanTheWidthStandsAlone()
    {
        Assert.Equal("a\nverylongword\nb", TextLines.Break("a  verylongword b", 4f, Measure));
        Assert.Equal("short", TextLines.Break("short", 100f, Measure));
        Assert.Equal(string.Empty, TextLines.Break(string.Empty, 10f, Measure));
    }

    /// <summary>A width that is not positive is refused.</summary>
    [Fact]
    public void AWidthThatIsNotPositiveIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TextLines.Break("a", 0f, Measure));
    }
}
