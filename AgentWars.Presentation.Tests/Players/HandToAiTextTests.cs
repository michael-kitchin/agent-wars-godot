using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Tests.Players;

/// <summary>Checks the words of the Give to AI question.</summary>
/// <remarks>
/// <para>Purpose: The question names the side and says that only a later load gives the seat back.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HandToAiTextTests
{
    /// <summary>Builds a row view.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each test to the home name.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: An open seat 3 with the given home name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PlayersRowView Row(string? home) => new() { Seat = 3, Name = "Open seat", Detail = "Human", Right = "Open", Badges = [], Actions = new RowActions(false, false, false, false, true), Highlight = false, HomeName = home };

    /// <summary>The question names the side by its home.</summary>
    /// <remarks>
    /// <para>Purpose: A player knows which side goes to the AI.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The heading, the sentence and the button of the plan's wording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheQuestionNamesTheHomeAndSaysOnlyALoadGivesTheSeatBack()
    {
        ConfirmText text = HandToAiText.ForRow(Row("Oceania"));

        Assert.Equal("Give Oceania to an AI commander?", text.Heading);
        Assert.Equal("A scripted commander plays the seat from this turn, and the match stops waiting for it. Only a later load can give the seat back to a person.", text.Body);
        Assert.Equal("Give to AI", text.ConfirmLabel);
    }

    /// <summary>A seat without a home is named by its number.</summary>
    /// <remarks>
    /// <para>Purpose: The question never reads "Give  to an AI commander".</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The seat's number, and "this seat" for no row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatWithoutAHomeIsNamedByItsNumber()
    {
        Assert.Equal("Give seat 3 to an AI commander?", HandToAiText.ForRow(Row(null)).Heading);
        Assert.Equal("Give seat 3 to an AI commander?", HandToAiText.ForRow(Row("  ")).Heading);
        Assert.Equal("Give this seat to an AI commander?", HandToAiText.ForRow(null).Heading);
    }
}
