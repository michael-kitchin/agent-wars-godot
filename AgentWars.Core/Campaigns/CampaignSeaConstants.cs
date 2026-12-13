namespace AgentWars.Core.Campaigns;

/// <summary>The numbers of a campaign lift by sea.</summary>
/// <remarks>
/// <para>Purpose: Holds the numbers that the prompt text quotes.</para>
/// <para>When to use: Read by the prompt builders and, once ported, by the campaign and operation rules.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class CampaignSeaConstants
{
    /// <summary>The ratio of its force to the enemy near the target that a lift needs before it sails</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 1.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const double LiftForceRatio = 1.5;

    /// <summary>The turns within which enemy reinforcements count against a lift</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int LiftReinforcerWindowTurns = 3;

    /// <summary>The turns a target waits for a lift before it is dropped</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SeaLaunchWaitTurns = 10;

    /// <summary>The turns before a dropped target may be picked again</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SeaSkipTurns = 20;

    /// <summary>The turns that loading and landing add to the distance of a lift target</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 4.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SeaStepPenalty = 4;

    /// <summary>The turns after a cancelled lift in which no new lift launches</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the rules and prompt text.</para>
    /// <para>Expected outcome: 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int LiftCancelCooldownTurns = 10;

    /// <summary>The most sea steps that a city may be from the force to count as reachable by sea</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the sea rules.</para>
    /// <para>Expected outcome: 16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxSeaSteps = 16;

    /// <summary>The sea steps within which a stored sea target stays reachable</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the sea rules.</para>
    /// <para>Expected outcome: 30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SeaReachLimitSteps = 30;

    /// <summary>The most ports tested for a sea route</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the sea rules.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SeaPortLimit = 3;

    /// <summary>The most cities tested for a sea route</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the sea rules.</para>
    /// <para>Expected outcome: 16.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SeaCityTestLimit = 16;

    /// <summary>The most landing hexes tested for each port</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the sea rules.</para>
    /// <para>Expected outcome: 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int SeaLandingTestLimit = 3;

    /// <summary>The most land steps from a landing hex to the target</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the number in one place, as the reference does.</para>
    /// <para>When to use: Read by the sea rules.</para>
    /// <para>Expected outcome: 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int LiftLandingMaxSteps = 6;
}
