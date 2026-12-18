using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;

namespace AgentWars.Host.Sessions.Battles;

/// <summary>Holds the battles that were chosen and not yet fought, and starts them one after another.</summary>
/// <remarks>
/// <para>Purpose: Battles are fought in the order they were chosen, in the next turn's planning, and the waiting ones are part of what a match file holds.</para>
/// <para>When to use: One for each <see cref="BattleRunner"/>, which adds the chosen hexes. Only the session's loop calls it.</para>
/// <para>Expected outcome: Empty in a match with the battles off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match, whose state takes the battle that starts.</param>
/// <param name="map">The map.</param>
/// <param name="random">The random sources of the match.</param>
internal sealed class BattleQueue(HostedMatch match, GameMap map, IRandomSources random)
{
    /// <summary>The hexes of the battles that are still to be fought, in order.</summary>
    private readonly Queue<HexCell> _hexes = new();

    /// <summary>Tells whether no battle waits.</summary>
    /// <remarks>
    /// <para>Purpose: A waiting battle keeps the next turn's planning back.</para>
    /// <para>When to use: By <see cref="BattleRunner.Busy"/>.</para>
    /// <para>Expected outcome: False while a chosen battle has not started.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => _hexes.Count == 0;

    /// <summary>Gives the hexes of the waiting battles, in order.</summary>
    /// <remarks>
    /// <para>Purpose: The match file holds them.</para>
    /// <para>When to use: Before each write.</para>
    /// <para>Expected outcome: A copy, without the battle that is open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> Hexes => [.. _hexes];

    /// <summary>Adds a chosen battle at the end.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order in which the seats chose.</para>
    /// <para>When to use: When an offer is accepted.</para>
    /// <para>Expected outcome: The battle waits behind the earlier ones.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The hex to fight on.</param>
    public void Add(HexCell hex) => _hexes.Enqueue(hex);

    /// <summary>Replaces the waiting battles.</summary>
    /// <remarks>
    /// <para>Purpose: Takes over the battles that a match file holds.</para>
    /// <para>When to use: Once, when a session starts from a stored state.</para>
    /// <para>Expected outcome: The given hexes wait, and nothing starts yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexes">The hexes, in order.</param>
    public void Fill(ImmutableArray<HexCell> hexes)
    {
        Clear();
        foreach (HexCell hex in hexes.IsDefault ? [] : hexes)
        {
            Add(hex);
        }
    }

    /// <summary>Drops the waiting battles.</summary>
    /// <remarks>
    /// <para>Purpose: A match that ends leaves no battle waiting.</para>
    /// <para>When to use: When the match is ended at the host's turn limit.</para>
    /// <para>Expected outcome: Empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear() => _hexes.Clear();

    /// <summary>Starts the next waiting battle, if none is active.</summary>
    /// <remarks>
    /// <para>Purpose: Battles are fought one after another, in the next turn's planning.</para>
    /// <para>When to use: After the turn finishes, after a battle ends and after a load.</para>
    /// <para>Expected outcome: A battle that the core refuses is skipped. The state holds the battle that started, or none when nothing waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void StartNext()
    {
        while (match.State.Battle is null && _hexes.Count > 0 && !match.IsEnded)
        {
            HexCell hex = _hexes.Dequeue();
            BattleStartResult started = BattleSession.Start(map, match.State, hex, random);
            if (started.State is { } state)
            {
                match.Adopt(state);
                GameLog.Info("Battle {0} started", state.Battle?.Id);
                return;
            }

            GameLog.Info("The battle on {0} was not started: {1}", hex, started.Refusal);
        }

        if (match.IsEnded)
        {
            Clear();
        }
    }
}
