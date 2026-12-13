using System.Text.Json;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Tests the parsing, filtering and sorting of the model list.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's row mapping, list building and batch ID tests.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OpenRouterModelListTests
{
    /// <summary>Parses JSON text into an element.</summary>
    /// <remarks>
    /// <para>Purpose: The mapper takes a parsed row.</para>
    /// <para>When to use: For every row of a test.</para>
    /// <para>Expected outcome: The root element of the JSON.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();

    /// <summary>A row with full metadata is mapped and trimmed.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the full metadata case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every field as the reference gives it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FullMetadataIsMapped()
    {
        OpenRouterModel? model = OpenRouterModelList.MapRow(Parse("""
            {"id":"openai/gpt-4","name":"GPT-4","description":"  A capable model.  ",
             "pricing":{"prompt":"0.00003","completion":"0.00006"},
             "reasoning":{"default_effort":" medium ","default_enabled":true,"mandatory":false,"supported_efforts":[" high ","low",""]},
             "supported_parameters":["tools"," response_format ",7],
             "top_provider":{"max_completion_tokens":32768.9,"context_length":128000},
             "architecture":{"tokenizer":"ignored"}}
            """));
        Assert.NotNull(model);
        Assert.Equal("openai/gpt-4", model.Id);
        Assert.Equal("GPT-4", model.Name);
        Assert.Equal("A capable model.", model.Description);
        Assert.Equal("0.00003", model.PromptPrice);
        Assert.Equal("0.00006", model.CompletionPrice);
        Assert.Equal("medium", model.Reasoning!.DefaultEffort);
        Assert.True(model.Reasoning.DefaultEnabled);
        Assert.False(model.Reasoning.Mandatory);
        Assert.Equal(["high", "low"], model.Reasoning.SupportedEfforts);
        Assert.False(model.Reasoning.OffersEveryEffort);
        Assert.Equal(["tools", "response_format"], model.SupportedParameters);
        Assert.Equal(32768, model.MaxCompletionTokens);
    }

    /// <summary>A null efforts list means every effort, and a missing one means none.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the null efforts case and keeps the two apart.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The flag is set only for a null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NullEffortsAreKeptApartFromMissingOnes()
    {
        OpenRouterModel? every = OpenRouterModelList.MapRow(Parse("""{"id":"r","reasoning":{"mandatory":true,"supported_efforts":null}}"""));
        Assert.True(every!.Reasoning!.OffersEveryEffort);
        Assert.True(every.Reasoning.Mandatory);
        OpenRouterModel? missing = OpenRouterModelList.MapRow(Parse("""{"id":"r","reasoning":{"mandatory":true}}"""));
        Assert.False(missing!.Reasoning!.OffersEveryEffort);
        Assert.Empty(missing.Reasoning.SupportedEfforts);
        Assert.Null(OpenRouterModelList.MapRow(Parse("""{"id":"r","reasoning":{}}"""))!.Reasoning);
    }

    /// <summary>Prices are kept as text, and bad ones are dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the missing reasoning, numeric price and garbage price cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Text prices, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PricesAreCoercedToText()
    {
        OpenRouterModel? partial = OpenRouterModelList.MapRow(Parse("""{"id":"x","pricing":{"prompt":"0.1"}}"""));
        Assert.Equal("0.1", partial!.PromptPrice);
        Assert.Null(partial.CompletionPrice);
        Assert.Null(partial.Reasoning);

        OpenRouterModel? numeric = OpenRouterModelList.MapRow(Parse("""{"id":"n","pricing":{"prompt":0.000003,"completion":0.000015}}"""));
        Assert.Equal("0.000003", numeric!.PromptPrice);
        Assert.Equal("0.000015", numeric.CompletionPrice);

        OpenRouterModel? exponent = OpenRouterModelList.MapRow(Parse("""{"id":"e","pricing":{"prompt":3e-6}}"""));
        Assert.Equal("0.000003", exponent!.PromptPrice);

        OpenRouterModel? junk = OpenRouterModelList.MapRow(Parse("""{"id":"g","pricing":{"prompt":"nope","completion":{}}}"""));
        Assert.Null(junk!.PromptPrice);
        Assert.Null(junk.CompletionPrice);
        Assert.Null(OpenRouterModelList.MapRow(Parse("""{"id":"g2","pricing":"bad"}"""))!.PromptPrice);
        Assert.Null(OpenRouterModelList.MapRow(Parse("""{"id":"g3","pricing":[1,2]}"""))!.PromptPrice);
    }

    /// <summary>A row without a usable ID is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the missing ID case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null for each bad row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"id":""}""")]
    [InlineData("""{"id":1}""")]
    [InlineData("[1]")]
    public void RowsWithoutAnIdAreDropped(string json) => Assert.Null(OpenRouterModelList.MapRow(Parse(json)));

    /// <summary>Batch models and junk are dropped, and the rest is sorted by name.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the list building case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The three kept IDs in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BatchModelsAndJunkAreDroppedAndTheRestIsSorted()
    {
        JsonElement rows = Parse("""
            [{"id":"zeta/model:batch","name":"AAA Batch"},{"id":"zeta/other:BATCH","name":"AAA Other"},
             {"id":"keep/free:free","name":"Free Keep"},{"id":"keep/beta","name":"Beta Keep"},
             {"id":"alpha/plain"},{"id":""},null,{"name":"no id"}]
            """);
        Assert.Equal(["alpha/plain", "keep/beta", "keep/free:free"], OpenRouterModelList.Build(rows.EnumerateArray()).Select(m => m.Id));
        Assert.Empty(OpenRouterModelList.Build([]));
        Assert.Empty(OpenRouterModelList.Build(Parse("""[{"id":"a/one:batch"},{"id":"b/two:BATCH"}]""").EnumerateArray()));
    }

    /// <summary>The batch suffix is matched ignoring case, and only at the end.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the batch ID tests.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: True only for a trailing batch suffix.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [InlineData("anthropic/claude-sonnet-4.5:batch", true)]
    [InlineData("openai/gpt-4o:BATCH", true)]
    [InlineData("openai/gpt-4o:Batch", true)]
    [InlineData("anthropic/claude-sonnet-4.5", false)]
    [InlineData("anthropic/claude-sonnet-4.5:free", false)]
    [InlineData("provider/batch-foo", false)]
    [InlineData("provider/foo:batch-extra", false)]
    [InlineData("", false)]
    public void TheBatchSuffixIsMatchedAtTheEnd(string id, bool expected) => Assert.Equal(expected, OpenRouterModelList.IsBatchModelId(id));
}
