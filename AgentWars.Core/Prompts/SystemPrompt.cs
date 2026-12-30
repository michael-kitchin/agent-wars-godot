using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Briefings;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Prompts;

/// <summary>What the system prompt reads.</summary>
/// <remarks>
/// <para>Purpose: Names the commander's view and the choices of the consultation.</para>
/// <para>When to use: Built once for each consultation.</para>
/// <para>Expected outcome: A positional record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The commander's view of the match</param>
/// <param name="ToolNames">The tools listed to the commander</param>
/// <param name="StructuredOutputs">Whether the model is held to a JSON schema</param>
/// <param name="HasBriefing">Whether the host writes the commander's briefing</param>
/// <param name="Messages">Whether the talk stage is on, which brings the wording about messages and agreements. False writes the wording of a match without them.</param>
public sealed record SystemPromptInput(CommanderView View, ImmutableArray<string> ToolNames, bool StructuredOutputs, bool HasBriefing, bool Messages = false);

/// <summary>The system prompt of a consultation.</summary>
/// <remarks>
/// <para>Purpose: Writes the part of the prompt that does not change from turn to turn: the command, the rules, the guidance and the answer format.</para>
/// <para>When to use: Called by each consultation.</para>
/// <para>Expected outcome: A static method.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SystemPrompt
{
    /// <summary>Writes the system prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the model its side, the rules, the tools and the answer format.</para>
    /// <para>When to use: Called when a consultation starts.</para>
    /// <para>Expected outcome: The text, with long prose lines wrapped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">What the prompt reads</param>
    public static string Build(SystemPromptInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        CommanderView view = input.View;
        GameLog.Debug("Writing the system prompt of {0} with {1} tools", view.Seat, input.ToolNames.Length);
        MatchState state = view.State;
        MatchSeat own = state.Seats.First(seat => seat.Id == view.Seat);
        ImmutableArray<MatchSeat> others = [.. state.Seats.Where(seat => seat.Id != view.Seat && seat.IsActive)];
        ToolFlags flags = ToolGroups.FlagsFor(input.ToolNames);
        ImmutableArray<MatchUnit> ownUnits = [.. view.Units.Where(unit => unit.Owner.Seat == view.Seat)];
        bool hasAir = ownUnits.Any(unit => unit.Type == UnitType.Air);
        bool hasNaval = ownUnits.Any(unit => unit.Type == UnitType.Naval);
        bool hasMissile = ownUnits.Any(unit => unit.Type == UnitType.Missile);
        SeatBuildCapabilities capabilities = flags.ProductionEnabled ? SeatBuildCapabilities.Of(view.Map, state, view.Seat) : new SeatBuildCapabilities(false, false);
        double? share = own.IsActive ? view.Map.Profile.HomeLossShare : null;
        (ImmutableArray<HexCell> shared, string homeLines) = HomeLines(view.Codes, own, others, share is not null);
        TalkGates talk = TalkGates.For(state, view.Seat, input.Messages);
        CoachingGates gates = new CoachingGates
        {
            Rules = view.Map.Profile.Rules,
            PlanningEnabled = flags.PlanningEnabled,
            OrdersEnabled = flags.OrdersEnabled,
            MemoryEnabled = flags.MemoryEnabled,
            ProductionEnabled = flags.ProductionEnabled,
            HasAirUnits = hasAir,
            HasNavalUnits = hasNaval,
            HomeRegionsOverlap = !shared.IsEmpty,
            IncludeScenarioWinPaths = true,
            ControlWinMinUrbanShare = share,
            SeatCount = state.Seats.Length,
            TurnLimitVictory = state.Settings.Victory.Rule == VictoryRule.MostCityHexesAtTurnLimit,
            Doctrine = own.Doctrine?.Doctrine ?? Doctrine.Balanced,
            CampaignEnabled = flags.OrdersEnabled,
            OperationsEnabled = flags.OrdersEnabled,
            PostureEnabled = flags.OrdersEnabled,
            HasMissileUnits = hasMissile,
            CanBuildNaval = capabilities.CanBuildNaval,
            CanBuildMissile = capabilities.CanBuildMissile,
            MercenariesAvailable = flags.ProductionEnabled,
            Talk = talk,
        };
        string scenarioSystem = string.Join('\n', new[]
        {
            ScenarioGoalText.ScenarioObjective(own.Home.DisplayName.Trim(), [.. others.Select(seat => seat.Home.DisplayName.Trim()).Where(name => name.Length > 0)], share),
            homeLines,
        }.Where(part => part.Length > 0));
        ImmutableArray<SidesPromptSeat> sidesSeats = [.. state.Seats.Select(seat => new SidesPromptSeat(seat.Code, seat.Home.DisplayName, seat.Knockout?.Turn))];
        string sides = SidesBlock.Build(
            own.Code,
            sidesSeats,
            view.Units.Any(unit => unit.Owner.Seat is null),
            view.Units.Any(unit => unit.IsMercenary));
        EnvelopeGates envelope = EnvelopeContract.GatesFor(flags, hasAir, hasNaval, hasMissile, talk.AgreementsEnabled);
        string submitMemory = flags.MemoryEnabled
            ? " Use optional \"memoryUpdates\" for memory writes/deletes (applied from JSON only; there are no memory_write or memory_delete tools)."
            : " When Memory tools are not listed above, omit \"memoryUpdates\" or use []; any entries are ignored.";
        string contract = AnswerFormatText.Contract(
            envelope,
            new AnswerFormatClauses(ToolsText.MovementInstruction(flags, input.HasBriefing), submitMemory, ProductionSubmitText.Clause(flags.ProductionEnabled), talk.HoldFire),
            input.StructuredOutputs);
        string example = AnswerFormatText.Example(envelope);
        string guide = BriefingGuideText.Build(new BriefingGuideGates { HasPrecomputedBriefing = input.HasBriefing, DistanceCaveatLines = BriefingDistanceCaveat.Lines(state.Settings.FogOfWar), IncludeOddsKey = input.HasBriefing, MemoryEnabled = flags.MemoryEnabled, HasAirUnits = hasAir, HasNavalUnits = hasNaval, HasMissileUnits = hasMissile });
        string text =
            $"{HeadingText.TopLevel(SectionHeadings.YourCommand)}\n\n"
            + string.Create(CultureInfo.InvariantCulture, $"You command {CommandedSideName(own)} in a WEGO (simultaneous movement) hex wargame with {state.Seats.Length} sides. Every other side is your enemy, and so are neutral garrisons.\n\n")
            + ScenarioGoalText.WinConditionReminder(state.Settings.Victory)
            + (scenarioSystem.Length > 0 ? $"\n\n{scenarioSystem}" : string.Empty)
            + (sides.Length > 0 ? $"\n\n{sides}" : string.Empty)
            + $"\n\n{HeadingText.TopLevel(SectionHeadings.Coordinates)}\n\n{ToolsText.CoordinatesPreamble(MapLabel(view.Map.Profile), view.Map.Profile.Resolutions.Strategic)}\n\n"
            + $"{HeadingText.TopLevel(SectionHeadings.Rules)}\n\n{RulesBody(view, flags, input.ToolNames, hasAir, hasNaval, hasMissile, capabilities)}\n\n"
            + $"{HeadingText.TopLevel(SectionHeadings.StrategicContext)}\n\n{StrategicCoachingText.Context(gates)}\n\n"
            + (guide.Length > 0 ? $"{guide}\n\n" : string.Empty)
            + $"{ToolsSection(flags, input.ToolNames, hasNaval, hasAir, input.HasBriefing)}\n\n"
            + (CoachingText.OrdersGuidance(gates) is { Length: > 0 } orders ? $"{orders}\n\n" : string.Empty)
            + $"{HeadingText.TopLevel(SectionHeadings.ResponseFormat)}\n\n{contract}\n\n"
            + $"{HeadingText.Sub(SectionHeadings.ExampleResponse)}\n\n{example}";
        return HeadingText.WrapLongProseLines(text);
    }

    /// <summary>Names the map in the way the reference does.</summary>
    /// <remarks>
    /// <para>Purpose: Calls the global map the Global Earth map.</para>
    /// <para>When to use: Called when the coordinates line is written.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="profile">The map's profile</param>
    private static string MapLabel(MapProfile profile) => profile.IsGlobal ? "Global Earth map" : profile.DisplayName;

    /// <summary>Names the side the commander leads.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the home region's name.</para>
    /// <para>When to use: Called when the first line is written.</para>
    /// <para>Expected outcome: The name, or <c>your side</c> when it is blank.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="own">The commander's seat</param>
    private static string CommandedSideName(MatchSeat own) => own.Home.DisplayName.Trim() is { Length: > 0 } name ? name : "your side";

    /// <summary>Writes the lines that list the home region hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander which hexes belong to which home region and which are shared.</para>
    /// <para>When to use: Called when the scenario objective is written.</para>
    /// <para>Expected outcome: The shared hexes and the lines, which are empty when no home has a hex of its own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The map's hex codes</param>
    /// <param name="own">The commander's seat</param>
    /// <param name="others">The other active seats</param>
    /// <param name="quoteShare">Whether the closing line about the urban share is written</param>
    private static (ImmutableArray<HexCell> Shared, string Lines) HomeLines(MapCodes codes, MatchSeat own, ImmutableArray<MatchSeat> others, bool quoteShare)
    {
        ImmutableArray<HexCell> ownHexes = own.Home.Hexes;
        ImmutableArray<HexCell> shared;
        ImmutableArray<HexCell> ownExclusive;
        var exclusive = new List<ImmutableArray<HexCell>>();
        if (others.Length == 1)
        {
            ImmutableArray<HexCell> left = Sorted(ownHexes);
            ImmutableArray<HexCell> right = Sorted(others[0].Home.Hexes);
            bool equal = left.Length == right.Length && left.All(right.Contains);
            shared = Sorted(left.Where(right.Contains));
            ownExclusive = equal ? [] : [.. left.Where(cell => !right.Contains(cell))];
            exclusive.Add(equal ? [] : [.. right.Where(cell => !left.Contains(cell))]);
        }
        else
        {
            shared = MoreThanOneHome([ownHexes, .. others.Select(seat => seat.Home.Hexes)]);
            ownExclusive = [.. ownHexes.Where(cell => !shared.Contains(cell))];
            exclusive.AddRange(others.Select(seat => (ImmutableArray<HexCell>)[.. seat.Home.Hexes.Where(cell => !shared.Contains(cell))]));
        }

        var lines = new List<string>();
        if (!ownExclusive.IsEmpty)
        {
            lines.Add($"- Your home region hexes are: {Codes(codes, ownExclusive)}");
        }

        for (int index = 0; index < others.Length; index++)
        {
            if (!exclusive[index].IsEmpty)
            {
                lines.Add($"- {others[index].Home.DisplayName} home region hexes are: {Codes(codes, exclusive[index])}");
            }
        }

        if (!shared.IsEmpty)
        {
            lines.Add($"- These hexes are in more than one home region: {Codes(codes, shared)}");
        }

        if (quoteShare)
        {
            lines.Add("- Those hex counts are territory, and the home-loss knockout is the urban-cell share in the scenario objective.");
        }

        return (shared, others.IsEmpty ? string.Empty : string.Join('\n', lines));
    }

    /// <summary>Sorts hexes as the reference sorts their H3 strings.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the same order as JavaScript's default sort.</para>
    /// <para>When to use: Called when home hexes are compared.</para>
    /// <para>Expected outcome: The hexes without duplicates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cells">The hexes</param>
    private static ImmutableArray<HexCell> Sorted(IEnumerable<HexCell> cells) => [.. cells.Distinct().OrderBy(cell => cell.ToString(), StringComparer.Ordinal)];

    /// <summary>Finds the hexes that more than one home region lists.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the order of first appearance.</para>
    /// <para>When to use: Called when the home lines are written.</para>
    /// <para>Expected outcome: The shared hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lists">The home regions' hexes</param>
    private static ImmutableArray<HexCell> MoreThanOneHome(IEnumerable<ImmutableArray<HexCell>> lists)
    {
        var counts = new Dictionary<HexCell, int>();
        var order = new List<HexCell>();
        foreach (ImmutableArray<HexCell> list in lists)
        {
            foreach (HexCell cell in list.Distinct())
            {
                if (!counts.TryAdd(cell, 1))
                {
                    counts[cell]++;
                }
                else
                {
                    order.Add(cell);
                }
            }
        }

        return [.. order.Where(cell => counts[cell] > 1)];
    }

    /// <summary>Writes hexes as briefing codes.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the codes that the commander reads.</para>
    /// <para>When to use: Called when the home lines are written.</para>
    /// <para>Expected outcome: Codes joined by a comma and a space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="codes">The map's hex codes</param>
    /// <param name="cells">The hexes</param>
    private static string Codes(MapCodes codes, ImmutableArray<HexCell> cells) => string.Join(", ", cells.Select(codes.Code));

    /// <summary>Writes the Rules body.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the rule gates from what the commander knows and writes the rule sections.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: The sections, which end with the rules pointer when the rules tool is listed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The commander's view</param>
    /// <param name="flags">The tool flags</param>
    /// <param name="toolNames">The listed tools</param>
    /// <param name="hasAir">Whether the seat has an air unit</param>
    /// <param name="hasNaval">Whether the seat has a ship</param>
    /// <param name="hasMissile">Whether the seat has a missile</param>
    /// <param name="capabilities">What the seat could build</param>
    private static string RulesBody(CommanderView view, ToolFlags flags, ImmutableArray<string> toolNames, bool hasAir, bool hasNaval, bool hasMissile, SeatBuildCapabilities capabilities)
    {
        ImmutableArray<GateUnit> known = [.. view.Units.Select(unit => new GateUnit(unit.Type, unit.Owner.Seat == view.Seat))];
        bool fortified = view.State.FortifiedCells.Any(pair => pair.Value.Count > 0 && view.Perspective.KnowsFortifications(pair.Key));
                RuleTextGates ruleGates = SituationGates.For(new CombatRuleGateInput { Rules = view.Map.Profile.Rules, MapId = view.Map.Profile.Id, Bonuses = view.State.Settings.Bonuses, Settings = view.State.Settings, Units = known, HasFortifiedHexes = fortified, HasAirUnits = hasAir, HasNavalUnits = hasNaval, HasMissileUnits = hasMissile, CanBuildNaval = capabilities.CanBuildNaval, CanBuildMissile = capabilities.CanBuildMissile, StandingOrdersIssuable = flags.OrdersEnabled, ProductionEnabled = flags.ProductionEnabled, RangedTargetHint = string.Empty });
        ruleGates = ruleGates with
        {
            NavalPlanRouteHint = hasNaval && flags.PlanningEnabled ? ToolPromptLines.NavalPlanRouteLandTargetHint.Trim() : string.Empty,
            ExtraCombatText = string.Empty,
            ProductionRules = flags.ProductionEnabled ? GameRuleText.ProductionRuleParagraphs(ruleGates, UnitCaps.ForSize(view.State.Settings.Size)) : [],
            MercenaryRule = flags.ProductionEnabled ? MercenaryRuleLevel.Full : view.Units.Any(unit => unit.Owner.Seat == view.Seat && unit.IsMercenary) ? MercenaryRuleLevel.Upkeep : MercenaryRuleLevel.None,
            RulesPointer = toolNames.Contains("rules") ? RulesTool.PointerLine : string.Empty,
        };
        return GameRuleText.BuildRulesSections(ruleGates);
    }

    /// <summary>Writes the Available Tools section.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the tools with their lines and the usage guidance.</para>
    /// <para>When to use: Called when the system prompt is written.</para>
    /// <para>Expected outcome: The section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flags">The tool flags</param>
    /// <param name="toolNames">The listed tools</param>
    /// <param name="hasNaval">Whether the seat has a ship</param>
    /// <param name="hasAir">Whether the seat has an air unit</param>
    /// <param name="hasBriefing">Whether the host writes the briefing</param>
    private static string ToolsSection(ToolFlags flags, ImmutableArray<string> toolNames, bool hasNaval, bool hasAir, bool hasBriefing)
    {
        ImmutableArray<string> listed = [.. ToolPromptLines.Order.Where(toolNames.Contains)];
        if (listed.IsEmpty)
        {
            return $"{HeadingText.TopLevel(SectionHeadings.AvailableTools)}\n\nNo tools available.";
        }

        string lines = string.Join('\n', listed.Select((name, index) => string.Create(CultureInfo.InvariantCulture, $"{index + 1}. ") + ToolPromptLines.For(name, hasNaval, hasAir)));
        return $"{HeadingText.TopLevel(SectionHeadings.AvailableTools)}\n\n{ToolsText.Intro(flags, hasBriefing, hasAir)}\n{lines}{ToolsText.UsageGuidance(flags, hasBriefing)}";
    }
}
