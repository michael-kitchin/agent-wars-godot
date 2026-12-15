using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Commanders;

/// <summary>Checks how the new-game screen keeps the commanders of its rows.</summary>
/// <remarks>
/// <para>Purpose: The rows hold a commander each, and adding, removing, copying and rebuilding rows move them as the reference does.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The start question, the key memory rule, and the commander of each row through every row change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LobbyCommandersTests
{
    /// <summary>A model of the global map with three sides, a human and two AI.</summary>
    /// <remarks>
    /// <para>Purpose: The usual start of the new-game screen.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Three rows, none with a model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rememberedKey">Whether a key is remembered.</param>
    private static LobbyModel Three(bool rememberedKey = false)
    {
        ImmutableArray<MapSummary> maps = [new("global", "Global", 6, [.. Enumerable.Range(1, 8).Select(number => new HomeSummary($"g{number}", $"Home {number}"))])];
        LobbyModel model = LobbyModel.Create(maps).WithLastGame(LastGameCommanders.Empty, rememberedKey).AddSide();
        return model;
    }

    /// <summary>Gives a row a commander with a model and a key.</summary>
    /// <remarks>
    /// <para>Purpose: Most tests need an AI row that can be led.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The model with the row set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="row">The row.</param>
    private static LobbyModel Led(LobbyModel model, int row) =>
        model.WithCommander(row, CommanderChoice.None with { ModelId = "a/b", Effort = "high", Doctrine = DoctrineChoice.Cautious, Sort = ProviderSort.Price, HasKey = true, Nickname = "Own" });

    /// <summary>Each row starts with the model picked last and no key.</summary>
    /// <remarks>
    /// <para>Purpose: The reference starts every row from the app-wide model.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The last model on every row, and no key unless one is remembered, then only on the first AI row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RowsStartWithTheStartingCommander()
    {
        LobbyModel plain = Three().WithLastGame(new LastGameCommanders([], "x/y"), false);
        Assert.All(plain.Commanders, choice => Assert.Equal("x/y", choice.ModelId));
        Assert.All(plain.Commanders, choice => Assert.False(choice.HasKey));
        LobbyModel kept = Three().WithLastGame(LastGameCommanders.Empty, true);
        Assert.Equal([false, true, false], kept.Commanders.Select(choice => choice.HasKey));
    }

    /// <summary>Add another opponent copies the last AI row and leaves its nickname to the home.</summary>
    /// <remarks>
    /// <para>Purpose: The reference copies key, model, reasoning, provider and doctrine.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The new row holds the same choice and an empty nickname.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAddedSideCopiesTheAiRowAboveWithoutItsNickname()
    {
        LobbyModel model = Led(Three(), 2).AddSide();
        Assert.Equal(4, model.Commanders.Length);
        Assert.Equal(model.CommanderAt(2) with { Nickname = string.Empty }, model.CommanderAt(3));
        Assert.True(model.CommanderAt(3).HasKey);
        Assert.Equal("Own", model.CommanderAt(2).Nickname);
    }

    /// <summary>A side added when only the human row stands starts from the starting commander.</summary>
    /// <remarks>
    /// <para>Purpose: With no AI row above, the starting commander is what there is.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The row equals the starting commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFirstAiRowIsAddedFromTheStartingCommander()
    {
        LobbyModel model = Three().WithLastGame(new LastGameCommanders([], "x/y"), false);
        LobbyModel grown = model.AddSide();
        Assert.Equal(model.Starting, grown.CommanderAt(3));
    }

    /// <summary>Remove drops the last row and its commander.</summary>
    /// <remarks>
    /// <para>Purpose: The rows and the commanders stay one to one.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One fewer entry, the others unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RemovingASideDropsTheLastCommander()
    {
        LobbyModel model = Led(Three().AddSide(), 3);
        LobbyModel shrunk = model.RemoveSide();
        Assert.Equal(3, shrunk.Commanders.Length);
        Assert.Equal(model.Commanders.Take(3), shrunk.Commanders);
        Assert.Equal(2, Three().RemoveSide().Commanders.Length);
        Assert.Equal(2, Three().RemoveSide().RemoveSide().Commanders.Length);
    }

    /// <summary>A new map or the Observe box gives every row the starting commander again.</summary>
    /// <remarks>
    /// <para>Purpose: The reference rebuilds the rows and fills only the first AI row key again.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The rows are fresh and the generation is higher.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewMapOrObserveBuildsTheRowsAgain()
    {
        LobbyModel model = Led(Three(true), 1);
        LobbyModel observed = model.WithObserveOnly(true);
        Assert.True(observed.Generation > model.Generation);
        Assert.Equal(observed.Starting with { HasKey = true }, observed.CommanderAt(0));
        Assert.Equal(observed.Starting, observed.CommanderAt(1));
        Assert.True(model.ChooseMap("global").Generation > model.Generation);
        Assert.All(observed.Commanders.Skip(1), choice => Assert.Null(choice.ModelId));
    }

    /// <summary>A new home gives the row its short home name back.</summary>
    /// <remarks>
    /// <para>Purpose: The reference resets the nickname when a row home changes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The nickname is empty, the rest stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChangedHomeResetsTheNickname()
    {
        LobbyModel model = Led(Three(), 1);
        string other = model.FreeHomes(1).First().Id;
        LobbyModel moved = model.SetHome(1, other);
        Assert.Equal(string.Empty, moved.CommanderAt(1).Nickname);
        Assert.Equal("a/b", moved.CommanderAt(1).ModelId);
    }

    /// <summary>Copy from Last Game takes the remembered commander and the remembered key.</summary>
    /// <remarks>
    /// <para>Purpose: The first AI row has no AI row above it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The row holds the last game first AI row, keeps its own nickname, and has a key when one is remembered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFirstAiRowCopiesTheLastGame()
    {
        var remembered = new RememberedCommander(CommanderChoice.None with { ModelId = "m/n", Doctrine = DoctrineChoice.Aggressive, Nickname = "Old" }, true);
        LobbyModel model = Three().WithLastGame(new LastGameCommanders([remembered], "m/n"), true).WithCommander(1, CommanderChoice.None with { Nickname = "Mine" });
        LobbyModel copied = model.CopyCommander(1);
        Assert.Equal("m/n", copied.CommanderAt(1).ModelId);
        Assert.Equal(DoctrineChoice.Aggressive, copied.CommanderAt(1).Doctrine);
        Assert.Equal("Mine", copied.CommanderAt(1).Nickname);
        Assert.True(copied.CommanderAt(1).HasKey);
        Assert.False(model.WithLastGame(new LastGameCommanders([remembered], "m/n"), false).CopyCommander(1).CommanderAt(1).HasKey);
    }

    /// <summary>Copy from Opponent 1 takes the settings and the key flag of the AI row above.</summary>
    /// <remarks>
    /// <para>Purpose: Each later row copies the AI row just above.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The row equals the one above except for its nickname.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaterAiRowCopiesTheRowAbove()
    {
        LobbyModel model = Led(Three(), 1).WithCommander(2, CommanderChoice.None with { Nickname = "Second" });
        LobbyModel copied = model.CopyCommander(2);
        Assert.Equal(model.CommanderAt(1) with { Nickname = "Second" }, copied.CommanderAt(2));
        Assert.Equal(model, model.CopyCommander(0));
        Assert.Equal(model, model.CopyCommander(9));
    }

    /// <summary>AI seats get the doctrine and the cleaned nickname, and the key never goes there.</summary>
    /// <remarks>
    /// <para>Purpose: Doctrine and nickname travel in the seat request.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The AI seat has the doctrine, a nickname that repeats the short home name is none, and the human seat has the player name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSeatRequestsCarryDoctrineAndNickname()
    {
        LobbyModel model = Led(Three(), 1);
        ImmutableArray<SeatRequest> seats = model.ToSeatRequests();
        Assert.Equal(DoctrineChoice.Cautious, seats[1].Doctrine);
        Assert.Equal("Own", seats[1].Nickname);
        Assert.Null(seats[2].Nickname);
        Assert.Equal(DoctrineChoice.Balanced, seats[2].Doctrine);
        LobbyModel named = model.WithCommander(1, model.CommanderAt(1) with { Nickname = model.Rows[1].HomeId is null ? "x" : ShortSideName.Of(model.HomeNameOf(model.Rows[1])) });
        Assert.Null(named.ToSeatRequests()[1].Nickname);
    }

    /// <summary>Start asks nothing when every AI side has a model and a key.</summary>
    /// <remarks>
    /// <para>Purpose: The question is only for sides the built-in commander would play.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No question.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoQuestionWhenEveryAiSideCanPlan()
    {
        LobbyModel model = Led(Led(Three(), 1), 2);
        Assert.Null(StartQuestion.For(model));
        Assert.Null(StartQuestion.For(LobbyModel.Create([])));
    }

    /// <summary>The question names how many AI sides have no model or no key.</summary>
    /// <remarks>
    /// <para>Purpose: It reads as the plan words it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One of two, and two of two, with the heading of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheQuestionCountsTheSidesWithoutAModelOrAKey()
    {
        LobbyModel one = Led(Three(), 1);
        StartQuestion? some = StartQuestion.For(one);
        Assert.Equal("No models set", some!.Heading);
        Assert.Equal("1 of 2 AI sides have no model or key. The built-in commander plays it. Start anyway?", some.Copy);
        Assert.Equal("2 of 2 AI sides have no model or key. The built-in commander plays them. Start anyway?", StartQuestion.For(Three())!.Copy);
        LobbyModel keyOnly = Three().WithCommander(1, CommanderChoice.None with { HasKey = true }).WithCommander(2, CommanderChoice.None with { ModelId = "a/b" });
        Assert.StartsWith("2 of 2", StartQuestion.For(keyOnly)!.Copy, StringComparison.Ordinal);
    }

    /// <summary>With one AI side the sentence does not count.</summary>
    /// <remarks>
    /// <para>Purpose: One of one would read badly.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The AI side has no model or key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASingleAiSideHasItsOwnSentence()
    {
        LobbyModel two = LobbyModel.Create([new MapSummary("global", "Global", 6, [new HomeSummary("a", "A"), new HomeSummary("b", "B")])]);
        Assert.Equal("The AI side has no model or key. The built-in commander plays it. Start anyway?", StartQuestion.For(two)!.Copy);
    }

    /// <summary>The remembered key follows the first AI row at a start.</summary>
    /// <remarks>
    /// <para>Purpose: Typing or clearing a key and leaving without a start changes nothing on disk.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Save with a key, Forget without, Keep with no AI row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheKeyIsWrittenOrForgottenAtAStart()
    {
        Assert.Equal(KeyMemoryAction.Save, KeyMemoryRule.AfterStart(true, true));
        Assert.Equal(KeyMemoryAction.Forget, KeyMemoryRule.AfterStart(true, false));
        Assert.Equal(KeyMemoryAction.Keep, KeyMemoryRule.AfterStart(false, false));
        Assert.Equal(KeyMemoryAction.Keep, KeyMemoryRule.AfterStart(false, true));
    }

    /// <summary>The commanders of a started match become the last game.</summary>
    /// <remarks>
    /// <para>Purpose: The next game copies them.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One row for each AI row, the first model, and the key flag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLastGameIsTakenFromTheStartedMatch()
    {
        LobbyModel model = Led(Three(), 1);
        LastGameCommanders last = LastGameCommanders.From(model);
        Assert.Equal(2, last.Rows.Length);
        Assert.Equal("a/b", last.LastModelId);
        Assert.True(last.Rows[0].UsedRememberedKey);
        Assert.False(last.Rows[1].UsedRememberedKey);
        Assert.Equal("x/y", LastGameCommanders.From(Three().WithLastGame(new LastGameCommanders([], "x/y"), false)).LastModelId);
        Assert.DoesNotContain("HasKey", last.ToText(), StringComparison.Ordinal);
    }
}
