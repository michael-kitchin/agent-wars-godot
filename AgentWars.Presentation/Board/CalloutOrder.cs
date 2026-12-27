using System.Collections.Immutable;

namespace AgentWars.Presentation.Board;

/// <summary>The order that the units of a stack are listed in.</summary>
/// <remarks>
/// <para>Purpose: The stack callout's rows and the layers of a piece are the same list, so they are ordered in one place.</para>
/// <para>When to use: Wherever the units of one hex are listed one by one.</para>
/// <para>Expected outcome: By side, with Neutral last, then by type and then by name.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static class CalloutOrder
{
    /// <summary>Orders units as the stack callout lists them.</summary>
    /// <param name="units">The units.</param>
    public static ImmutableArray<BoardUnit> Of(IEnumerable<BoardUnit> units)
    {
        ArgumentNullException.ThrowIfNull(units);
        return
        [
            .. units
                .OrderBy(unit => unit.Owner.Seat?.Number ?? int.MaxValue)
                .ThenBy(unit => unit.Type.ToString(), StringComparer.Ordinal)
                .ThenBy(unit => unit.Name, StringComparer.Ordinal),
        ];
    }
}
