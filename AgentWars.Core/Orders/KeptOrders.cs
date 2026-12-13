using System.Collections.Immutable;

namespace AgentWars.Core.Orders;

/// <summary>The legal part of an order set and the reason for each dropped row.</summary>
/// <remarks>
/// <para>Purpose: The result of <see cref="OrderRules.KeepLegal"/>.</para>
/// <para>When to use: When an AI plan arrives.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Orders">The rows that stay.</param>
/// <param name="Problems">One reason for each dropped row, in the order they were found.</param>
public readonly record struct KeptOrders(OrderSet Orders, ImmutableArray<string> Problems);
