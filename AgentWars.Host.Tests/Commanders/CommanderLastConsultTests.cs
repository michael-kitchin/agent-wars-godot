using AgentWars.Core.Seats;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Commanders;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>When a commander's last consultation finished, as the status board keeps it.</summary>
/// <remarks>
/// <para>Purpose: Proves that a consultation that counts stamps the time it settled, and that one that does not count leaves the stamp as it was.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes on a manual clock.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderLastConsultTests
{
    private static readonly SeatId Seat = new(2);

    /// <summary>A consultation that ends Ready stamps its end, and a stop afterwards keeps that stamp.</summary>
    [Fact]
    public void AFinishedConsultationStampsItsEndTime()
    {
        var clock = new ManualTimeProvider();
        var board = new CommanderStatusBoard(null, clock);
        Assert.Null(board.Snapshot().FirstOrDefault(status => status.Seat == Seat)?.LastConsultedAt);

        board.Set(Seat, CommanderState.Planning, true);
        clock.Advance(TimeSpan.FromSeconds(30));
        board.Set(Seat, CommanderState.Ready, true);
        DateTimeOffset stamp = board.Snapshot().Single(status => status.Seat == Seat).LastConsultedAt!.Value;
        Assert.Equal(clock.GetUtcNow(), stamp);

        clock.Advance(TimeSpan.FromSeconds(10));
        board.Set(Seat, CommanderState.Planning, true);
        clock.Advance(TimeSpan.FromSeconds(5));
        board.Set(Seat, CommanderState.Out, true);
        Assert.Equal(stamp, board.Snapshot().Single(status => status.Seat == Seat).LastConsultedAt);
    }
}
