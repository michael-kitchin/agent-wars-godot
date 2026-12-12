using System.Collections.Immutable;
using AgentWars.Core.Units;

namespace AgentWars.Core.Mercenaries;

/// <summary>One unit type that a hex can raise.</summary>
/// <remarks>
/// <para>Purpose: Gives the cost in production and the fee in credits of one unit.</para>
/// <para>When to use: In <see cref="HexHire"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The unit type.</param>
/// <param name="UnitCost">The unit's cost on the map being played, set against the hex's capacity.</param>
/// <param name="Fee">The fee in credits for one unit.</param>
/// <param name="Upkeep">One turn of upkeep.</param>
public readonly record struct RaiseOption(UnitType Type, int UnitCost, int Fee, int Upkeep);

/// <summary>A Neutral unit that a seat may rehire.</summary>
/// <remarks>
/// <para>Purpose: Gives the fee of taking the unit back.</para>
/// <para>When to use: In <see cref="HexHire"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The Neutral unit.</param>
/// <param name="Type">Its type.</param>
/// <param name="Fee">The fee in credits.</param>
/// <param name="Upkeep">One turn of upkeep.</param>
public readonly record struct RehireCandidate(UnitId Unit, UnitType Type, int Fee, int Upkeep);

/// <summary>What a seat may hire in one hex.</summary>
/// <remarks>
/// <para>Purpose: Holds why the hex is closed, why raising is closed, what can be raised and who can be rehired.</para>
/// <para>When to use: As the result of <see cref="HireRules.Evaluate"/>.</para>
/// <para>Expected outcome: An immutable value. A closed hex has no options and no candidates.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Blocked">The refusal that closes the whole hex, or null.</param>
/// <param name="RaiseBlocked">The refusal that closes raising only, or null.</param>
/// <param name="Capacity">What the hex can raise in a turn, in units' cost.</param>
/// <param name="RaiseOptions">The unit types that can be raised.</param>
/// <param name="Rehires">The Neutral units that can be rehired.</param>
public sealed record HexHire(string? Blocked, string? RaiseBlocked, int Capacity, ImmutableArray<RaiseOption> RaiseOptions, ImmutableArray<RehireCandidate> Rehires);
