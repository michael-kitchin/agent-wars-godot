using System.Collections.Immutable;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Panels;

/// <summary>One ship or air unit of the Transport tab.</summary>
/// <remarks>
/// <para>Purpose: A carrier with its slots, as one row of the reference's Transport tab.</para>
/// <para>When to use: In <see cref="TransportTabModel.Rows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Carrier">The ship or air unit.</param>
/// <param name="IsAir">Whether it is an air unit, which carries infantry only.</param>
/// <param name="Slots">Its slots, four for a ship and two for an air unit.</param>
/// <param name="DisabledReason">Why the choice lists are off at this hex, or null while they are on.</param>
public sealed record TransportRow(UnitId Carrier, bool IsAir, ImmutableArray<TransportSlotRow> Slots, string? DisabledReason);
