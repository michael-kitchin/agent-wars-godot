using AgentWars.Core.Maps;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Commanders;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Hosting;

/// <summary>What a hosted game needs, besides the lobby's choices, to build its match.</summary>
/// <remarks>
/// <para>Purpose: The lobby holds the seats, the map and the options that the players choose. The rest of a match comes from the host: how to load the map, the settings that the lobby does not offer, the seed, where the match file goes and how the AI commanders are led.</para>
/// <para>When to use: Given to <see cref="HostedGame"/> with each lobby, for a new match or for a saved one (<see cref="ForLoaded"/>).</para>
/// <para>Expected outcome: An immutable value. A match that cannot be built from it leaves the players in the lobby.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="LoadMap">Loads the map that the lobby ended up with. The match shares what it returns.</param>
/// <param name="Settings">The settings that the lobby does not offer. The lobby's options replace the human ones.</param>
/// <param name="Seed">The seed of the match.</param>
/// <param name="MatchesFolder">The folder for the match file, or null for the default folder.</param>
public sealed record HostedMatchPlan(Func<string, GameMap> LoadMap, MatchSettings Settings, uint Seed, string? MatchesFolder)
{
    /// <summary>The models that lead AI seats, or null for scripted commanders only.</summary>
    public ModelShelf? Models { get; init; }

    /// <summary>Gives the commander set-up of the AI seat that stood at a number in the lobby, or null for a scripted one.</summary>
    public Func<int, CommanderSetup?>? CommanderFor { get; init; }

    /// <summary>The saved match that the lobby resumes, or null for a new match.</summary>
    public OpenedMatch? Loaded { get; init; }

    /// <summary>Gives the key of a seat that a saved match's model leads.</summary>
    public Func<SeatId, ApiKey?>? KeyOf { get; init; }

    /// <summary>Whether the AI commanders plan from the first turn.</summary>
    public bool AutoStartAi { get; init; } = true;

    /// <summary>Whether the match file keeps every prompt, reply and random draw.</summary>
    /// <remarks>
    /// <para>Purpose: The host's <c>full-detail</c> choice for a match that a lobby starts, as <c>--full-detail</c> is for a match that the console starts.</para>
    /// <para>When to use: Set by the dedicated host from its file and by the client from <c>full-detail=</c>.</para>
    /// <para>Expected outcome: False by default. When on, the build logs the warning that <see cref="AgentWars.Host.Recording.FullDetail"/> logs, and the file holds everything every commander was told.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool FullDetail { get; init; }

    /// <summary>When a model-led commander is consulted.</summary>
    /// <remarks>
    /// <para>Purpose: The host's <c>consult</c> choice, as <c>--consult</c> is for the console.</para>
    /// <para>When to use: Set by the dedicated host from its file.</para>
    /// <para>Expected outcome: Events by default. Every model-led seat of the match uses it, also one that is given a model after the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgentWars.Core.Consultations.ConsultMode Consult { get; init; } = AgentWars.Core.Consultations.ConsultMode.Events;

    /// <summary>The number of turns to play. A match plays until it ends by its own rules by default.</summary>
    public int TurnLimit { get; init; } = int.MaxValue;

    /// <summary>The set-up of the stand-in commander, or null when the match has none.</summary>
    /// <remarks>
    /// <para>Purpose: The host may give the seat of a player who dropped to a commander of its own. Without a set-up the answer "stand-in" is refused.</para>
    /// <para>When to use: Set by the dedicated host and by a client that has a key for it.</para>
    /// <para>Expected outcome: Passed to the session's options. Its key is never sent or saved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgentWars.Host.Sessions.StandIns.StandInSetup? StandIn { get; init; }

    /// <summary>Gives the stand-in commander when the match is built, instead of one fixed beforehand.</summary>
    /// <remarks>
    /// <para>Purpose: The host player may set the stand-in up in the lobby, after the plan was made, and its key stays on the host.</para>
    /// <para>When to use: Set it for a lobby that edits the stand-in. The result wins over <see cref="StandIn"/> when it is not null.</para>
    /// <para>Expected outcome: Called once, when the host builds the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<AgentWars.Host.Sessions.StandIns.StandInSetup?>? StandInFor { get; init; }

    /// <summary>Chooses a seat's doctrine, from the seat's number in the lobby, or null for the default.</summary>
    /// <remarks>
    /// <para>Purpose: A settings file may fix the doctrine of an AI commander.</para>
    /// <para>When to use: Set by the dedicated host.</para>
    /// <para>Expected outcome: The doctrine for an AI seat, or null to keep the balanced one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<int, AgentWars.Core.Seats.DoctrineChoice?>? DoctrineFor { get; init; }

    /// <summary>Makes the plan for a saved match.</summary>
    /// <remarks>
    /// <para>Purpose: The map, the settings and the seed come from the file.</para>
    /// <para>When to use: When the host loads a saved match into a lobby.</para>
    /// <para>Expected outcome: A plan whose match is the saved one. The hosted game owns the opened match from then on and closes its file.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a missing argument.</para>
    /// </remarks>
    /// <param name="opened">The opened match.</param>
    /// <param name="keyOf">Gives the key of a model-led seat, or null.</param>
    /// <param name="models">The models, or null.</param>
    public static HostedMatchPlan ForLoaded(OpenedMatch opened, Func<SeatId, ApiKey?>? keyOf, ModelShelf? models)
    {
        ArgumentNullException.ThrowIfNull(opened);
        return new HostedMatchPlan(_ => opened.Map, opened.State.Settings, opened.State.Seed, null) { Loaded = opened, KeyOf = keyOf, Models = models };
    }
}
