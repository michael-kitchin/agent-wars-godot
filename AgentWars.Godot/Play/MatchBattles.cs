using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Messages;

namespace AgentWars.Godot.Play;

/// <summary>What a played match keeps for its tactical battles, apart from the battle host.</summary>
/// <remarks>
/// <para>Purpose: Owns the theater that says which map the panels belong to, and remembers the ID and beat of the newest battle view that arrived, so a message written in a battle is filed under its beat.</para>
/// <para>When to use: One for a played match. The match creates it, passes each update, calls <see cref="Process"/> and disposes it.</para>
/// <para>Expected outcome: The newest battle is known as soon as its view arrives, not when its scene shows it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchBattles : IDisposable
{
    /// <summary>Makes the owner of a match's battle state.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the theater on the world's input.</para>
    /// <para>When to use: When the match is built.</para>
    /// <para>Expected outcome: The world is the active map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world map's input.</param>
    public MatchBattles(MapInput world) => Theater = new PlayTheater(world);

    /// <summary>Says which map the panels, the callout and the Orders tab belong to.</summary>
    /// <remarks>
    /// <para>Purpose: Every host that reads the active map goes through it.</para>
    /// <para>When to use: Attach hosts once and read it later.</para>
    /// <para>Expected outcome: The same theater for the whole match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayTheater Theater { get; }

    /// <summary>The ID, beat and turn of the newest battle view that arrived, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tag and the key of a battle's message.</para>
    /// <para>When to use: Read when a message is taken.</para>
    /// <para>Expected outcome: Null with no battle, after a battle ended, or when only a notice arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattlePlace? Newest { get; private set; }

    /// <summary>Presses Ready after a battle that the player fought, once the match gives it the screen's facts.</summary>
    /// <remarks>
    /// <para>Purpose: Owned here with the rest of the battle state.</para>
    /// <para>When to use: Read through the members below.</para>
    /// <para>Expected outcome: Null until <see cref="UseReady"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private AutomaticReadyHost? _ready;

    /// <summary>The tick of "Offer tactical battles", once the match gives it its session.</summary>
    /// <remarks>
    /// <para>Purpose: The game menu and the battle host read it here.</para>
    /// <para>When to use: After <see cref="UseOffer"/>.</para>
    /// <para>Expected outcome: Null before.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleOfferSwitch? Offer { get; private set; }

    /// <summary>Makes the tick of "Offer tactical battles".</summary>
    /// <remarks>
    /// <para>Purpose: The match owns the settings and the session, so it hands them over once.</para>
    /// <para>When to use: Once, when the match is built.</para>
    /// <para>Expected outcome: <see cref="Offer"/> is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The computer's settings.</param>
    /// <param name="session">The match's session.</param>
    public void UseOffer(ClientSettings settings, IMatchSession session) => Offer = new BattleOfferSwitch(settings, session);

    /// <summary>Gives the automatic Ready what it asks of the screen.</summary>
    /// <remarks>
    /// <para>Purpose: The match owns the screen, so it hands over delegates once.</para>
    /// <para>When to use: Once, when the match is built.</para>
    /// <para>Expected outcome: The other members of the automatic Ready work.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sources">What the automatic Ready asks of the screen.</param>
    public void UseReady(AutomaticReadySources sources) => _ready = new AutomaticReadyHost(sources);

    /// <summary>Arms the Ready that follows a battle that the player fought.</summary>
    /// <remarks>
    /// <para>Purpose: The reference presses Ready when the player leaves a battle.</para>
    /// <para>When to use: When such a battle closes.</para>
    /// <para>Expected outcome: The press is made when the button unlocks, or dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ArmReady() => _ready?.Arm();

    /// <summary>Notes that the player did something of their own.</summary>
    /// <remarks>
    /// <para>Purpose: A player who took over is left alone.</para>
    /// <para>When to use: When a request of the player is sent, or a gesture or a cancel button gives an order.</para>
    /// <para>Expected outcome: The armed press is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void TakeOver() => _ready?.TakeOver();

    /// <summary>Notes the turn of a world view that arrived.</summary>
    /// <remarks>
    /// <para>Purpose: A newer turn than the one shown means the turn moved on.</para>
    /// <para>When to use: When a world view arrives.</para>
    /// <para>Expected outcome: The turn is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn.</param>
    public void NoteArrived(int turn) => _ready?.NoteArrived(turn);

    /// <summary>Notes the world view that is shown now.</summary>
    /// <remarks>
    /// <para>Purpose: The first view after a battle fixes the turn of the press.</para>
    /// <para>When to use: Each time a world view is shown.</para>
    /// <para>Expected outcome: The facts of the automatic Ready follow.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The player's seat, or null.</param>
    /// <param name="observing">Whether the client observes.</param>
    public void NoteShown(AgentWars.Core.Views.MatchView view, AgentWars.Core.Seats.SeatId? viewer, bool observing)
    {
        _ready?.NoteShown(view, viewer, observing);
        Offer?.Shown(view, viewer, observing);
    }

    /// <summary>Does the per-frame work of the match's battles.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the automatic Ready.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A press, a toast or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Process() => _ready?.Process();

    /// <summary>Notes a battle update.</summary>
    /// <remarks>
    /// <para>Purpose: A view makes it the newest battle, and a notice alone clears it.</para>
    /// <para>When to use: When an update arrives, in the order of arrival.</para>
    /// <para>Expected outcome: <see cref="Newest"/> follows the updates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public void Take(ClientUpdate update)
    {
        if (update is BattleArrived arrived)
        {
            Newest = arrived.View is { } view ? new BattlePlace(view.Id, view.Beat, view.StrategicTurn) { Parties = [.. new[] { view.Lead.Seat, view.Opposing.Seat }.OfType<AgentWars.Core.Seats.SeatId>()] } : null;
        }
    }

    /// <summary>Releases the theater's events.</summary>
    /// <remarks>
    /// <para>Purpose: Lets go of the world's input.</para>
    /// <para>When to use: When the match closes.</para>
    /// <para>Expected outcome: Nothing is forwarded afterwards.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => Theater.Dispose();
}
