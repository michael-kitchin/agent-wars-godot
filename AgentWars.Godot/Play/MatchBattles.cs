using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;

namespace AgentWars.Godot.Play;

/// <summary>What a played match keeps for its tactical battles, apart from the battle host.</summary>
/// <remarks>
/// <para>Purpose: Owns the theater that says which map the panels belong to, and remembers the ID and beat of the newest battle view that arrived, so a message written in a battle is filed under its beat.</para>
/// <para>When to use: One for a played match. The match creates it, passes each update, calls <see cref="Process"/> and disposes it.</para>
/// <para>Expected outcome: The newest battle is known as soon as its view arrives, not when its scene shows it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchBattles : IDisposable
{
    /// <summary>Makes the owner of a match's battle state.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the theater on the world's input.</para>
    /// <para>When to use: When the match is built.</para>
    /// <para>Expected outcome: The world is the active map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="world">The world map's input.</param>
    public MatchBattles(MapInput world) => Theater = new PlayTheater(world);

    /// <summary>Says which map the panels, the callout and the Orders tab belong to.</summary>
    /// <remarks>
    /// <para>Purpose: Every host that reads the active map goes through it.</para>
    /// <para>When to use: Attach hosts once and read it later.</para>
    /// <para>Expected outcome: The same theater for the whole match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayTheater Theater { get; }

    /// <summary>The ID and beat of the newest battle view that arrived, or null.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the tag and the key of a battle's message.</para>
    /// <para>When to use: Read when a message is taken.</para>
    /// <para>Expected outcome: Null with no battle, after a battle ended, or when only a notice arrived.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (string Battle, int Beat)? Newest { get; private set; }

    /// <summary>Notes a battle update.</summary>
    /// <remarks>
    /// <para>Purpose: A view makes it the newest battle, and a notice alone clears it.</para>
    /// <para>When to use: When an update arrives, in the order of arrival.</para>
    /// <para>Expected outcome: <see cref="Newest"/> follows the updates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    public void Take(ClientUpdate update)
    {
        if (update is BattleArrived arrived)
        {
            Newest = arrived.View is { } view ? (view.Id, view.Beat) : null;
        }
    }

    /// <summary>Releases the theater's events.</summary>
    /// <remarks>
    /// <para>Purpose: Lets go of the world's input.</para>
    /// <para>When to use: When the match closes.</para>
    /// <para>Expected outcome: Nothing is forwarded afterwards.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose() => Theater.Dispose();
}
