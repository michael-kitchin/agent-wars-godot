using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Tests the capabilities, efforts, provider routing and request profile.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's capability, reasoning effort, provider sort, provider routing and request profile tests, leaving out stored seat records, labels on screen and environment variables.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RequestChoicesTests
{
    /// <summary>Makes a model that offers every effort.</summary>
    /// <remarks>
    /// <para>Purpose: Most profile tests need such a model.</para>
    /// <para>When to use: With a size, when the test is about the size.</para>
    /// <para>Expected outcome: A listed model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static OpenRouterModel ReasoningModel(string id = "r", int? maxTokens = null, string? defaultEffort = null) => new()
    {
        Id = id,
        Reasoning = new ModelReasoning { OffersEveryEffort = true, DefaultEffort = defaultEffort },
        MaxCompletionTokens = maxTokens,
    };

    /// <summary>The no-tool-calling notice is granted once for each model, for each object.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the capabilities test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True, false, true, and a new object starts over.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheNoToolCallingNoticeIsGrantedOncePerModel()
    {
        var capabilities = new ModelCapabilities();
        Assert.True(capabilities.RecordNoToolCallingNotice("m"));
        Assert.False(capabilities.RecordNoToolCallingNotice("m"));
        Assert.True(capabilities.RecordNoToolCallingNotice("n"));
        Assert.True(new ModelCapabilities().RecordNoToolCallingNotice("m"));
    }

    /// <summary>Quirks and models are kept for each object.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that two objects do not share state.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A mark in one object is not seen in another.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CapabilitiesAreNotShared()
    {
        var first = new ModelCapabilities();
        var second = new ModelCapabilities();
        first.Mark(ModelQuirk.CacheBreakpointDropped, "m");
        first.Remember([ReasoningModel("m")]);
        Assert.True(first.Has(ModelQuirk.CacheBreakpointDropped, "m"));
        Assert.False(first.Has(ModelQuirk.StructuredOutputsRejected, "m"));
        Assert.False(second.Has(ModelQuirk.CacheBreakpointDropped, "m"));
        Assert.NotNull(first.Find("m"));
        Assert.Null(second.Find("m"));
    }

    /// <summary>An unknown model gets the baseline profile.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the baseline case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The profile equals the baseline.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownModelGetsTheBaseline() =>
        Assert.Equal(RequestProfile.Baseline, RequestProfile.Resolve(null, "high", ProviderSort.Throughput));

    /// <summary>Every effort uses the advertised output limit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the advertised limit cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The limit of each model and the effort that was chosen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryEffortUsesTheAdvertisedOutputLimit()
    {
        RequestProfile minimal = RequestProfile.Resolve(ReasoningModel(maxTokens: 4096), "minimal", ProviderSort.Throughput);
        Assert.Equal("minimal", minimal.ReasoningEffort);
        Assert.Equal(4096, minimal.PreferredMaxTokens);
        Assert.Equal(128000, RequestProfile.Resolve(ReasoningModel(maxTokens: 128000), "high", ProviderSort.Throughput).PreferredMaxTokens);
        Assert.Equal(20000, RequestProfile.Resolve(ReasoningModel(maxTokens: 20000), "max", ProviderSort.Throughput).PreferredMaxTokens);
    }

    /// <summary>A model with no limit keeps the base budget.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the unusable limit case (the parser already drops zero and negative limits).</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 8192.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AModelWithoutALimitKeepsTheBaseBudget()
    {
        Assert.Equal(8192, RequestProfile.Resolve(ReasoningModel(), "low", ProviderSort.Throughput).PreferredMaxTokens);
        Assert.Equal(3000, RequestProfile.Resolve(ReasoningModel(), "low", ProviderSort.Throughput, 3000).PreferredMaxTokens);
    }

    /// <summary>The default effort is not sent, and the budget follows the limit.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the default effort case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No requested effort, the default as the effective one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheDefaultEffortIsNotSent()
    {
        RequestProfile profile = RequestProfile.Resolve(ReasoningModel(maxTokens: 128000, defaultEffort: "xhigh"), string.Empty, ProviderSort.Throughput);
        Assert.Null(profile.ReasoningEffort);
        Assert.Equal("xhigh", profile.EffectiveReasoningEffort);
        Assert.Equal(128000, profile.PreferredMaxTokens);
    }

    /// <summary>Structured outputs need both parameters.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the structured outputs case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True only with both.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StructuredOutputsNeedBothParameters()
    {
        static bool For(params string[] parameters) =>
            RequestProfile.Resolve(new OpenRouterModel { Id = "m", SupportedParameters = [.. parameters] }, null, ProviderSort.Throughput).StructuredOutputs;
        Assert.True(For("response_format", "structured_outputs"));
        Assert.False(For("response_format"));
        Assert.False(For());
    }

    /// <summary>Tool support follows the listed parameters, and an empty list assumes support.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the tool support case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The pairs of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ToolSupportFollowsTheListedParameters()
    {
        static (bool, bool) For(params string[] parameters)
        {
            RequestProfile profile = RequestProfile.Resolve(new OpenRouterModel { Id = "m", SupportedParameters = [.. parameters] }, null, ProviderSort.Throughput);
            return (profile.ToolCalling, profile.ToolChoice);
        }

        Assert.Equal((true, true), For("tools", "tool_choice"));
        Assert.Equal((true, false), For("tools"));
        Assert.Equal((false, false), For("response_format"));
        Assert.Equal((true, true), For());
    }

    /// <summary>Two seats get different profiles.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the two seats case without stored seat records.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each profile has its own effort, size and sort.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoSeatsGetDifferentProfiles()
    {
        RequestProfile first = RequestProfile.Resolve(ReasoningModel("small", 4096), "minimal", ProviderSort.Latency);
        RequestProfile second = RequestProfile.Resolve(ReasoningModel("large", 20000), "high", ProviderSort.Nitro);
        Assert.Equal(ProviderSort.Latency, first.ProviderSort);
        Assert.Equal(ProviderSort.Nitro, second.ProviderSort);
        Assert.Equal("minimal", first.ReasoningEffort);
        Assert.Equal(4096, first.PreferredMaxTokens);
        Assert.Equal("high", second.ReasoningEffort);
        Assert.Equal(20000, second.PreferredMaxTokens);
        Assert.NotEqual(first, second);
    }

    /// <summary>The selectable efforts come from the model's list.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the selectable list cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Empty, every effort, or the list without none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SelectableEffortsComeFromTheModelsList()
    {
        Assert.Empty(ReasoningEfforts.Selectable(new OpenRouterModel { Id = "m", Reasoning = new ModelReasoning { DefaultEffort = "high" } }));
        Assert.Empty(ReasoningEfforts.Selectable(null));
        Assert.Equal(ReasoningEfforts.Known, ReasoningEfforts.Selectable(ReasoningModel()));
        var mandatory = new OpenRouterModel { Id = "m", Reasoning = new ModelReasoning { Mandatory = true, SupportedEfforts = ["high", "none"] } };
        Assert.Equal(["high"], ReasoningEfforts.Selectable(mandatory));
    }

    /// <summary>An effort that the model does not offer falls back to its default.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the invalid override and unselectable default cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The default, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEffortThatIsNotOfferedFallsBackToTheDefault()
    {
        var model = new OpenRouterModel { Id = "m", Reasoning = new ModelReasoning { DefaultEffort = "medium", SupportedEfforts = ["high", "medium", "low"] } };
        Assert.Null(ReasoningEfforts.Requested(model, "xhigh"));
        Assert.Equal("medium", ReasoningEfforts.Effective(model, "xhigh"));
        Assert.Equal("high", ReasoningEfforts.Effective(model, " high "));
        var noneDefault = new OpenRouterModel { Id = "m", Reasoning = new ModelReasoning { DefaultEffort = "none", Mandatory = true, SupportedEfforts = ["high", "none"] } };
        Assert.Null(ReasoningEfforts.Default(noneDefault));
    }

    /// <summary>A choice needs two efforts, and unknown efforts sort last.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the threshold and order cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The values of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChoiceNeedsTwoEffortsAndUnknownOnesSortLast()
    {
        Assert.False(ReasoningEfforts.IsSelectable(new OpenRouterModel { Id = "m", Reasoning = new ModelReasoning { SupportedEfforts = ["high"] } }));
        Assert.True(ReasoningEfforts.IsSelectable(new OpenRouterModel { Id = "m", Reasoning = new ModelReasoning { SupportedEfforts = ["high", "low"] } }));
        Assert.Equal(ImmutableArray.Create("none", "high", "turbo"), ReasoningEfforts.SortAscending(["turbo", "high", "none"]));
    }

    /// <summary>Provider choices are kept, and unknown text becomes throughput.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the provider sort test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The choice or throughput.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnknownProviderChoiceBecomesThroughput()
    {
        Assert.Equal(ProviderSort.Latency, ProviderRouting.Parse("latency"));
        Assert.Equal(ProviderSort.Throughput, ProviderRouting.Parse(null));
        Assert.Equal(ProviderSort.Throughput, ProviderRouting.Parse("fast"));
        Assert.Equal("nitro", ProviderRouting.NameOf(ProviderSort.Nitro));
    }

    /// <summary>A provider choice sorts by that value, and nitro is a suffix or a throughput sort.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the provider routing test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The bodies of the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ProviderRoutingFollowsTheChoice()
    {
        JsonObject Apply(JsonObject body, ProviderSort sort)
        {
            ProviderRouting.Apply(body, sort);
            return body;
        }

        JsonObject throughput = Apply(new JsonObject { ["model"] = "m", ["max_tokens"] = 10 }, ProviderSort.Throughput);
        Assert.Equal("m", (string?)throughput["model"]);
        Assert.Equal("throughput", (string?)throughput["provider"]!["sort"]);
        Assert.Equal("price", (string?)Apply(new JsonObject { ["model"] = "m" }, ProviderSort.Price)["provider"]!["sort"]);

        JsonObject nitro = Apply(new JsonObject { ["model"] = "m", ["provider"] = new JsonObject { ["sort"] = "price" } }, ProviderSort.Nitro);
        Assert.Equal("m:nitro", (string?)nitro["model"]);
        Assert.False(nitro.ContainsKey("provider"));

        JsonObject suffixed = Apply(new JsonObject { ["model"] = "m:floor" }, ProviderSort.Nitro);
        Assert.Equal("m:floor", (string?)suffixed["model"]);
        Assert.Equal("throughput", (string?)suffixed["provider"]!["sort"]);

        JsonObject missing = Apply(new JsonObject { ["max_tokens"] = 10 }, ProviderSort.Nitro);
        Assert.False(missing.ContainsKey("model"));
        Assert.Equal("throughput", (string?)missing["provider"]!["sort"]);
    }
}
