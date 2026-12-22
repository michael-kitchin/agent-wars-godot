using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Tests of the commanders' error lines and stop sentences in the program's log.</summary>
/// <remarks>
/// <para>Purpose: Proves that a board that no screen reads logs the lines that say a model call failed, and the sentences that say why planning stopped, and still posts them to the news, and that a board that a screen reads logs nothing.</para>
/// <para>When to use: Run them after a change to <see cref="CommanderStatusBoard"/>.</para>
/// <para>Expected outcome: Each test reads the log through a capture.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection("SharedLogger")]
public sealed class CommanderStatusBoardLogTests
{
    /// <summary>The seat in the tests.</summary>
    private static readonly SeatId Seat = new(2);

    /// <summary>A board that logs failures writes an error line and a stop sentence, and still posts both.</summary>
    [Fact]
    public void AnErrorLineAndAStopSentenceAreLoggedAndStillPosted()
    {
        using var log = new CapturedLog();
        var news = new CommanderNews();
        var board = new CommanderStatusBoard(news, TimeProvider.System) { LogsFailures = true };

        board.Line(Seat, "The model call failed: no credits.", true);
        board.Stopped("Planning was stopped.");

        Assert.Equal(["Commander of seat 2: The model call failed: no credits.", "Planning was stopped."], log.Lines);
        Assert.True(news.TryRead(out CommanderNewsItem? line));
        Assert.Equal(CommanderNewsKind.Line, line!.Kind);
        Assert.True(news.TryRead(out CommanderNewsItem? stopped));
        Assert.Equal(CommanderNewsKind.Stopped, stopped!.Kind);
    }

    /// <summary>A line that names no seat is logged with none.</summary>
    [Fact]
    public void ALineWithNoSeatNamesNone()
    {
        using var log = new CapturedLog();
        var board = new CommanderStatusBoard(null, TimeProvider.System) { LogsFailures = true };

        board.Line(null, "The model list could not be read.", true);

        Assert.Equal("Commander of seat none: The model list could not be read.", Assert.Single(log.Lines));
    }

    /// <summary>A board that logs no failures writes nothing, and posts as before.</summary>
    [Fact]
    public void ABoardWithoutTheOptionLogsNothing()
    {
        using var log = new CapturedLog();
        var news = new CommanderNews();
        var board = new CommanderStatusBoard(news, TimeProvider.System);

        board.Line(Seat, "The model call failed.", true);
        board.Stopped("Planning was stopped.");

        Assert.Empty(log.Lines);
        Assert.True(news.TryRead(out _));
    }

    /// <summary>A line that is not an error is not logged.</summary>
    [Fact]
    public void ALineThatIsNotAnErrorIsNotLogged()
    {
        using var log = new CapturedLog();
        var board = new CommanderStatusBoard(null, TimeProvider.System) { LogsFailures = true };

        board.Line(Seat, "Planned 3 orders.", false);

        Assert.Empty(log.Lines);
    }
}
