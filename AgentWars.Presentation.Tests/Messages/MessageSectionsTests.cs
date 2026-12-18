using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Tests.Messages;

/// <summary>Tests the sections of a tab and the side codes in words.</summary>
/// <remarks>
/// <para>Purpose: Checks `buildAiStrategyToastSections` and `sideCodeDisplayText.ts` of the reference.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MessageSectionsTests
{
    /// <summary>Makes a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Short names for the sides in the cases below.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The side with that number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The number.</param>
    private static SeatId Seat(int number) => new(number);

    /// <summary>Makes the names of three sides.</summary>
    /// <remarks>
    /// <para>Purpose: One human and two AI sides, which the side codes name h1, a1 and a2.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static IReadOnlyDictionary<string, string> Names() => SideCodeText.Names([(new SideCode(SeatKind.Human, 1), "Aurora"), (new SideCode(SeatKind.Ai, 1), "Borea"), (new SideCode(SeatKind.Ai, 2), "Cinder")]);

    /// <summary>A commander with a broadcast, two lines and a note.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows the broadcast and the lines under Messages, then Strategy.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Two sections, with the lines in side order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void MessagesComeFirstThenStrategy()
    {
        var spoken = new CommanderDispatch(Seat(2), 3, "Peace", "Hold", [new SpokenLine(Seat(4), "four"), new SpokenLine(Seat(3), "three")]);

        System.Collections.Immutable.ImmutableArray<MessageSection> sections = MessageSections.Of(spoken);

        Assert.Equal(["Messages", "Strategy"], sections.Select(section => section.Title));
        Assert.Equal("Peace", sections[0].Broadcast);
        Assert.Equal(["three", "four"], sections[0].Lines.Select(line => line.Text));
        Assert.Equal("Hold", sections[1].Body);
    }

    /// <summary>A commander with a broadcast and nothing else.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows the heading and the broadcast.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One section with the broadcast and no lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABroadcastAloneStillMakesTheMessagesSection()
    {
        MessageSection section = Assert.Single(MessageSections.Of(new CommanderDispatch(Seat(2), 3, "Peace", null, [])));

        Assert.Equal("Messages", section.Title);
        Assert.Empty(section.Lines);
    }

    /// <summary>A commander with a note and nothing else.</summary>
    /// <remarks>
    /// <para>Purpose: No empty Messages heading.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One section, Strategy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANoteAloneMakesOnlyStrategy()
    {
        MessageSection section = Assert.Single(MessageSections.Of(new CommanderDispatch(Seat(2), 3, null, "Hold", [])));

        Assert.Equal("Strategy", section.Title);
        Assert.Empty(MessageSections.Of(null));
    }

    /// <summary>Text with h1, a1 and a2 standing alone.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows the side's name where a commander wrote its code.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The names stand in place of the codes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideCodesBecomeNames()
    {
        string shown = SideCodeText.Replace("h1 and a1, not a2.", Names());

        Assert.Equal("Aurora and Borea, not Cinder.", shown);
    }

    /// <summary>Codes next to letters, digits, underscores and hyphens, an uppercase hex code and a unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Only a code that stands alone is a side.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The text is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACodeInsideAWordOrAnIdIsLeftAlone()
    {
        const string Text = "ha1 a1b a1_x x-a1 a11 831F9DFFFFFFFFF unit-a1-3 A1";

        Assert.Equal(Text, SideCodeText.Replace(Text, Names()));
    }

    /// <summary>a3 and h2 when only three sides play.</summary>
    /// <remarks>
    /// <para>Purpose: The reference leaves a code of a side that is not in the match.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The text is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACodeOfASideNotInTheMatchIsLeftAlone()
    {
        Assert.Equal("a3 and h2", SideCodeText.Replace("a3 and h2", Names()));
        Assert.Equal("h1", SideCodeText.Replace("h1", new Dictionary<string, string>()));
    }

    /// <summary>A side called with BBCode in its name.</summary>
    /// <remarks>
    /// <para>Purpose: A name is a nickname that a player wrote, and the window draws text, never markup.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The name is put in as it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANameWithMarkupStaysText()
    {
        var names = new Dictionary<string, string> { ["a1"] = "[b]Evil[/b]" };

        Assert.Equal("Hello [b]Evil[/b]!", SideCodeText.Replace("Hello a1!", names));
    }
}
