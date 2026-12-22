using System.Globalization;

namespace AgentWars.Core.Logging;

/// <summary>Writes the first line of a log.</summary>
/// <remarks>
/// <para>Purpose: A log that a player sends says first which version ran, when it started and on what. The client and the host program say it in one form, each with the facts it has.</para>
/// <para>When to use: Once, when a program starts.</para>
/// <para>Expected outcome: One line with no line break.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LogHeaders
{
    /// <summary>What the line says for a build that has no version.</summary>
    private const string DevelopmentBuild = "development build";

    /// <summary>Writes the header line.</summary>
    /// <remarks>
    /// <para>Purpose: Gives one form to the header of every program.</para>
    /// <para>When to use: At the start of a program, after its facts are known.</para>
    /// <para>Expected outcome: <c>Agent Wars {version} started {yyyy-MM-dd HH:mm:ss zzz} on {facts}</c>, with the facts joined by a comma and a space.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> without facts.</para>
    /// </remarks>
    /// <param name="version">The version without its commit suffix, or null for a development build.</param>
    /// <param name="startedAt">When the program started.</param>
    /// <param name="facts">What the program runs on, such as the system and the runtime.</param>
    public static string Line(string? version, DateTimeOffset startedAt, IReadOnlyList<string> facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        string started = startedAt.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture);
        return string.Create(CultureInfo.InvariantCulture, $"Agent Wars {version ?? DevelopmentBuild} started {started} on {string.Join(", ", facts)}");
    }
}
