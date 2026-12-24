using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Memories;

namespace AgentWars.Core.Prompts;

/// <summary>The facts that decide which parts of the briefing guide are written.</summary>
/// <remarks>
/// <para>Purpose: Keeps the guide's gates in one place.</para>
/// <para>When to use: Built once for each consultation by the system prompt.</para>
/// <para>Expected outcome: A positional record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record BriefingGuideGates
{
    /// <summary>Whether the host wrote a precomputed briefing for this consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the map legend and the distance caveat, which explain parts of a briefing that only exists when the host wrote one.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleSystemPrompt"/>, which always sets it for a battle; read by <see cref="BriefingGuideText.Build"/>.</para>
    /// <para>Expected outcome: False leaves out the legend and the Distances and Intel Age part.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasPrecomputedBriefing { get; init; }

    /// <summary>The lines of the Distances and Intel Age part of the guide.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the caveat text, which differs with fog of war, so the guide does not need to know the match settings.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> from <see cref="BriefingDistanceCaveat.Lines"/>, and empty for a battle; read by <see cref="BriefingGuideText.Build"/>.</para>
    /// <para>Expected outcome: Joined with blank lines; an empty or default list leaves the part out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<string> DistanceCaveatLines { get; init; }

    /// <summary>Whether the guide writes the key to the Odds column of the Best Options table.</summary>
    /// <remarks>
    /// <para>Purpose: Explains Kill, Hurt and Loss only when the briefing has the table that uses them.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleSystemPrompt"/>, from whether a briefing was written; read by <see cref="BriefingGuideText.Build"/>.</para>
    /// <para>Expected outcome: True writes <see cref="BriefingGuideText.BestOptionsOddsLine"/> under its own heading.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IncludeOddsKey { get; init; }

    /// <summary>Whether the commander's memory tools are listed.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the part that explains the memory slots, which is useless without the tools.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleSystemPrompt"/>, from the tool flags and always false in a battle; read by <see cref="BriefingGuideText.Build"/>.</para>
    /// <para>Expected outcome: True writes the memory slot rules, except in a battle's guide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool MemoryEnabled { get; init; }

    /// <summary>Whether the seat owns an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the air operations rules and the airlift rule, which matter only to a seat with aircraft.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleSystemPrompt"/> from the seat's units; read by <see cref="BriefingGuideText.Build"/>.</para>
    /// <para>Expected outcome: True writes the air operations part and the airlift rule, in their battle form for a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasAirUnits { get; init; }

    /// <summary>Whether the seat owns a naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the sealift rule, which matters only to a seat with ships.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> and <see cref="AgentWars.Core.Battles.Briefing.BattleSystemPrompt"/> from the seat's units; read by <see cref="BriefingGuideText.Build"/>.</para>
    /// <para>Expected outcome: True writes the naval embark rule, or the battle sealift rule for a battle, under Transport.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasNavalUnits { get; init; }

    /// <summary>Whether the seat owns a missile.</summary>
    /// <remarks>
    /// <para>Purpose: Gates the opening line of the Missile Targets table.</para>
    /// <para>When to use: Set by <see cref="SystemPrompt"/> from the seat's units, and always false for a battle; read by <see cref="BriefingGuideText.Build"/>.</para>
    /// <para>Expected outcome: True writes <see cref="BriefingGuideText.MissileTargetsTableIntro"/>, except in a battle's guide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasMissileUnits { get; init; }

    /// <summary>Whether the guide is a battle's.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has its own legend, air rule and sealift rule, and no distance caveat, memory or missile part.</para>
    /// <para>When to use: Set for a consultation in a tactical battle.</para>
    /// <para>Expected outcome: False for the strategic guide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Battle { get; init; }
}

/// <summary>The Reading the Briefing section of the system prompt.</summary>
/// <remarks>
/// <para>Purpose: Teaches how to read the legend, the odds and the tables of the briefing.</para>
/// <para>When to use: Read by the system prompt.</para>
/// <para>Expected outcome: A static method and the texts it joins.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BriefingGuideText
{
    /// <summary>The glyph of an empty overlay cell.</summary>
    /// <remarks>
    /// <para>Purpose: Quotes the legend in the guide and draws the map.</para>
    /// <para>When to use: Read by the legend and the map.</para>
    /// <para>Expected outcome: A hyphen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string EmptyOverlayGlyph = "-";

    /// <summary>The line that explains the Best Options odds.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches Kill, Hurt and Loss.</para>
    /// <para>When to use: Read by the guide and the Best Options table.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BestOptionsOddsLine = "Odds is Kill, Hurt, and Loss for every listed unit taking part. Kill is the chance the defenders are wiped out. Hurt is the chance at least one hit lands, including a hit that only removes a fortification. Loss is the chance you lose a unit. An em dash is not a fight, or it could not be estimated.";

    /// <summary>The line that opens the Missile Targets table.</summary>
    /// <remarks>
    /// <para>Purpose: Says which hexes the table lists.</para>
    /// <para>When to use: Read by the guide and the missile section.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MissileTargetsTableIntro = "Best missile targets are explored enemy hexes that at least one of your missiles can reach.";

    /// <summary>The lines of the map legend.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the cell format of the operational map.</para>
    /// <para>When to use: Read by the guide.</para>
    /// <para>Expected outcome: Five lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string[] MapLegendLines =
    [
        "Each cell: top = hex code, bottom = terrain + overlay.",
        "Terrain: x = land, . = water.",
        $"Overlay: {EmptyOverlayGlyph} = nothing here, * = your units, ! = enemy units, including neutral garrisons, # = contested, ? = undiscovered intel.",
        "Features: A/a airport, S/s seaport, B/b both, U/u urban only; uppercase = your control.",
        "Each fenced block is one connected area. Odd rows in that block are indented one space. Use only hex codes from these blocks or the tables.",
    ];

    /// <summary>The legend lines of a battle's map.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's cells carry tactical codes and may show fortified cells.</para>
    /// <para>When to use: In the guide of a battle.</para>
    /// <para>Expected outcome: Five lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string[] BattleMapLegendLines =
    [
        "Each cell: top = tactical hex code, bottom = terrain + overlay.",
        "Terrain: x = land, . = water.",
        $"Overlay: {EmptyOverlayGlyph} = nothing here, * = your units, ! = enemy units, including neutral garrisons, # = contested.",
        "Features: A/a airport, S/s seaport, B/b both, U/u urban only, F/f fortified city cell (F = yours); uppercase = your control.",
        "Odd rows are indented one space. Use only hex codes from this map or tables.",
    ];

    /// <summary>The air rule of a battle's guide.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>TACTICAL_AIR_OPERATIONS_TABLE_RULES</c>.</para>
    /// <para>When to use: In the guide of a battle with an air sub-unit.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string BattleAirOperationsRules = string.Create(CultureInfo.InvariantCulture, $"Air rules (tactical): strikes and drops cover this battle footprint; ferry is one hop between intact airport cells; an air sub-unit carries up to {OptionCopyText.AirliftInfantryCapacity} infantry sub-units.");

    /// <summary>The sealift rule of a battle's guide.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>TACTICAL_SEALIFT_RULE</c>.</para>
    /// <para>When to use: In the guide of a battle with a naval sub-unit.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string BattleSealiftRule = $"Tactical sealift: 4 slots per naval sub-unit; infantry takes 1 and armor 2, so a naval sub-unit carries 4 infantry, 2 armor, or 1 armor and 2 infantry. Capacity Used in {SectionHeadings.NavalTransportStatus} counts slots. Debark before independent land marches.";

    /// <summary>The airlift rule of a battle's guide.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>AIRLIFT_RULE_TACTICAL</c>.</para>
    /// <para>When to use: In the guide of a battle with an air sub-unit.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string BattleAirliftRule = string.Create(CultureInfo.InvariantCulture, $"An air sub-unit carries up to {OptionCopyText.AirliftInfantryCapacity} infantry sub-units, boarded with embark (one row per sub-unit), unloaded with disembark or airDrops. A drop lands every infantry sub-unit aboard.");

    /// <summary>The air rules of the air operations table.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the ferry and strike ranges.</para>
    /// <para>When to use: Read by the guide.</para>
    /// <para>Expected outcome: Two paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string AirOperationsTableRules = "Air rules: an air unit ferries any distance by hopping controlled intact airports. Each hop is at most 4 hexes, or 2 into snow when the unit lacks the snow tag. It strikes and drops within 3 of its current airport. Ferry Destinations lists at most 8 nearest reachable airports; any other airport you control may be legal, and plan_route confirms the chain. One air action per unit per turn.\n\nCallback support: subscribe with event \"infrastructure_destroyed\" and parameters targetType plus the briefing hex code to be re-consulted after successful infra strikes.";

    /// <summary>The embark rule of the transport part.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches where and how much a ship loads.</para>
    /// <para>When to use: Read by the guide.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string NavalEmbarkRule = $"Embark: coastal, a land seaport with water or coast next to it (control not required), or a water seaport you control. Capacity: 4 slots per naval unit; infantry takes 1 and armor 2, so a ship carries 4 infantry, 2 armor, or 1 armor and 2 infantry. Capacity Used in {SectionHeadings.NavalTransportStatus} counts slots.";

    /// <summary>The airlift rule of the transport part.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches how infantry rides an air unit.</para>
    /// <para>When to use: Read by the guide.</para>
    /// <para>Expected outcome: One paragraph.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string AirliftRule = string.Create(CultureInfo.InvariantCulture, $"An air unit carries up to {OptionCopyText.AirliftInfantryCapacity} infantry units, boarded with embark (one row per unit), moved with ferryOrders, unloaded with disembark or airDrops. A drop lands every infantry unit aboard.");

    /// <summary>The memory slot rule.</summary>
    /// <remarks>
    /// <para>Purpose: Teaches the persistent limit and the tools.</para>
    /// <para>When to use: Read by the guide.</para>
    /// <para>Expected outcome: Two paragraphs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly string MemorySlotRules = string.Create(CultureInfo.InvariantCulture, $"A new persistent key replaces the oldest persistent note when all {MemoryLimits.PersistentLimit} persistent slots are full.\n\nUse memory_read to retrieve stored memories by key or tag. To add, update, or remove memories, use \"memoryUpdates\" in your final JSON (write/delete actions); there are no memory_write or memory_delete tools.");

    /// <summary>Adds a sub section to a list when its body is not blank.</summary>
    /// <remarks>
    /// <para>Purpose: Skips empty parts.</para>
    /// <para>When to use: Called for each part of the guide.</para>
    /// <para>Expected outcome: The list holds one more entry or is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sections">The list to add to</param>
    /// <param name="title">The sub heading</param>
    /// <param name="body">The text of the part</param>
    private static void PushSubsection(List<string> sections, string title, string body)
    {
        string trimmed = body.Trim();
        if (trimmed.Length > 0)
        {
            sections.Add($"{HeadingText.Sub(title)}\n\n{trimmed}");
        }
    }

    /// <summary>Writes the Reading the Briefing section.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the commander the key to the briefing's tables.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: A top level heading and its parts, or an empty string when no part applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="gates">The gates of the guide</param>
    public static string Build(BriefingGuideGates gates)
    {
        ArgumentNullException.ThrowIfNull(gates);
        GameLog.Trace("Writing the briefing guide, briefing {0}", gates.HasPrecomputedBriefing);
        var sections = new List<string>();
        if (gates.HasPrecomputedBriefing && !gates.Battle && !gates.DistanceCaveatLines.IsDefaultOrEmpty)
        {
            PushSubsection(sections, SubsectionHeadings.DistancesAndIntelAge, string.Join("\n\n", gates.DistanceCaveatLines));
        }

        if (gates.HasPrecomputedBriefing)
        {
            PushSubsection(sections, SubsectionHeadings.MapLegend, string.Join('\n', (gates.Battle ? BattleMapLegendLines : MapLegendLines).Select(line => $"- {line}")));
        }

        if (gates.IncludeOddsKey)
        {
            PushSubsection(sections, SubsectionHeadings.BestOptionsOdds, BestOptionsOddsLine);
        }

        if (gates.MemoryEnabled && !gates.Battle)
        {
            PushSubsection(sections, SubsectionHeadings.MemorySlots, MemorySlotRules);
        }

        if (gates.HasAirUnits)
        {
            PushSubsection(sections, SubsectionHeadings.AirOperationsTable, gates.Battle ? BattleAirOperationsRules : AirOperationsTableRules);
        }

        if (gates.HasMissileUnits && !gates.Battle)
        {
            PushSubsection(sections, SubsectionHeadings.MissileTargets, MissileTargetsTableIntro);
        }

        var transport = new List<string>();
        if (gates.HasNavalUnits)
        {
            transport.Add(gates.Battle ? BattleSealiftRule : NavalEmbarkRule);
        }

        if (gates.HasAirUnits)
        {
            transport.Add(gates.Battle ? BattleAirliftRule : AirliftRule);
        }

        if (transport.Count > 0)
        {
            PushSubsection(sections, SubsectionHeadings.Transport, string.Join("\n\n", transport));
        }

        return sections.Count == 0 ? string.Empty : $"{HeadingText.TopLevel(SectionHeadings.ReadingTheBriefing)}\n\n{string.Join("\n\n", sections)}";
    }
}
