using AgentWars.Core.Storage.Tables;

namespace AgentWars.Core.Storage;

/// <summary>The list of config groups.</summary>
/// <remarks>
/// <para>Purpose: Registers each group of <c>game_config</c> keys by one line, so later work adds a file and a line.</para>
/// <para>When to use: By <see cref="GameConfigTable"/>.</para>
/// <para>Expected outcome: The groups, in the order they write and read.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ConfigGroups
{
    /// <summary>Gets the groups.</summary>
    /// <remarks>
    /// <para>Purpose: One line for each group.</para>
    /// <para>When to use: By <see cref="GameConfigTable"/>.</para>
    /// <para>Expected outcome: The same list each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<IConfigGroup> All { get; } =
    [
        new MatchSettingsConfig(),
        new BonusConfig(),
        new ResultConfig(),
        new UnitSequenceConfig(),
        new QueuePauseConfig(),
        new OriginDetailConfig(),
        new HireNumberConfig(),
        new TurnReportConfig(),
        new CommanderConfig(),
        new DiplomacyConfig(),
        new HumanOptionsConfig(),
        new AgreementLimitNoteConfig(),
        new BattleConfig(),
        new ChosenBattlesConfig(),
        new TurnPlansConfig(),
        new ConsultBasisConfig(),
        new SightCueConfig(),
        new ServiceRecordConfig(),
    ];
}
