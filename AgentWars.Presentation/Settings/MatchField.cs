namespace AgentWars.Presentation.Settings;

/// <summary>One option that the Match tab can change during a match.</summary>
/// <remarks>
/// <para>Purpose: Names each option the host seat may change, so the edit, the rows and the requests agree on what a change is.</para>
/// <para>When to use: In <see cref="MatchOptionsDraft"/>, <see cref="MatchOptionsEdit"/> and the rows of <see cref="MatchTabModel"/>.</para>
/// <para>Expected outcome: One value for each option. The size, the starting month and the fog never change and have no value here.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum MatchField
{
    /// <summary>The victory rule.</summary>
    /// <remarks>
    /// <para>Purpose: Names the rule of the match.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Rule,

    /// <summary>The turn limit.</summary>
    /// <remarks>
    /// <para>Purpose: Names the limit of a turn-limit match.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TurnLimit,

    /// <summary>The origin bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Names the origin bonus.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Origin,

    /// <summary>The tech bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Names the tech bonus.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Tech,

    /// <summary>The terrain bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Names the terrain bonus.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Terrain,

    /// <summary>The weather bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Names the weather bonus.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Weather,

    /// <summary>Whether AI sides write to each other.</summary>
    /// <remarks>
    /// <para>Purpose: Names whether AI commanders write to each other.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AiMessages,

    /// <summary>The allowance for non-aggression agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Names the allowance for non-aggression.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NonAggression,

    /// <summary>The allowance for ceasefires in place.</summary>
    /// <remarks>
    /// <para>Purpose: Names the allowance for ceasefires in place.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    CeasefireInPlace,

    /// <summary>The allowance for no-entry zones.</summary>
    /// <remarks>
    /// <para>Purpose: Names the allowance for no-entry zones.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoEntryZone,

    /// <summary>The allowance for joint actions.</summary>
    /// <remarks>
    /// <para>Purpose: Names the allowance for joint actions.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    JointAction,

    /// <summary>The allowance for information sharing.</summary>
    /// <remarks>
    /// <para>Purpose: Names the allowance for information sharing.</para>
    /// <para>When to use: Wherever the option is read or set.</para>
    /// <para>Expected outcome: A distinct value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    InformationSharing,

    /// <summary>Whether sight cues are on. It is not a rule, so it goes with the options for messages.</summary>
    SightCues,

    /// <summary>The turn timer in minutes, with 0 for off. The host seat of a match between computers changes it.</summary>
    TurnTimer,

    /// <summary>What happens to the side of a player who drops. The host seat of a match between computers changes it.</summary>
    PlayerDrops,

    /// <summary>When a match pauses because no human is connected. The host seat of a match between computers changes it.</summary>
    PauseOnDisconnect,

    /// <summary>Which battles between AI sides an observer watches. Not a rule. The host seat, or the observer of a match with no human seat, changes it while it plans a turn.</summary>
    AiOnlyBattles,

    /// <summary>The most beats of an AI-only battle, with 0 for no limit. Locked while AI-only battles is None.</summary>
    BeatLimit,

    /// <summary>Which battles Ready offers to players. The host seat of a match between computers changes it.</summary>
    HumanBattles,

    /// <summary>The most beats of a battle between two players, with 0 for no limit. Shown while Battles offered is Every battle with a human.</summary>
    HumanBeatLimit,
}
