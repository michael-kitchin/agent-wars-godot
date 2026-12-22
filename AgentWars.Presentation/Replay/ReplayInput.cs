namespace AgentWars.Presentation.Replay;

/// <summary>Holds the facts that decide whether the replay of the port's own match may be turned on.</summary>
/// <remarks>
/// <para>Purpose: The client copies what it knows into this record, and <see cref="ReplayAvailability"/> decides.</para>
/// <para>When to use: Each time the game menu opens or the P key is pressed.</para>
/// <para>Expected outcome: A plain record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="InBattle">Whether a tactical battle is open.</param>
/// <param name="Resolving">Whether Ready or a beat is in flight or its playback runs.</param>
/// <param name="GuestAfterEnd">Whether this player is a guest of a match between computers and the match has ended.</param>
/// <param name="ReplayOn">Whether the replay is on.</param>
public sealed record ReplayInput(bool InBattle, bool Resolving, bool GuestAfterEnd, bool ReplayOn)
{
    /// <summary>Says whether a tactical battle is open for this client, whether it fights it or only watches.</summary>
    /// <remarks>
    /// <para>Purpose: Only a party has a battle input, so an observer or watcher who sees the battle would otherwise reach the replay of world turns inside it.</para>
    /// <para>When to use: When the client copies its facts into <see cref="InBattle"/>.</para>
    /// <para>Expected outcome: True when the party's input exists or the battle screen is open, opening or held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="partyInputExists">Whether the player's battle input exists.</param>
    /// <param name="battleScreenActive">Whether the battle screen is open, opening, or holds updates.</param>
    public static bool BattleIsOpen(bool partyInputExists, bool battleScreenActive) => partyInputExists || battleScreenActive;

    /// <summary>Gets a value saying that the battle scene is on screen for this client.</summary>
    /// <remarks>
    /// <para>Purpose: Inside a battle the replay steps through its beats, which only a client that shows the battle can do.</para>
    /// <para>When to use: Set by the client when it copies its facts.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ShowsBattle { get; init; }

    /// <summary>Gets a value saying that the battle on screen is busy.</summary>
    /// <remarks>
    /// <para>Purpose: The battle is opening, playing a beat, showing its result, holding updates that are not applied yet, or this client pressed Ready for the beat on screen.</para>
    /// <para>When to use: Set by the client when it copies its facts.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool BeatBusy { get; init; }
}
