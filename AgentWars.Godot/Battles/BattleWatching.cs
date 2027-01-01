using AgentWars.Core.Seats;
using AgentWars.Core.Text;
using AgentWars.Host.Clients;
using AgentWars.Presentation.Battles;
using Godot;
using AgentWars.Presentation.Players;

namespace AgentWars.Godot.Battles;

/// <summary>Keeps another player's battle at hand until this player chooses to watch it.</summary>
/// <remarks>
/// <para>Purpose: A seat that sees a battle that two other sides fight is told by a banner and opens the battle only with Watch. Until then the updates are held, so the world map stays in use and nothing is drawn or sent. After Watch, the updates queue as a party's do.</para>
/// <para>When to use: By <see cref="BattleHost"/> for every battle update that reaches a seated player who is not a party.</para>
/// <para>Expected outcome: The newest view is kept until the battle ends. Going back to the map keeps it too, so Watch works again.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BattleWatching
{
    /// <summary>The newest update that carried a view of the battle, or null.</summary>
    private BattleArrived? _last;

    /// <summary>The battle's continents as its notice named them, or null.</summary>
    private string? _continent;

    /// <summary>Whether the battle that is running is one that this seat fights.</summary>
    private bool _party;

    /// <summary>Whether the player asked to watch and has not gone back.</summary>
    public bool Wanted { get; private set; }

    /// <summary>The continents for the banner, or null.</summary>
    public string? Continent => _continent;

    /// <summary>Whether a view is held, so that Watch can open the battle.</summary>
    public bool HasHeld => _last is not null;

    /// <summary>Takes an update for a seat that is not a party.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the update while the player is not watching, and lets it queue while they are.</para>
    /// <para>When to use: For each update that reaches a seated player who is not a party.</para>
    /// <para>Expected outcome: True when the update was held and must not be queued.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="arrived">The update.</param>
    /// <param name="seat">The seat of this client.</param>
    public bool Holds(BattleArrived arrived, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(arrived);
        // A party always gets the view of its battle first, so a notice with no view belongs to a party only after such a view came.
        if (arrived.View is { } view)
        {
            _party = !BattleViewer.Watches(false, seat, view);
        }

        bool party = _party;
        if (arrived.Notice is { Ended: true })
        {
            _party = false;
        }

        if (party)
        {
            return false;
        }

        if (arrived.Notice is { Continents.IsDefaultOrEmpty: false } notice)
        {
            _continent = ProseList.WithAnd(notice.Continents);
        }

        if (arrived.Notice is { Ended: true })
        {
            _last = null;
            _continent = Wanted ? _continent : null;
            return !Wanted;
        }

        if (arrived.View is not null)
        {
            _last = arrived;
        }
        else
        {
            _last = Wanted ? _last : null;
        }

        return !Wanted;
    }

    /// <summary>Queues the held view because the player chose Watch.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the battle at its newest beat.</para>
    /// <para>When to use: When Watch is pressed.</para>
    /// <para>Expected outcome: True when there was a view to open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="items">The host's queue.</param>
    public bool Begin(List<BattleArrived> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (_last is not { } held)
        {
            return false;
        }

        Wanted = true;
        items.Add(held);
        return true;
    }

    /// <summary>Forgets the choice to watch, keeping the held view.</summary>
    /// <remarks>
    /// <para>Purpose: A player who went back to the map may watch again.</para>
    /// <para>When to use: When the battle screen closes.</para>
    /// <para>Expected outcome: Later updates are held again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Stop() => Wanted = false;

    /// <summary>Whether the player pressed Escape since the last call, and nothing else was using the key.</summary>
    /// <remarks>
    /// <para>Purpose: Escape goes back to the world map from a watched battle.</para>
    /// <para>When to use: Each frame while a battle is on screen.</para>
    /// <para>Expected outcome: True once for each press, and only while watching.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="popupOpen">Whether a dialog or popup is open and takes Escape first.</param>
    public bool EscapePressed(bool popupOpen)
    {
        return _escape.Take(Input.IsKeyPressed(Key.Escape), Wanted, popupOpen);
    }

    /// <summary>Marks Escape as already used by something else.</summary>
    /// <remarks>
    /// <para>Purpose: The beat replay leaves on Escape before the battle's frame runs, and the same press must not also leave a watched battle.</para>
    /// <para>When to use: When the beat replay leaves on Escape.</para>
    /// <para>Expected outcome: No press is seen until the key has been released.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void EscapeUsed() => _escape.Used();

    /// <summary>Tells which presses of Escape leave a watched battle.</summary>
    /// <remarks>
    /// <para>Purpose: A press that closes a popup must not also leave the battle.</para>
    /// <para>When to use: By <see cref="EscapePressed"/> and <see cref="EscapeUsed"/>.</para>
    /// <para>Expected outcome: One for the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly WatchEscape _escape = new();
}
