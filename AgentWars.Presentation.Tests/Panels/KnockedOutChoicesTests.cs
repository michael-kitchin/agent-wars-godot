using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Tests what a knocked-out player may see and write while other humans still play.</summary>
/// <remarks>
/// <para>Purpose: The View as picker is for a player who watches every side, and the chat follows what the host says in the view. Every combination of the option, the other humans and the player's own state has a case.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class KnockedOutChoicesTests
{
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
    public KnockedOutChoicesTests(MapFixture maps) => _maps = maps;

    /// <summary>Makes a view of two humans and an AI side, with the first human out.</summary>
    /// <remarks>
    /// <para>Purpose: The match goes on, and the second human is still in unless the caller knocks it out too.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A view with the option set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="see">What a knocked-out player sees.</param>
    /// <param name="secondHumanOut">Whether the second human is out as well.</param>
    private MatchView ViewWith(KnockedOutSee see, bool secondHumanOut)
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Human, SeatKind.Ai), 1);
        SeatKnockout knockout = new(4, new SeatId(3), [SeatOutReason.HomeControl]);
        ImmutableArray<SeatSummary> seats = [.. view.Seats.Select(seat => seat.Id.Number == 1 || (secondHumanOut && seat.Id.Number == 2) ? seat with { Knockout = knockout } : seat)];
        return view with { Seats = seats, Settings = view.Settings with { Humans = view.Settings.Humans with { KnockedOutSee = see } } };
    }

    /// <summary>With another human still in, "Every side" gives the picker and "Own view" does not.</summary>
    /// <remarks>
    /// <para>Purpose: The option decides whether a knocked-out player may watch while others play.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Out and watching, with the picker, for Every side. Out with no picker for Own view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnotherHumanInMakesTheOptionDecideThePicker()
    {
        KnockedOutChoice every = KnockedOutChoices.Of(ViewWith(KnockedOutSee.EverySide, false), new SeatId(1));
        KnockedOutChoice own = KnockedOutChoices.Of(ViewWith(KnockedOutSee.OwnView, false), new SeatId(1));

        Assert.True(every.IsOut);
        Assert.True(every.OthersStillPlay);
        Assert.True(every.WatchesEverySide);
        Assert.True(every.WatchesEverySide);
        Assert.True(own.IsOut);
        Assert.True(own.OthersStillPlay);
        Assert.False(own.WatchesEverySide);
        Assert.False(own.WatchesEverySide);
    }

    /// <summary>With no human left in, the player watches every side whatever the option says.</summary>
    /// <remarks>
    /// <para>Purpose: Nobody is held up, and a blank own view would be useless, as in a match with one human.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Watching and the picker for both values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoHumanLeftWatchesEverySideWhateverTheOptionSays()
    {
        foreach (KnockedOutSee see in new[] { KnockedOutSee.OwnView, KnockedOutSee.EverySide })
        {
            KnockedOutChoice choice = KnockedOutChoices.Of(ViewWith(see, true), new SeatId(1));

            Assert.False(choice.OthersStillPlay);
            Assert.True(choice.WatchesEverySide);
            Assert.True(choice.WatchesEverySide);
        }
    }

    /// <summary>A seat that is still in, an observer and a finished match get nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The rule starts only for a player who is out of a match that goes on.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: Not out, no picker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatThatIsInAnObserverAndAFinishedMatchGetNothing()
    {
        MatchView view = ViewWith(KnockedOutSee.EverySide, false);
        MatchView finished = view with { Result = new MatchResult(GameEndReason.LastSideStanding, new SeatId(2)) };

        Assert.Equal(new KnockedOutChoice(false, false, false, false), KnockedOutChoices.Of(view, new SeatId(2)));
        Assert.Equal(new KnockedOutChoice(false, false, false, false), KnockedOutChoices.Of(view, null));
        Assert.Equal(new KnockedOutChoice(false, false, false, false), KnockedOutChoices.Of(finished, new SeatId(1)));
    }

    /// <summary>The chat follows what the host's view says about writing.</summary>
    /// <remarks>
    /// <para>Purpose: The message option for knocked-out players lives in the host, which sends the recipients; the client adds no rule of its own.</para>
    /// <para>When to use: Runs with the tests.</para>
    /// <para>Expected outcome: May write exactly when the view has public writing or a recipient.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheChatFollowsTheViewsRecipients()
    {
        MatchView view = ViewWith(KnockedOutSee.OwnView, false);
        SeatDiplomacy silent = view.Diplomacy with { CanWritePublic = false, Recipients = [] };
        SeatDiplomacy humans = silent with { Recipients = [new SeatId(2)] };

        Assert.False(KnockedOutChoices.Of(view with { Diplomacy = silent }, new SeatId(1)).MayWrite);
        Assert.True(KnockedOutChoices.Of(view with { Diplomacy = humans }, new SeatId(1)).MayWrite);
        Assert.True(KnockedOutChoices.Of(view with { Diplomacy = silent with { CanWritePublic = true } }, new SeatId(1)).MayWrite);
    }
}
