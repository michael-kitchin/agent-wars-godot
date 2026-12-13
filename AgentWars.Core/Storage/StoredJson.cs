using System.Text.Json;
using AgentWars.Core.Logging;
using AgentWars.Core.Views;

namespace AgentWars.Core.Storage;

/// <summary>The JSON options and helpers for text columns that hold JSON.</summary>
/// <remarks>
/// <para>Purpose: One set of options writes IDs and enums as their stored text, with camel-case names that the file format freezes.</para>
/// <para>When to use: By every table or config group that stores JSON.</para>
/// <para>Expected outcome: Compact JSON that reads back to an equal value.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for JSON that cannot be read.</para>
/// </remarks>
internal static class StoredJson
{
    /// <summary>Gets the options. Changing them changes the file format, so raise the format version with it.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the converters.</para>
    /// <para>When to use: Through <see cref="Write{T}"/> and <see cref="Read{T}"/>.</para>
    /// <para>Expected outcome: The same options each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static JsonSerializerOptions Options { get; } = Build();

    /// <summary>Writes a value as JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the text of a column.</para>
    /// <para>When to use: When a table stores JSON.</para>
    /// <para>Expected outcome: Compact JSON.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The enum has no stored text.</exception>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);

    /// <summary>Reads a value from JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds a value from a column.</para>
    /// <para>When to use: When a table reads JSON.</para>
    /// <para>Expected outcome: The value.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The JSON cannot be read, or is null.</exception>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="json">The JSON text.</param>
    public static T Read<T>(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, Options) ?? throw new MatchStorageException("The match file holds an empty JSON value.");
        }
        catch (JsonException exception)
        {
            GameLog.Error(exception, "Stored JSON could not be read");
            throw new MatchStorageException($"The match file holds JSON that cannot be read: {exception.Message}", exception);
        }
    }

    /// <summary>Builds the options.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the ID converters of the views and the stored enum converter.</para>
    /// <para>When to use: Once.</para>
    /// <para>Expected outcome: Options with camel-case names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonSerializerOptions Build()
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = false };
        ViewJson.AddTextConverters(options);
        options.Converters.Add(new StoredEnumConverter());
        return options;
    }
}
