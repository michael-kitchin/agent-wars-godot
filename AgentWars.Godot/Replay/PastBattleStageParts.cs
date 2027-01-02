using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Godot.Battles;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Play;

namespace AgentWars.Godot.Replay;

/// <summary>What a <see cref="PastBattleStage"/> works with.</summary>
/// <remarks>
/// <para>Purpose: A past battle is shown over a match or a recording, with no battle host, session or theater behind it.</para>
/// <para>When to use: Made once for each stage.</para>
/// <para>Expected outcome: An immutable bundle.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record PastBattleStageParts
{
    /// <summary>What a load of a battle's scene takes. Its parent also gets the scene, and its world map is covered.</summary>
    public required BattleLoadingParts Loading { get; init; }

    /// <summary>The interface over the map.</summary>
    public required MatchChrome Chrome { get; init; }

    /// <summary>The player's saved choices.</summary>
    public required ClientSettings Settings { get; init; }

    /// <summary>The layer that shows the hex tips, or null.</summary>
    public TooltipLayer? Tips { get; init; }

    /// <summary>Gives who looks at the battles.</summary>
    public required Func<StageSeats> Seats { get; init; }
}

/// <summary>Who looks at a past battle, which decides how its units are drawn.</summary>
/// <remarks>
/// <para>Purpose: The same facts that a live battle reads from the match.</para>
/// <para>When to use: Read each time a past view is drawn.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Viewer">The seat that looks, or null for an observer.</param>
/// <param name="Observing">Whether the client only watches.</param>
/// <param name="AiSeats">The seats that AI commanders lead.</param>
internal sealed record StageSeats(SeatId? Viewer, bool Observing, IReadOnlySet<SeatId> AiSeats);

/// <summary>The world around one past beat.</summary>
/// <remarks>
/// <para>Purpose: The date, the names, the weather and the origins of the units come from the world view of the beat.</para>
/// <para>When to use: With each past beat that the stage shows.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The world view of the beat.</param>
/// <param name="Births">The births of the units in it.</param>
internal sealed record StageWorld(MatchView View, ImmutableArray<UnitBirth> Births);

/// <summary>How the stage comes onto the screen, or leaves it.</summary>
/// <remarks>
/// <para>Purpose: Buttons and keys glide, and a slider drag cuts.</para>
/// <para>When to use: With a request to the stage.</para>
/// <para>Expected outcome: A named way.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal enum StageEntry
{
    /// <summary>The world map's camera glides toward the battle's hex, or back from it.</summary>
    Glide,

    /// <summary>The maps switch at once.</summary>
    Cut,
}
