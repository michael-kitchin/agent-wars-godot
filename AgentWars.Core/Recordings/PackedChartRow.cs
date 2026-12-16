namespace AgentWars.Core.Recordings;

/// <summary>One packed chart row of a recording.</summary>
/// <remarks>
/// <para>Purpose: Holds the type, the turn and the packed payload of a statistics, agreement, decision or losses row until <see cref="RecordingCharts"/> unpacks it. The bytes are dropped after the unpack.</para>
/// <para>When to use: Only inside the recording reader.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="RecordId">The row's number.</param>
/// <param name="Type">The row's type.</param>
/// <param name="TurnNumber">The row's turn.</param>
/// <param name="Bytes">The packed payload.</param>
internal sealed record PackedChartRow(long RecordId, string Type, int TurnNumber, byte[] Bytes);
