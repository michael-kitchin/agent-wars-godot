using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;

namespace AgentWars.Godot.Battles;

/// <summary>What the newest world view says, which the battle screen reads from.</summary>
/// <remarks>
/// <para>Purpose: A battle view holds no date, weather, names or seats, and its viewer can change between two views, so the host reads all of them from the newest world view that arrived, shown or not.</para>
/// <para>When to use: One for each match. <see cref="BattleHost"/> notes each view and asks it questions.</para>
/// <para>Expected outcome: The facts of the newest view, or the defaults of an observer before the first view.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="observing">Whether the client observes before the first view.</param>
internal sealed class BattleWorld(bool observing)
{
    /// <summary>The newest view, or null before the first.</summary>
    public MatchView? View { get; private set; }

    /// <summary>The seat that looks at the newest view, or null for an observer.</summary>
    public SeatId? Viewer { get; private set; }

    /// <summary>Whether the client only watches.</summary>
    public bool Observing { get; private set; } = observing;

    /// <summary>Whether a seat of the newest view is in a battle.</summary>
    public bool InBattle { get; private set; }

    /// <summary>The births of the units, for the origin of a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: The battle's planning reads where a unit came from.</para>
    /// <para>When to use: Read when a battle view is shown.</para>
    /// <para>Expected outcome: The births of the newest world view, or default when it had none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitBirth> Births { get; private set; }

    /// <summary>The newest seats of the match.</summary>
    private ImmutableArray<SeatStatus> _seats = [];

    /// <summary>Whether a battle is open that this client opens a scene for.</summary>
    /// <remarks>
    /// <para>Purpose: The picture of a loaded match waits for that scene.</para>
    /// <para>When to use: By <see cref="BattleHost.PictureReady"/>.</para>
    /// <para>Expected outcome: True for an observer while any battle is open, and for a player only while the own seat fights, because another battle may be out of sight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ShowsBattle => InBattle && (Observing || _seats.Any(seat => seat.Seat == Viewer && seat.Phase == SeatPhase.InBattle));

    /// <summary>Notes a view or a match result.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the facts that the battle needs.</para>
    /// <para>When to use: When a view or a match result arrives.</para>
    /// <para>Expected outcome: The facts are kept. A result has no seats, so the old ones stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="seats">The seats' statuses, or default for a result.</param>
    /// <param name="viewer">The seat that looks, or null.</param>
    /// <param name="observing">Whether the client only watches.</param>
    /// <param name="births">The births of the units in the view.</param>
    public void Note(MatchView view, ImmutableArray<SeatStatus> seats, SeatId? viewer, bool observing, ImmutableArray<UnitBirth> births)
    {
        Births = births;
        View = view;
        Viewer = viewer;
        Observing = observing;
        if (!seats.IsDefault)
        {
            _seats = seats;
            InBattle = seats.Any(seat => seat.Phase == SeatPhase.InBattle);
        }
    }

    /// <summary>Gives the seats that AI commanders lead.</summary>
    /// <remarks>
    /// <para>Purpose: Their coins face the other way, as on the world map.</para>
    /// <para>When to use: When a battle board is made.</para>
    /// <para>Expected outcome: The AI seats of the newest view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlySet<SeatId> AiSeats() => _seats.Where(seat => seat.Kind == SeatKind.Ai).Select(seat => seat.Seat).ToHashSet();
}
