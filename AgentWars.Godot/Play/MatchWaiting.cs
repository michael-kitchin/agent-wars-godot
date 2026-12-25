using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Godot.Chrome;
using AgentWars.Godot.Net;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Players;
using Godot;

namespace AgentWars.Godot.Play;

/// <summary>What the waiting strip needs from the match around it.</summary>
/// <remarks>
/// <para>Purpose: Keeps the strip free of the played match's own types.</para>
/// <para>When to use: Built by <see cref="PlayedMatch"/> for a hosted or joined session.</para>
/// <para>Expected outcome: Plain delegates.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Drafts">The orders drafted so far, as the Ready button would send them.</param>
/// <param name="Leave">Leaves the match, with no question.</param>
/// <param name="MatchEnded">Whether the match is over, so a closing connection no longer matters.</param>
/// <param name="FileNotice">Files a sentence in the Reports tab.</param>
internal sealed record WaitingParts(Func<OrderSet> Drafts, Action Leave, Func<bool> MatchEnded, Action<string> FileNotice)
{
    /// <summary>The banner that tells of a battle that others fight, or null.</summary>
    public Func<BannerBattleInput?> Battle { get; init; } = () => null;

    /// <summary>Opens the battle that the banner offered.</summary>
    public Action Watch { get; init; } = () => { };

    /// <summary>The orders to send for a beat whose clock ran out, or null when this client has no such beat open.</summary>
    public Func<int, BeatOrders?> BeatDrafts { get; init; } = _ => null;
}

/// <summary>Keeps waiting from ever being silent in a match between computers.</summary>
/// <remarks>
/// <para>Purpose: Shows the banner strip and the clock pill, answers the host when a clock ran out, tells the player what was dropped, and says why a connection ended. It decides nothing: <see cref="BannersFeed"/>, <see cref="MatchBanners"/>, <see cref="ClockModel"/>, <see cref="TimedOrdersText"/> and <see cref="ConnectionEndText"/> hold the rules, and <see cref="WaitingAdapter"/> copies the host's facts.</para>
/// <para>When to use: Built by <see cref="PlayedMatch"/> next to <see cref="MatchPlayers"/> for a hosted or joined session only. Solo play never builds it.</para>
/// <para>Expected outcome: A lost connection shows "Reconnecting, attempt n of 10" with Leave match while the map stays in view and orders stay editable. A goodbye opens the stopped dialog with its reason and Leave match, and the strip keeps the same words. The turn clock's pill shows in the top bar.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class MatchWaiting : Node
{
    /// <summary>How long the one-time notice that the match was paused with nobody in it stays.</summary>
    private const double ResumedNoticeSeconds = 15.0;

    /// <summary>The match's chrome, which holds the strip and the top bar.</summary>
    private readonly MatchChrome _chrome;

    /// <summary>The session that sends the answer to a clock.</summary>
    private readonly SeatRequestSession _session;

    /// <summary>The Players feed that the strip reads.</summary>
    private readonly MatchPlayers _players;

    /// <summary>What the strip needs from the match.</summary>
    private readonly WaitingParts _parts;

    /// <summary>The strip.</summary>
    private readonly BannerStrip _strip = new();

    /// <summary>The newest message of each clock and when it was read, in milliseconds.</summary>
    private readonly Dictionary<ClockKind, (ClockChanged Update, ulong ReadAt)> _clocks = [];

    /// <summary>The goodbye that was read before the connection closed, or null.</summary>
    private GoodbyeReason? _goodbye;

    /// <summary>The pause message that carried the one-time notice, and when it was seen.</summary>
    private (PlayersFeedPause? Pause, double Seen) _resumed;

    /// <summary>The titles of the banners that were filed in Reports and still show, so each is filed once.</summary>
    private readonly HashSet<string> _filed = [];

    /// <summary>The seconds that this node has run, for the notice's lifetime.</summary>
    private double _clock;

    /// <summary>Builds the strip and connects its buttons.</summary>
    /// <remarks>
    /// <para>Purpose: Puts the strip at the top of the map and the pill in the bar.</para>
    /// <para>When to use: Once, when the match's interface is built.</para>
    /// <para>Expected outcome: An empty strip that takes no clicks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chrome">The match's chrome.</param>
    /// <param name="session">The hosted or joined session.</param>
    /// <param name="players">The Players tab's feed.</param>
    /// <param name="parts">What the strip needs from the match.</param>
    public MatchWaiting(MatchChrome chrome, SeatRequestSession session, MatchPlayers players, WaitingParts parts)
    {
        Name = "MatchWaiting";
        _chrome = chrome;
        _session = session;
        _players = players;
        _parts = parts;
        chrome.AddChild(_strip);
        _strip.ActionPressed += action =>
        {
            switch (action)
            {
                case BannerAction.LeaveMatch:
                    _parts.Leave();
                    break;
                case BannerAction.StopWaiting:
                    _players.StopWaiting();
                    break;
                case BannerAction.Watch:
                    _parts.Watch();
                    break;
                case BannerAction.Answer:
                    _players.ReopenQuestion();
                    break;
                case BannerAction.ShowPlayers:
                    _chrome.Console.Open(ConsoleTab.Players);
                    break;
                default:
                    break;
            }
        };
        chrome.Ends.RetryRequested += () => (_session as JoinedMatchSession)?.Connection.Retry();
    }

    /// <summary>Whether the match waits for a person or for the connection, so nothing may press Ready by itself.</summary>
    /// <remarks>
    /// <para>Purpose: The automatic Ready after a battle must not act while the match is paused or the connection is down.</para>
    /// <para>When to use: By the automatic Ready host, each frame.</para>
    /// <para>Expected outcome: True while a pause holds the match or the connection is reconnecting or ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Holds => _players.Feed.Pause.Paused || _session.Link is { Stage: RemoteStage.Reconnecting or RemoteStage.Ended };

    /// <summary>Takes the clock and send-now updates.</summary>
    /// <remarks>
    /// <para>Purpose: A clock message starts, stops or changes the pill. A send-now message sends the drafts and a drop message is told to the player.</para>
    /// <para>When to use: By the update reader for each update.</para>
    /// <para>Expected outcome: True when the update was one of these three, so the reader does not pass it on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public bool Take(ClientUpdate update)
    {
        switch (update)
        {
            case ClockChanged clock:
                _clocks[clock.Kind] = (clock, Time.GetTicksMsec());
                if (clock.Kind == ClockKind.Offer && clock.Total <= TimeSpan.Zero)
                {
                    // The host counted the open offer as Ignore, so the list must close and answer nothing.
                    _chrome.Ends.BattleList.TimedOut();
                }

                return true;
            case SendNowArrived { Kind: ClockKind.Turn } now:
                // The same drafts that the Ready button sends. The host marks the seat ready and the order panel locks with its next status.
                _session.TimedReady(now.Number, _parts.Drafts());
                return true;
            case SendNowArrived { Kind: ClockKind.Beat } beatNow:
                // The same check as Ready, and the host drops what is not valid. A client with no beat open sends nothing.
                if (_parts.BeatDrafts(beatNow.Number) is { } orders)
                {
                    _session.TimedBeatReady(beatNow.Number, orders);
                }

                return true;
            case SendNowArrived:
                return true;
            case OrdersDroppedArrived dropped:
                _chrome.Toast(TimedOrdersText.Dropped(WaitingAdapter.KindOf(dropped.Kind), dropped.Problems));
                return true;
            case GoodbyeArrived goodbye:
                _goodbye = goodbye.Reason;
                return false;
            default:
                return false;
        }
    }

    /// <summary>Opens the dialog that says why the connection ended.</summary>
    /// <remarks>
    /// <para>Purpose: A removed, cut-off or let-go player must read what happened and be offered Leave match.</para>
    /// <para>When to use: When the connection closed before the match was over.</para>
    /// <para>Expected outcome: The stopped dialog opens with the cause's words. A host's own session has no connection to lose and gets the old words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Ended()
    {
        if (_session.Link is not { } link)
        {
            _chrome.Ends.ShowStopped();
            return;
        }

        _chrome.Ends.ShowStopped(ConnectionEndText.Of(WaitingAdapter.EndCause(link, _goodbye)));
    }

    /// <summary>Draws the strip and the pill.</summary>
    /// <remarks>
    /// <para>Purpose: Every fact that can change is read each frame, and only a difference is drawn.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The strip and the pill follow the feed, the connection and the clocks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        _clock += delta;
        ClockInput? clock = CurrentClock();
        BannerConnection connection = _session.Link is { } link && !_parts.MatchEnded()
            ? WaitingAdapter.Connection(link, _goodbye)
            : new BannerConnection(ConnectionStateInput.Connected, 0, ReconnectSchedule.Attempts, null);
        PlayersFeed feed = _players.Feed;
        if (feed.Pause.ResumedAfterEmpty)
        {
            if (!ReferenceEquals(_resumed.Pause, feed.Pause))
            {
                _resumed = (feed.Pause, _clock);
            }

            if (_clock - _resumed.Seen > ResumedNoticeSeconds)
            {
                feed = feed with { Pause = feed.Pause with { ResumedAfterEmpty = false } };
            }
        }

        ImmutableArray<Banner> banners = MatchBanners.Of(BannersFeed.Of(feed, connection, clock, _parts.Battle()));
        _strip.Show(banners);
        FileNew(banners);
        _chrome.Bar.Clock.Show(ClockModel.Of(clock));
        _chrome.Ends.BattleList.ShowClock(clock is { Kind: ClockKindInput.Offer } && ClockModel.Of(clock) is { } offer ? $"This offer counts as Ignore in {offer.Text}." : null);
        Place();
    }

    private void FileNew(ImmutableArray<Banner> banners)
    {
        _filed.IntersectWith(banners.Where(banner => banner.FiledInReports).Select(banner => banner.Title));
        foreach (Banner banner in banners.Where(banner => banner.FiledInReports))
        {
            if (_filed.Add(banner.Title))
            {
                _parts.FileNotice($"{banner.Title} {banner.Text}");
            }
        }
    }

    private ClockInput? CurrentClock()
    {
        // An open offer's clock, then a battle's beat clock, outrank the turn's, because the turn waits for them.
        foreach (ClockKind kind in new[] { ClockKind.Offer, ClockKind.Beat, ClockKind.Turn })
        {
            if (_clocks.TryGetValue(kind, out (ClockChanged Update, ulong ReadAt) held) && held.Update.Total > TimeSpan.Zero)
            {
                return WaitingAdapter.Clock(held.Update, (long)(Time.GetTicksMsec() - held.ReadAt));
            }
        }

        return null;
    }

    private void Place()
    {
        if (!_strip.Any)
        {
            return;
        }

        // The minimap holds the top left corner, so the strip starts beside it.
        MinimapPanel map = _chrome.Minimap;
        float left = map.Visible ? map.Position.X + map.Size.X + 16f : 16f;
        float width = Math.Clamp(_chrome.ConsoleLeft() - left - 16f, 320f, 760f);
        _strip.Position = new Vector2(left, 56f);
        _strip.CustomMinimumSize = new Vector2(width, 0f);
        _strip.Size = new Vector2(width, _strip.Size.Y);
    }
}
