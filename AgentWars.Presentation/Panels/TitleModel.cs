using System.Collections.Immutable;
using AgentWars.Presentation.Diagnostics;

namespace AgentWars.Presentation.Panels;

/// <summary>What the title screen says.</summary>
/// <remarks>
/// <para>Purpose: The tagline, the name, the buttons and the version line of the title screen. Continue, Load, Host and Join are not shown, because nothing is behind them yet.</para>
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
        new(TitleAction.WatchRecording, "Watch a recording", "Electron recordings"),
        new(TitleAction.Settings, "Settings", string.Empty),
        new(TitleAction.Quit, "Quit", string.Empty),
    ];

    /// <summary>The buttons, with the multiplayer ones where the screen offers them.</summary>
    /// <remarks>
    /// <para>Purpose: Host multiplayer and Join multiplayer sit after New game, as in the mockup, and appear only when the screen can lead somewhere.</para>
    /// <para>When to use: When the screen is made.</para>
    /// <para>Expected outcome: The same four buttons as <see cref="Entries"/> when neither is offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="host">Whether Host multiplayer is offered.</param>
    /// <param name="join">Whether Join multiplayer is offered.</param>
    public static ImmutableArray<TitleEntry> EntriesFor(bool host, bool join)
    {
        ImmutableArray<TitleEntry>.Builder entries = ImmutableArray.CreateBuilder<TitleEntry>();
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
    /// <para>Expected outcome: For example "Version 0.3.0 · Godot .NET", or "Development build · Godot .NET".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="informationalVersion">The assembly's informational version, or null.</param>
    public static string Footer(string? informationalVersion)
    {
        string? version = BuildVersion.Of(informationalVersion);
        return (version is null ? DevelopmentBuild : "Version " + version) + " · Godot .NET";
    }
}
