using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Logging;

namespace AgentWars.Core.CommanderTools;

/// <summary>Reads the arguments of a tool call the way the reference's loose JavaScript reads them.</summary>
/// <remarks>
/// <para>Purpose: A model may send any value for any argument, and a tool must never throw for it.</para>
/// <para>When to use: Called by every commander tool.</para>
/// <para>Expected outcome: Static readers that give null or false for a value of the wrong kind.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ToolArguments
{
    /// <summary>Finds an argument by name.</summary>
    /// <remarks>
    /// <para>Purpose: Ignores a call whose arguments are not an object, as the reference does.</para>
    /// <para>When to use: Called by the readers below.</para>
    /// <para>Expected outcome: The node, or null when the key is missing or the arguments are not an object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="key">The argument name</param>
    public static JsonNode? Find(JsonNode? arguments, string key) => arguments is JsonObject fields && fields.TryGetPropertyValue(key, out JsonNode? value) ? value : null;

    /// <summary>Tells whether the arguments hold a key, even with a null value.</summary>
    /// <remarks>
    /// <para>Purpose: The reference tells a missing argument from a null one with a check for undefined.</para>
    /// <para>When to use: Called by tools that branch on the presence of a key.</para>
    /// <para>Expected outcome: True when the key is there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="key">The argument name</param>
    public static bool Has(JsonNode? arguments, string key) => arguments is JsonObject fields && fields.ContainsKey(key);

    /// <summary>Reads an argument that must be a string.</summary>
    /// <remarks>
    /// <para>Purpose: The reference tests the type of a value before it uses it.</para>
    /// <para>When to use: Called by the tools.</para>
    /// <para>Expected outcome: The text, or null for any other kind of value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="key">The argument name</param>
    public static string? Text(JsonNode? arguments, string key) => Find(arguments, key) is JsonValue value && value.TryGetValue(out string? text) ? text : null;

    /// <summary>Tells whether an argument is the boolean true.</summary>
    /// <remarks>
    /// <para>Purpose: The reference compares with true, so a string or a number does not count.</para>
    /// <para>When to use: Called by the tools.</para>
    /// <para>Expected outcome: True only for the boolean true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="key">The argument name</param>
    public static bool IsTrue(JsonNode? arguments, string key) => Find(arguments, key) is JsonValue value && value.GetValueKind() == JsonValueKind.True;

    /// <summary>Converts an argument as JavaScript's Number function does.</summary>
    /// <remarks>
    /// <para>Purpose: The reference converts a count with Number before it checks it.</para>
    /// <para>When to use: Called by the tools that read a count.</para>
    /// <para>Expected outcome: The number, or NaN when it has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments</param>
    /// <param name="key">The argument name</param>
    public static double Number(JsonNode? arguments, string key)
    {
        GameLog.Trace("Reading the number {0}", key);
        if (Find(arguments, key) is not JsonValue value)
        {
            return Find(arguments, key) is null && Has(arguments, key) ? 0 : double.NaN;
        }

        return value.GetValueKind() switch
        {
            JsonValueKind.Number => value.GetValue<double>(),
            JsonValueKind.True => 1,
            JsonValueKind.False => 0,
            JsonValueKind.String => FromText(value.GetValue<string>()),
            _ => double.NaN,
        };
    }

    /// <summary>Converts text as JavaScript's Number function does.</summary>
    /// <remarks>
    /// <para>Purpose: Handles the plain decimal forms a model writes.</para>
    /// <para>When to use: Called by <c>Number</c>.</para>
    /// <para>Expected outcome: Zero for blank text, the value for a decimal number, and NaN otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text</param>
    private static double FromText(string text)
    {
        string trimmed = text.Trim();
        if (trimmed.Length == 0)
        {
            return 0;
        }

        return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ? parsed : double.NaN;
    }

    /// <summary>Reads an argument that must be a whole JSON number.</summary>
    /// <remarks>
    /// <para>Purpose: The reference checks some counts with an integer test that does not convert text.</para>
    /// <para>When to use: By the hire tool.</para>
    /// <para>Expected outcome: The number, or null for text, a fraction or any other kind of value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arguments">The parsed arguments.</param>
    /// <param name="key">The argument name.</param>
    public static int? Whole(JsonNode? arguments, string key) =>
        Find(arguments, key) is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.GetValue<double>() is var number && number == Math.Floor(number) && Math.Abs(number) < int.MaxValue ? (int)number : null;

    /// <summary>Tells whether a value is a whole number in a range.</summary>
    /// <remarks>
    /// <para>Purpose: The reference checks counts with an integer test.</para>
    /// <para>When to use: Called by the production and hire tools.</para>
    /// <para>Expected outcome: True for a whole number from the minimum to the maximum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number</param>
    /// <param name="min">The least allowed</param>
    /// <param name="max">The most allowed</param>
    public static bool IsWholeIn(double value, int min, int max) => !double.IsNaN(value) && !double.IsInfinity(value) && value == Math.Floor(value) && value >= min && value <= max;

    /// <summary>The message of a tool that changes a consultation that is over.</summary>
    /// <remarks>
    /// <para>Purpose: A late call changes nothing and says so.</para>
    /// <para>When to use: By the tools that change something.</para>
    /// <para>Expected outcome: The message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ConsultationEnded = "The consultation has ended.";

    /// <summary>Builds the error answer of a tool.</summary>
    /// <remarks>
    /// <para>Purpose: Every tool answers a bad call with the same shape.</para>
    /// <para>When to use: Called by the tools.</para>
    /// <para>Expected outcome: An object with the status error and the message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="message">The message</param>
    public static JsonObject Error(string message) => new() { ["status"] = "error", ["error"] = message };
}
