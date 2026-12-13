using System.Diagnostics.CodeAnalysis;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>One seat's secret OpenRouter key, held in memory only.</summary>
/// <remarks>
/// <para>Purpose: Keeps a key from reaching a log, an error text, a JSON document or a database by accident, because every way to print it shows <c>[API key]</c>.</para>
/// <para>When to use: Wrap the text a player entered once, and pass the wrapper around. It is a class and not a record, because a record prints its members.</para>
/// <para>Expected outcome: Two keys with the same text are equal. The text is readable only inside this assembly.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ApiKey : IEquatable<ApiKey>
{
    /// <summary>The text that replaces a key wherever text could reach a person.</summary>
    /// <remarks>
    /// <para>Purpose: One agreed placeholder for logs, errors and tests.</para>
    /// <para>When to use: By <see cref="ToString"/> and <see cref="Redact"/>.</para>
    /// <para>Expected outcome: A constant.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Placeholder = "[API key]";

    /// <summary>Wraps the key text.</summary>
    /// <remarks>
    /// <para>Purpose: Rejects a key that could not be sent as a header value.</para>
    /// <para>When to use: Once, when a player enters a key.</para>
    /// <para>Expected outcome: The trimmed text is kept.</para>
    /// </remarks>
    /// <exception cref="ArgumentException">The text is blank or holds a character outside printable ASCII. The message never quotes the text.</exception>
    /// <param name="text">The key as typed. Surrounding white space is removed.</param>
    public ApiKey(string text)
    {
        string trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("The API key is blank.", nameof(text));
        }

        foreach (char c in trimmed)
        {
            if (c is < ' ' or > '~')
            {
                throw new ArgumentException("The API key holds a character outside printable ASCII.", nameof(text));
            }
        }

        Value = trimmed;
    }

    /// <summary>The key text, for building the authorization header only.</summary>
    /// <remarks>
    /// <para>Purpose: The one place the text leaves the wrapper, and only inside this assembly.</para>
    /// <para>When to use: Only when building a request header, or when redacting.</para>
    /// <para>Expected outcome: The trimmed key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    internal string Value { get; }

    /// <summary>Replaces every copy of the key in a text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets error texts and logged messages be cleaned, in case a server repeats the key.</para>
    /// <para>When to use: On any text that came from outside before it is shown, logged or returned.</para>
    /// <para>Expected outcome: The text with each match of the key replaced by <see cref="Placeholder"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to clean.</param>
    public string Redact(string text)
    {
        GameLog.Trace("Redacting a text of {0} characters", text.Length);
        return text.Replace(Value, Placeholder, StringComparison.Ordinal);
    }

    /// <summary>Gives the placeholder and never the key.</summary>
    /// <remarks>
    /// <para>Purpose: Makes interpolation and logging safe.</para>
    /// <para>When to use: Implicitly, when the key is printed.</para>
    /// <para>Expected outcome: <c>[API key]</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override string ToString() => Placeholder;

    /// <summary>Compares two keys by their text, ordinally.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client keep one set of limits for each key.</para>
    /// <para>When to use: As the dictionary key comparison.</para>
    /// <para>Expected outcome: True when both hold the same text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The other key, or null.</param>
    public bool Equals([NotNullWhen(true)] ApiKey? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);

    /// <summary>Compares with any object.</summary>
    /// <remarks>
    /// <para>Purpose: Completes the equality contract.</para>
    /// <para>When to use: Implicitly.</para>
    /// <para>Expected outcome: True only for an equal key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="obj">The other object.</param>
    public override bool Equals(object? obj) => Equals(obj as ApiKey);

    /// <summary>Hashes the text without exposing it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a key index a dictionary. The hash is randomized for each process, so it says nothing about the text.</para>
    /// <para>When to use: Implicitly.</para>
    /// <para>Expected outcome: A number that is equal for equal keys.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override int GetHashCode() => string.GetHashCode(Value, StringComparison.Ordinal);
}
