using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Battles;

namespace AgentWars.Godot.Battles;

/// <summary>What the battle host does with the host's battle updates and refusals.</summary>
/// <remarks>
/// <para>Purpose: Keeps the host's own file within the size limit.</para>
/// <para>When to use: Part of <see cref="BattleHost"/>.</para>
/// <para>Expected outcome: See each member.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BattleHost
{
    /// <summary>Takes an offer or a battle update.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the list for a player, or answers an observer's offer at once, because the host waits for the answer, and queues a battle update behind the ones before it.</para>
    /// <para>When to use: When one arrives.</para>
    /// <para>Expected outcome: The offer is answered or shown. A notice without a view for a battle that goes on turns an observer's view to every side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public void Take(ClientUpdate update)
    {
        switch (update)
        {
            case BattleOffered offer when !_world.Observing && !_parts.OfferOn():
                _parts.Session.ChooseBattle(offer.TurnNumber, null);
                break;
            case BattleOffered offer when !_world.Observing:
                _entry.Offer(offer);
                break;
            case BattleOffered offer:
                _parts.Session.ChooseBattle(offer.TurnNumber, BattleOfferAnswer.For([.. offer.Offered.Select(row => row.Hex)], _world.Observing));
                break;
            case BattleArrived arrived:
                _entry.Settled();
                if (arrived.View is null && arrived.Notice is { Ended: false } && _world.Observing && _viewAs.OnNoticeOnly(_world.Viewer))
                {
                    _parts.Session.Observe(null);
                }

                _items.Add(arrived);
                break;
            default:
                break;
        }
    }

    /// <summary>Tells whether a refusal belongs to a battle that this client has already left.</summary>
    /// <remarks>
    /// <para>Purpose: A beat or an exit can cross the end of the battle, and the refusal is not worth a toast. A refused Ready that the host did not take also returns the button to its state before the press. A refused start request ends the wait for it, and shows its text as a toast.</para>
    /// <para>When to use: When the host refuses a request.</para>
    /// <para>Expected outcome: True when the toast is not wanted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="refused">The refusal.</param>
    public bool Refused(RequestRefused refused)
    {
        _entry.Settled();
        if (!Active)
        {
            return false;
        }

        // Only a refusal that a beat's Ready can earn gives the button back. Others, such as a refused message, say nothing of the beat, and SeatReady says that the host has it.
        if (refused.Reason is RejectionReason.NotInBattle or RejectionReason.StaleTurn or RejectionReason.InvalidOrders)
        {
            _pressed = false;
        }

        bool ended = _items.Any(item => item.Notice is { Ended: true });
        if (_exitSent && _map is not null && !ended && refused.Reason != RejectionReason.NotInBattle)
        {
            // A refusal that did not cross the battle's end is a real refusal of Exit, so the button works again.
            _exitSent = false;
            _parts.Chrome.Toast("Could not exit tactical battle.");
            return true;
        }

        return refused.Reason == RejectionReason.NotInBattle && (_exitSent || ended);
    }
}
