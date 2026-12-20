using AgentWars.Core.Battles;
using AgentWars.Core.Views;
using AgentWars.Presentation.Settings;

namespace AgentWars.Godot.Play;

/// <summary>The game menu's "Offer tactical battles" tick and what it tells the host.</summary>
/// <remarks>
/// <para>Purpose: Unticking only stops the list: Ready then resolves every melee as Ignore does. The host builds the finished turn from the state it had when it paused for an offer, so a change made in that moment is lost; the switch therefore sends its value when the first view of a played seat is shown, at each change, and once more after the next view that follows a change. As a second guard, the battle host answers any offer with Ignore at once while the tick is off. The tick is a computer-wide preference and a launch with <c>battles=off</c> does not change it.</para>
/// <para>When to use: One for a match, owned by <see cref="MatchBattles"/>.</para>
/// <para>Expected outcome: The host knows the tick whenever it matters.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="settings">The computer's settings, where the tick is kept.</param>
/// <param name="session">The match's session.</param>
internal sealed class BattleOfferSwitch(ClientSettings settings, IMatchSession session)
{
    private bool _sent;

    private bool _resend;

    private bool _available;

    /// <summary>Whether the tick can be used in this match.</summary>
    /// <remarks>
    /// <para>Purpose: Only a played seat in a match that allows battles with humans has a list to switch.</para>
    /// <para>When to use: By the game menu.</para>
    /// <para>Expected outcome: True after the first view of such a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Available => _available;

    /// <summary>Whether the tick is on.</summary>
    /// <remarks>
    /// <para>Purpose: The remembered setting.</para>
    /// <para>When to use: By the game menu and the battle host.</para>
    /// <para>Expected outcome: True unless the player unticked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool On => settings.Current.OfferBattles;

    /// <summary>Flips the tick.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the choice for the next run and tells the host at once. A list that is open stays open.</para>
    /// <para>When to use: When the menu entry is chosen.</para>
    /// <para>Expected outcome: The preference is saved and the host told.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Toggle()
    {
        settings.Save(settings.Current with { OfferBattles = !On });
        session.OfferBattles(On);
        _sent = true;
        _resend = true;
    }

    /// <summary>Notes a world view that is shown now.</summary>
    /// <remarks>
    /// <para>Purpose: Sends the tick with the first view of a played seat, and again after the first view that follows a change.</para>
    /// <para>When to use: Each time a world view is shown.</para>
    /// <para>Expected outcome: At most one message for each view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The player's seat, or null.</param>
    /// <param name="observing">Whether the client observes.</param>
    public void Shown(MatchView view, AgentWars.Core.Seats.SeatId? viewer, bool observing)
    {
        _available = viewer is not null && !observing && view.Settings.Battles.WithHumans != HumanBattles.Off;
        if (!_available || (_sent && !_resend))
        {
            return;
        }

        _sent = true;
        _resend = false;
        session.OfferBattles(On);
    }
}
