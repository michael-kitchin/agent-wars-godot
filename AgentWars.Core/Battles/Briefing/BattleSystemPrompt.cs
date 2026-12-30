using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Briefing;

/// <summary>What the system prompt of a battle consultation is written from.</summary>
/// <remarks>
/// <para>Purpose: Carries the workspace and the gates of one battle consultation, so the prompt does not read the host.</para>
/// <para>When to use: Built once for each battle consultation.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Workspace">The consultation's workspace, which holds the battle view.</param>
/// <param name="ToolNames">The tools offered, in the order of the catalog.</param>
/// <param name="StructuredOutputs">Whether the model answers in a structured form, so the prompt leaves out the header.</param>
/// <param name="IncludeExitBattle">Whether the commander may set exitBattle, which an AI-only battle allows.</param>
/// <param name="Messages">Whether the commanders may talk.</param>
/// <param name="BattleTalk">What the battle adds to the rule block of messages, or null when the commanders may not talk.</param>
public sealed record BattleSystemPromptInput(ConsultWorkspace Workspace, ImmutableArray<string> ToolNames, bool StructuredOutputs, bool IncludeExitBattle, bool Messages = false, BattleTalkWording? BattleTalk = null);

/// <summary>Writes the system prompt of a battle consultation.</summary>
/// <remarks>
/// <para>Purpose: Ports the tactical branch of <c>buildConsultPromptParts</c>: the command, the sides, the coordinates, the battle rules and context, the guide to the briefing, the tools, the orders guidance and the answer format.</para>
/// <para>When to use: Once for each battle consultation, as the first message.</para>
/// <para>Expected outcome: The text the reference writes, byte for byte.</para>
/// <para>Exceptions: An invalid operation exception when the workspace holds no battle.</para>
/// </remarks>
public static class BattleSystemPrompt
{
    /// <summary>Writes the system prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the sections in the reference's order and wraps long prose lines.</para>
    /// <para>When to use: By the battle consultation prompt.</para>
    /// <para>Expected outcome: The prompt text.</para>
    /// <para>Exceptions: An invalid operation exception when the workspace holds no battle.</para>
    /// </remarks>
    /// <param name="input">What the prompt is written from.</param>
    public static string Build(BattleSystemPromptInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Tools.BattleView view = input.Workspace.Battle ?? throw new InvalidOperationException("The consultation is not in a battle.");
        GameLog.Debug("Writing the system prompt of {0} in battle {1}", view.Seat, view.Battle.Id);
        MatchState state = view.Context.State;
        MatchSeat own = state.Seats.First(seat => seat.Id == view.Seat);
        ToolFlags flags = ToolGroups.FlagsFor(input.ToolNames);
        ImmutableArray<SubUnit> units = view.Battle.SubUnits;
        ImmutableArray<SubUnit> ownUnits = [.. units.Where(unit => unit.Owner == view.Own)];
        bool hasAir = ownUnits.Any(unit => unit.Type == UnitType.Air);
        bool hasNaval = ownUnits.Any(unit => unit.Type == UnitType.Naval);
        bool hasMissile = ownUnits.Any(unit => unit.Type == UnitType.Missile);
        TalkGates talk = TalkGates.For(state, view.Seat, input.Messages);
        BattleTalkWording? wording = input.Messages ? input.BattleTalk : null;
        CoachingGates coaching = new CoachingGates
        {
            Rules = input.Workspace.View.Map.Profile.Rules,
            PlanningEnabled = flags.PlanningEnabled,
            OrdersEnabled = false,
            MemoryEnabled = false,
            ProductionEnabled = false,
            HasAirUnits = hasAir,
            HasNavalUnits = hasNaval,
            HomeRegionsOverlap = false,
            Battle = true,
            IncludeExitBattle = input.IncludeExitBattle,
            Doctrine = own.Doctrine?.Doctrine ?? Doctrine.Balanced,
            SeatCount = state.Seats.Length,
            Talk = input.Messages ? talk : null,
            BattleTalk = wording,
            StepLosses = state.Settings.StepLosses,
        };
        ImmutableArray<SidesPromptSeat> sidesSeats = [.. state.Seats.Select(seat => new SidesPromptSeat(seat.Code, seat.Home.DisplayName, seat.Knockout?.Turn))];
        string sides = SidesBlock.Build(own.Code, sidesSeats, units.Any(unit => unit.Owner.Seat is null), false);
        EnvelopeGates envelope = new(hasAir, false, false) { Battle = true, IncludeExitBattle = input.IncludeExitBattle, IncludeStandingOrderActions = false, IncludeNavalActions = hasNaval };
        string contract = AnswerFormatText.Contract(envelope, new AnswerFormatClauses(ToolsText.MovementInstruction(flags, true, true), string.Empty, string.Empty, talk.HoldFire), input.StructuredOutputs);
        string guide = BriefingGuideText.Build(new BriefingGuideGates { HasPrecomputedBriefing = true, DistanceCaveatLines = [], IncludeOddsKey = true, MemoryEnabled = false, HasAirUnits = hasAir, HasNavalUnits = hasNaval, HasMissileUnits = false, Battle = true });
        string orders = CoachingText.OrdersGuidance(coaching);
        string text =
            $"{HeadingText.TopLevel(SectionHeadings.YourCommand)}\n\n"
            + string.Create(CultureInfo.InvariantCulture, $"You command {CommandedSideName(own)} in a WEGO (simultaneous movement) hex wargame with {state.Seats.Length} sides. Every other side is your enemy, and so are neutral garrisons.\n\n")
            + ScenarioGoalText.BattleGoal
            + (sides.Length > 0 ? $"\n\n{sides}" : string.Empty)
            + $"\n\n{HeadingText.TopLevel(SectionHeadings.Coordinates)}\n\n{ToolsText.BattleCoordinatesPreamble}\n\n"
            + $"{HeadingText.TopLevel(SectionHeadings.Rules)}\n\n{BattleRulesSections.Build(Gates(input, view, ownUnits, hasAir, hasNaval, hasMissile, flags))}\n\n"
            + $"{HeadingText.TopLevel(SectionHeadings.BattleContext)}\n\n{BattleCoachingText.Context(coaching)}\n\n"
            + (guide.Length > 0 ? $"{guide}\n\n" : string.Empty)
            + $"{ToolsSection(flags, input.ToolNames, hasNaval, hasAir)}\n\n"
            + (orders.Length > 0 ? $"{orders}\n\n" : string.Empty)
            + $"{HeadingText.TopLevel(SectionHeadings.ResponseFormat)}\n\n{contract}\n\n"
            + $"{HeadingText.Sub(SectionHeadings.ExampleResponse)}\n\n{AnswerFormatText.Example(envelope)}";
        return HeadingText.WrapLongProseLines(text);
    }

    /// <summary>Names the side the commander leads.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>commandedSideName</c>: the home region's name, or a plain phrase when it has none.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="own">The seat.</param>
    private static string CommandedSideName(MatchSeat own) => own.Home.DisplayName.Trim() is { Length: > 0 } name ? name : "your side";

    /// <summary>Chooses the gates of the battle rules.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>combatRuleGatesForPrompt</c> for a battle, reading the battle's sub-units as the known roster.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The gates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">What the prompt is written from.</param>
    /// <param name="view">The view of the battle.</param>
    /// <param name="ownUnits">The commander's sub-units.</param>
    /// <param name="hasAir">Whether the commander has an air sub-unit.</param>
    /// <param name="hasNaval">Whether the commander has a naval sub-unit.</param>
    /// <param name="hasMissile">Whether the commander has a missile sub-unit.</param>
    /// <param name="flags">The flags of the tools offered.</param>
    private static RuleTextGates Gates(BattleSystemPromptInput input, Tools.BattleView view, ImmutableArray<SubUnit> ownUnits, bool hasAir, bool hasNaval, bool hasMissile, ToolFlags flags)
    {
        ImmutableArray<SubUnit> units = view.Battle.SubUnits;
        bool rosterKnown = units.Length > 0;
        return new RuleTextGates(input.Workspace.View.Map.Profile.Rules, view.Context.State.Settings.Bonuses)
        {
            Settings = view.Context.State.Settings,
            MapId = input.Workspace.View.Map.Profile.Id,
            HasAirUnits = hasAir,
            HasNavalUnits = hasNaval,
            HasMissileUnits = hasMissile,
            HasFortifiedCells = view.Battle.FortificationOwners.Count > 0,
            IncludeArmorTerrainEntry = IncludeArmorTerrainEntry(view, ownUnits, rosterKnown),
            IncludeMountainLineOfSight = !rosterKnown || units.Any(unit => unit.Type is UnitType.Armor or UnitType.Naval),
            TacticalTypesPresent = rosterKnown ? [.. units.Select(unit => unit.Type).Distinct()] : [],
            IncludeMissileCasualty = !rosterKnown || units.Any(unit => unit.Type == UnitType.Missile),
            IncludeWeatherAirSentence = !rosterKnown || hasAir,
            NavalPlanRouteHint = hasNaval && flags.PlanningEnabled ? ToolPromptLines.NavalPlanRouteLandTargetHint.Trim() : string.Empty,
            RulesPointer = input.ToolNames.Contains("rules") ? RulesTool.PointerLine : string.Empty,
        };
    }

    /// <summary>Tells whether the terrain bonus text names the armor entry.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>includeArmorTerrainEntry</c>: armor always has the entry, and a naval sub-unit has it when its birth ground gives a march bonus.</para>
    /// <para>When to use: By <see cref="Gates"/>.</para>
    /// <para>Expected outcome: True when the entry is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view of the battle.</param>
    /// <param name="ownUnits">The commander's sub-units.</param>
    /// <param name="rosterKnown">Whether any sub-unit is known.</param>
    private static bool IncludeArmorTerrainEntry(Tools.BattleView view, ImmutableArray<SubUnit> ownUnits, bool rosterKnown)
    {
        if (!rosterKnown || ownUnits.IsEmpty || ownUnits.Any(unit => unit.Type == UnitType.Armor))
        {
            return true;
        }

        IEnumerable<SubUnit> naval = ownUnits.Where(unit => unit.Type == UnitType.Naval);
        return naval.Any() && naval.Any(unit => unit.Origin is not { } origin || MarchBudgets.TerrainBonusCategory(true, UnitType.Naval, origin.Terrain) is not null);
    }

    /// <summary>Writes the Available Tools section.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the tools in the catalog's order, with the battle forms of the lines, the introduction and the usage guidance.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The section.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="flags">The flags of the tools offered.</param>
    /// <param name="toolNames">The tools offered.</param>
    /// <param name="hasNaval">Whether the commander has a naval sub-unit.</param>
    /// <param name="hasAir">Whether the commander has an air sub-unit.</param>
    private static string ToolsSection(ToolFlags flags, ImmutableArray<string> toolNames, bool hasNaval, bool hasAir)
    {
        ImmutableArray<string> listed = [.. ToolPromptLines.Order.Where(toolNames.Contains)];
        if (listed.IsEmpty)
        {
            return $"{HeadingText.TopLevel(SectionHeadings.AvailableTools)}\n\nNo tools available.";
        }

        string lines = string.Join('\n', listed.Select((name, index) => string.Create(CultureInfo.InvariantCulture, $"{index + 1}. ") + ToolPromptLines.For(name, hasNaval, hasAir, true)));
        return $"{HeadingText.TopLevel(SectionHeadings.AvailableTools)}\n\n{ToolsText.Intro(flags, true, hasAir, true)}\n{lines}{ToolsText.UsageGuidance(flags, true, true)}";
    }
}
