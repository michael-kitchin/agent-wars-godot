using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Network;

/// <summary>What the results screen of a match between computers says and offers below the result.</summary>
/// <remarks>
/// <para>Purpose: After a network match every player stays connected. The host player may open the lobby of another match, and the guests wait for it. This holds those words and the one button, so the Godot strip only draws them.</para>
/// <para>When to use: Build with <see cref="Of"/> when the result shows and each frame that the connection may have ended.</para>
/// <para>Expected outcome: The sentence to show and whether the New match button shows, or null when there is nothing to say.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The sentence.</param>
/// <param name="HasNewMatch">Whether the New match button shows.</param>
/// <param name="OffersSetup">Whether the result panel may show its solo setup with the sentence, because the match cannot go on.</param>
public sealed record NetworkResultBar(string Text, bool HasNewMatch, bool OffersSetup = false)
{
    /// <summary>Works out the strip for a player.</summary>
    /// <remarks>
    /// <para>Purpose: The host player of a hosted game gets New match. A guest waits while the connection is open, and once it is gone for good reads one sentence that says why and what to do.</para>
    /// <para>When to use: When the result shows, and when the connection's state changes.</para>
    /// <para>Expected outcome: The strip, or null for a solo match. A guest whose connection ended gets the sentence of the cause, and the solo setup may show with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isNetwork">Whether the match was played between computers.</param>
    /// <param name="isHost">Whether this player hosts the game from the client.</param>
    /// <param name="ended">Why the connection to the host ended for good, or null while it is up.</param>
    public static NetworkResultBar? Of(bool isNetwork, bool isHost, ConnectionEndCause? ended)
    {
        if (!isNetwork)
        {
            return null;
        }

        if (ended is { } cause && !isHost)
        {
            return new NetworkResultBar(ResultEndText.Of(cause), false, true);
        }

        return isHost
            ? new NetworkResultBar("Everyone is still connected. New match opens the lobby again with the same seats and options.", true)
            : new NetworkResultBar("Waiting for the host to open the lobby of the next match. Leave from the game menu to go back to the title screen.", false);
    }

    /// <summary>Tells whether the result may offer the setup of another solo match below it.</summary>
    /// <remarks>
    /// <para>Purpose: The result panel doubles as the new-game screen. In a match between computers, New game there would leave the game and end it for every other player, so the panel keeps only the result while the strip below it offers the way on.</para>
    /// <para>When to use: Whenever the strip below a result shows or hides.</para>
    /// <para>Expected outcome: True when no strip is on offer, as after a solo match, or when the strip says the match cannot go on, as for a guest whose connection ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bar">The strip that shows now, or null for none.</param>
    public static bool OffersSoloSetup(NetworkResultBar? bar) => bar is null || bar.OffersSetup;
}
