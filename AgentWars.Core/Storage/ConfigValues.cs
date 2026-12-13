using System.Globalization;

namespace AgentWars.Core.Storage;

/// <summary>Reads the keys of the <c>game_config</c> table.</summary>
/// <remarks>
/// <para>Purpose: Gives each config group the same required and optional reads, with errors that name the key.</para>
/// <para>When to use: By the config groups and by tables that read their own key.</para>
/// <para>Expected outcome: Invariant-culture numbers and <c>1</c> or <c>0</c> flags.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for a missing or unreadable key.</para>
/// </remarks>
internal static class ConfigValues
{
    /// <summary>Reads a key that must exist.</summary>
    /// <remarks><para>Purpose: Names the key when a file lacks it.</para><para>When to use: For required keys.</para><para>Expected outcome: The text.</para><para>Exceptions: <see cref="MatchStorageException"/> when missing.</para></remarks>
    /// <param name="values">Every key.</param>
    /// <param name="key">The key.</param>
    public static string Require(IReadOnlyDictionary<string, string> values, string key)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.TryGetValue(key, out string? value) ? value : throw new MatchStorageException($"The match file has no '{key}' setting.");
    }

    /// <summary>Reads a whole number that must exist.</summary>
    /// <remarks><para>Purpose: Parses with the invariant culture.</para><para>When to use: For required numbers.</para><para>Expected outcome: The number.</para><para>Exceptions: <see cref="MatchStorageException"/> when missing or not a number.</para></remarks>
    /// <param name="values">Every key.</param>
    /// <param name="key">The key.</param>
    public static int RequireInt(IReadOnlyDictionary<string, string> values, string key) => ParseInt(Require(values, key), key);

    /// <summary>Reads a whole number that may be missing.</summary>
    /// <remarks><para>Purpose: Reads an optional number.</para><para>When to use: For optional numbers.</para><para>Expected outcome: The number, or null.</para><para>Exceptions: <see cref="MatchStorageException"/> when present but not a number.</para></remarks>
    /// <param name="values">Every key.</param>
    /// <param name="key">The key.</param>
    public static int? OptionalInt(IReadOnlyDictionary<string, string> values, string key)
    {
        ArgumentNullException.ThrowIfNull(values);
        return values.TryGetValue(key, out string? value) ? ParseInt(value, key) : null;
    }

    /// <summary>Reads a flag that must exist.</summary>
    /// <remarks><para>Purpose: Reads <c>1</c> or <c>0</c>.</para><para>When to use: For required flags.</para><para>Expected outcome: The flag.</para><para>Exceptions: <see cref="MatchStorageException"/> for any other text.</para></remarks>
    /// <param name="values">Every key.</param>
    /// <param name="key">The key.</param>
    public static bool RequireFlag(IReadOnlyDictionary<string, string> values, string key) => Require(values, key) switch
    {
        "1" => true,
        "0" => false,
        var other => throw new MatchStorageException($"The match file has '{other}' for '{key}', which is not 1 or 0."),
    };

    /// <summary>Writes a number as text.</summary>
    /// <remarks><para>Purpose: Writes with the invariant culture.</para><para>When to use: When a group writes a number.</para><para>Expected outcome: Digits.</para><para>Exceptions: None.</para></remarks>
    /// <param name="value">The number.</param>
    public static string Text(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Writes a flag as text.</summary>
    /// <remarks><para>Purpose: Writes <c>1</c> or <c>0</c>.</para><para>When to use: When a group writes a flag.</para><para>Expected outcome: <c>1</c> or <c>0</c>.</para><para>Exceptions: None.</para></remarks>
    /// <param name="value">The flag.</param>
    public static string Text(bool value) => value ? "1" : "0";

    /// <summary>Parses a whole number.</summary>
    /// <remarks><para>Purpose: Names the key in the error.</para><para>When to use: By the reads above.</para><para>Expected outcome: The number.</para><para>Exceptions: <see cref="MatchStorageException"/>.</para></remarks>
    /// <param name="text">The text.</param>
    /// <param name="key">The key, for the message.</param>
    private static int ParseInt(string text, string key) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
            ? number
            : throw new MatchStorageException($"The match file has '{text}' for '{key}', which is not a number.");
}
