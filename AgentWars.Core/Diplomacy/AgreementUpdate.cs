using System.Collections.Immutable;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Diplomacy;

/// <summary>The fields a commander may change on an agreement it recorded.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>SideAgreementUpdate</c>.</para>
/// <para>When to use: When a reply keeps, changes or closes an agreement.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The agreement.</param>
/// <param name="Terms">The terms.</param>
/// <param name="Zone">The zone.</param>
/// <param name="EndTurn">The last turn.</param>
/// <param name="Status">The status.</param>
/// <param name="Intent">The intent.</param>
/// <param name="Reason">The reason.</param>
/// <param name="TurnNumber">The turn of the change.</param>
public sealed record AgreementUpdate(int Id, string Terms, ImmutableArray<HexCell> Zone, int EndTurn, AgreementStatus Status, AgreementIntent Intent, string Reason, int TurnNumber);
