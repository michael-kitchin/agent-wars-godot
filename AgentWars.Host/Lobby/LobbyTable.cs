using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Text;
using AgentWars.Host.Connections;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;

namespace AgentWars.Host.Lobby;

/// <summary>The seats of a lobby and the rules for changing them.</summary>
/// <remarks>
/// <para>Purpose: Keeps who holds each seat, which home each picked and what commander leads each AI seat, and checks every change against the map and the others.</para>
/// <para>When to use: One for each lobby. Only the lobby's own loop calls it.</para>
/// <para>Expected outcome: Each method returns null when it made the change, or the rejection to send. A rejected change leaves the table as it was.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="content">What the lobby starts with.</param>
/// <param name="register">The players of the run, whose tokens follow their seats.</param>
internal sealed class LobbyTable(LobbyContent content, PlayerRegister register)
{
    /// <summary>The longest name of a commander.</summary>
    private const int MaxCommanderName = 40;

    /// <summary>The longest model name.</summary>
    private const int MaxModel = 100;

    /// <summary>The state of one seat.</summary>
    private sealed class Row
    {
        /// <summary>Who plays the seat.</summary>
        public LobbySeatKind Kind { get; set; }

        /// <summary>The home that was picked, or null.</summary>
        public string? Home { get; set; }

        /// <summary>The name an AI seat is shown with.</summary>
        public string CommanderName { get; set; } = string.Empty;

        /// <summary>The model of an AI seat.</summary>
        public string? Model { get; set; }

        /// <summary>A name that the settings file fixed.</summary>
        public string? FixedName { get; init; }

        /// <summary>A home that the settings file fixed.</summary>
        public string? FixedHome { get; init; }

        /// <summary>Whether the seat was out when the match was saved.</summary>
        public bool KnockedOut { get; init; }

        /// <summary>The host player's own client when it holds the seat.</summary>
        public ClientConnection? Local { get; set; }

        /// <summary>Whether the host player gave the seat to the AI after a load.</summary>
        public bool HandedToAi { get; set; }
    }

    /// <summary>The rows, one for each seat.</summary>
    private readonly List<Row> _rows = [.. content.Seats.Select(spec => new Row { Kind = spec.Kind, Home = spec.Home, CommanderName = spec.CommanderName, Model = spec.Model, FixedName = spec.FixedName, FixedHome = spec.FixedHome, KnockedOut = spec.KnockedOut })];

    /// <summary>The map that the match is played on.</summary>
    public MapSummary Map { get; private set; } = content.Map;

    /// <summary>The options as the host last sent them, before the battles default is applied.</summary>
    private LobbySettings _settings = content.Settings;

    /// <summary>Whether the host chose the human battles option, so that the seats no longer change it.</summary>
    private bool _battlesPicked = content.BattlesPicked || content.Loaded;

    /// <summary>Whether the host chose the human battles option.</summary>
    public bool BattlesPicked => _battlesPicked;

    /// <summary>The options of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The human battles option follows the seats until the host picks a value: every battle when no AI seat plays, otherwise battles against AI only.</para>
    /// <para>When to use: Whenever the options are shown or the match starts.</para>
    /// <para>Expected outcome: The host's options, with the default of the battles option while nobody picked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LobbySettings Settings => _battlesPicked ? _settings : _settings with { Battles = HumanBattleDefault.For(_rows.All(row => row.Kind != LobbySeatKind.Ai)) };

    /// <summary>The name of the host player's own client.</summary>
    public string HostName { get; private set; } = content.HostName;

    /// <summary>Whether the host has no player of its own.</summary>
    public bool Dedicated => content.Dedicated;

    /// <summary>Whether the lobby is that of a saved match.</summary>
    public bool Loaded => content.Loaded;

    /// <summary>Lists the seats as the rules read them.</summary>
    /// <remarks>
    /// <para>Purpose: One copy for the checks and for the state that is sent.</para>
    /// <para>When to use: Whenever the lobby changed or a player connected or dropped.</para>
    /// <para>Expected outcome: Each seat with its holder and its effective home.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SeatView> Views()
    {
        IReadOnlyList<PlayerSnapshot> players = register.Players();
        var views = ImmutableArray.CreateBuilder<SeatView>(_rows.Count);
        for (int index = 0; index < _rows.Count; index++)
        {
            Row row = _rows[index];
            views.Add(new SeatView { Number = index + 1, Kind = row.Kind, HomeId = row.FixedHome ?? row.Home, Holder = HolderOf(index + 1, row, players), KnockedOut = row.KnockedOut, HandedToAi = row.HandedToAi, FixedName = row.FixedName, HomeFixed = row.FixedHome is not null, CommanderName = row.CommanderName, Model = row.Model });
        }

        return views.MoveToImmutable();
    }

    /// <summary>Finds the seat that a client holds.</summary>
    /// <remarks>
    /// <para>Purpose: Several requests act on the sender's own seat.</para>
    /// <para>When to use: By the request handlers.</para>
    /// <para>Expected outcome: The seat number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public int? SeatOf(ClientConnection client)
    {
        if (client.PlayerId is { } player)
        {
            return register.SeatOf(player) is { } seat ? seat.Number : null;
        }

        int index = _rows.FindIndex(row => ReferenceEquals(row.Local, client));
        return index < 0 ? null : index + 1;
    }

    /// <summary>Takes an open seat for a client.</summary>
    /// <remarks>
    /// <para>Purpose: A player picks a seat in the lobby, and a registered player is given the token that keeps it.</para>
    /// <para>When to use: On a take-seat request.</para>
    /// <para>Expected outcome: The client holds the seat, or a rejection says why not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    /// <param name="seat">The seat number.</param>
    public RequestRejected? Take(ClientConnection client, int seat)
    {
        if (RowAt(seat) is not { } row)
        {
            return new RequestRejected(RejectionReason.UnknownSeat, "There is no such seat.");
        }

        if (row.Kind != LobbySeatKind.Human)
        {
            return new RequestRejected(RejectionReason.SeatNotHuman, "That seat is not for a person.");
        }

        if (SeatOf(client) is not null)
        {
            return new RequestRejected(RejectionReason.AlreadySeated, "You hold a seat already.");
        }

        if (row.Local is not null || register.HolderOf(new SeatId(seat)) is not null)
        {
            return new RequestRejected(RejectionReason.SeatTaken, "Somebody holds that seat.");
        }

        if (client.PlayerId is not { } player)
        {
            row.Local = client;
            return null;
        }

        if (!register.TryTakeSeat(player, new SeatId(seat), out byte[]? token))
        {
            return new RequestRejected(RejectionReason.SeatKept, "That seat is kept for somebody.");
        }

        if (token is not null)
        {
            client.Send(new SeatToken(new SeatId(seat), token));
        }

        return null;
    }

    /// <summary>Gives up the seat that a client holds.</summary>
    /// <remarks>
    /// <para>Purpose: A player who changes their mind opens the seat to others, and the token ends.</para>
    /// <para>When to use: On a leave-seat request, and when the host player's client drops.</para>
    /// <para>Expected outcome: The seat is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public RequestRejected? Leave(ClientConnection client)
    {
        if (SeatOf(client) is not { } seat)
        {
            return new RequestRejected(RejectionReason.NoSeat, "You hold no seat.");
        }

        Evict(seat);
        return null;
    }

    /// <summary>Picks the home of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Homes belong to the map and are unique, and a settings file may fix a seat's home.</para>
    /// <para>When to use: On a home request. The holder may pick for the seat they hold, and the host player for any seat.</para>
    /// <para>Expected outcome: The home is kept, or a rejection says why not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The sender.</param>
    /// <param name="seat">The seat, or 0 for the sender's own.</param>
    /// <param name="homeId">The home, or null to clear it.</param>
    /// <param name="isHost">Whether the sender is the host player.</param>
    public RequestRejected? SetHome(ClientConnection client, int seat, string? homeId, bool isHost)
    {
        int target = seat == 0 ? SeatOf(client) ?? 0 : seat;
        if (RowAt(target) is not { } row)
        {
            return new RequestRejected(RejectionReason.UnknownSeat, "There is no such seat.");
        }

        if (SeatOf(client) != target && !isHost)
        {
            return Refuse("Only the player who holds a seat picks its home.");
        }

        if (row.FixedHome is not null || row.Kind == LobbySeatKind.Closed || content.Loaded)
        {
            return Refuse("The home of that seat is fixed.");
        }

        if (homeId is not null && !Map.Homes.Any(home => string.Equals(home.Id, homeId, StringComparison.Ordinal)))
        {
            return Refuse("That home is not on this map.");
        }

        if (homeId is not null && _rows.Where(other => !ReferenceEquals(other, row)).Any(other => string.Equals(other.FixedHome ?? other.Home, homeId, StringComparison.Ordinal)))
        {
            return Refuse("Another seat has that home.");
        }

        row.Home = homeId;
        return null;
    }

    /// <summary>Changes the name that a player is shown with.</summary>
    /// <remarks>
    /// <para>Purpose: The name is cleaned as a nickname is.</para>
    /// <para>When to use: On a name request.</para>
    /// <para>Expected outcome: The register or the host player's name has the new name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The sender.</param>
    /// <param name="name">The name that was sent.</param>
    public RequestRejected? Rename(ClientConnection client, string name)
    {
        string cleaned = Nicknames.Normalize(name);
        if (cleaned.Length == 0)
        {
            return Refuse("A name needs at least one letter or digit.");
        }

        if (client.PlayerId is { } player)
        {
            register.Rename(player, cleaned);
        }
        else
        {
            HostName = cleaned;
        }

        return null;
    }

    /// <summary>Gives the name that a client writes chat with.</summary>
    /// <remarks>
    /// <para>Purpose: Chat lines name their writer.</para>
    /// <para>When to use: By the chat.</para>
    /// <para>Expected outcome: The player's name, or the host player's.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public string NameOf(ClientConnection client) =>
        client.PlayerId is { } player ? register.Players().FirstOrDefault(snapshot => snapshot.Id == player)?.Name ?? "Player" : HostName;

    /// <summary>Changes who plays a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The host player opens, closes and hands out seats. A player who holds the seat loses it, and only after the host confirmed.</para>
    /// <para>When to use: On a seat-kind request.</para>
    /// <para>Expected outcome: The seat has the new kind, or a rejection says why not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="kind">The new kind.</param>
    /// <param name="confirmed">Whether the sender confirmed that a holder loses the seat.</param>
    public RequestRejected? SetKind(int seat, LobbySeatKind kind, bool confirmed)
    {
        if (RowAt(seat) is not { } row || !Enum.IsDefined(kind))
        {
            return new RequestRejected(RejectionReason.UnknownSeat, "There is no such seat.");
        }

        if (content.Loaded && (kind != LobbySeatKind.Ai || row.Kind != LobbySeatKind.Human))
        {
            return Refuse("The seats of a saved match can only be given to the AI.");
        }

        if (kind == row.Kind)
        {
            return null;
        }

        if (kind != LobbySeatKind.Closed && row.Kind == LobbySeatKind.Closed && _rows.Count(other => other.Kind != LobbySeatKind.Closed) >= Map.MaxSides)
        {
            return Refuse(string.Create(CultureInfo.InvariantCulture, $"This map takes at most {Map.MaxSides} sides."));
        }

        if (HolderNames(seat) is { Length: > 0 } holders && !confirmed)
        {
            return Confirmation(string.Create(CultureInfo.InvariantCulture, $"{string.Join(", ", holders)} would lose seat {seat}."));
        }

        Evict(seat);
        row.Kind = kind;
        row.HandedToAi = content.Loaded;
        row.Home = kind == LobbySeatKind.Human ? row.Home : null;
        if (kind == LobbySeatKind.Ai && row.CommanderName.Length == 0)
        {
            row.CommanderName = "Built-in commander";
        }

        return null;
    }

    /// <summary>Names the commander of an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: The host player chooses a name and a model. A key never travels in a lobby message.</para>
    /// <para>When to use: On a commander request.</para>
    /// <para>Expected outcome: The name and model are kept. An empty name is kept as empty, because the commander panel sends one for the default nickname, and the seat's row then reads as an AI commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="name">The name, which may be empty.</param>
    /// <param name="model">The model, or null.</param>
    public RequestRejected? SetCommander(int seat, string name, string? model)
    {
        if (content.Loaded)
        {
            return Refuse("A saved match keeps its commanders.");
        }

        if (RowAt(seat) is not { } row || row.Kind != LobbySeatKind.Ai)
        {
            return Refuse("That seat has no commander to name.");
        }

        if (name is null || (name.Length > 0 && !IsPlain(name, MaxCommanderName)) || (model is not null && !IsPlain(model, MaxModel)))
        {
            return Refuse("The commander's name or model is not text that can be used.");
        }

        row.CommanderName = name.Trim();
        row.Model = string.IsNullOrWhiteSpace(model) ? null : model.Trim();
        return null;
    }

    /// <summary>Changes the options of the match.</summary>
    /// <remarks>
    /// <para>Purpose: Every value must be one that the match offers.</para>
    /// <para>When to use: On an options request, in a lobby of a new match.</para>
    /// <para>Expected outcome: The options are kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The new options.</param>
    public RequestRejected? SetSettings(LobbySettings settings)
    {
        if (content.Loaded || settings is null || !settings.IsOffered())
        {
            return new RequestRejected(RejectionReason.InvalidOptions, "Those options are not offered.");
        }

        _battlesPicked |= settings.Battles != Settings.Battles;
        _settings = settings;
        return null;
    }

    /// <summary>Changes the map.</summary>
    /// <remarks>
    /// <para>Purpose: Homes belong to a map, so every seat is opened, and nobody may be left without the map they need.</para>
    /// <para>When to use: On a map request, in a lobby of a new match.</para>
    /// <para>Expected outcome: The map changes and every seat is open and without a home, or a rejection says who would lose a seat or who lacks the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The new map.</param>
    /// <param name="confirmed">Whether the sender confirmed that holders lose their seats.</param>
    public RequestRejected? SetMap(MapSummary map, bool confirmed)
    {
        if (content.Loaded)
        {
            return Refuse("The map of a saved match cannot change.");
        }

        if (_rows.Count(row => row.Kind != LobbySeatKind.Closed) > map.MaxSides)
        {
            return Refuse(string.Create(CultureInfo.InvariantCulture, $"That map takes at most {map.MaxSides} sides."));
        }

        foreach (PlayerSnapshot player in register.Players().Where(candidate => candidate.Connected))
        {
            if (!register.HasMap(player.Id, map.Id))
            {
                return Refuse(RefusalTexts.For(new Refused(RefusalReason.MissingMap, 0, string.Empty, map.Id), 0, string.Empty));
            }
        }

        // The host player asks for the change, so only the other players are named and asked about.
        string[] holders = [.. Enumerable.Range(1, _rows.Count).Select(seat => RowAt(seat) is { } row ? HolderOf(seat, row, register.Players()) : null).OfType<HolderView>().Where(holder => holder.PlayerId is not null).Select(holder => holder.Name)];
        if (holders.Length > 0 && !confirmed)
        {
            return Confirmation($"Changing the map opens every seat. {string.Join(", ", holders)} would lose {Counted.Word(holders.Length, "their seat", "their seats")} and would have to take one again.");
        }

        for (int seat = 1; seat <= _rows.Count; seat++)
        {
            Evict(seat);
            _rows[seat - 1].Home = null;
        }

        Map = map;
        return null;
    }

    /// <summary>Opens a seat and ends its player's token.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving, a release, a removal and a change of the seat all end a hold the same way.</para>
    /// <para>When to use: By this table and by the host's release and removal.</para>
    /// <para>Expected outcome: The seat has no holder, and a registered player keeps no seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public void Evict(int seat)
    {
        if (RowAt(seat) is not { } row)
        {
            return;
        }

        row.Local = null;
        if (register.HolderOf(new SeatId(seat)) is { } player)
        {
            register.EndToken(player);
        }
    }

    /// <summary>Gives the names of the players who hold a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The text of a confirmation names who would lose out.</para>
    /// <para>When to use: By the changes that need confirming.</para>
    /// <para>Expected outcome: Zero or one name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public string[] HolderNames(int seat) =>
        RowAt(seat) is { } row && HolderOf(seat, row, register.Players()) is { } holder ? [holder.Name] : [];

    /// <summary>Frees the seat of a host player's client that dropped.</summary>
    /// <remarks>
    /// <para>Purpose: A client of this process that is gone holds nothing.</para>
    /// <para>When to use: When the host player's client drops.</para>
    /// <para>Expected outcome: The seat is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="client">The client.</param>
    public void ForgetLocal(ClientConnection client)
    {
        foreach (Row row in _rows.Where(row => ReferenceEquals(row.Local, client)))
        {
            row.Local = null;
        }
    }

    /// <summary>Finds a row by seat number.</summary>
    /// <param name="seat">The seat number from 1.</param>
    private Row? RowAt(int seat) => seat >= 1 && seat <= _rows.Count ? _rows[seat - 1] : null;

    /// <summary>Finds who holds a seat.</summary>
    /// <param name="seat">The seat number.</param>
    /// <param name="row">Its row.</param>
    /// <param name="players">The register's players.</param>
    private HolderView? HolderOf(int seat, Row row, IReadOnlyList<PlayerSnapshot> players)
    {
        if (row.Kind != LobbySeatKind.Human)
        {
            return null;
        }

        if (row.Local is not null)
        {
            return new HolderView(row.FixedName ?? HostName, true, null, PersonIf(row, HostName));
        }

        PlayerSnapshot? kept = players.FirstOrDefault(player => player.Seat == new SeatId(seat) && player.HasToken);
        return kept is null ? null : new HolderView(row.FixedName ?? kept.Name, kept.Connected, kept.Id, PersonIf(row, kept.Name));
    }

    /// <summary>Gives the person's own name when the seat shows its side's saved name instead.</summary>
    /// <param name="row">The seat's row.</param>
    /// <param name="person">The name the person signed in with.</param>
    private static string? PersonIf(Row row, string person) =>
        row.FixedName is { } side && !string.Equals(side, person, StringComparison.Ordinal) ? person : null;

    /// <summary>Tells whether a text is plain enough to keep.</summary>
    /// <param name="text">The text.</param>
    /// <param name="limit">The most characters.</param>
    private static bool IsPlain(string text, int limit) => !string.IsNullOrWhiteSpace(text) && text.Length <= limit && !text.Any(char.IsControl);

    /// <summary>Makes the rejection for a refused change.</summary>
    /// <param name="text">The sentence.</param>
    private static RequestRejected Refuse(string text) => new(RejectionReason.LobbyRefused, text);

    /// <summary>Makes the rejection that asks for a confirmation.</summary>
    /// <param name="text">The sentence.</param>
    private static RequestRejected Confirmation(string text) => new(RejectionReason.NeedsConfirmation, text);
}
