using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Tests.Commanders;

/// <summary>Checks the model list and the reasoning list of the commander popover.</summary>
/// <remarks>
/// <para>Purpose: The lists must read as the reference draws them.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The order, the labels with their price and reasoning parts, and the reasoning list with its default.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ModelChoicesTests
{
    /// <summary>Makes a model with the given reasoning.</summary>
    /// <remarks>
    /// <para>Purpose: Most tests need a model with a few levels.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A model priced at 3 dollars per million tokens.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reasoning">The reasoning, or null.</param>
    private static OpenRouterModel Model(ModelReasoning? reasoning) => new()
    {
        Id = "maker/model-y",
        Name = "Maker: Model Y",
        PromptPrice = "0.000001",
        CompletionPrice = "0.000002",
        Reasoning = reasoning,
    };

    /// <summary>The list opens with the empty choice and keeps the order given.</summary>
    /// <remarks>
    /// <para>Purpose: The reference puts "— Select model —" first.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The empty item, then each model, and an unlisted chosen ID last.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheListStartsWithSelectModelAndKeepsTheOrder()
    {
        OpenRouterModel a = Model(null) with { Id = "a/a", Name = "A" };
        OpenRouterModel b = Model(null) with { Id = "b/b", Name = "B" };
        ImmutableArray<ModelChoice> list = ModelChoices.List([a, b], "c/gone");
        Assert.Equal(["", "a/a", "b/b", "c/gone"], list.Select(item => item.Id));
        Assert.Equal("\u2014 Select model \u2014", list[0].Label);
        Assert.Equal("c/gone", list[3].Label);
        Assert.Equal(3, ModelChoices.List([a, b], "a/a").Length);
        Assert.Equal(3, ModelChoices.List([a, b], null).Length);
    }

    /// <summary>A label shows the price per million tokens and the levels.</summary>
    /// <remarks>
    /// <para>Purpose: The player picks a model by its name and its cost.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Low, Med with a star for the default, High.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALabelHasThePriceAndTheReasoningLevels()
    {
        var reasoning = new ModelReasoning { DefaultEffort = "medium", SupportedEfforts = ["high", "low", "medium"] };
        Assert.Equal("Maker: Model Y [$3.00/M, reasoning: Low/Med*/High]", ModelChoices.Label(Model(reasoning)));
    }

    /// <summary>A model with no price and no reasoning has no suffix.</summary>
    /// <remarks>
    /// <para>Purpose: The suffix is only there when there is something to say.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The name, or the ID without a name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALabelWithNothingToSayIsTheNameOrTheId()
    {
        OpenRouterModel bare = new() { Id = "x/y", Name = "X" };
        Assert.Equal("X", ModelChoices.Label(bare));
        Assert.Equal("x/y", ModelChoices.Label(new OpenRouterModel { Id = "x/y" }));
        Assert.Equal("X [$0.00/M]", ModelChoices.Label(bare with { PromptPrice = "0", CompletionPrice = "0" }));
        Assert.Equal("X [$1.00/M]", ModelChoices.Label(bare with { PromptPrice = "0.000001" }));
    }

    /// <summary>A model that reasons but lists no levels says "default" or its level.</summary>
    /// <remarks>
    /// <para>Purpose: The suffix still tells that the model reasons.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: reasoning: default, or reasoning: and the level.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AModelThatReasonsWithoutLevelsSaysSo()
    {
        OpenRouterModel bare = new() { Id = "x/y", Name = "X" };
        Assert.Equal("X [reasoning: default]", ModelChoices.Label(bare with { Reasoning = new ModelReasoning { DefaultEnabled = true } }));
        Assert.Equal("X [reasoning: high]", ModelChoices.Label(bare with { Reasoning = new ModelReasoning { Mandatory = true, DefaultEffort = "high" } }));
        Assert.Equal("X", ModelChoices.Label(bare with { Reasoning = new ModelReasoning { DefaultEnabled = false } }));
    }

    /// <summary>The reasoning list marks the model default and selects it.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows "Medium (default)".</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Three items, the default marked, selected, and the list enabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheReasoningListMarksTheDefault()
    {
        var reasoning = new ModelReasoning { DefaultEffort = "medium", SupportedEfforts = ["low", "medium", "high"] };
        EffortChoices choices = ModelChoices.Efforts(Model(reasoning), null);
        Assert.Equal(["Low", "Medium (default)", "High"], choices.Items.Select(item => item.Label));
        Assert.Equal("medium", choices.Selected);
        Assert.True(choices.Enabled);
        Assert.Equal("high", ModelChoices.Efforts(Model(reasoning), "high").Selected);
        Assert.Equal("medium", ModelChoices.Efforts(Model(reasoning), "ultra").Selected);
    }

    /// <summary>Model default comes first when the model has no default level.</summary>
    /// <remarks>
    /// <para>Purpose: The empty choice stands for what the model does on its own.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Model default, then the levels, selected when nothing was chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AModelWithoutADefaultLevelStartsWithModelDefault()
    {
        var reasoning = new ModelReasoning { SupportedEfforts = ["low", "high"] };
        EffortChoices choices = ModelChoices.Efforts(Model(reasoning), null);
        Assert.Equal(["Model default", "Low", "High"], choices.Items.Select(item => item.Label));
        Assert.Equal(string.Empty, choices.Selected);
        Assert.True(choices.Enabled);
    }

    /// <summary>The list cannot be used for a model with one level or none.</summary>
    /// <remarks>
    /// <para>Purpose: There is nothing to choose.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Disabled, with Model default for no levels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheReasoningListIsDisabledWithFewerThanTwoLevels()
    {
        EffortChoices none = ModelChoices.Efforts(Model(null), "high");
        Assert.False(none.Enabled);
        Assert.Equal(["Model default"], none.Items.Select(item => item.Label));
        Assert.Equal(string.Empty, none.Selected);
        Assert.False(ModelChoices.Efforts(Model(new ModelReasoning { SupportedEfforts = ["low"] }), null).Enabled);
        Assert.False(ModelChoices.Efforts(null, null).Enabled);
    }

    /// <summary>A model that must reason has no None level.</summary>
    /// <remarks>
    /// <para>Purpose: The core removes it, and the list must follow.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: None is missing from the items.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMandatoryModelDoesNotOfferNone()
    {
        var reasoning = new ModelReasoning { Mandatory = true, SupportedEfforts = ["none", "low", "high"] };
        Assert.Equal(["Model default", "Low", "High"], ModelChoices.Efforts(Model(reasoning), null).Items.Select(item => item.Label));
    }
}
