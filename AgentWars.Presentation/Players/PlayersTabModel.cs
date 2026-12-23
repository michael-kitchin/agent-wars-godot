using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Text;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Network;

namespace AgentWars.Presentation.Players;

/// <summary>Works out the Players tab of a match between computers.</summary>
/// <remarks>
/// <para>Purpose: Words each seat, decides which buttons each row and the host area have for this client, and keeps every AI seat read-only. What the AI commanders cost shows to everyone.</para>
/// <para>When to use: Each time the players, the pause or the door change, and for the round trips every few seconds.</para>
/// <para>Expected outcome: A <see cref="PlayersTabView"/>. The host re-checks every request, so a flag only shows or hides a button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PlayersTabModel
{
    /// <summary>The line under the title.</summary>
    public const string Note = "Everyone sees what the AI commanders cost. The player in control has the seat controls.";

    /// <summary>The tip of Save match, which stays disabled.</summary>
    public const string SaveTip = "The host saves the match by itself, every turn.";

    /// <summary>The tip of Copy join address while the door is closed.</summary>
    public const string CopyClosedTip = "Open to players first. There is no address to join by while the door is closed.";

    /// <summary>The tip of Copy join address.</summary>
    public const string CopyTip = "Copy the address that other players join by.";

    /// <summary>The tip of Open to players.</summary>
    public const string OpenTip = "Open the door so that players can join and come back.";

    /// <summary>The tip of Stop letting players in.</summary>
    public const string StopTip = "Close the door. Nobody can join or come back until it is opened again. Players who are connected stay.";

    /// <summary>The sentence under the host area while the door is closed.</summary>
    public const string ClosedDoorNote = "The door is closed. Nobody can join or come back until you open it.";

    /// <summary>The label of Copy join address.</summary>
    public const string CopyLabel = "Copy join address";

    /// <summary>The label of Save match.</summary>
    public const string SaveLabel = "Save match";

    /// <summary>Works out the tab.</summary>
    /// <remarks>
    /// <para>Purpose: One place for every rule of the tab.</para>
    /// <para>When to use: Whenever the tab is drawn.</para>
    /// <para>Expected outcome: Rows in seat order and the host area for this client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static PlayersTabView Of(PlayersTabInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ImmutableArray<PlayersRowView> rows = [.. input.Rows.OrderBy(row => row.Seat).Select(row => RowOf(input, row))];
        ImmutableArray<PlayersControl> controls = ControlsOf(input);
        bool hostPlayer = input.YouHost && !input.Dedicated;
        return new PlayersTabView(Note, rows, controls, hostPlayer && !input.DoorOpen ? ClosedDoorNote : null);
    }

    /// <summary>The wait switch's label when the match does not wait for the player yet.</summary>
    public const string WaitLabel = "Wait for this player";

    /// <summary>Words a cost.</summary>
    /// <remarks>
    /// <para>Purpose: One format for what a commander cost.</para>
    /// <para>When to use: By the rows, and by other screens that show a cost.</para>
    /// <para>Expected outcome: For example "$0.12".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="usd">The cost in dollars.</param>
    public static string Cost(double usd) => string.Create(CultureInfo.InvariantCulture, $"${Math.Max(0, usd):0.00}");

    private static PlayersRowView RowOf(PlayersTabInput input, PlayerRowInput row)
    {
        bool human = row.Kind == PlayerKindInput.Human;
        bool away = human && row.Presence == LobbyPresenceInput.Away;
        bool open = human && row.Presence == LobbyPresenceInput.Open;
        ImmutableArray<string>.Builder badges = ImmutableArray.CreateBuilder<string>();
        if (row.IsHostSeat)
        {
            badges.Add("Host");
        }

        if (row.StandIn)
        {
            badges.Add("Stand-in");
        }
        else if (!human)
        {
            badges.Add("AI");
        }

        var actions = new RowActions(
            ShowWaitSwitch: input.YouControl && human && (away || row.Waiting),
            WaitOn: row.Waiting,
            CanRelease: input.YouControl && away && !row.IsYou,
            CanRemove: input.YouControl && human && !open && !row.IsHostSeat && !row.IsYou,
            CanHandToAi: input.YouControl && human && row.CanHandToAi && !row.IsYou);
        string name = NameOf(row, human, open);
        return new PlayersRowView { Seat = row.Seat, Name = name, Detail = DetailOf(row, human, input.NowMilliseconds), Right = RightOf(row, human, away, open, input.NowMilliseconds), Badges = badges.ToImmutable(), Actions = actions, Highlight = row.Waiting || away, HomeName = human ? row.HomeName : null };
    }

    private static string NameOf(PlayerRowInput row, bool human, bool open) =>
        !human ? (string.IsNullOrWhiteSpace(row.Name) ? "AI commander" : row.Name)
        : open || string.IsNullOrWhiteSpace(row.Name) ? "Open seat"
        : row.IsYou ? "You" : row.Name;

    private static string DetailOf(PlayerRowInput row, bool human, long now)
    {
        string who = row.StandIn ? "Stand-in commander plays this seat" : human ? (string.IsNullOrWhiteSpace(row.PlayedBy) ? "Human" : "Played by " + row.PlayedBy) : row.Model ?? LobbySeatRows.ScriptedCommander;
        string home = string.IsNullOrWhiteSpace(row.HomeName) || string.Equals(row.HomeName, who, StringComparison.Ordinal) ? string.Empty : " · " + row.HomeName;
        string detail = who + home;
        if (row.CostUsd is { } cost && (!human || row.StandIn))
        {
            detail += string.Create(CultureInfo.InvariantCulture, $" · Cost so far {Cost(cost)} · {row.Consultations} {Counted.Word(row.Consultations, "consultation", "consultations")}");
            if (row.ConsultedAtMilliseconds is { } consulted)
            {
                detail += string.Concat(" · last consult ", ElapsedText.Clock(now - consulted), " ago");
            }
        }

        return detail;
    }

    private static string? RightOf(PlayerRowInput row, bool human, bool away, bool open, long now)
    {
        if (row.KnockedOut)
        {
            return "Knocked out";
        }

        if (open)
        {
            return "Open";
        }

        if (away)
        {
            return row.AwayStartedAtMilliseconds is { } started ? string.Concat("Away ", ElapsedText.Clock(now - started)) : "Away";
        }

        return human && row.RoundTripMilliseconds is { } ms ? string.Create(CultureInfo.InvariantCulture, $"{ms} ms") : null;
    }

    private static ImmutableArray<PlayersControl> ControlsOf(PlayersTabInput input)
    {
        ImmutableArray<PlayersControl>.Builder controls = ImmutableArray.CreateBuilder<PlayersControl>();
        if (input.YouControl)
        {
            bool canCopy = input.JoinAddress is not null && (input.DoorOpen || !input.YouHost);
            controls.Add(new PlayersControl(PlayersControlKind.CopyJoinAddress, CopyLabel, canCopy, canCopy ? CopyTip : CopyClosedTip));
            controls.Add(new PlayersControl(PlayersControlKind.SaveMatch, SaveLabel, false, SaveTip));
        }

        if (input.YouHost && !input.Dedicated)
        {
            controls.Add(input.DoorOpen
                ? new PlayersControl(PlayersControlKind.StopLettingIn, OpenToPlayersModel.CloseLabel, true, StopTip)
                : new PlayersControl(PlayersControlKind.OpenToPlayers, OpenToPlayersModel.OpenLabel, true, OpenTip));
        }

        return controls.ToImmutable();
    }
}
