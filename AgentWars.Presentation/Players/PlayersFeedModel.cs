using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Players;

/// <summary>Works out the Players tab, the drop question and the leave question from the host's messages.</summary>
/// <remarks>
/// <para>Purpose: One place for the rules that join the messages into rows: which seats are human or AI, who is waited for, whose cost shows, and who may answer a question.</para>
/// <para>When to use: By the client after each players, pause, commander or view update.</para>
/// <para>Expected outcome: A <see cref="PlayersFeedView"/>. Costs show on every row of every client. Controls show only to the client in control.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlayersFeedModel
{
    /// <summary>Words the feed.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the rows, the tab and the open question.</para>
    /// <para>When to use: After each update.</para>
    /// <para>Expected outcome: Rows in seat order. The drop dialog is set only while a question is open and this client may answer it.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the feed is null.</para>
    /// </remarks>
    /// <param name="feed">The feed.</param>
    public static PlayersFeedView Of(PlayersFeed feed, long nowMilliseconds = 0)
    {
        ArgumentNullException.ThrowIfNull(feed);
        PlayersFeedContext context = feed.Context;
        ImmutableArray<PlayerRowInput> rows = Rows(feed);
        var tab = new PlayersTabInput { Rows = rows, YouControl = context.YouControl, YouHost = context.Hosting && !context.Dedicated, Dedicated = context.Dedicated, DoorOpen = context.DoorOpen, JoinAddress = context.JoinAddress, Paused = feed.Pause.Paused, NowMilliseconds = nowMilliseconds };
        DropDialogView? drop = null;
        int? dropSeat = null;
        if (feed.Pause.QuestionOpen && feed.Pause.CanAnswer && !feed.Pause.Seats.IsDefaultOrEmpty)
        {
            dropSeat = feed.Pause.Seats[0];
            string name = rows.FirstOrDefault(row => row.Seat == dropSeat)?.Name is { Length: > 0 } ? SeatNaming.Sentence(feed, dropSeat.Value) : "A player";
            bool standIn = context.StandIn is not null || context.StandInUnknown;
            drop = DropDialogModel.Of(new DropDialogInput(name, context.Turn, standIn, context.StandIn, context.InBattle, context.YouControl ? DropAsker.Control : DropAsker.OtherAfterWait));
        }

        return new PlayersFeedView(PlayersTabModel.Of(tab), drop, dropSeat, LeaveOf(feed));
    }

    /// <summary>Tells which leave and quit questions to ask.</summary>
    /// <remarks>
    /// <para>Purpose: A guest keeps its seat, a host with other people ends the match for them, and a match with nobody else is asked as it always was.</para>
    /// <para>When to use: When the game menu asks.</para>
    /// <para>Expected outcome: Guest when this client does not host. HostWithGuests when it hosts and another human seat is held. Otherwise Solo.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="feed">The feed.</param>
    public static LeaveKind LeaveOf(PlayersFeed feed)
    {
        ArgumentNullException.ThrowIfNull(feed);
        if (!feed.Context.Hosting)
        {
            return LeaveKind.Guest;
        }

        return feed.Humans.Any(human => human.Seat != feed.Context.OwnSeat && human.Presence != LobbyPresenceInput.Open) ? LeaveKind.HostWithGuests : LeaveKind.Solo;
    }

    private static ImmutableArray<PlayerRowInput> Rows(PlayersFeed feed)
    {
        PlayersFeedContext context = feed.Context;
        ImmutableArray<PlayerRowInput>.Builder rows = ImmutableArray.CreateBuilder<PlayerRowInput>();
        HashSet<int> waiting = [.. feed.Pause.Paused ? feed.Pause.Seats : []];
        foreach (PlayersFeedSeat seat in feed.Seats.OrderBy(seat => seat.Seat))
        {
            PlayersFeedHuman? human = feed.Humans.FirstOrDefault(row => row.Seat == seat.Seat);
            PlayersFeedCommander? commander = feed.Commanders.FirstOrDefault(row => row.Seat == seat.Seat);
            bool isHuman = human is not null || !seat.IsAi;
            bool standIn = human?.StandIn == true;
            bool isYou = context.OwnSeat == seat.Seat;
            rows.Add(new PlayerRowInput
            {
                Seat = seat.Seat,
                Name = isHuman ? (!string.IsNullOrWhiteSpace(seat.Name) ? seat.Name : human?.Name ?? seat.Nickname) : !string.IsNullOrWhiteSpace(seat.Name) ? seat.Name : seat.SideName,
                Kind = isHuman ? PlayerKindInput.Human : PlayerKindInput.Ai,
                Presence = human?.Presence ?? LobbyPresenceInput.Connected,
                StandIn = standIn,
                KnockedOut = human?.KnockedOut ?? seat.KnockedOut,
                RoundTripMilliseconds = human?.RoundTripMilliseconds,
                IsYou = isYou,
                IsHostSeat = context.Hosting && !context.Dedicated && isYou,
                HomeName = isHuman ? seat.SideName : null,
                Model = commander?.Model,
                CostUsd = !isHuman || standIn ? commander?.CostUsd : null,
                Consultations = commander?.Consultations ?? 0,
                Waiting = waiting.Contains(seat.Seat),
                PlayedBy = isHuman ? SeatNaming.PlayedBy(feed, seat.Seat) : null,
                CanHandToAi = human?.CanHandToAi == true,
                AwayStartedAtMilliseconds = human?.AwayStartedAtMilliseconds,
                ConsultedAtMilliseconds = commander?.ConsultedAtMilliseconds,
            });
        }

        return rows.ToImmutable();
    }
}
