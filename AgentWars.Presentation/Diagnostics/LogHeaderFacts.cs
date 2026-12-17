namespace AgentWars.Presentation.Diagnostics;

/// <summary>What the first line of a run's log says.</summary>
/// <remarks>
/// <para>Purpose: Holds the facts that a bug report needs and nothing personal: no user name, computer name, path, language or key.</para>
/// <para>When to use: The client gathers it once at start and passes it to <see cref="LogHeader.Line"/>.</para>
/// <para>Expected outcome: Plain texts that hold no line break.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Version">The build's version, or null for a development build.</param>
/// <param name="System">The operating system's name and version.</param>
/// <param name="Godot">The engine's version text.</param>
/// <param name="Renderer">The rendering method and its driver.</param>
/// <param name="Adapter">The name of the graphics adapter, empty when there is no display.</param>
/// <param name="StartedAt">The local time of the start, with its offset from UTC.</param>
public sealed record LogHeaderFacts(string? Version, string System, string Godot, string Renderer, string Adapter, DateTimeOffset StartedAt);
