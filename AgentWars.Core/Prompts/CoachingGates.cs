using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Prompts;

/// <summary>The facts that decide which coaching text a commander reads.</summary>
/// <remarks>
/// <para>Purpose: Keeps every coaching gate of the reference in one place, so the text builders take one argument.</para>
/// <para>When to use: Built once for each consultation by the system prompt, and by tests.</para>
/// <para>Expected outcome: A record whose init properties default to off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record CoachingGates
{
    /// <summary>The loaded map's rules, which give ranges and costs.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the coaching quote numbers such as the missile range and the infantry cost of the map that is played.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleSystemPrompt"/> from the map profile; read by <see cref="StrategicCoachingText"/> for the missile and production bullets.</para>
    /// <para>Expected outcome: The rules of the map in play; never null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required MapRules Rules { get; init; }

    /// <summary>Whether the routing tools are listed.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the commander is told to copy Best Options or call <c>plan_route</c>, or to pick only from the adjacent-cell listing.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleSystemPrompt"/> from the tool flags; read by <see cref="OptionCopyText.CopyOrRoutingBullet"/>.</para>
    /// <para>Expected outcome: False writes the bullet that limits destinations to adjacent cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool PlanningEnabled { get; init; }

    /// <summary>Whether the seat may give standing orders.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the coaching about orderless units and leaving missions alone.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> from the tool flags, and false for a battle; read by <see cref="StrategicCoachingText"/>.</para>
    /// <para>Expected outcome: True adds the standing order bullets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool OrdersEnabled { get; init; }

    /// <summary>Whether the memory tools are listed.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the bullet that teaches how to use the memory slots.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> from the tool flags, and false for a battle; read by <see cref="StrategicCoachingText"/>.</para>
    /// <para>Expected outcome: True adds the memory bullet, worded for a campaign when <see cref="CampaignEnabled"/> is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool MemoryEnabled { get; init; }

    /// <summary>Whether the production tools are listed.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the production bullet, which only helps a commander that can build.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> from the tool flags, and false for a battle; read by <see cref="StrategicCoachingText"/>.</para>
    /// <para>Expected outcome: True adds the production bullet with the map's credit guidance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ProductionEnabled { get; init; }

    /// <summary>Whether the seat owns an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the air coaching and the air words of the routing and tempo bullets.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleSystemPrompt"/> from the seat's units; read by <see cref="StrategicCoachingText"/>, <see cref="BattleCoachingText"/> and <see cref="OptionCopyText"/>.</para>
    /// <para>Expected outcome: True adds the idle-air and airlift bullets, or their battle forms.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasAirUnits { get; init; }

    /// <summary>Whether the seat owns a naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the naval routing and sealift coaching.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleSystemPrompt"/> from the seat's units; read by <see cref="StrategicCoachingText"/> and <see cref="BattleCoachingText"/>.</para>
    /// <para>Expected outcome: True adds the naval bullets; the strategic text also adds them when <see cref="CanBuildNaval"/> is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasNavalUnits { get; init; }

    /// <summary>Whether the seat's home region shares a hex with another side's.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the bullet that explains a shared home in a region against region match.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> from the shared home hexes, and false for a battle; read by <see cref="StrategicCoachingText"/>.</para>
    /// <para>Expected outcome: True adds the shared home bullet when <see cref="IncludeScenarioWinPaths"/> is also on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HomeRegionsOverlap { get; init; }

    /// <summary>Whether the text names the win paths of a region against region match.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the win bullet and the scenario goals.</para>
    /// <para>When to use: Read by the coaching builders.</para>
    /// <para>Expected outcome: True in a region against region match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeScenarioWinPaths { get; init; }

    /// <summary>The urban share that knocks a home out, as a fraction.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the win bullet quote the percentage.</para>
    /// <para>When to use: Read by the win bullet.</para>
    /// <para>Expected outcome: A number such as 0.9, or null when the match has no share.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? ControlWinMinUrbanShare { get; init; }

    /// <summary>The number of sides in the match.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the free for all bullet from three sides.</para>
    /// <para>When to use: Read by the win bullets.</para>
    /// <para>Expected outcome: Two or more.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int SeatCount { get; init; }

    /// <summary>Whether the match ends at a turn limit.</summary>
    /// <remarks>
    /// <para>Purpose: Adds the turn limit sentence to the win bullet.</para>
    /// <para>When to use: Read by the win bullet.</para>
    /// <para>Expected outcome: True when the most city hexes wins at the limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TurnLimitVictory { get; init; }

    /// <summary>The seat's doctrine.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the doctrine block.</para>
    /// <para>When to use: Read by the context coaching.</para>
    /// <para>Expected outcome: A doctrine, balanced by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Doctrine Doctrine { get; init; } = Doctrine.Balanced;

    /// <summary>Whether the seat has a campaign.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the campaign rules and the campaign wording.</para>
    /// <para>When to use: Read by the coaching builders.</para>
    /// <para>Expected outcome: True when orders are on in a region against region match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CampaignEnabled { get; init; }

    /// <summary>Whether the seat may launch operations.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the operation rules.</para>
    /// <para>When to use: Read by the coaching builders.</para>
    /// <para>Expected outcome: True when orders are on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OperationsEnabled { get; init; }

    /// <summary>Whether the seat names a posture.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the posture rules.</para>
    /// <para>When to use: Read by the coaching builders.</para>
    /// <para>Expected outcome: True when orders are on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool PostureEnabled { get; init; }

    /// <summary>Whether the seat owns a missile.</summary>
    /// <remarks>
    /// <para>Purpose: Turns on the missile bullets.</para>
    /// <para>When to use: Read by the coaching builders.</para>
    /// <para>Expected outcome: True when the seat has a missile unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasMissileUnits { get; init; }

    /// <summary>Whether the seat may build a naval unit now.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the naval tool before the first ship exists.</para>
    /// <para>When to use: Read by the tools block.</para>
    /// <para>Expected outcome: True when a controlled city can build one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanBuildNaval { get; init; }

    /// <summary>Whether the seat may build a missile now.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the missile tool before the first one exists.</para>
    /// <para>When to use: Read by the tools block.</para>
    /// <para>Expected outcome: True when a controlled city can build one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanBuildMissile { get; init; }

    /// <summary>Whether the seat may raise mercenaries.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the mercenary tool.</para>
    /// <para>When to use: Read by the tools block.</para>
    /// <para>Expected outcome: True when production is on and the match has the mercenary economy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool MercenariesAvailable { get; init; }

    /// <summary>What the wording about messages and agreements depends on.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the coaching text, the campaign rules and the operation rules speak of messages and pacts.</para>
    /// <para>When to use: Read by the strategic context. Null writes the wording of a match without messages.</para>
    /// <para>Expected outcome: The gates of the seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TalkGates? Talk { get; init; }

    /// <summary>Whether the guidance is a battle's.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has its own context and guidance sections.</para>
    /// <para>When to use: Set for a consultation in a tactical battle.</para>
    /// <para>Expected outcome: False for the strategic guidance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Battle { get; init; }

    /// <summary>Whether the commander may set <c>exitBattle</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Only a battle between AI commanders that may end early teaches the exit.</para>
    /// <para>When to use: Set for a battle in which the answer has the field.</para>
    /// <para>Expected outcome: False leaves the exit bullet out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IncludeExitBattle { get; init; }

    /// <summary>What the rule block of messages says about the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Names the battle's agreement record and shot count in the block.</para>
    /// <para>When to use: Set for a battle in which the commander may talk.</para>
    /// <para>Expected outcome: Null outside a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleTalkWording? BattleTalk { get; init; }

    /// <summary>Whether the match plays with step losses.</summary>
    /// <remarks>
    /// <para>Purpose: A battle under step losses wears its units down at the end instead of removing the weakened ones.</para>
    /// <para>When to use: Set for a battle of a match with the option on.</para>
    /// <para>Expected outcome: False keeps the exit bullet's sentence about weakened units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool StepLosses { get; init; }
}
