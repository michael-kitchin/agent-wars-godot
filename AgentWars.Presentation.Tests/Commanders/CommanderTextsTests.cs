using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Tests.Commanders;

/// <summary>Checks the words of the commander popover and of a row button.</summary>
/// <remarks>
/// <para>Purpose: The labels, summaries and nickname rules follow the reference.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The summary and button texts, the doctrine and provider names, and the nickname field.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderTextsTests
{


    /// <summary>A commander with a model reads as model, effort and doctrine.</summary>
    /// <remarks>
    /// <para>Purpose: The button of a row shows it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The provider prefix and the price suffix are dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSummaryNamesTheModelTheEffortAndTheDoctrine()
    {
        Assert.Equal("Model Y \u00b7 High \u00b7 Aggressive", CommanderTexts.Summary("Maker: Model Y [$3.00/M, reasoning: Low/High]", "high", DoctrineChoice.Aggressive));
        Assert.Equal("Model Y \u00b7 Balanced", CommanderTexts.Summary("Model Y", null, DoctrineChoice.Balanced));
        Assert.Equal("Model Y \u00b7 Balanced", CommanderTexts.Summary("Model Y", "  ", DoctrineChoice.Balanced));
    }

    /// <summary>Random reads "Random, drew Cautious" once the draw is known.</summary>
    /// <remarks>
    /// <para>Purpose: The draw is revealed when the game ends.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The drawn doctrine is named, and only for Random.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARandomDoctrineSaysWhatItDrew()
    {
        Assert.Equal("Model Y \u00b7 Random, drew Cautious", CommanderTexts.Summary("Model Y", null, DoctrineChoice.Random, Doctrine.Cautious));
        Assert.Equal("Model Y \u00b7 Random", CommanderTexts.Summary("Model Y", null, DoctrineChoice.Random));
        Assert.Equal("Model Y \u00b7 Aggressive", CommanderTexts.Summary("Model Y", null, DoctrineChoice.Aggressive, Doctrine.Cautious));
    }

    /// <summary>A null doctrine choice leaves the doctrine part out.</summary>
    /// <remarks>
    /// <para>Purpose: The standings never guess a doctrine that the view does not hold.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The model and the effort only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANullDoctrineLeavesTheDoctrineOut()
    {
        Assert.Equal("Model Y \u00b7 High", CommanderTexts.Summary("Model Y", "high", null));
        Assert.Equal("Model Y", CommanderTexts.Summary("Model Y", null, null, Doctrine.Cautious));
    }

    /// <summary>A commander with no model is the built-in one.</summary>
    /// <remarks>
    /// <para>Purpose: The button says Select Model and the summary says what plays.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No model summary, and Select Model on the button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoModelReadsStandingOrdersOnly()
    {
        Assert.Equal("No model \u00b7 standing orders only", CommanderTexts.Summary(null, "high", DoctrineChoice.Cautious));
        Assert.Equal("No model \u00b7 standing orders only", CommanderTexts.Summary("No model", null, DoctrineChoice.Balanced));
        Assert.Equal("No model \u00b7 standing orders only", CommanderTexts.Summary("   ", null, DoctrineChoice.Balanced));
        Assert.Equal("Select Model", CommanderTexts.ButtonText(null, null, DoctrineChoice.Balanced));
        Assert.Equal("Model Y \u00b7 Balanced", CommanderTexts.ButtonText("Model Y", null, DoctrineChoice.Balanced));
    }

    /// <summary>Providers and doctrines are named as the reference names them.</summary>
    /// <remarks>
    /// <para>Purpose: The wording must not drift.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Four of each, in order, with the reference descriptions.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheChoicesHaveTheReferencesNames()
    {
        Assert.Equal(["Highest Throughput", "Lowest Price", "Lowest Latency", "Priority Service (Nitro)"], CommanderTexts.ProviderSorts.Select(CommanderTexts.ProviderName));
        Assert.Equal(["Aggressive", "Balanced", "Cautious", "Random"], CommanderTexts.Doctrines.Select(CommanderTexts.DoctrineName));
        Assert.Equal("Uses speed and surprise, attacks weak points, and avoids the enemy's strengths.", CommanderTexts.DoctrineDescription(DoctrineChoice.Balanced));
        Assert.StartsWith("Draws Aggressive, Balanced, or Cautious", CommanderTexts.DoctrineDescription(DoctrineChoice.Random), StringComparison.Ordinal);
        Assert.Equal("Med", CommanderTexts.ShortEffort("medium"));
        Assert.Equal("Xhigh", CommanderTexts.ShortEffort("xhigh"));
        Assert.Equal("Custom", CommanderTexts.ShortEffort("custom"));
    }

    /// <summary>An empty or default nickname shows the default.</summary>
    /// <remarks>
    /// <para>Purpose: A side with no chosen name keeps its short home name.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The cleaned nickname, or the default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNicknameFieldFallsBackToTheDefault()
    {
        Assert.Equal("Brazil", CommanderTexts.NicknameField("", "Brazil"));
        Assert.Equal("Brazil", CommanderTexts.NicknameField("Brazil", "Brazil"));
        Assert.Equal("Halyard", CommanderTexts.NicknameField(" Halyard ", "Brazil"));
        Assert.Equal("Brazil", CommanderTexts.NicknameField("you", "Brazil"));
        Assert.Equal(16, CommanderTexts.NicknameMaxLength);
    }
}
