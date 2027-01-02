using System.Collections.Immutable;

namespace AgentWars.Core.Recordings;

/// <summary>One row's compressed payload, as it lies in the file.</summary>
/// <remarks>
/// <para>Purpose: Keeps the bytes of a snapshot or a result in memory, still packed, so that the file can be closed and each turn unpacked only when it is needed.</para>
/// <para>When to use: In <see cref="PackedTurn"/>.</para>
/// <para>Expected outcome: An immutable pair.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="RecordId">The row's ID, which orders rows in file order.</param>
/// <param name="Bytes">The zlib-compressed JSON.</param>
internal sealed record PackedRow(long RecordId, byte[] Bytes);

/// <summary>What a recording holds for one strategic turn.</summary>
/// <remarks>
/// <para>Purpose: A turn with a battle has two or more snapshots. The first shows the turn as it began, and the newest shows it as it ended.</para>
/// <para>When to use: In <see cref="PackedRecording.Turns"/>.</para>
/// <para>Expected outcome: Both snapshots are the same row for a turn with one snapshot. <see cref="Results"/> are the strategic results recorded after this turn, in file order, which lead into the next turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn number of the rows.</param>
/// <param name="First">The first snapshot of the turn.</param>
/// <param name="Newest">The newest snapshot of the turn.</param>
/// <param name="Results">The strategic results of the turn.</param>
internal sealed record PackedTurn(int TurnNumber, PackedRow First, PackedRow Newest, ImmutableArray<PackedRow> Results)
{
    /// <summary>Gets the snapshots of the turn that come just before one of its battles, other than the first and the newest.</summary>
    /// <remarks>
    /// <para>Purpose: The step of a turn shows the map as it was when a battle that follows it began.</para>
    /// <para>When to use: By <see cref="RecordedBattles"/>.</para>
    /// <para>Expected outcome: Empty for most turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PackedRow> BeforeBattles { get; init; } = [];
}

/// <summary>The wanted rows of a recording, in memory.</summary>
/// <remarks>
/// <para>Purpose: The whole result of reading a recording file, which is closed by then.</para>
/// <para>When to use: By <c>MatchRecording</c>.</para>
/// <para>Expected outcome: At least one turn, in turn order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turns">The recorded strategic turns, oldest first.</param>
internal sealed record PackedRecording(ImmutableArray<PackedTurn> Turns)
{
    /// <summary>The packed rows of the charts: statistics, agreements, decisions and losses.</summary>
    /// <remarks>
    /// <para>Purpose: Carries them from the file to <see cref="RecordingCharts.Read"/>, which unpacks them into facts.</para>
    /// <para>When to use: While a recording opens.</para>
    /// <para>Expected outcome: Empty after the open, so no term or reason stays in memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PackedChartRow> ChartRows { get; init; } = [];

    /// <summary>The packed rows of the tactical battles.</summary>
    /// <remarks>
    /// <para>Purpose: Carries them from the file until the map is known and <see cref="RecordedBattles"/> can check them.</para>
    /// <para>When to use: While a recording opens and loads.</para>
    /// <para>Expected outcome: Empty for a recording with no battle, or whose battle rows could not be read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PackedBattle> Battles { get; init; } = [];
}

/// <summary>The rows of one recorded battle, still packed.</summary>
/// <remarks>
/// <para>Purpose: Keeps a battle's beats until the map is loaded.</para>
/// <para>When to use: In <see cref="PackedRecording.Battles"/>.</para>
/// <para>Expected outcome: The last snapshot and the last result of each beat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Turn">The strategic turn of its rows.</param>
/// <param name="Id">The battle's id.</param>
/// <param name="FirstRecordId">The ID of its first row, which is its place in the file.</param>
/// <param name="Snapshots">The snapshot of each beat, by beat number.</param>
/// <param name="Results">The result of each beat, by beat number.</param>
internal sealed record PackedBattle(int Turn, string Id, long FirstRecordId, ImmutableSortedDictionary<int, PackedRow> Snapshots, ImmutableSortedDictionary<int, PackedRow> Results);
