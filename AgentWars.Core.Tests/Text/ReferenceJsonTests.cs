using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Text;

namespace AgentWars.Core.Tests.Text;

/// <summary>Tests the JSON text against what <c>JSON.stringify</c> gives, and the markdown tables.</summary>
/// <remarks>
/// <para>Purpose: Tool answers are compared with the reference as text, so one escaped character or one extra <c>.0</c> would fail every comparison.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReferenceJsonTests
{
    /// <summary>An object keeps its fields' order, leaves out undefined fields, keeps null and writes whole numbers without a decimal.</summary>
    /// <remarks>
    /// <para>Purpose: The four rules that the plain <c>System.Text.Json</c> writer does not follow.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The text Node gives for the same object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ObjectsFollowJavaScript()
    {
        object?[] value = [new List<KeyValuePair<string, object?>> { new("b", 5.0), new("a", ReferenceJson.Undefined), new("c", null), new("d", 0.1 + 0.2), new("e", double.NaN) }, ReferenceJson.Undefined, -0.0];

        Assert.Equal("[{\"b\":5,\"c\":null,\"d\":0.30000000000000004,\"e\":null},null,0]", ReferenceJson.Write(value));
    }

    /// <summary>Only the quote, the backslash and control characters are escaped.</summary>
    /// <remarks>
    /// <para>Purpose: Node writes <c>é</c>, <c>'</c>, <c>&lt;</c>, <c>/</c> and U+2028 as they are, and a lone surrogate in lower case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StringsAreEscapedLikeJavaScript()
    {
        string text = "q\"b\\n\n\t\u0001<'/\u00E9\u2028 \uD83D\uDE00 \uD800";

        Assert.Equal("\"q\\\"b\\\\n\\n\\t\\u0001<'/\u00E9\u2028 \uD83D\uDE00 \\ud800\"", ReferenceJson.Write(text));
    }

    /// <summary>Indented output follows <c>JSON.stringify(value, null, 2)</c>, and an empty object and array stay on one line.</summary>
    /// <remarks>
    /// <para>Purpose: The layout with an indent.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void IndentationFollowsJavaScript()
    {
        JsonNode node = JsonNode.Parse("{\"a\":[1,2.50,{}],\"b\":{\"c\":[]},\"d\":\"x\"}") ?? throw new InvalidOperationException();

        Assert.Equal("{\n  \"a\": [\n    1,\n    2.5,\n    {}\n  ],\n  \"b\": {\n    \"c\": []\n  },\n  \"d\": \"x\"\n}", ReferenceJson.Write(node, 2));
        Assert.Equal("{\"a\":[1,2.5,{}],\"b\":{\"c\":[]},\"d\":\"x\"}", ReferenceJson.Write(node));
        Assert.Equal("[1,2.5]", ReferenceJson.Write(JsonDocument.Parse("[1,2.50]").RootElement));
    }

    /// <summary>A table has a header, a divider and rows, an empty row stands in for no rows, and cells are made safe.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>buildPromptTableLines</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The listed lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TablesFollowThePromptHelper()
    {
        IReadOnlyList<string> lines = MarkdownTables.Lines(["A", "B"], [["x|y", null], ["", 2.0]]);
        IReadOnlyList<string> empty = MarkdownTables.Lines(["A", "B"], [], ["\u2014", "None."]);

        Assert.Equal(["| A | B |", "| --- | --- |", "| x\\|y | \u2014 |", "| \u2014 | 2 |"], lines);
        Assert.Equal(["| A | B |", "| --- | --- |", "| \u2014 | None. |"], empty);
        Assert.Equal(["| A | B |", "| --- | --- |"], MarkdownTables.Lines(["A", "B"], []));
        Assert.Equal("a b", MarkdownTables.Cell("a\r\nb"));
        Assert.Equal("# T\n\n", MarkdownTables.Heading1("T"));
        Assert.Equal("\n\n## T\n\n", MarkdownTables.Heading2("T"));
    }
}
