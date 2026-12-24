using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Text;
using AgentWars.Presentation.Battles;

namespace AgentWars.Presentation.Players;

/// <summary>Works out the banners at the top of the map.</summary>
/// <remarks>
/// <para>Purpose: One ordered list from the connection, the pause, the dropped players, the clock and another player's battle, so that waiting is never silent and the screen holds no rule.</para>
/// <para>When to use: Each time one of those facts changes.</para>
/// <para>Expected outcome: The banners in order. A lost connection hides the rest, because those facts are old. Only the notice of a dropped player is filed in Reports.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MatchBanners
{
    /// <summary>The label of the button that stops the wait.</summary>
    public const string StopWaitingLabel = "Stop waiting";

    /// <summary>The label of the button that opens the question about a dropped player.</summary>
    public const string AnswerLabel = "Answer\u2026";

    /// <summary>The label of the button that leaves the match.</summary>
    public const string LeaveLabel = ConnectionEndText.LeaveLabel;

    /// <summary>The label of the button that opens the Players tab.</summary>
    public const string PlayersLabel = "Players";

    /// <summary>What the banner tells the player in control.</summary>
    public const string LoadedSeatsControlText = "The match was loaded and waits for every human seat. Give a seat to an AI commander from the Players tab, or wait for its player.";

    /// <summary>What the banner tells everyone else.</summary>
    public const string LoadedSeatsGuestText = "The match was loaded and waits for every human seat. The host can give a seat to an AI commander.";

    /// <summary>Works out the banners.</summary>
    /// <remarks>
    /// <para>Purpose: Orders and words every banner.</para>
    /// <para>When to use: Whenever the strip is redrawn.</para>
    /// <para>Expected outcome: Connection first, then the pause, the dropped players, the clock and the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static ImmutableArray<Banner> Of(MatchBannersInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (ConnectionBanner(input.Connection) is { } lost)
        {
            return [lost];
        }

        ImmutableArray<Banner>.Builder banners = ImmutableArray.CreateBuilder<Banner>();
        AddPause(banners, input.Pause);
        AddDropped(banners, input);
        if (input.SeatWait is { Names.IsDefaultOrEmpty: false } wait)
        {
            banners.Add(new Banner
            {
                Kind = BannerKind.WaitingForLoadedSeats,
                Title = $"Waiting for {ProseList.WithAnd(wait.Names)} to take their seats.",
                Text = wait.YouControl ? LoadedSeatsControlText : LoadedSeatsGuestText,
                Action = wait.YouControl ? BannerAction.ShowPlayers : BannerAction.None,
                ActionLabel = wait.YouControl ? PlayersLabel : null,
                Tone = BannerTone.Warning,
                FiledInReports = false,
            });
        }

        if (ClockBanner(input.Clock) is { } clock)
        {
            banners.Add(clock);
        }

        if (input.Battle is { } battle)
        {
            BattleBanner words = BattleBannerText.Of(battle);
            banners.Add(new Banner { Kind = BannerKind.Battle, Title = words.Title, Text = words.Text, Action = words.ShowWatch ? BannerAction.Watch : BannerAction.None, ActionLabel = words.ShowWatch ? BattleBannerText.WatchLabel : null, Tone = BannerTone.Info, FiledInReports = false });
        }

        return banners.ToImmutable();
    }

    private static Banner? ConnectionBanner(BannerConnection connection) => connection.State switch
    {
        ConnectionStateInput.Reconnecting => new Banner
        {
            Kind = BannerKind.Connection,
            Title = "Connection to the host lost.",
            Text = string.Create(CultureInfo.InvariantCulture, $"Reconnecting, attempt {Math.Max(1, connection.Attempt)} of {Math.Max(1, connection.MaxAttempts)}. Your Ready orders are kept on the host."),
            Action = BannerAction.LeaveMatch,
            ActionLabel = LeaveLabel,
            Tone = BannerTone.Alert,
            FiledInReports = false,
        },
        ConnectionStateInput.Ended => EndedBanner(ConnectionEndText.Of(connection.Cause ?? ConnectionEndCause.Lost)),
        _ => null,
    };

    private static Banner EndedBanner(ConnectionEndView end) => new() { Kind = BannerKind.Ended, Title = end.Title, Text = end.Text, Action = BannerAction.LeaveMatch, ActionLabel = end.LeaveLabel, Tone = BannerTone.Alert, FiledInReports = false };

    private static void AddPause(ImmutableArray<Banner>.Builder banners, BannerPause pause)
    {
        if (!pause.Paused)
        {
            if (pause.ResumedAfterEmpty)
            {
                banners.Add(new Banner { Kind = BannerKind.PausedAfterEmpty, Title = "The match was paused.", Text = "Nobody was connected, so the host waited. It plays on now.", Action = BannerAction.None, ActionLabel = null, Tone = BannerTone.Info, FiledInReports = false });
            }

            return;
        }

        if (pause.Cause != PauseCauseInput.WaitingForSeats || pause.WaitedNames.IsDefaultOrEmpty)
        {
            return;
        }

        string names = ProseList.WithAnd(pause.WaitedNames);
        if (pause.QuestionOpen && !pause.CanAnswer)
        {
            banners.Add(new Banner { Kind = BannerKind.HostDeciding, Title = $"{names} dropped out.", Text = pause.InBattle ? "The battle is paused. The host is deciding." : "The host is deciding.", Action = BannerAction.None, ActionLabel = null, Tone = BannerTone.Warning, FiledInReports = false });
            return;
        }

        if (pause.QuestionOpen)
        {
            banners.Add(new Banner { Kind = BannerKind.AnswerNeeded, Title = $"{names} dropped out.", Text = pause.InBattle ? "The battle is paused until you choose what their seat does." : "The match is paused until you choose what their seat does.", Action = BannerAction.Answer, ActionLabel = AnswerLabel, Tone = BannerTone.Warning, FiledInReports = false });
            return;
        }

        string text = pause.InBattle
            ? BattleWatchText.Paused(pause.WaitedNames)
            : pause.CanAnswer
                ? "The turn resolves when they are back or you stop waiting."
                : "The host chose to wait. The turn resolves when they are back or the host stops waiting.";
        banners.Add(new Banner { Kind = BannerKind.WaitingForPlayer, Title = $"Waiting for {names} to rejoin.", Text = text, Action = pause.CanAnswer ? BannerAction.StopWaiting : BannerAction.None, ActionLabel = pause.CanAnswer ? StopWaitingLabel : null, Tone = BannerTone.Warning, FiledInReports = false });
    }

    private static void AddDropped(ImmutableArray<Banner>.Builder banners, MatchBannersInput input)
    {
        ImmutableArray<string> waited = input.Pause.Paused ? input.Pause.WaitedNames : [];
        string[] dropped = [.. input.DroppedNames.Where(name => !waited.Contains(name, StringComparer.Ordinal))];
        if (dropped.Length > 0)
        {
            banners.Add(new Banner { Kind = BannerKind.PlayerDropped, Title = $"{ProseList.WithAnd(dropped)} lost connection.", Text = dropped.Length == 1 ? "Their side plays its standing orders until they rejoin." : "Their sides play their standing orders until they rejoin.", Action = BannerAction.None, ActionLabel = null, Tone = BannerTone.Alert, FiledInReports = true });
        }
    }

    private static Banner? ClockBanner(ClockInput? clock)
    {
        if (clock is not { Running: true } || ClockModel.Of(clock) is not { Urgent: true })
        {
            return null;
        }

        long seconds = (Math.Max(0, clock.RemainingMilliseconds) + 999) / 1000;
        string title = string.Create(CultureInfo.InvariantCulture, $"{seconds} {(seconds == 1 ? "second" : "seconds")} left.");
        string text = clock.Kind switch
        {
            ClockKindInput.Beat => "When the timer runs out, each party that is not ready commits the beat orders it has.",
            ClockKindInput.Offer => "When the timer runs out, the offer counts as Ignore.",
            _ => "When the timer runs out, every human side not marked Ready commits the orders it has. AI commanders keep their own consultation deadline.",
        };
        return new Banner { Kind = BannerKind.ClockLow, Title = title, Text = text, Action = BannerAction.None, ActionLabel = null, Tone = BannerTone.Warning, FiledInReports = false };
    }
}
