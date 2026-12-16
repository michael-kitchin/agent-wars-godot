namespace AgentWars.Core.Prompts;

/// <summary>The section titles of a prompt, as the reference writes them.</summary>
/// <remarks>
/// <para>Purpose: Gives every part of the prompt one wording for its titles.</para>
/// <para>When to use: Read by the prompt text builders and the tests.</para>
/// <para>Expected outcome: Constants. The titles of tactical battles and of messages are left out until those are ported.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SectionHeadings
{
    /// <summary>The title <c>Commander's Briefing</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Commander's Briefing</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CommandersBriefing = "Commander's Briefing";

    /// <summary>The title <c>Unit Status and Threats</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Unit Status and Threats</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string UnitStatusAndThreats = "Unit Status and Threats";

    /// <summary>The title <c>Attention Flags</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Attention Flags</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AttentionFlags = "Attention Flags";

    /// <summary>The title <c>Operational Map</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Operational Map</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OperationalMap = "Operational Map";

    /// <summary>The title <c>Best Options This Turn</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Best Options This Turn</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BestOptionsThisTurn = "Best Options This Turn";

    /// <summary>The title <c>Supplemental Hex Intelligence</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Supplemental Hex Intelligence</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string SupplementalHexIntelligence = "Supplemental Hex Intelligence";

    /// <summary>The title <c>Recent Turn Notes</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Recent Turn Notes</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RecentTurnNotes = "Recent Turn Notes";

    /// <summary>The title <c>Recent Beat Notes</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text of a battle's notes in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever the section of a battle's earlier beats is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Recent Beat Notes</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RecentBeatNotes = "Recent Beat Notes";

    /// <summary>The title <c>Production Status</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Production Status</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ProductionStatus = "Production Status";

    /// <summary>The title <c>Controlled Hex Queues</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Controlled Hex Queues</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ControlledHexQueues = "Controlled Hex Queues";

    /// <summary>The title <c>Paused Queues</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Paused Queues</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string PausedQueues = "Paused Queues";

    /// <summary>The title <c>Production Priorities</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Production Priorities</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ProductionPriorities = "Production Priorities";

    /// <summary>The title <c>Your Strategic Memory</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Your Strategic Memory</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StrategicMemory = "Your Strategic Memory";

    /// <summary>The title <c>Standing Order Status</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Standing Order Status</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StandingOrderStatus = "Standing Order Status";

    /// <summary>The title <c>Campaign Objective</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Campaign Objective</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CampaignObjective = "Campaign Objective";

    /// <summary>The title <c>Campaign Orders</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Campaign Orders</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CampaignOrders = "Campaign Orders";

    /// <summary>The title <c>Active Operations</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Active Operations</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Operations = "Active Operations";

    /// <summary>The title <c>Posture</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Posture</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Posture = "Posture";

    /// <summary>The title <c>Operation Options</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Operation Options</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OperationOptions = "Operation Options";

    /// <summary>The title <c>Campaign</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Campaign</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Campaign = "Campaign";

    /// <summary>The title <c>Operations</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Operations</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OperationRules = "Operations";

    /// <summary>The title <c>Postures</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Postures</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string PostureRules = "Postures";

    /// <summary>The title <c>Active Callbacks</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Active Callbacks</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ActiveCallbacks = "Active Callbacks";

    /// <summary>The title <c>Air Operations Status</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Air Operations Status</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AirOperationsStatus = "Air Operations Status";

    /// <summary>The title <c>Missile Forces</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Missile Forces</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MissileForces = "Missile Forces";

    /// <summary>The title <c>Mercenaries</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Mercenaries</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Mercenaries = "Mercenaries";

    /// <summary>The title <c>Naval Transport Status</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Naval Transport Status</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NavalTransportStatus = "Naval Transport Status";

    /// <summary>The title <c>Available Tools</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Available Tools</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AvailableTools = "Available Tools";

    /// <summary>The title <c>Scenario Objective (Required)</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Scenario Objective (Required)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ScenarioObjective = "Scenario Objective (Required)";

    /// <summary>The title <c>Reading the Briefing</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Reading the Briefing</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ReadingTheBriefing = "Reading the Briefing";

    /// <summary>The title <c>Scenario Progress</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Scenario Progress</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ScenarioProgress = "Scenario Progress";

    /// <summary>The title <c>Your Command</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Your Command</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string YourCommand = "Your Command";

    /// <summary>The title <c>Current Situation</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Current Situation</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CurrentSituation = "Current Situation";

    /// <summary>The title <c>Coordinates</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Coordinates</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Coordinates = "Coordinates";

    /// <summary>The title <c>Rules</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Rules</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Rules = "Rules";

    /// <summary>The title <c>Orders Guidance</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Orders Guidance</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OrdersGuidance = "Orders Guidance";

    /// <summary>The title <c>Strategic Context</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Strategic Context</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StrategicContext = "Strategic Context";

    /// <summary>The title <c>Battle Context</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text of a battle's context in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever the context section of a battle's system prompt is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Battle Context</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BattleContext = "Battle Context";

    /// <summary>The title <c>How to Use These Tools Effectively</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>How to Use These Tools Effectively</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ToolUsageGuidance = "How to Use These Tools Effectively";

    /// <summary>The title <c>Unit Roster</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Unit Roster</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string UnitRoster = "Unit Roster";

    /// <summary>The title <c>Response Format</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Response Format</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ResponseFormat = "Response Format";

    /// <summary>The title <c>Example Response</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Example Response</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ExampleResponse = "Example Response";

    /// <summary>The title <c>Units Without Standing Orders</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Units Without Standing Orders</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string UnitsWithoutStandingOrders = "Units Without Standing Orders";

    /// <summary>The title <c>Sides</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Sides</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Sides = "Sides";

    /// <summary>The title <c>Your Mercenaries</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Your Mercenaries</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string YourMercenaries = "Your Mercenaries";

    /// <summary>The title <c>Rehire Candidates</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Rehire Candidates</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RehireCandidates = "Rehire Candidates";

    /// <summary>The title <c>Raise Options</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the heading text in one place, because prompts and tests name it.</para>
    /// <para>When to use: Wherever a section or subsection heading is written or looked up.</para>
    /// <para>Expected outcome: The exact text <c>Raise Options</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RaiseOptions = "Raise Options";
}
