using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Presentation.Panels;

/// <summary>What the title screen says.</summary>
/// <remarks>
/// <para>Purpose: The tagline, the name, the buttons and the version line of the title screen. Continue appears only when an unfinished saved match exists, and Host and Join only where the screen offers them.</para>
/// <para>When to use: When the screen is made.</para>
/// <para>Expected outcome: Fixed words, and a version line that is honest about a build with no version.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TitleModel
{
    /// <summary>The line above the name.</summary>
    public const string Tagline = "GRAND STRATEGY WITH LLM COMMANDERS";

    /// <summary>The name of the game.</summary>
    public const string Name = "Agent Wars";

    /// <summary>What the footer says when the build has no version.</summary>
    public const string DevelopmentBuild = "Development build";

    /// <summary>The buttons, top to bottom.</summary>
    public static ImmutableArray<TitleEntry> Entries { get; } =
    [
        new(TitleAction.NewGame, "New game", "Solo, against AI commanders"),
        new(TitleAction.LoadGame, "Load game", string.Empty),
        new(TitleAction.WatchRecording, "Watch a recording", "Electron recordings"),
        new(TitleAction.Settings, "Settings", string.Empty),
        new(TitleAction.Quit, "Quit", string.Empty),
    ];

    /// <summary>The buttons, with Continue and the multiplayer ones where the screen offers them.</summary>
    /// <remarks>
    /// <para>Purpose: Continue sits above New game, and Host multiplayer and Join multiplayer after it, as in the mockup. Each appears only when the screen can lead somewhere.</para>
    /// <para>When to use: When the screen is made, and again when the newest unfinished match is known.</para>
    /// <para>Expected outcome: The same buttons as <see cref="Entries"/> when none is offered. The caption of Continue is the map, the turn and when the match was saved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="resume">The match that Continue opens, or null for no Continue button.</param>
    /// <param name="host">Whether Host multiplayer is offered.</param>
    /// <param name="join">Whether Join multiplayer is offered.</param>
    /// <param name="now">The time that the caption's "ago" counts from.</param>
    public static ImmutableArray<TitleEntry> EntriesFor(ContinueEntry? resume, bool host, bool join, DateTimeOffset now)
    {
        ImmutableArray<TitleEntry>.Builder entries = ImmutableArray.CreateBuilder<TitleEntry>();
        if (resume is not null)
        {
            string caption = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{resume.MapName} · Turn {resume.Turn} · saved {Network.RecentGameRows.Ago(now - resume.SavedAt)}");
            entries.Add(new TitleEntry(TitleAction.Continue, "Continue", caption));
        }

        entries.Add(Entries[0]);
        if (host)
        {
            entries.Add(new TitleEntry(TitleAction.HostMultiplayer, "Host multiplayer", "Let others join your game") { IsNew = true });
        }

        if (join)
        {
            entries.Add(new TitleEntry(TitleAction.JoinMultiplayer, "Join multiplayer", "A game on another computer") { IsNew = true });
        }

        entries.AddRange(Entries.Skip(1));
        return entries.ToImmutable();
    }

    /// <summary>Writes the footer.</summary>
    /// <remarks>
    /// <para>Purpose: The version is the assembly's informational version without the part after a plus sign. A build that sets none shows "Development build" and no made-up number.</para>
    /// <para>When to use: When the screen is made.</para>
    /// <para>Expected outcome: For example "Version 0.3.0 · Godot .NET · Map data credits in Settings › About", or "Development build · Godot .NET · Map data credits in Settings › About".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="informationalVersion">The assembly's informational version, or null.</param>
    public static string Footer(string? informationalVersion)
    {
        string? version = BuildVersion.Of(informationalVersion);
        return (version is null ? DevelopmentBuild : "Version " + version) + " · Godot .NET · Map data credits in Settings › About";
    }
}
