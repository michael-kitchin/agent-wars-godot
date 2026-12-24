namespace AgentWars.Presentation.Lobby;

/// <summary>One seat row of the lobby, worded.</summary>
/// <remarks>
/// <para>Purpose: The cells of the Seats table and the controls of the row.</para>
/// <para>When to use: Built by <see cref="HostLobbyModel.Of"/>.</para>
/// <para>Expected outcome: An immutable record. The number picks the flag, which the screen draws beside the name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record LobbySeatRow
{
    /// <summary>The seat's number.</summary>
    /// <remarks>
    /// <para>Purpose: Identifies the seat in the row's actions and picks the flag beside the player's name.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/> from <see cref="LobbySeatInput.Number"/>. The Godot client's <c>NetworkLobbyRows</c> draws its flag and sends it with Take, Release, Remove, a kind or a home, and the Godot client's <c>NetworkSeatTable</c> finds rows by it.</para>
    /// <para>Expected outcome: A seat number from 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Number { get; init; }

    /// <summary>The player cell: a side's name, You, the commander of an AI seat, Open seat or Closed seat.</summary>
    /// <remarks>
    /// <para>Purpose: Says who plays the seat.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>. The Godot client's <c>NetworkLobbyRows</c> draws it with a tip, and the Godot client's <c>NetworkSeatTable</c> names the player in the release and remove questions with it.</para>
    /// <para>Expected outcome: A held human seat shows its side's name, with <c>played by</c> and the person when they differ, or <c>You</c> for this client. An AI seat shows its commander's name or <c>AI commander</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Player { get; init; }

    /// <summary>Whether the seat is the one this client holds.</summary>
    /// <remarks>
    /// <para>Purpose: Marks this client's own row.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and read by the Godot client's <c>NetworkLobbyRows</c>, which draws the player cell in the semibold face when it is true.</para>
    /// <para>Expected outcome: True only for the row of <see cref="LobbyInput.YourSeat"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsYou { get; init; }

    /// <summary>The seat cell: Human (host), Human, AI or Closed.</summary>
    /// <remarks>
    /// <para>Purpose: Says what kind of seat it is when the kind cannot be changed here.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and drawn by the Godot client's <c>NetworkLobbyRows</c> as text when the row offers no kind drop-down.</para>
    /// <para>Expected outcome: <c>Human (host)</c> for the host player's own seat, otherwise <c>Human</c>, <c>AI</c> or <c>Closed</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Seat { get; init; }

    /// <summary>The home cell: the name of the seat's home region, or a note while it has none.</summary>
    /// <remarks>
    /// <para>Purpose: Says where the side starts when this client cannot pick the home.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and drawn by the Godot client's <c>NetworkLobbyRows</c> as text when the row offers no home picker.</para>
    /// <para>Expected outcome: The home's display name, or its id when the map is not installed. <c>Choosing…</c> while a held human seat has none, <see cref="LobbySeatRows.AiHomeLater"/> for an AI seat with none, and <c>—</c> for an open or closed seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Home { get; init; }

    /// <summary>The commander cell.</summary>
    /// <remarks>
    /// <para>Purpose: Says what leads an AI seat, or that this client plays its own seat.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and drawn muted by the Godot client's <c>NetworkLobbyRows</c> when the row has no commander button.</para>
    /// <para>Expected outcome: An AI seat's model id or <see cref="LobbySeatRows.ScriptedCommander"/>, <c>Played by you</c> for this client's own human seat, and empty otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Commander { get; init; }

    /// <summary>The status cell.</summary>
    /// <remarks>
    /// <para>Purpose: Says whether the seat is ready for the start.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>. The Godot client's <c>NetworkLobbyRows</c> draws it in the color of <see cref="Tone"/>, and the Godot client's <c>NetworkSeatTable</c> words the remove question by whether it reads <c>Away</c>.</para>
    /// <para>Expected outcome: <c>Ready</c>, <c>Picking region</c>, <c>Away</c>, <c>Open</c>, <c>Knocked out</c> or <c>Closed</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Status { get; init; }

    /// <summary>The color of the status cell.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the status color show at a glance which seats are ready and which still wait.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/> with <see cref="Status"/>, and read by the Godot client's <c>NetworkLobbyRows</c> to pick the color.</para>
    /// <para>Expected outcome: <see cref="SeatTone.Ready"/> for a ready seat, <see cref="SeatTone.Waiting"/> while a held seat picks its region, and <see cref="SeatTone.Muted"/> for the rest.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatTone Tone { get; init; }

    /// <summary>What this client may do with the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the role rules for the row, so the screen only reads flags.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>. The Godot client's <c>NetworkLobbyRows</c> and the Godot client's <c>NetworkSeatTable</c> enable the row's buttons, pickers and commander button by its flags.</para>
    /// <para>Expected outcome: A <see cref="LobbySeatControls"/> for this client and this seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required LobbySeatControls Controls { get; init; }

    /// <summary>Whether the seat is closed, so that the table leaves it out.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps closed seats in the model, for the counts and Add a seat, while the table shows only seats that play.</para>
    /// <para>When to use: Set by <see cref="LobbySeatRows.Of"/>, and read by the Godot client's <c>NetworkSeatTable</c>, which skips the row when it is true.</para>
    /// <para>Expected outcome: True for a seat of kind <see cref="LobbySeatKindInput.Closed"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Closed { get; init; }
}
