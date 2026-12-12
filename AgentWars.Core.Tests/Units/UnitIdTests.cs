using AgentWars.Core.Seats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Units;

/// <summary>Tests unit IDs, unit caps and the game size.</summary>
/// <remarks>
/// <para>Purpose: Guards this behavior: tests unit IDs, unit caps and the game size.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The assertions hold.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitIdTests
{
    /// <summary>Every unit type of every side code prints and parses back.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: every unit type of every side code prints and parses back.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryTypeAndSideRoundTrips()
    {
        foreach (SeatKind kind in Enum.GetValues<SeatKind>())
        {
            for (int number = 1; number <= 6; number++)
            {
                foreach (UnitType type in Enum.GetValues<UnitType>())
                {
                    var id = new UnitId(new SideCode(kind, number), type, 7);
                    Assert.Equal(id, UnitId.TryParse(id.ToString()));
                }
            }
        }
    }

    /// <summary>The type letters are i, t, n, a and m.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: the type letters are i, t, n, a and m.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TypeLettersAreTheReferences()
    {
        var side = new SideCode(SeatKind.Human, 1);
        Assert.Equal(
            ["h1-i3", "h1-t3", "h1-n3", "h1-a3", "h1-m3"],
            Enum.GetValues<UnitType>().Select(type => new UnitId(side, type, 3).ToString()));
        Assert.Equal("a4-t2", new UnitId(new SideCode(SeatKind.Ai, 4), UnitType.Armor, 2).ToString());
    }

    /// <summary>Text that does not print back to itself is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: text that does not print back to itself is refused.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("h01-i1")]
    [InlineData("h1-i01")]
    [InlineData("h1-i0")]
    [InlineData("h1-s1")]
    [InlineData("h7-i1")]
    [InlineData("a7-t2")]
    [InlineData("h0-i1")]
    [InlineData("human-infantry-1")]
    [InlineData("h1-i1-s2")]
    [InlineData("H1-I1")]
    [InlineData("h1-i")]
    [InlineData("")]
    [InlineData(null)]
    public void ParseRefusesOtherText(string? text) => Assert.Null(UnitId.TryParse(text));

    /// <summary>Side codes up to six are valid for both kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: side codes up to six are valid for both kinds.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSidesOfEachKindParse()
    {
        Assert.NotNull(UnitId.TryParse("h6-i1"));
        Assert.NotNull(UnitId.TryParse("a6-m12"));
        Assert.Equal(new SideCode(SeatKind.Ai, 6), UnitId.TryParse("a6-m12")?.Side);
    }

    /// <summary>A zero or negative ordinal cannot be made.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a zero or negative ordinal cannot be made.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANonPositiveOrdinalIsRefused()
    {
        var side = new SideCode(SeatKind.Human, 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => new UnitId(side, UnitType.Infantry, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new UnitId(side, UnitType.Infantry, -1));
    }

    /// <summary>IDs sort naturally, with every a code before every h code.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: iDs sort naturally, with every a code before every h code.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void IdsSortInTheReferencesNaturalOrder()
    {
        string[] texts = ["h1-i10", "h1-i2", "a1-a10", "a1-a2", "a2-i1", "h1-a1", "a1-i1"];
        string[] sorted = [.. texts.Select(text => UnitId.TryParse(text)!.Value).Order().Select(id => id.ToString())];
        Assert.Equal(["a1-a2", "a1-a10", "a1-i1", "a2-i1", "h1-a1", "h1-i2", "h1-i10"], sorted);
        Assert.True(UnitId.TryParse("h1-i2")! < UnitId.TryParse("h1-i10")!);
        Assert.True(UnitId.TryParse("h1-i2")! <= UnitId.TryParse("h1-i2")!);
        Assert.True(UnitId.TryParse("h2-i1")! > UnitId.TryParse("h1-i9")!);
        Assert.True(UnitId.TryParse("h2-i1")! >= UnitId.TryParse("h1-i9")!);
    }

    /// <summary>A side code outside 1 to 6 cannot be made.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a side code outside 1 to 6 cannot be made.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideCodeRefusesOutOfRangeNumbers()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SideCode(SeatKind.Human, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new SideCode(SeatKind.Ai, 7));
    }

    /// <summary>A match of human, ai, human has the codes h1, a1, h2.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: a match of human, ai, human has the codes h1, a1, h2.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideCodesNumberEachKindInSeatOrder()
    {
        var codes = SideCode.ForSeats([SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        Assert.Equal(["h1", "a1", "h2"], codes.Select(code => code.ToString()));
    }

    /// <summary>Six seats get six codes and a seventh is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: six seats get six codes and a seventh is refused.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SixSeatsGetSixCodes()
    {
        var codes = SideCode.ForSeats([SeatKind.Ai, SeatKind.Ai, SeatKind.Human, SeatKind.Human, SeatKind.Ai, SeatKind.Human]);
        Assert.Equal(["a1", "a2", "h1", "h2", "a3", "h3"], codes.Select(code => code.ToString()));
        Assert.Throws<ArgumentOutOfRangeException>(() => SideCode.ForSeats([.. Enumerable.Repeat(SeatKind.Ai, 7)]));
    }

    /// <summary>The small caps are 12, 8, 8, 6 and 2, doubled for medium and tripled for large.</summary>
    /// <remarks>
    /// <para>Purpose: Guards this behavior: the small caps are 12, 8, 8, 6 and 2, doubled for medium and tripled for large.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CapsScaleWithTheSize()
    {
        int[] small = [.. Enum.GetValues<UnitType>().Select(UnitCaps.ForSize(GameSize.Small).For)];
        Assert.Equal([12, 8, 8, 6, 2], small);
        Assert.Equal([24, 16, 16, 12, 4], Enum.GetValues<UnitType>().Select(UnitCaps.ForSize(GameSize.Medium).For));
        Assert.Equal([36, 24, 24, 18, 6], Enum.GetValues<UnitType>().Select(UnitCaps.ForSize(GameSize.Large).For));
        Assert.Throws<ArgumentOutOfRangeException>(() => UnitCaps.ForSize((GameSize)9));
        Assert.Throws<ArgumentOutOfRangeException>(() => UnitCaps.ForSize(GameSize.Small).For((UnitType)9));
    }
}
