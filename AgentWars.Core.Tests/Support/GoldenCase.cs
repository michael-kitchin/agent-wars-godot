using System.Text.Json;

namespace AgentWars.Core.Tests.Support;

/// <summary>One recorded call of an h3-js function.</summary>
/// <remarks>
/// <para>Purpose: Holds the arguments and the answer that the reference gave, so a test can compare the port with it.</para>
/// <para>When to use: Read from <see cref="H3GoldenFile.Read"/>.</para>
/// <para>Expected outcome: Either <c>Result</c> or <c>ErrorCode</c> is set, never both.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Args">The arguments in call order, as a JSON array.</param>
/// <param name="Result">The answer, or null when the call threw.</param>
/// <param name="ErrorCode">The h3-js error code when the call threw, otherwise null.</param>
public sealed record GoldenCase(JsonElement Args, JsonElement? Result, int? ErrorCode)
{
    /// <summary>The answer of a call that did not throw.</summary>
    /// <remarks>
    /// <para>Purpose: Spares each test a null check.</para>
    /// <para>When to use: For a case with no <see cref="ErrorCode"/>.</para>
    /// <para>Expected outcome: The recorded answer.</para>
    /// </remarks>
    /// <exception cref="InvalidDataException">The case has no answer, because the call threw.</exception>
    public JsonElement Answer => Result ?? throw new InvalidDataException("The recorded call has no answer.");

    /// <summary>Reads one argument as text.</summary>
    /// <remarks>
    /// <para>Purpose: Most arguments are cells, which are text.</para>
    /// <para>When to use: When the argument at the index is a string.</para>
    /// <para>Expected outcome: The string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The zero-based argument number.</param>
    public string Text(int index) => Args[index].GetString() ?? string.Empty;

    /// <summary>Reads one argument as a whole number.</summary>
    /// <remarks>
    /// <para>Purpose: Resolutions and distances are whole numbers.</para>
    /// <para>When to use: When the argument at the index is an integer.</para>
    /// <para>Expected outcome: The number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The zero-based argument number.</param>
    public int Number(int index) => Args[index].GetInt32();

    /// <summary>Reads the answer as a list of cell texts.</summary>
    /// <remarks>
    /// <para>Purpose: Many functions answer with an array of cells.</para>
    /// <para>When to use: When the answer is an array of strings.</para>
    /// <para>Expected outcome: The strings in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string[] ResultTexts() => [.. Answer.EnumerateArray().Select(item => item.GetString() ?? string.Empty)];
}
