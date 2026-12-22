using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the check of a solo load's seat lists against a file's header.</summary>
/// <remarks>
/// <para>Purpose: The sentence that names the seats must hold without a window or a map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SoloLoadSeatsTests
{
    /// <summary>Makes one seat of a header.</summary>
    private static MatchFileSeat Seat(int number, SeatKind kind, bool active = true, bool wasHuman = false) =>
        new(new SeatId(number), kind, new SideCode(kind, number), null, null, active, wasHuman || kind == SeatKind.Human);

    /// <summary>Makes a header of the given seats.</summary>
    private static MatchFileHeader Header(bool finished, params MatchFileSeat[] seats) => new("western_europe", 4, finished, [.. seats]);

    /// <summary>Makes a header of three human seats, as the sample battle files have.</summary>
    private static MatchFileHeader Three() => Header(false, Seat(1, SeatKind.Human), Seat(2, SeatKind.Human), Seat(3, SeatKind.Human));

    /// <summary>One seat handed over leaves two, and the sentence suggests the list.</summary>
    [Fact]
    public void ThreeHumansWithOneHandedOverNameTheTwoLeft()
    {
        Assert.Equal([1, 3], SoloLoadSeats.StillHuman(Three(), [2], []));
        Assert.Equal("Seats 1 and 3 would still have players, and solo play keeps one. Choose the seats for the AI with ai-seats=, such as ai-seats=2,3.", SoloLoadSeats.Refusal(Three(), [2], []));
    }

    /// <summary>Two seats handed over leave one.</summary>
    [Fact]
    public void ThreeHumansWithTwoHandedOverAreFine() => Assert.Null(SoloLoadSeats.Refusal(Three(), [2, 3], []));

    /// <summary>Two human seats with one handed over leave one.</summary>
    [Fact]
    public void TwoHumansWithOneHandedOverAreFine() =>
        Assert.Null(SoloLoadSeats.Refusal(Header(false, Seat(1, SeatKind.Human), Seat(2, SeatKind.Human)), [2], []));

    /// <summary>A seat given back counts as human.</summary>
    [Fact]
    public void ASeatGivenBackCountsAsHuman() =>
        Assert.Equal([1, 3], SoloLoadSeats.StillHuman(Header(false, Seat(1, SeatKind.Human), Seat(2, SeatKind.Ai), Seat(3, SeatKind.Ai, wasHuman: true)), [], [3]));

    /// <summary>The player keeps the seat given back, and the suggestion names the other.</summary>
    [Fact]
    public void TheSeatGivenBackIsTheOneThePlayerKeeps()
    {
        MatchFileHeader header = Header(false, Seat(1, SeatKind.Human), Seat(2, SeatKind.Ai), Seat(3, SeatKind.Ai, wasHuman: true));

        string? sentence = SoloLoadSeats.Refusal(header, [], [3]);

        Assert.NotNull(sentence);
        Assert.EndsWith("such as ai-seats=1.", sentence, StringComparison.Ordinal);
    }

    /// <summary>Two seats given back have no ai-seats= answer.</summary>
    [Fact]
    public void TwoSeatsGivenBackPointToHumanSeats()
    {
        MatchFileHeader header = Header(false, Seat(1, SeatKind.Ai), Seat(2, SeatKind.Ai, wasHuman: true), Seat(4, SeatKind.Ai, wasHuman: true));

        Assert.Equal("Seats 2 and 4 would still have players, and solo play keeps one. Give back at most one seat with human-seats=.", SoloLoadSeats.Refusal(header, [], [2, 4]));
    }

    /// <summary>A knocked-out human does not count.</summary>
    [Fact]
    public void AKnockedOutHumanDoesNotCount() =>
        Assert.Null(SoloLoadSeats.Refusal(Header(false, Seat(1, SeatKind.Human), Seat(2, SeatKind.Human, active: false)), [], []));

    /// <summary>A finished match only shows its result.</summary>
    [Fact]
    public void AFinishedMatchIsNeverRefused()
    {
        MatchFileHeader header = Header(true, Seat(1, SeatKind.Human), Seat(2, SeatKind.Human));

        Assert.Empty(SoloLoadSeats.StillHuman(header, [], []));
        Assert.Null(SoloLoadSeats.Refusal(header, [], []));
    }

    /// <summary>Four seats read with commas and an and.</summary>
    [Fact]
    public void FourSeatsReadWithCommas()
    {
        MatchFileHeader header = Header(false, Seat(1, SeatKind.Human), Seat(3, SeatKind.Human), Seat(4, SeatKind.Human), Seat(6, SeatKind.Human));

        Assert.StartsWith("Seats 1, 3, 4 and 6 would", SoloLoadSeats.Refusal(header, [], []), StringComparison.Ordinal);
        Assert.Contains("such as ai-seats=3,4,6.", SoloLoadSeats.Refusal(header, [], []), StringComparison.Ordinal);
    }

    /// <summary>The seats already named stay in the suggestion.</summary>
    [Fact]
    public void TheNamedSeatsStayInTheSuggestion() =>
        Assert.Contains("ai-seats=2,3,4.", SoloLoadSeats.Refusal(Header(false, Seat(1, SeatKind.Human), Seat(2, SeatKind.Human), Seat(3, SeatKind.Human), Seat(4, SeatKind.Human)), [2], []), StringComparison.Ordinal);
}
