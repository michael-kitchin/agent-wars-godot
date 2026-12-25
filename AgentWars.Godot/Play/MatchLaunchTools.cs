using AgentWars.Presentation.Map;

namespace AgentWars.Godot.Play;

/// <summary>Adds the launch options' tools to a match that has just been shown.</summary>
/// <remarks>
/// <para>Purpose: The measuring options and the unattended battle picture each need something done once the match exists.</para>
/// <para>When to use: Once for each shown match, after it is in the tree.</para>
/// <para>Expected outcome: The tools that the options ask for are added, and nothing without them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class MatchLaunchTools
{
    /// <summary>Adds the tools.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: See the class.</para>
    /// <para>Expected outcome: An AI-only battle picture advances turns by itself, <c>measure=</c> measures frame times and <c>buildtime=</c> times build edits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client, below which a tool is added.</param>
    /// <param name="played">The match.</param>
    /// <param name="started">What the start made.</param>
    /// <param name="options">The launch options.</param>
    public static void Attach(GameClient client, PlayedMatch played, Started started, MapLaunchOptions options)
    {
        if (options.Battles.Mode != AgentWars.Core.Battles.AiOnlyBattles.None && options.Screenshot is not null)
        {
            played.AutoAdvance();
        }

        if (options.Measure is string file)
        {
            played.AutoAdvance();
            client.AddChild(new MapMeasurement { View = new MeasuredMatch(client, played.Map, started.Loaded.Map), Options = options with { MapId = started.Loaded.Map.Profile.Id }, File = file });
        }

        if (options.BuildTime is string times)
        {
            client.AddChild(new BuildTimeTrial(new BuildTimeTrialParts { Played = played, File = times, Screenshot = options.Screenshot }));
        }
    }
}
