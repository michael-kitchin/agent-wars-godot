using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Watches whether the ships of an operation have stopped sailing.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>seaOperationStall.ts</c>: the ships' hexes are kept as a key, and the sail is stalled when the key has not changed for <see cref="OperationRules.SailStallTurns"/> turns.</para>
/// <para>When to use: By the transit and return phases.</para>
/// <para>Expected outcome: Static helpers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SeaOperationStall
{
    /// <summary>Writes the key of the hexes the ships are on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>shipHexKey</c>.</para>
    /// <para>When to use: By <see cref="Watch"/>.</para>
    /// <para>Expected outcome: The ship and hex texts joined, sorted by code unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="carriers">The ships.</param>
    /// <param name="facts">The facts of the step.</param>
    public static string ShipHexKey(IEnumerable<UnitId> carriers, OperationFacts facts)
    {
        ArgumentNullException.ThrowIfNull(carriers);
        ArgumentNullException.ThrowIfNull(facts);
        return string.Join(',', carriers.Select(ship => ship + "@" + (facts.UnitHex.TryGetValue(ship, out Geometry.HexCell hex) ? StoredText.Of(hex) : string.Empty)).Order(StringComparer.Ordinal));
    }

    /// <summary>Updates the sail watch of an operation.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>watchSail</c>. The watch is kept while the key is the same and starts again when it changes.</para>
    /// <para>When to use: Once per step of a sailing phase.</para>
    /// <para>Expected outcome: The watch and whether the ships have been still long enough.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operation">The operation.</param>
    /// <param name="facts">The facts of the step.</param>
    /// <param name="carriers">The ships that still sail.</param>
    public static (SailWatch Watch, bool Stalled) Watch(Operation operation, OperationFacts facts, IEnumerable<UnitId> carriers)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(facts);
        string key = ShipHexKey(carriers, facts);
        SailWatch watch = operation.SailWatch is { } prior && string.Equals(prior.ShipHexKey, key, StringComparison.Ordinal) ? prior : new SailWatch(key, facts.TurnNumber);
        return (watch, facts.TurnNumber - watch.SinceTurn >= OperationRules.SailStallTurns);
    }
}
