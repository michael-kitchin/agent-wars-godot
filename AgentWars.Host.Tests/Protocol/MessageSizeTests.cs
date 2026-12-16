using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Relations;
using AgentWars.Core.Seats;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Measures the largest updates of the history of agreements, stances and postures.</summary>
/// <remarks>
/// <para>Purpose: Proves that the biggest part, with six sides and the longest texts, is far under the limit of a socket line, and measures the usual turn, so the figures in the architecture document are true.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageSizeTests
{
    /// <summary>Encodes an update and counts its bytes.</summary>
    /// <remarks>
    /// <para>Purpose: The size that a socket line would have.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The length of the encoded update.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    private static int Size(RelationsUpdate update) => MessageCodec.Encode<HostMessage>(update).Length;

    /// <summary>Makes the most expensive version of an agreement.</summary>
    /// <remarks>
    /// <para>Purpose: The longest terms and reason, with characters that the encoder writes as six bytes each, and the longest zone.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: A version with 160 characters of terms and of reason and six hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The agreement's number.</param>
    /// <param name="turn">The turn.</param>
    private static AgreementVersion Heavy(int id, int turn) =>
        new(id, turn, AgreementStatus.BrokenByThem, 9, new AgreementIntention(AgreementIntent.PlanToBreak, new string('\u4e2d', AgreementLimits.TermsMaxChars)))
        {
            Terms = new string('\u4e2d', AgreementLimits.TermsMaxChars),
            Zone = [.. Enumerable.Repeat(HexCell.Parse("8140fffffffffff"), AgreementLimits.ZoneMaxHexes)],
        };

    /// <summary>Two hundred of the heaviest versions in one update.</summary>
    /// <remarks>
    /// <para>Purpose: A part of 200 records must fit one line, whatever the commanders wrote, even when every character is written as six bytes.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The update is under half the limit, at about 430 KB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLargestPartIsFarUnderTheLimitOfASocketLine()
    {
        var update = new RelationsUpdate(true) { Versions = [.. Enumerable.Range(1, RelationsFeed.PartRecords).Select(id => Heavy(id, 5))] };

        int bytes = Size(update);

        Assert.True(bytes < SocketLimits.MaxLineBytes / 2, $"{bytes} bytes");
    }

    /// <summary>Two hundred of the heaviest versions in plain letters.</summary>
    /// <remarks>
    /// <para>Purpose: Commanders write plain text for the most part, and the size that the architecture document gives is for that.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The update is under 200 KB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePartOfPlainTextIsAboutOneHundredAndTenKilobytes()
    {
        AgreementVersion Plain(int id) => new(id, 5, AgreementStatus.BrokenByThem, 9, new AgreementIntention(AgreementIntent.PlanToBreak, new string('r', AgreementLimits.TermsMaxChars))) { Terms = new string('t', AgreementLimits.TermsMaxChars), Zone = [.. Enumerable.Repeat(HexCell.Parse("8140fffffffffff"), AgreementLimits.ZoneMaxHexes)] };
        var update = new RelationsUpdate(true) { Versions = [.. Enumerable.Range(1, RelationsFeed.PartRecords).Select(Plain)] };

        int bytes = Size(update);

        Assert.True(bytes < 200_000, $"{bytes} bytes");
    }

    /// <summary>One turn of six AI sides: 30 stances, 6 postures and a few versions.</summary>
    /// <remarks>
    /// <para>Purpose: The usual turn is small, so a hundred turns are under a megabyte in all.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: One turn is under 16 KB.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASixSidedTurnWithTheDefaultAllowancesIsSmall()
    {
        SeatId[] seats = [.. Enumerable.Range(1, 6).Select(number => new SeatId(number))];
        var update = new RelationsUpdate(false)
        {
            Stances = [.. seats.SelectMany(seat => seats.Where(other => other != seat).Select(other => new StanceEntry(seat, other, 40, Stance.Cordial, 39) { Trust = 3, Threat = 1 }))],
            Postures = [.. seats.Select(seat => new PostureEntry(seat, 40, Posture.Maritime, true, true))],
            Versions = [.. Enumerable.Range(1, 6).Select(id => new AgreementVersion(id, 40, AgreementStatus.Active, 49, new AgreementIntention(AgreementIntent.Keep, new string('r', 120))) { Terms = new string('t', 120) })],
        };

        int bytes = Size(update);

        Assert.Equal(36 + 6, update.Records().Count);
        Assert.True(bytes < 16 * 1024, $"{bytes} bytes");
    }

    /// <summary>A full part of statistics for six sides.</summary>
    /// <remarks>
    /// <para>Purpose: A part of 200 records must stay far under the limit of a socket line.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Under half of the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATwoHundredRecordPartOfStatisticsIsFarUnderTheLimitOfASocketLine()
    {
        var update = new StatisticsUpdate(false)
        {
            Sides = [.. Enumerable.Range(1, 200).Select(index => new AgentWars.Core.Statistics.SideStatistics { Seat = new SeatId(index % 6 + 1), TurnNumber = index, BuiltUnits = new(99, 99, 99, 99, 99), MercenaryUnits = new(99, 99, 99, 99, 0), Hexes = 9999, ProductionPerTurn = 9999, StoredPoints = 9999, Treasury = 99999, UpkeepPerTurn = 9999, UnitsLost = 999, CostUsd = 123.456789, IsOut = true })],
        };

        int bytes = MessageCodec.Encode<HostMessage>(update).Length;

        Assert.Equal(200, update.Records().Count);
        Assert.True(bytes < SocketLimits.MaxLineBytes / 2, $"{bytes} bytes");
    }
}
