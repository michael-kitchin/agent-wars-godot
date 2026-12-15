using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Tests.Commanders;

/// <summary>Checks the rules for copying a commander.</summary>
/// <remarks>
/// <para>Purpose: The copy button, the row names and the nickname rule follow the reference.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The button texts for each kind of row, the row above, and the nickname that stays.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderCopyTests
{
    /// <summary>A human row and three AI rows.</summary>
    /// <remarks>
    /// <para>Purpose: The usual shape of a game with three opponents.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Human first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<SeatKind> Rows = [SeatKind.Human, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai];

    /// <summary>The first AI row offers the last game.</summary>
    /// <remarks>
    /// <para>Purpose: There is no AI row above it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The label names the row, and the button is disabled while there is no last game.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFirstAiRowCopiesFromTheLastGame()
    {
        CopyButton? button = CommanderCopy.ButtonFor(Rows, false, 1, true);
        Assert.Equal(new CopyButton("Copy from Last Game (Opponent 1)", false, CopySource.PreviousGame), button);
        Assert.Equal(new CopyButton("No previous game", true, CopySource.PreviousGame), CommanderCopy.ButtonFor(Rows, false, 1, false));
    }

    /// <summary>A later AI row copies from the AI row above.</summary>
    /// <remarks>
    /// <para>Purpose: The reference names the row it copies from.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Copy from Opponent 1, and Copy from Opponent 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaterRowCopiesFromTheAiRowAbove()
    {
        Assert.Equal(new CopyButton("Copy from Opponent 1", false, CopySource.PreviousOpponent), CommanderCopy.ButtonFor(Rows, false, 2, false));
        Assert.Equal(new CopyButton("Copy from Opponent 2", false, CopySource.PreviousOpponent), CommanderCopy.ButtonFor(Rows, false, 3, true));
        Assert.Equal(1, CommanderCopy.PreviousAiRow(Rows, 2));
        Assert.Null(CommanderCopy.PreviousAiRow(Rows, 1));
    }

    /// <summary>A human row has no copy button.</summary>
    /// <remarks>
    /// <para>Purpose: Only AI commanders have settings.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null for the human row and for an index that is not a row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanRowAndABadIndexHaveNoButton()
    {
        Assert.Null(CommanderCopy.ButtonFor(Rows, false, 0, true));
        Assert.Null(CommanderCopy.ButtonFor(Rows, false, -1, true));
        Assert.Null(CommanderCopy.ButtonFor(Rows, false, 4, true));
        Assert.Null(CommanderCopy.PreviousAiRow(Rows, 0));
        Assert.Null(CommanderCopy.PreviousAiRow(Rows, 9));
    }

    /// <summary>While observing the rows are Side 1, Side 2 and so on.</summary>
    /// <remarks>
    /// <para>Purpose: Every row is an AI side and there is no "You".</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The labels in the button follow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ObservingNamesTheRowsSideOne()
    {
        ImmutableArray<SeatKind> all = [SeatKind.Ai, SeatKind.Ai, SeatKind.Ai];
        Assert.Equal("Copy from Last Game (Side 1)", CommanderCopy.ButtonFor(all, true, 0, true)!.Label);
        Assert.Equal("Copy from Side 1", CommanderCopy.ButtonFor(all, true, 1, true)!.Label);
        Assert.Equal("You", CommanderCopy.RowLabel(Rows, false, 0));
        Assert.Equal("Opponent 3", CommanderCopy.RowLabel(Rows, false, 3));
        Assert.Equal(string.Empty, CommanderCopy.RowLabel(Rows, false, 7));
    }

    /// <summary>A copied commander keeps the nickname of the row it goes to.</summary>
    /// <remarks>
    /// <para>Purpose: Each side keeps its own name.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The model and doctrine come over, the nickname stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACopyKeepsTheNicknameOfItsRow()
    {
        var copied = new CommanderChoice("a/b", "high", ProviderSort.Price, DoctrineChoice.Cautious, "Other");
        var current = new CommanderChoice(null, null, ProviderSort.Throughput, DoctrineChoice.Balanced, "Mine");
        Assert.Equal(copied with { Nickname = "Mine" }, CommanderCopy.KeepingNickname(copied, current));
        Assert.Equal(copied with { Nickname = string.Empty }, CommanderCopy.KeepingNickname(copied, null));
    }

    /// <summary>A new side copies the last AI row without its nickname.</summary>
    /// <remarks>
    /// <para>Purpose: The reference does this when Add another opponent is pressed.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The last row, or the starting commander when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANewSideStartsAsTheLastAiRow()
    {
        var last = new CommanderChoice("a/b", "high", ProviderSort.Price, DoctrineChoice.Cautious, "Other");
        Assert.Equal(last with { Nickname = string.Empty }, CommanderCopy.ForNewSide(last, CommanderChoice.None));
        var starting = CommanderChoice.None with { ModelId = "x/y", Nickname = "Start" };
        Assert.Equal(starting with { Nickname = string.Empty }, CommanderCopy.ForNewSide(null, starting));
        Assert.False(CommanderChoice.None.HasModel);
        Assert.True(last.HasModel);
    }
}
