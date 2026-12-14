using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Style;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests the order, the rings and the style of sight lines.</summary>
/// <remarks>
/// <para>Purpose: Ports the ring and style cases of the reference's <c>sightCueDrawModel.test.ts</c>. The viewer filter has no counterpart, because a recording shows every side.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SightLinesTests
{
    /// <summary>The first spotter hex.</summary>
    private static readonly HexCell A = HexCell.Parse("831f25fffffffff");

    /// <summary>The spotted hex.</summary>
    private static readonly HexCell B = HexCell.Parse("831f24fffffffff");

    /// <summary>Another spotted hex.</summary>
    private static readonly HexCell C = HexCell.Parse("83194bfffffffff");

    /// <summary>Makes a beam.</summary>
    /// <remarks>
    /// <para>Purpose: The cases vary only the fields they name.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A beam.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number.</param>
    /// <param name="from">The spotter hex.</param>
    /// <param name="to">The spotted hex.</param>
    /// <param name="isNew">Whether it is a new contact.</param>
    private static SightBeam Beam(int seat, HexCell from, HexCell to, bool isNew) => new(new SeatId(seat), from, to, isNew);

    /// <summary>Ongoing lines are drawn first, and each group keeps its order.</summary>
    /// <remarks>
    /// <para>Purpose: A new contact is drawn over the quieter lines.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The ongoing beam, then the two new ones in input order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OngoingLinesComeFirst()
    {
        SightBeam first = Beam(1, A, B, true);
        SightBeam ongoing = Beam(1, A, C, false);
        SightBeam second = Beam(2, A, B, true);
        SightLines lines = SightLines.Of([first, ongoing, second]);
        Assert.Equal([ongoing, first, second], lines.Lines);
    }

    /// <summary>A ring belongs to the first new contact of each seat and hex.</summary>
    /// <remarks>
    /// <para>Purpose: Several units in one hex share a ring, and an ongoing line has none.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two rings, one for each seat that sees the hex, with the first spotter's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RingsKeepTheFirstNewContactForEachSeatAndHex()
    {
        SightBeam first = Beam(1, A, B, true);
        SightBeam duplicate = Beam(1, C, B, true);
        SightBeam otherSeat = Beam(2, A, B, true);
        SightBeam ongoing = Beam(1, A, C, false);
        SightLines lines = SightLines.Of([ongoing, first, duplicate, otherSeat]);
        Assert.Equal([first, otherSeat], lines.Rings);
        Assert.Equal(4, lines.Lines.Length);
    }

    /// <summary>A turn without beams has nothing to draw.</summary>
    /// <remarks>
    /// <para>Purpose: A default array, as an unset record member, must not throw.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Empty lines and rings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoBeamsGiveNoLines()
    {
        Assert.True(SightLines.Of([]).IsEmpty);
        Assert.True(SightLines.Of(default).IsEmpty);
        Assert.Empty(SightLines.Of(default).Rings);
    }

    /// <summary>The numbers are the reference's.</summary>
    /// <remarks>
    /// <para>Purpose: <c>SIGHT_CUE_STYLE</c> gives these values, and the color is the seat's map color.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Each style number and color equals the reference's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StyleFollowsTheReference()
    {
        Assert.Equal(new SightLineStyle(0.45, 0.05, 0.5), SightLines.StyleOf(Beam(1, A, B, false)));
        Assert.Equal(new SightLineStyle(0.85, 0.15, 0.8), SightLines.StyleOf(Beam(1, A, B, true)));
        Assert.Equal((1d, 2d, 0.85, 0.15, 0.8), (SightLines.RingStartRadius, SightLines.RingEndRadius, SightLines.RingStartOpacity, SightLines.RingEndOpacity, SightLines.CasingAlpha));
        Assert.Equal(SeatPalettes.Of(new SeatId(3)).Map, SightLines.ColorOf(Beam(3, A, B, true)));
    }

    /// <summary>The lit map lifts the core's opacity and keeps the order of the two kinds.</summary>
    /// <remarks>
    /// <para>Purpose: The core must stay readable along the whole line on the lit relief, and a new contact must still read stronger than an ongoing line.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A floor of 0.55, a ceiling of 1, and every ongoing value under the matching new-contact value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLitCoreKeepsAFloorAndTheOrderOfTheKinds()
    {
        Assert.Equal((0.55, 1.0), (SightLines.LitCoreOpacity(0), SightLines.LitCoreOpacity(1)));
        Assert.True(SightLines.LitCoreOpacity(SightLines.Ongoing.EndOpacity) >= 0.55);
        Assert.True(SightLines.LitCoreOpacity(SightLines.Ongoing.StartOpacity) < SightLines.LitCoreOpacity(SightLines.NewContact.StartOpacity));
    }

    /// <summary>Extras with no lists are harmless.</summary>
    /// <remarks>
    /// <para>Purpose: A record built with unset lists must not break the timeline.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No stage and no time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefaultExtrasTakeNoTime()
    {
        var phase = new PlaybackPhase(new AgentWars.Core.Turns.TurnPlayback(1), new PlaybackExtras(default, default));
        Assert.Equal(0, phase.TotalMs);
        Assert.Equal(ImmutableArray<SightBeam>.Empty, PlaybackExtras.None.Sights);
    }
}
