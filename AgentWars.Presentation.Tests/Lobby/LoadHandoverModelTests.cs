using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the rows and answers of the dialog that opens a saved match in the host's lobby.</summary>
/// <remarks>
/// <para>Purpose: The rules of who sits where must hold without a window.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LoadHandoverModelTests
{
    /// <summary>Makes a header of two humans, an AI seat and a knocked-out human.</summary>
    private static MatchFileHeader Header() => new("global", 7, false,
    [
        Seat(1, SeatKind.Human, "Corsair", true),
        Seat(2, SeatKind.Human, "Quinn", true),
        Seat(3, SeatKind.Ai, "Ada", true),
        new(new SeatId(5), SeatKind.Ai, new SideCode(SeatKind.Ai, 5), "Was", null, true, true),
        Seat(4, SeatKind.Human, "Gone", false),
    ]);

    /// <summary>Makes one seat of a header.</summary>
    private static MatchFileSeat Seat(int number, SeatKind kind, string name, bool active) =>
        new(new SeatId(number), kind, new SideCode(kind, number), name, null, active, kind == SeatKind.Human);

    /// <summary>Knocked-out seats get no row, and the first human is Me.</summary>
    [Fact]
    public void TheRowsSkipKnockedOutSeatsAndTheFirstHumanIsMe()
    {
        ImmutableArray<LoadDialogRow> rows = LoadHandoverModel.Rows(Header());

        Assert.Equal([1, 2, 3, 5], rows.Select(row => row.Seat));
        Assert.Equal([LoadSeatChoice.Me, LoadSeatChoice.OpenHuman, LoadSeatChoice.Ai, LoadSeatChoice.Ai], rows.Select(row => row.Default));
        Assert.Equal([LoadSeatChoice.Ai], rows[2].Choices);
        Assert.Equal(3, rows[3].Choices.Length);
        Assert.Contains("Corsair", rows[0].Label, StringComparison.Ordinal);
    }

    /// <summary>The defaults change nothing in the file.</summary>
    [Fact]
    public void TheDefaultsHandOverNothingAndSeatTheHostAtTheFirstHuman()
    {
        LoadHandover result = LoadHandoverModel.Resolve(Header(), LoadHandoverModel.Defaults(LoadHandoverModel.Rows(Header())));

        Assert.Empty(result.ToAi);
        Assert.Empty(result.ToHuman);
        Assert.Equal(1, result.HostSeat);
    }

    /// <summary>A human seat played as AI goes to the AI, and an AI seat taken by Me goes to a human.</summary>
    [Fact]
    public void TheAnswersBecomeTheLoadersLists()
    {
        ImmutableArray<LoadDialogRow> rows = LoadHandoverModel.Rows(Header());
        ImmutableArray<LoadSeatChoice> choices = [LoadSeatChoice.Ai, LoadSeatChoice.OpenHuman, LoadSeatChoice.Ai, LoadSeatChoice.Me];

        LoadHandover result = LoadHandoverModel.Resolve(Header(), choices);

        Assert.Equal([1], result.ToAi);
        Assert.Equal([5], result.ToHuman);
        Assert.Equal(5, result.HostSeat);
        Assert.Equal(4, rows.Length);
    }

    /// <summary>Only one row can be Me.</summary>
    [Fact]
    public void ChoosingMeTakesItFromTheOtherRow()
    {
        ImmutableArray<LoadDialogRow> rows = LoadHandoverModel.Rows(Header());
        ImmutableArray<LoadSeatChoice> next = LoadHandoverModel.With(rows, LoadHandoverModel.Defaults(rows), 3, LoadSeatChoice.Me);

        Assert.Equal([LoadSeatChoice.OpenHuman, LoadSeatChoice.OpenHuman, LoadSeatChoice.Ai, LoadSeatChoice.Me], next);
    }

    /// <summary>The subtitle names the turn and the map and nothing of the file.</summary>
    [Fact]
    public void TheSubtitleNamesTheTurnAndTheMap()
    {
        Assert.Equal("Turn 7 · Global", LoadHandoverModel.Subtitle(Header(), "Global"));
    }

    /// <summary>Only a file with several active human seats needs a solo choice.</summary>
    [Fact]
    public void OnlySeveralActiveHumanSeatsNeedASoloChoice()
    {
        Assert.True(LoadHandoverModel.NeedsSoloChoice(Header()));
        Assert.False(LoadHandoverModel.NeedsSoloChoice(new MatchFileHeader("global", 1, false, [Seat(1, SeatKind.Human, "Solo", true), Seat(2, SeatKind.Ai, "Ada", true)])));
        Assert.False(LoadHandoverModel.NeedsSoloChoice(new MatchFileHeader("global", 1, false, [Seat(1, SeatKind.Human, "Gone", false), Seat(2, SeatKind.Human, "Quinn", true)])));
    }

    /// <summary>The solo rows offer Me and Play as AI only, and one Me is needed.</summary>
    [Fact]
    public void SoloRowsOfferMeOrTheAiAndNeedExactlyOneMe()
    {
        ImmutableArray<LoadDialogRow> rows = LoadHandoverModel.SoloRows(Header());

        Assert.Equal([1, 2, 5], rows.Select(row => row.Seat));
        Assert.All(rows, row => Assert.DoesNotContain(LoadSeatChoice.OpenHuman, row.Choices));
        Assert.Equal([LoadSeatChoice.Me, LoadSeatChoice.Ai, LoadSeatChoice.Ai], rows.Select(row => row.Default));
        Assert.True(LoadHandoverModel.SoloConfirmable(LoadHandoverModel.Defaults(rows)));
        Assert.False(LoadHandoverModel.SoloConfirmable([LoadSeatChoice.Ai, LoadSeatChoice.Ai, LoadSeatChoice.Ai]));
        Assert.False(LoadHandoverModel.SoloConfirmable([LoadSeatChoice.Me, LoadSeatChoice.Me, LoadSeatChoice.Ai]));
    }

    /// <summary>The solo choices hand the other humans to the AI and may give a seat back.</summary>
    [Fact]
    public void SoloResolveHandsTheOtherHumansToTheAiAndMayGiveASeatBack()
    {
        LoadHandover keep = LoadHandoverModel.SoloResolve(Header(), [LoadSeatChoice.Me, LoadSeatChoice.Ai, LoadSeatChoice.Ai]);
        Assert.Equal([2], keep.ToAi);
        Assert.Empty(keep.ToHuman);
        Assert.Equal(1, keep.HostSeat);

        LoadHandover back = LoadHandoverModel.SoloResolve(Header(), [LoadSeatChoice.Ai, LoadSeatChoice.Ai, LoadSeatChoice.Me]);
        Assert.Equal([1, 2], back.ToAi);
        Assert.Equal([5], back.ToHuman);
        Assert.Equal(5, back.HostSeat);
    }
}
