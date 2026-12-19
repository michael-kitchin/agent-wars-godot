using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>The requests that a player makes in the lobby before a match.</summary>
/// <remarks>
/// <para>Purpose: Gives the host and join screens one method for each thing a player may ask of the lobby, so no screen builds a message by hand. The host decides every one of them, and answers a refused one with a rejection that arrives as an update.</para>
/// <para>When to use: Through <see cref="SeatClient.Lobby"/>.</para>
/// <para>Expected outcome: Each method sends one request and returns when it is written. A closed connection drops the request without an error.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="send">Sends one message over the client's connection.</param>
public sealed class LobbyRequests(Func<ClientMessage, Task> send)
{
    /// <summary>Takes a human seat.</summary>
    /// <remarks>
    /// <para>Purpose: A player sits down at a seat that is open.</para>
    /// <para>When to use: When the player picks a seat row.</para>
    /// <para>Expected outcome: The lobby's state shows the player there, or a rejection arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number, from 1.</param>
    public Task TakeSeatAsync(int seat) => send(new LobbyTakeSeatRequest(seat));

    /// <summary>Gives up the player's seat.</summary>
    /// <remarks>
    /// <para>Purpose: A player stands up and the seat becomes open.</para>
    /// <para>When to use: When the player asks to leave the seat.</para>
    /// <para>Expected outcome: The seat is open in the next state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Task LeaveSeatAsync() => send(new LobbyLeaveSeatRequest());

    /// <summary>Picks a home for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: A player picks the home of their own seat, and the host's controller picks any seat's.</para>
    /// <para>When to use: When the player picks a home.</para>
    /// <para>Expected outcome: The state shows the home, or a rejection arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number, from 1.</param>
    /// <param name="homeId">The home's ID, or null to leave it to the host.</param>
    public Task PickHomeAsync(int seat, string? homeId) => send(new LobbyHomeRequest(seat, homeId));

    /// <summary>Changes the player's name.</summary>
    /// <remarks>
    /// <para>Purpose: The name shown beside the seat and in the chat.</para>
    /// <para>When to use: When the player edits the name.</para>
    /// <para>Expected outcome: The host cleans the name and the state shows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    public Task RenameAsync(string name) => send(new LobbyNameRequest(name));

    /// <summary>Writes a line in the lobby's chat.</summary>
    /// <remarks>
    /// <para>Purpose: Players talk before the match.</para>
    /// <para>When to use: When the player sends a line.</para>
    /// <para>Expected outcome: Every player reads the line, or a rejection says that it was too long or too fast.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The line.</param>
    public Task ChatAsync(string text) => send(new LobbyChatRequest(text));

    /// <summary>Asks to start the match.</summary>
    /// <remarks>
    /// <para>Purpose: The player in control starts the match, with a confirmation when seats are empty.</para>
    /// <para>When to use: When the player presses Start.</para>
    /// <para>Expected outcome: A match-starting update arrives, or a rejection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="confirmed">Whether the player confirmed a start with empty seats.</param>
    public Task StartAsync(bool confirmed = false) => send(new LobbyStartRequest(confirmed));

    /// <summary>Picks the map.</summary>
    /// <remarks>
    /// <para>Purpose: The player in control chooses where the match is played.</para>
    /// <para>When to use: When the player picks a map.</para>
    /// <para>Expected outcome: The state names the map, with the seats that no longer fit asking for a confirmation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mapId">The map's ID.</param>
    /// <param name="confirmed">Whether the player confirmed the loss of seats.</param>
    public Task PickMapAsync(string mapId, bool confirmed = false) => send(new LobbyMapRequest(mapId, confirmed));

    /// <summary>Changes what a seat is.</summary>
    /// <remarks>
    /// <para>Purpose: The player in control turns a seat into a human seat, an AI seat, an open seat or a closed one.</para>
    /// <para>When to use: When the player changes a seat row.</para>
    /// <para>Expected outcome: The state shows the kind, or a rejection arrives.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number, from 1.</param>
    /// <param name="becomes">The new kind.</param>
    /// <param name="confirmed">Whether the player confirmed the removal of a player.</param>
    public Task SetSeatKindAsync(int seat, LobbySeatKind becomes, bool confirmed = false) => send(new LobbySeatKindRequest(seat, becomes, confirmed));

    /// <summary>Names the commander of an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: The player in control picks the commander's name and model. The key never travels: the host uses its own.</para>
    /// <para>When to use: When the player edits an AI seat.</para>
    /// <para>Expected outcome: The state shows the commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat number, from 1.</param>
    /// <param name="name">The commander's name.</param>
    /// <param name="model">The model's ID, or null for a scripted commander.</param>
    public Task SetCommanderAsync(int seat, string name, string? model) => send(new LobbyCommanderRequest(seat, name, model));

    /// <summary>Changes the options of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The player in control sets the timer, the drop rules and the battle options.</para>
    /// <para>When to use: When the player changes an option row.</para>
    /// <para>Expected outcome: The state shows the options, or a rejection says that one is not offered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The options in full.</param>
    public Task SetOptionsAsync(LobbySettings settings) => send(new LobbyOptionsRequest(settings));

    /// <summary>Opens or closes the door to new players.</summary>
    /// <remarks>
    /// <para>Purpose: The host player decides whether other computers may join.</para>
    /// <para>When to use: When the player switches Open to players.</para>
    /// <para>Expected outcome: The state shows whether the door is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="open">Whether the door is open.</param>
    public Task OpenAsync(bool open) => send(new LobbyOpenRequest(open));
}
