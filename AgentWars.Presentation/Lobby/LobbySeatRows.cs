using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Lobby;

/// <summary>Words the seat rows of the lobby and works out each row's controls.</summary>
/// <remarks>
/// <para>Purpose: Keeps the role rules of the seats in one place beside the words of the cells.</para>
/// <para>When to use: By <see cref="HostLobbyModel"/>.</para>
/// <para>Expected outcome: One row for each seat, in the host's order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbySeatRows
{
    /// <summary>What an AI seat with no model reads as.</summary>
    public const string ScriptedCommander = "Scripted commander";

    /// <summary>What an AI seat reads while its home is not set, because the host assigns it when the match starts.</summary>
    public const string AiHomeLater = "Assigned at the start";

    /// <summary>Builds the rows.</summary>
    /// <remarks>
    /// <para>Purpose: Words each seat for this client and decides what it may do there.</para>
    /// <para>When to use: Each time a lobby state arrives.</para>
    /// <para>Expected outcome: One row for each seat of the input.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The lobby.</param>
    public static ImmutableArray<LobbySeatRow> Of(LobbyInput input)
    {
        bool hasSeat = input.YourSeat is not null;
        return [.. input.Seats.Select(seat => RowOf(input, seat, hasSeat))];
    }

    private static LobbySeatRow RowOf(LobbyInput input, LobbySeatInput seat, bool hasSeat)
    {
        bool isYou = input.YourSeat == seat.Number;
        bool hostEdits = input.YouHost && !input.Dedicated;
        bool human = seat.Kind == LobbySeatKindInput.Human;
        bool held = human && seat.Presence != LobbyPresenceInput.Open && seat.PlayerName is not null;
        bool ownerCanEdit = isYou && held;
        var controls = new LobbySeatControls
        {
            CanTake = human && !held && !hasSeat,
            CanLeave = ownerCanEdit && !input.YouHost,
            CanPickHome = ownerCanEdit && !seat.HomeFixed && !input.Loaded,
            CanRename = ownerCanEdit && !seat.NameFixed,
            CanChangeKind = hostEdits && !input.Loaded && !isYou,
            CanHandToAi = hostEdits && input.Loaded && human && !isYou,
            CanSetCommander = hostEdits && seat.Kind == LobbySeatKindInput.Ai,
            CanRelease = input.YouControl && held && seat.Presence == LobbyPresenceInput.Away && !isYou,
            CanRemove = input.YouControl && held && !isYou,
        };
        (string status, SeatTone tone) = Status(seat, held);
        return new LobbySeatRow { Number = seat.Number, Player = PlayerCell(seat, isYou, held), IsYou = isYou, Seat = KindCell(seat, isYou && input.YouHost), Home = HomeCell(input, seat, held), Commander = CommanderCell(seat, isYou), Status = status, Tone = tone, Controls = controls, Closed = seat.Kind == LobbySeatKindInput.Closed };
    }

    private static string PlayerCell(LobbySeatInput seat, bool isYou, bool held) => seat.Kind switch
    {
        LobbySeatKindInput.Ai => string.IsNullOrWhiteSpace(seat.CommanderName) ? "AI commander" : seat.CommanderName,
        LobbySeatKindInput.Closed => "Closed seat",
        _ => held ? HeldCell(seat, isYou) : isYou ? "You" : "Open seat",
    };

    /// <summary>Names a held human seat: its side, with the person beside it when they differ, as the Players tab does.</summary>
    private static string HeldCell(LobbySeatInput seat, bool isYou)
    {
        string side = Nicknames.Normalize(seat.PlayerName) is { Length: > 0 } clean ? clean : "Player";
        string? person = Nicknames.Normalize(seat.PlayedBy) is { Length: > 0 } own && !string.Equals(own, side, StringComparison.Ordinal) ? own : null;
        return (isYou, person) switch
        {
            (true, not null) => $"{side}, played by you",
            (true, null) => "You",
            (false, not null) => $"{side}, played by {person}",
            _ => side,
        };
    }

    private static string KindCell(LobbySeatInput seat, bool isHost) => seat.Kind switch
    {
        LobbySeatKindInput.Ai => "AI",
        LobbySeatKindInput.Closed => "Closed",
        _ => isHost ? "Human (host)" : "Human",
    };

    private static string HomeCell(LobbyInput input, LobbySeatInput seat, bool held)
    {
        if (seat.Kind == LobbySeatKindInput.Closed || (seat.Kind == LobbySeatKindInput.Human && !held))
        {
            return "—";
        }

        if (seat.HomeId is null && seat.Kind == LobbySeatKindInput.Ai)
        {
            return AiHomeLater;
        }

        return seat.HomeId is null ? "Choosing…" : input.HomeNames.TryGetValue(seat.HomeId, out string? name) ? name : seat.HomeId;
    }

    private static string CommanderCell(LobbySeatInput seat, bool isYou) => seat.Kind switch
    {
        LobbySeatKindInput.Ai => seat.Model ?? ScriptedCommander,
        LobbySeatKindInput.Human when isYou => "Played by you",
        _ => string.Empty,
    };

    private static (string Text, SeatTone Tone) Status(LobbySeatInput seat, bool held) => seat.Kind switch
    {
        LobbySeatKindInput.Closed => ("Closed", SeatTone.Muted),
        LobbySeatKindInput.Ai => ("Ready", SeatTone.Ready),
        _ when seat.KnockedOut => ("Knocked out", SeatTone.Muted),
        _ when !held => ("Open", SeatTone.Muted),
        _ when seat.Presence == LobbyPresenceInput.Away => ("Away", SeatTone.Muted),
        _ when seat.HomeId is null => ("Picking region", SeatTone.Waiting),
        _ => ("Ready", SeatTone.Ready),
    };
}
