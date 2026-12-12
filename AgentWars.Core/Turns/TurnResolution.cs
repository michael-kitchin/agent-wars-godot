using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.State;

namespace AgentWars.Core.Turns;

/// <summary>Resolves one turn of the stub game. A stand-in for the real rules' resolution.</summary>
/// <remarks>
/// <para>Purpose: Applies every seat's orders together, after one die roll that can stop all moves.</para>
/// <para>When to use: When every seat has committed or is a vacant human seat.</para>
/// <para>Expected outcome: The next state, with the turn number one higher.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TurnResolution
{
    /// <summary>The roll that brings a storm and stops every move.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the die matter, so a wrong or missing draw shows up in the result.</para>
    /// <para>When to use: Compared with each turn's roll.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int StormRoll = 1;

    /// <summary>The number of sides on the die.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a draw from 0 up to 1 into a roll.</para>
    /// <para>When to use: When the roll is computed.</para>
    /// <para>Expected outcome: 6, so rolls run from 1 to 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int DieSides = 6;

    /// <summary>Draws one roll, then applies all moves unless the roll is a storm.</summary>
    /// <remarks>
    /// <para>Purpose: The roll is drawn every turn, even when nobody moves, so the random sequence stays in step. Units keep their order.</para>
    /// <para>When to use: Once per turn, by the host only.</para>
    /// <para>Expected outcome: A new state with the roll recorded.</para>
    /// </remarks>
    /// <param name="state">The state to resolve.</param>
    /// <param name="envelopes">The committed orders, in seat order.</param>
    /// <param name="random">The host's random source.</param>
    /// <exception cref="ArgumentException">An envelope has a problem found by <see cref="OrderGuards"/>.</exception>
    public static GameState Resolve(GameState state, IEnumerable<OrderEnvelope> envelopes, IRandomSource random)
    {
        ImmutableArray<OrderEnvelope> committed = [.. envelopes];
        GameLog.Debug("Resolving turn {0} with {1} envelopes", state.TurnNumber, committed.Length);
        foreach (OrderEnvelope envelope in committed)
        {
            if (OrderGuards.FindProblem(state, envelope) is { } problem)
            {
                throw new ArgumentException($"Orders of {envelope.Seat} cannot be resolved: {problem}", nameof(envelopes));
            }
        }

        int roll = 1 + (int)Math.Floor(random.NextDouble() * DieSides);
        Dictionary<string, int> moves = roll == StormRoll
            ? []
            : committed.SelectMany(envelope => envelope.Orders).ToDictionary(order => order.UnitId, order => order.ToCell, StringComparer.Ordinal);
        ImmutableArray<GameUnit> units = [.. state.Units.Select(unit => moves.TryGetValue(unit.Id, out int cell) ? unit with { Cell = cell } : unit)];
        return state with { TurnNumber = state.TurnNumber + 1, Units = units, LastRoll = roll };
    }
}
