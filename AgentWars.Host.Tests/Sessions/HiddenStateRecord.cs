using System.Text;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>What one client received in a run, cut into the parts that do not depend on how fast the host's writer ran.</summary>
/// <remarks>
/// <para>Purpose: A client's queue holds one unsent view and lets a newer view take its place in the queue, so which views reach a client, how often, and where they stand among the other messages depend on timing. Every other message keeps its order. The record therefore keeps the other messages in order, and the views by the moment that they show, so that a pair of runs is compared only where the host's output is the same every time.</para>
/// <para>When to use: By the hidden state checks, on each client of each run.</para>
/// <para>Expected outcome: The messages that are not views, as the host encoded them and in order, up to the cut. For each moment, the newest view that the client received at it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class HiddenStateRecord
{
    /// <summary>The fewest moments that two records must share for a comparison to count.</summary>
    private const int FewestSharedMoments = 3;

    private readonly string[] _others;
    private readonly List<string> _order;
    private readonly Dictionary<string, SortedSet<string>> _views;

    private HiddenStateRecord(string[] others, List<string> order, Dictionary<string, SortedSet<string>> views)
    {
        _others = others;
        _order = order;
        _views = views;
    }

    /// <summary>Cuts what a client received into a record.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the messages before the first one that satisfies the cut, that one included, because what comes after it is a matter of timing.</para>
    /// <para>When to use: After the client has received the message that ends the cut.</para>
    /// <para>Expected outcome: The record. A moment is a view's turn, phase and the phase of each seat, which every seat is told. A players list has no round trips, and one that repeats the list before it is left out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="received">The messages in the order that they arrived.</param>
    /// <param name="isCut">Whether a message ends the record. Null keeps everything.</param>
    public static HiddenStateRecord Of(IEnumerable<HostMessage> received, Func<HostMessage, bool>? isCut = null)
    {
        List<(string? Moment, string Text)> parts = [];
        string? lastPlayers = null;
        foreach (HostMessage message in received)
        {
            // A seat token is drawn at random for each run and goes only to its own seat, so it is kept without its bytes.
            // A round trip is measured by the heartbeat, so the players list is kept without it, and a list that then repeats the one before is a matter of timing.
            HostMessage kept = message switch
            {
                SeatToken token => token with { Token = [] },
                PlayersUpdate players => players with { Rows = [.. players.Rows.Select(row => row with { RoundTripMilliseconds = null })] },
                _ => message,
            };
            string text = Encoding.UTF8.GetString(MessageCodec.Encode(kept));
            if (kept is PlayersUpdate)
            {
                if (string.Equals(text, lastPlayers, StringComparison.Ordinal))
                {
                    continue;
                }

                lastPlayers = text;
            }

            parts.Add((message is SeatViewUpdate view ? $"turn {view.View.TurnNumber}, {view.View.Phase}, {string.Join(' ', view.Seats.Select(seat => $"{seat.Seat}={seat.Phase}"))}" : null, text));
            if (isCut is not null && isCut(message))
            {
                break;
            }
        }

        return FromParts(parts);
    }

    /// <summary>Makes a record from messages that are already cut into their moment and their text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test make the records of a coalescing client without building a view.</para>
    /// <para>When to use: By <see cref="Of"/> and by the test of this type.</para>
    /// <para>Expected outcome: The record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="parts">Each message in arrival order: the moment that a view shows, or null for any other message, and its text.</param>
    public static HiddenStateRecord FromParts(IEnumerable<(string? Moment, string Text)> parts)
    {
        List<string> others = [];
        List<string> order = [];
        Dictionary<string, SortedSet<string>> views = new(StringComparer.Ordinal);
        foreach ((string? moment, string text) in parts)
        {
            if (moment is null)
            {
                others.Add(text);
            }
            else
            {
                if (!views.TryGetValue(moment, out SortedSet<string>? texts))
                {
                    views[moment] = texts = new(StringComparer.Ordinal);
                    order.Add(moment);
                }

                texts.Add(text);
            }
        }

        return new([.. others], order, views);
    }

    /// <summary>Lists the views of this record that the other record holds no equal of.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="DifferenceFrom"/> cannot judge a view that only one client received, or that one client received at a moment where the other received only other views. A leak in such a view is not a difference of the pair, so each of them is handed to a check that needs no partner.</para>
    /// <para>When to use: After <see cref="DifferenceFrom"/> found nothing, with the views of a client that must not know a hidden fact.</para>
    /// <para>Expected outcome: The encoded views, in the order of their moments. Empty when every view here has an equal there.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The record to compare with.</param>
    public IReadOnlyList<string> UnpairedViews(HiddenStateRecord other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return [.. _order.SelectMany(moment => other._views.TryGetValue(moment, out SortedSet<string>? there) ? _views[moment].Except(there, StringComparer.Ordinal) : _views[moment])];
    }

    /// <summary>Names the first difference between two records, or says that they are the same.</summary>
    /// <remarks>
    /// <para>Purpose: Reports where a hidden fact reached a client. A moment that only one record has is skipped, because the other client's writer may have replaced its view with a newer one, but a view of a moment that both have must be the same letter for letter.</para>
    /// <para>When to use: After both runs.</para>
    /// <para>Expected outcome: Null when the other messages are the same in order and every shared moment shows the same view. A text names the difference, or says that the records share too few moments to prove anything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The record of the other run.</param>
    public string? DifferenceFrom(HiddenStateRecord other)
    {
        if (HiddenStateDifferenceTests.FirstDifference(_others, other._others) is { } message)
        {
            return $"Messages that are not views: {message}";
        }

        string[] shared = [.. _order.Where(other._views.ContainsKey)];
        if (!shared.SequenceEqual(other._order.Where(_views.ContainsKey), StringComparer.Ordinal))
        {
            return $"The moments that both records have come in another order: {string.Join(" | ", shared)} against {string.Join(" | ", other._order.Where(_views.ContainsKey))}";
        }

        foreach (string moment in shared)
        {
            // One client may lack a view that the other has, because it was replaced. Each side having a view that the other lacks is a difference.
            string[] onlyHere = [.. _views[moment].Except(other._views[moment], StringComparer.Ordinal)];
            string[] onlyThere = [.. other._views[moment].Except(_views[moment], StringComparer.Ordinal)];
            if (onlyHere.Length > 0 && onlyThere.Length > 0)
            {
                return $"View at ({moment}): {HiddenStateDifferenceTests.FirstDifference([onlyHere[0]], [onlyThere[0]])}";
            }
        }

        return shared.Length < FewestSharedMoments ? $"Only {shared.Length} moments are in both records, which is too few to compare." : null;
    }
}
