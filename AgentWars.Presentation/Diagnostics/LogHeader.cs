using AgentWars.Core.Logging;

namespace AgentWars.Presentation.Diagnostics;

/// <summary>Writes the first line of a run's log.</summary>
/// <remarks>
/// <para>Purpose: A log that a player sends names the version, the system, the engine and the graphics on its first line.</para>
/// <para>When to use: Once at the start of the client, through the logger.</para>
/// <para>Expected outcome: One line with the date and the offset from UTC, so the time of day on each later line is unambiguous.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class LogHeader
{
    /// <summary>What the line says when there is no graphics adapter, as in a headless run.</summary>
    private const string NoDisplay = "no display";

    /// <summary>Writes the header line.</summary>
    /// <remarks>
    /// <para>Purpose: Formats the facts with the invariant culture.</para>
    /// <para>When to use: Once at start.</para>
    /// <para>Expected outcome: For example <c>Agent Wars 0.1.0-preview.1 started 2026-12-16 14:03:07 +01:00 on Windows 10.0.19045, Godot 4.7.2-stable (official), renderer forward_plus (vulkan), GPU Example Card</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">What to say.</param>
    /// <returns>The line.</returns>
    public static string Line(LogHeaderFacts facts)
    {
        string adapter = string.IsNullOrWhiteSpace(facts.Adapter) ? NoDisplay : facts.Adapter;
        return LogHeaders.Line(facts.Version, facts.StartedAt, [facts.System, $"Godot {facts.Godot}", $"renderer {facts.Renderer}", $"GPU {adapter}"]);
    }
}
