using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests the knocked-out dialog, the result heading and the auto-advance rule.</summary>
/// <remarks>
/// <para>Purpose: The wording and the choice of dialog follow the reference and the UX document.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class EndDialogsTests
{
    /// <summary>The places that the ordinal test writes.</summary>
    private static readonly int[] Places = [1, 2, 3, 4, 11, 12, 13, 21, 22];

    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public EndDialogsTests(MapFixture maps) => _maps = maps;

    /// <summary>Builds a view in which seat 1 is knocked out, by seat 2 or by nobody.</summary>
    /// <remarks>
    /// <para>Purpose: A real opening view with a changed seat list and result.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="by">The credited seat, or null.</param>
    /// <param name="result">The match result, or null.</param>
    private static MatchView KnockedOutView(GameMap map, SeatId? by, MatchResult? result)
    {
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai), 1);
        SeatKnockout knockout = new(7, by, [SeatOutReason.NoCityHexes, SeatOutReason.HomeControl]);
        return view with { Result = result, Seats = [.. view.Seats.Select(seat => seat.Id.Number == 1 ? seat with { Knockout = knockout, Place = 2 } : seat)] };
    }

    /// <summary>A credited knockout names the side and the place.</summary>
    /// <remarks>
    /// <para>Purpose: "{Name} knocked you out on turn N." and "You placed 2nd of 2.".</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The reference's sentences.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACreditedKnockoutNamesTheSide()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = KnockedOutView(map, new SeatId(2), null);

        KnockedOutText text = EndDialogs.KnockedOut(map, view, new SeatId(1));

        Assert.Equal("You're out", text.Title);
        Assert.EndsWith(" knocked you out on turn 7.", text.Lead, StringComparison.Ordinal);
        Assert.Equal("You placed 2nd of 2.", text.PlaceLine);
        Assert.Equal(EndDialog.KnockedOut, EndDialogs.Which(view, new SeatId(1)));
    }

    /// <summary>The map behind the knocked-out dialog shows every side, unless another human still plays.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that is out has lost its knowledge of the map, so its own view would be blank. The host refuses observers while a human seat plays.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: True only for the knocked-out seat of a match that goes on among AI seats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKnockedOutSeatWatchesEverySideWhenNoHumanIsLeft()
    {
        GameMap map = _maps.Map("western_europe");
        SeatId seat = new(1);
        MatchView view = KnockedOutView(map, new SeatId(2), null);
        MatchView withAnotherHuman = view with { Seats = [.. view.Seats.Select(summary => summary.Id == seat ? summary : summary with { Kind = SeatKind.Human })] };

        Assert.True(KnockedOutChoices.Of(view, seat).WatchesEverySide);
        Assert.False(KnockedOutChoices.Of(view, null).WatchesEverySide);
        Assert.False(KnockedOutChoices.Of(view, new SeatId(2)).WatchesEverySide);
        Assert.False(KnockedOutChoices.Of(withAnotherHuman, seat).WatchesEverySide);
        Assert.False(KnockedOutChoices.Of(view with { Result = new MatchResult(GameEndReason.LastSideStanding, new SeatId(2)) }, seat).WatchesEverySide);
    }

    /// <summary>An uncredited knockout says why, in the reference's order.</summary>
    /// <remarks>
    /// <para>Purpose: Home control comes before no city hexes.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Both sentences, with the regional 90 percent share.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUncreditedKnockoutSaysWhy()
    {
        GameMap map = _maps.Map("western_europe");

        KnockedOutText text = EndDialogs.KnockedOut(map, KnockedOutView(map, null, null), new SeatId(1));

        Assert.Equal("Other sides and Neutral hold 90% of your home's cities. You hold no city hexes.", text.Lead);
    }

    /// <summary>A match that ends in the same turn shows only its own dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Match over wins over knocked out, and an observer sees only match over.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The winner is named, or no side won.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFinishedMatchShowsOnlyMatchOver()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView won = KnockedOutView(map, new SeatId(2), new MatchResult(GameEndReason.LastSideStanding, new SeatId(2)));
        MatchView draw = KnockedOutView(map, null, new MatchResult(GameEndReason.TurnLimit, null));

        Assert.Equal(EndDialog.MatchOver, EndDialogs.Which(won, new SeatId(1)));
        Assert.Equal(EndDialog.None, EndDialogs.Which(KnockedOutView(map, null, null), null));
        Assert.EndsWith(" wins.", EndDialogs.MatchOver(map, won).Heading, StringComparison.Ordinal);
        Assert.StartsWith("You placed ", EndDialogs.MatchOver(map, won, new SeatId(1)).Heading, StringComparison.Ordinal);
        Assert.Equal(new SeatId(2), EndDialogs.MatchOver(map, won).Winner);
        Assert.Null(EndDialogs.MatchOver(map, won, new SeatId(1)).Winner);
        Assert.Equal(new MatchOverText("No side won.", null), EndDialogs.MatchOver(map, draw));
    }

    /// <summary>Ordinals follow English.</summary>
    /// <remarks>
    /// <para>Purpose: 11, 12 and 13 take "th".</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: The listed suffixes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OrdinalsFollowEnglish() =>
        Assert.Equal(["1st", "2nd", "3rd", "4th", "11th", "12th", "13th", "21st", "22nd"], Places.Select(Ordinals.Of));

    /// <summary>The next turn starts by itself once for each turn.</summary>
    /// <remarks>
    /// <para>Purpose: Ticked, enabled and not yet asked for.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: True once, and false when unticked, disabled or already asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNextTurnStartsOncePerTurn()
    {
        var enabled = new ReadyState(ReadyMode.NextTurn, "Next turn", null, true, ReadyPress.NextTurn);
        var waiting = new ReadyState(ReadyMode.NextTurn, "Next turn", null, false, ReadyPress.None);

        Assert.True(AutoAdvance.ShouldPress(enabled, true, 3, 2));
        Assert.False(AutoAdvance.ShouldPress(enabled, true, 3, 3));
        Assert.False(AutoAdvance.ShouldPress(enabled, false, 3, 2));
        Assert.False(AutoAdvance.ShouldPress(waiting, true, 3, 2));
    }

    /// <summary>An observer's View as list marks the side being watched and disables a seat that is out.</summary>
    /// <remarks>
    /// <para>Purpose: The dropdown shows the current side and cannot pick a knocked-out seat.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Exactly one current choice, and seat 1 disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheViewAsListMarksTheCurrentSide()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = KnockedOutView(map, new SeatId(2), null);
        SeatReadiness[] seats = [.. view.Seats.Select(seat => new SeatReadiness(seat.Id, seat.Kind, false, seat.Knockout is not null))];

        TopBarModel model = TopBarModel.Create(map, view, seats, null, null, new SeatId(2));

        Assert.Equal("Turn 1 \u00b7 Observing", model.Turn);
        Assert.Equal(new SeatId(2), Assert.Single(model.ViewAs, choice => choice.IsCurrent).Seat);
        Assert.False(model.ViewAs.First(choice => choice.Seat == new SeatId(1)).IsEnabled);
        Assert.Empty(TopBarModel.Create(map, view, seats, new SeatId(2), null).ViewAs);
    }
}
