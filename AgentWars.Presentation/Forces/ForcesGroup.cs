using System.Collections.Immutable;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Forces;

/// <summary>One unit type's group on the Forces tab.</summary>
/// <remarks>
/// <para>Purpose: A header with a count against the cap, and the rows that pass the filter and search.</para>
/// <para>When to use: Returned by <see cref="ForcesTabModel.Groups"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The unit type.</param>
/// <param name="Title">The type's name, such as "Infantry".</param>
/// <param name="CountText">"{fielded} of {cap}", where fielded leaves mercenaries out.</param>
/// <param name="Rows">The rows, in the chosen order.</param>
public sealed record ForcesGroup(UnitType Type, string Title, string CountText, ImmutableArray<ForcesTabRow> Rows);
