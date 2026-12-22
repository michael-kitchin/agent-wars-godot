using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Panels;

/// <summary>What a knocked-out player may see and write while other humans still play.</summary>
/// <remarks>
/// <para>Purpose: With "Every side" a knocked-out player may watch every side, and the View as picker is theirs. With "Own view" there is none, and the player keeps the view of their own seat. When no other human is left, the player always watches every side, as before. The chat follows the host's own answer in the view, which already holds the message option.</para>
/// <para>When to use: After each turn's playback, with the view that the playback leads to.</para>
/// <para>Expected outcome: A <see cref="KnockedOutChoice"/> that says whether to start watching, whether the picker shows, and whether the player may write.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class KnockedOutChoices
{
    /// <summary>Decides for a seat in a view.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the rule that the knocked-out dialog, the picker and the chat read.</para>
    /// <para>When to use: With the view just shown and the seat of this client, or null for an observer.</para>
    /// <para>Expected outcome: Not out for a seat that is in, for an observer and for a finished match. A seat that is out watches at once when no human plays or when the option says every side.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the view is null.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="viewer">The seat of this client, or null when observing.</param>
    public static KnockedOutChoice Of(MatchView view, SeatId? viewer)
    {
        ArgumentNullException.ThrowIfNull(view);
        bool isOut = view.Result is null && viewer is { } seat && view.Seats.Any(summary => summary.Id == seat && summary.Knockout is not null);
        if (!isOut)
        {
            return new KnockedOutChoice(false, false, false, false);
        }

        bool othersPlay = view.Seats.Any(summary => summary.Kind == SeatKind.Human && summary.Knockout is null);
        bool watches = !othersPlay || view.Settings.Humans.KnockedOutSee == KnockedOutSee.EverySide;
        bool writes = view.Diplomacy.CanWritePublic || !view.Diplomacy.Recipients.IsDefaultOrEmpty;
        return new KnockedOutChoice(true, othersPlay, watches, writes);
    }
}
