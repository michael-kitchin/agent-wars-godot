using System.Globalization;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Battles;

/// <summary>The identity of one battle.</summary>
/// <remarks>
/// <para>Purpose: The reference's battle id holds the clock, and the port's must not. Its seeds, notes and messages are keyed by this text.</para>
/// <para>When to use: When a battle starts, and wherever a note, a message or a seed names the battle.</para>
/// <para>Expected outcome: Text such as <c>tb-81263ffffffffff-4-1</c>: the hex, the strategic turn and the number of the battle in that turn. A comparison with the reference passes the reference's own id in.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Value">The id's text.</param>
public readonly record struct BattleId(string Value)
{
    /// <summary>Makes the id of a battle that starts now.</summary>
    /// <remarks>
    /// <para>Purpose: Two battles of one turn on one hex, after an exit, must not share an id.</para>
    /// <para>When to use: When a battle starts.</para>
    /// <para>Expected outcome: <c>tb-{hex}-{turn}-{number}</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hex">The strategic hex.</param>
    /// <param name="turn">The strategic turn.</param>
    /// <param name="number">The number of the battle in that turn, from 1.</param>
    public static BattleId For(HexCell hex, int turn, int number) => new(string.Create(CultureInfo.InvariantCulture, $"tb-{hex}-{turn}-{number}"));

    /// <inheritdoc />
    public override string ToString() => Value;
}
