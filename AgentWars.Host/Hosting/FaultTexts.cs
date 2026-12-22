namespace AgentWars.Host.Hosting;

/// <summary>The sentences that the lobby's players read when something went wrong on the host.</summary>
/// <remarks>
/// <para>Purpose: Each sentence says what happened to the player's request and that the host's log has the details, because the players of a game cannot read the host's log themselves.</para>
/// <para>When to use: In <see cref="HostedGame"/> and <see cref="DoorKeeper"/>, as the text of a rejected request.</para>
/// <para>Expected outcome: Fixed sentences that name no path, no address and no exception.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class FaultTexts
{
    /// <summary>What the clients of a lobby read after a fault in the lobby's own loop.</summary>
    public const string Lobby = "Something went wrong on the host, and the last change may not have been made. The host's log has the details.";

    /// <summary>What the clients of a lobby read when the match could not be built.</summary>
    public const string Start = "The match could not be started. Nothing was changed. The host's log has the details.";

    /// <summary>What the clients of a lobby read when a request to open or close the door failed.</summary>
    public const string Door = "The door could not be changed. The host's log has the details.";
}
