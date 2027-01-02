using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Godot.Play;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>What a <see cref="BattleHost"/> works with.</summary>
/// <remarks>
/// <para>Purpose: Keeps the host's constructor within the limit on arguments, and tells the host nothing about the match screen's own fields.</para>
/// <para>When to use: Made once by <see cref="PlayedMatch"/> when the interface is built.</para>
/// <para>Expected outcome: An immutable bundle of the match's parts and the few questions the host asks the screen.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record BattleHostParts
{
    /// <summary>The node that the battle scene is added to.</summary>
    public required Node Parent { get; init; }

    /// <summary>The world map, which a battle covers.</summary>
    public required MatchMap World { get; init; }

    /// <summary>The interface over the match.</summary>
    public required MatchChrome Chrome { get; init; }

    /// <summary>The match's session.</summary>
    public required IMatchSession Session { get; init; }

    /// <summary>The map, its elevation pack and its content.</summary>
    public required LoadedMap Loaded { get; init; }

    /// <summary>The gate for engine calls from a worker.</summary>
    public required EngineGate Gate { get; init; }

    /// <summary>The player's saved choices.</summary>
    public required ClientSettings Settings { get; init; }

    /// <summary>The launch options.</summary>
    public required MapLaunchOptions Options { get; init; }

    /// <summary>Tells whether the world map still plays a turn.</summary>
    public required Func<bool> WorldBusy { get; init; }

    /// <summary>Gives the commanders' cards.</summary>
    public required Func<ImmutableArray<CommanderCard>> Cards { get; init; }

    /// <summary>Gives the reports of the match.</summary>
    public required Func<MatchReports?> Reports { get; init; }

    /// <summary>Gives a held view back to the playback queue.</summary>
    public required Action<PlaybackRunner.PendingView> Release { get; init; }

    /// <summary>Says which map the panels, the callout and the Orders tab belong to.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that the player fights becomes the active map while it is on screen.</para>
    /// <para>When to use: Read by the wiring.</para>
    /// <para>Expected outcome: The match's theater.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required PlayTheater Theater { get; init; }

    /// <summary>Whether the match ended or the connection to the host closed.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that has not opened must not open over a finished match.</para>
    /// <para>When to use: Read each frame while a battle waits to open.</para>
    /// <para>Expected outcome: True after the match ends or the connection closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<bool> MatchOver { get; init; }

    /// <summary>Tells whether the player still wants battles offered.</summary>
    /// <remarks>
    /// <para>Purpose: With the tick off, an offer is answered with Ignore at once.</para>
    /// <para>When to use: When an offer arrives.</para>
    /// <para>Expected outcome: True while the game menu's "Offer tactical battles" is ticked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<bool> OfferOn { get; init; }

    /// <summary>Says that a battle that the player fought has closed.</summary>
    /// <remarks>
    /// <para>Purpose: Arms the Ready that the game presses when the world map is back.</para>
    /// <para>When to use: Called once when such a battle closes, never for an observer's battle or one that could not be shown.</para>
    /// <para>Expected outcome: The match arms its automatic Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Action PartyBattleClosed { get; init; }

    /// <summary>Gets the test of whether the replay of a battle's beats is on.</summary>
    /// <remarks>
    /// <para>Purpose: While it is true the battle waits: no update is applied, no automatic Ready is pressed, and Ready and Exit Battle are disabled.</para>
    /// <para>When to use: By <see cref="BattleHost"/> each frame.</para>
    /// <para>Expected outcome: False when no beat replay runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required Func<bool> ReplayOn { get; init; }

    /// <summary>Gives the relief that applies now.</summary>
    public ReliefExaggeration Relief => Options.ReliefGiven ? MapLoader.ParseRelief(Options.Relief) : Settings.Relief;

    /// <summary>What a load of a battle's scene takes from the match.</summary>
    public BattleLoadingParts Loading => new() { Parent = Parent, World = World, Loaded = Loaded, Gate = Gate, Relief = () => Relief };

    /// <summary>The map.</summary>
    public GameMap Map => Loaded.Map;
}
