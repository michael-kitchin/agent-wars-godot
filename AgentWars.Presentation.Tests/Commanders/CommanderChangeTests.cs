using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Tests.Commanders;

/// <summary>Checks which parts of a commander a change of the popover asks the host to replace.</summary>
/// <remarks>
/// <para>Purpose: A change during a match must send the host only what changed, and a doctrine or nickname must never cancel planning.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The model, effort, provider and key replace the model, and the doctrine and nickname only describe the seat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderChangeTests
{
    /// <summary>The choice that the tests start from.</summary>
    private static readonly CommanderChoice Start = new("test/alpha", "high", ProviderSort.Throughput, DoctrineChoice.Balanced, "Nina") { HasKey = true };

    /// <summary>A choice equal to the old one asks for nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The popover can report a choice that it already had.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: IsNone is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingChangedIsNone()
    {
        Assert.True(CommanderChange.Between(Start, Start with { }).IsNone);
    }

    /// <summary>Start is on as soon as the host holds a setup that can plan.</summary>
    /// <remarks>
    /// <para>Purpose: A change after a seat posted its orders counts from the next turn, and Start must not wait for the card.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: CanStart follows the host, and the footer then says Commanders off while planning is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StartFollowsTheHostsCountOfModels()
    {
        CommandersModel model = CommandersModel.Empty.Seated([(new SeatId(2), "Side 2", true)], false, 1);
        Assert.False(model.CanStart);
        CommandersModel wanted = model.WithModelWanted(true);
        Assert.True(wanted.CanStart);
        Assert.Equal("Commanders off", wanted.FooterLabel(0, 1));
        Assert.Same(wanted, wanted.WithModelWanted(true));
    }

    /// <summary>A change of model, effort, provider or key is a setup change.</summary>
    /// <remarks>
    /// <para>Purpose: Each of them cancels the seat plan in the host.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Setup is true and the other two are false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AModelEffortProviderOrKeyReplacesTheModel()
    {
        foreach (CommanderChoice next in new[] { Start with { ModelId = "test/beta" }, Start with { Effort = null }, Start with { Sort = ProviderSort.Price }, Start with { HasKey = false } })
        {
            CommanderChange change = CommanderChange.Between(Start, next);
            Assert.True(change.Setup);
            Assert.False(change.Doctrine);
            Assert.False(change.Nickname);
        }
    }

    /// <summary>A doctrine or nickname does not replace the model.</summary>
    /// <remarks>
    /// <para>Purpose: The reference does not cancel planning for a nickname.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Setup is false, and the changed part is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADoctrineOrANicknameOnlyDescribes()
    {
        CommanderChange doctrine = CommanderChange.Between(Start, Start with { Doctrine = DoctrineChoice.Cautious });
        Assert.False(doctrine.Setup);
        Assert.True(doctrine.Doctrine);
        CommanderChange nickname = CommanderChange.Between(Start, Start with { Nickname = "Ivo" });
        Assert.False(nickname.Setup);
        Assert.True(nickname.Nickname);
        Assert.False(nickname.IsNone);
    }

    /// <summary>The words of a card button wait for the card.</summary>
    /// <remarks>
    /// <para>Purpose: The client knows the choices before the first view.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The card made by the view carries the words, and a later one replaces them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AButtonSummaryIsKeptUntilTheCardExists()
    {
        CommandersModel model = CommandersModel.Empty.WithSummary(new SeatId(2), "Alpha One · Balanced");
        CommandersModel seated = model.Seated([(new SeatId(2), "Side 2", true)], false, 1);
        Assert.Equal("Alpha One · Balanced", seated.Cards[0].Summary);
        Assert.Equal("Beta · Cautious", seated.WithSummary(new SeatId(2), "Beta · Cautious").Cards[0].Summary);
        Assert.Equal(CommanderTexts.NoModelButton, CommandersModel.Empty.Seated([(new SeatId(3), "Side 3", true)], false, 1).Cards[0].Summary);
    }
}
