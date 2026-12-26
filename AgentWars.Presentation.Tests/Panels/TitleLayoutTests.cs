using AgentWars.Presentation.Style;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the title screen's layout rule.</summary>
/// <remarks>
/// <para>Purpose: Proves that the column never meets the footer, in every size down to the smallest window and below.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TitleLayoutTests
{
    /// <summary>The head's height as the client measures it.</summary>
    private const float Head = 139f;

    /// <summary>The footer's height.</summary>
    private const float Footer = 20f;

    /// <summary>A window with room keeps the full layout.</summary>
    [Theory]
    [InlineData(648f)]
    [InlineData(1080f)]
    public void ARoomyWindowKeepsTheFullLayout(float height) =>
        Assert.Equal(new TitleLayout(TitleLayout.Top, TitleLayout.FullEntry, TitleLayout.FullGap, false), TitleLayout.For(height, Head, 5, Footer));

    /// <summary>Seven entries at the default window move the column up and keep their size.</summary>
    [Fact]
    public void AFullColumnMovesUpBeforeItShrinks()
    {
        TitleLayout layout = TitleLayout.For(648f, Head, 7, Footer);

        Assert.InRange(layout.ColumnTop, TitleLayout.MinimumTop, TitleLayout.Top - 1f);
        Assert.Equal(TitleLayout.FullEntry, layout.EntryHeight);
        Assert.False(layout.Scrolls);
    }

    /// <summary>Every entry fits the smallest window without scrolling.</summary>
    [Fact]
    public void EveryEntryFitsTheSmallestWindow()
    {
        TitleLayout layout = TitleLayout.For(OpeningWindow.MinimumHeight, Head, 8, Footer);

        Assert.Equal(TitleLayout.CompactEntry, layout.EntryHeight);
        Assert.False(layout.Scrolls);
    }

    /// <summary>Below the smallest window the entries scroll.</summary>
    [Fact]
    public void AWindowBelowTheSmallestScrolls() => Assert.True(TitleLayout.For(400f, Head, 8, Footer).Scrolls);

    /// <summary>The column ends above the footer whenever it does not scroll, and a taller window never gives a lower top.</summary>
    [Fact]
    public void TheColumnNeverMeetsTheFooter()
    {
        for (int entries = 1; entries <= 8; entries++)
        {
            float lastTop = 0f;
            for (float height = 300f; height <= 1200f; height += 1f)
            {
                TitleLayout layout = TitleLayout.For(height, Head, entries, Footer);

                Assert.True(layout.ColumnTop >= lastTop, $"The top fell at {height} with {entries} entries");
                lastTop = layout.ColumnTop;
                if (!layout.Scrolls)
                {
                    float end = layout.ColumnTop + Head + (entries * layout.EntryHeight) + ((entries - 1) * layout.EntryGap);
                    Assert.True(end <= height - TitleLayout.FooterRise - TitleLayout.MinimumGap, $"Met the footer at {height} with {entries} entries");
                }
            }
        }
    }

    /// <summary>A footer taller than its usual rise is still left clear.</summary>
    [Fact]
    public void ATallFooterMovesTheEndUp() => Assert.True(TitleLayout.EntriesEnd(600f, 80f) < TitleLayout.EntriesEnd(600f, Footer));
}
