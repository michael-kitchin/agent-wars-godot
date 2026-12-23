using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Reports;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>Builds the tip that replaces a battle hex's tooltip while units are selected.</summary>
/// <remarks>
/// <para>Purpose: Says what an order to the hovered hex would cost or why it is blocked, with the reference's words: "Blocked:", "Slower:" and "Using:" for a march, and the enemy roster, Effects, Cover and "Kill: x%, Hurt: y%, Loss: z%" for a shot. A strike gets Effects and Cover with no odds, a ferry gets nothing, and every refused drop reads "Blocked: Cannot strike here".</para>
/// <para>When to use: Each time the hovered hex, the selection or the aim changes in a battle. Shift brings the hex tooltip back.</para>
/// <para>Expected outcome: A tip, or null when nothing needs saying.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
/// </remarks>
public static partial class BattleOrderTips
{
    /// <summary>The refusal of every drop that cannot land.</summary>
    /// <remarks>
    /// <para>Purpose: The reference gives no finer reason for a drop.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string CannotStrikeHere = "Cannot strike here";

    /// <summary>Builds the tip of the order a double-click on the hex would give.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the same checks as the planner, so the tip and the click agree.</para>
    /// <para>When to use: While at least one unit is selected.</para>
    /// <para>Expected outcome: A tip, flagged transient when it is a "Blocked" tip, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="planning">The battle as the rules see it.</param>
    /// <param name="drafts">The orders already given.</param>
    /// <param name="request">The selection, the aim and the hovered hex.</param>
    /// <param name="sideName">Names the side of an owner for the roster.</param>
    public static OrderTip? Build(BattlePlanning planning, BattleDrafts drafts, PlanRequest request, Func<AgentWars.Core.State.Owner, string> sideName)
    {
        ArgumentNullException.ThrowIfNull(planning);
        ArgumentNullException.ThrowIfNull(drafts);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(sideName);
        if (request.Selection.IsDefaultOrEmpty || !planning.Context.Area.Contains(request.Target))
        {
            return null;
        }

        SubUnit[] units = [.. request.Selection.Select(planning.Find).OfType<SubUnit>().Where(unit => unit.Owner == planning.Player)];
        if (units.Length == 0)
        {
            return null;
        }

        return request.Mode == AimMode.None ? Movement(planning, drafts, request, units) : Aimed(planning, request, units, sideName);
    }

    /// <summary>Tips a march or a ferry.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="drafts">The drafts.</param>
    /// <param name="request">The request.</param>
    /// <param name="units">The selected units.</param>
    private static OrderTip? Movement(BattlePlanning planning, BattleDrafts drafts, PlanRequest request, SubUnit[] units)
    {
        HoverRoute route = BattleHoverRoutes.Of(planning, drafts, request.Selection, request.Target);
        if (route.InvalidAt is not null)
        {
            string? reason = OrderBlockTip.ForMarch(route.Refusal, BattleHexTooltip.TerrainWord(planning.Context.Terrain.KindAt(request.Target)));
            return reason is null ? null : new OrderTip(OrderBlockTip.Tip(reason), true);
        }

        if (route.Lines.IsEmpty || units.All(unit => unit.Type == UnitType.Air))
        {
            return null;
        }

        OrderEffectsInput input = InputOf(planning, units, request.Target) with { StopWords = StopWords(planning, route.ArmorHexes) };
        TipText? text = OrderEffectsTip.March(input);
        return text is null ? null : new OrderTip(text, false);
    }

    /// <summary>Tips a shot, a strike or a drop.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="request">The request.</param>
    /// <param name="units">The selected units.</param>
    /// <param name="sideName">Names a side.</param>
    private static OrderTip? Aimed(BattlePlanning planning, PlanRequest request, SubUnit[] units, Func<AgentWars.Core.State.Owner, string> sideName)
    {
        BattlePlanResult plan = BattleOrderPlanner.Plan(planning, BattleDrafts.Empty, request);
        if (plan.Kind == PlanKind.Refused)
        {
            string? reason = request.Mode switch
            {
                AimMode.Ranged => OrderBlockTip.ForRanged(plan.Refusal),
                AimMode.Drop => CannotStrikeHere,
                AimMode.Launch => OrderBlockTip.ForMissile(plan.Refusal),
                _ => OrderBlockTip.ForAirStrike(plan.Refusal),
            };
            return reason is null ? null : new OrderTip(OrderBlockTip.Tip(reason), true);
        }

        if (plan.Kind != PlanKind.Drafts)
        {
            return null;
        }

        OrderEffectsInput input = InputOf(planning, units, request.Target);
        if (request.Mode == AimMode.Ranged)
        {
            input = input with { Odds = OddsOf(planning, units, request.Target), Roster = RosterOf(planning, request.Target, sideName) };
        }

        TipText? text = request.Mode switch
        {
            AimMode.Ranged => OrderEffectsTip.Ranged(input),
            AimMode.Strike => OrderEffectsTip.AirStrike(input),
            _ => null,
        };
        return text is null ? null : new OrderTip(text, false);
    }

    /// <summary>Gathers what the effect lines read.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="units">The selected units.</param>
    /// <param name="target">The hovered hex.</param>
    private static OrderEffectsInput InputOf(BattlePlanning planning, SubUnit[] units, HexCell target)
    {
        Battle battle = planning.Battle;
        WeatherState weather = battle.Weather ?? WeatherState.Mild;
        bool enemyHere = battle.SubUnits.Any(unit => unit.Cell == target && unit.Owner != planning.Player);
        return new OrderEffectsInput
        {
            Level = battle.Weather is null ? BonusLevel.Off : battle.WeatherLevel,
            Units = [.. units.Select(unit => new OrderEffectsUnit(unit.Type, weather, planning.Context.FactsOf(unit).Tags))],
            TargetWeather = weather,
            TargetCover = enemyHere ? BattleCover.PlaceOf(planning.Context.Terrain, target) : null,
        };
    }

    /// <summary>Names what slows an armored march.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="hexes">The hexes where armor stops.</param>
    private static ImmutableArray<string> StopWords(BattlePlanning planning, ImmutableArray<HexCell> hexes)
    {
        HashSet<string> words = new(StringComparer.Ordinal);
        foreach (HexCell cell in hexes)
        {
            if (planning.Context.Terrain.Flags.Urban.Contains(cell))
            {
                words.Add("Urban");
            }

            TerrainKind kind = planning.Context.Terrain.KindAt(cell);
            if (kind == TerrainKind.Mountain)
            {
                words.Add("Mountain");
            }

            if (kind == TerrainKind.Arctic)
            {
                words.Add("Arctic");
            }
        }

        return [.. words];
    }

    /// <summary>Estimates the odds of a shot with the same estimate that an AI commander reads.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="units">The shooters.</param>
    /// <param name="target">The target hex.</param>
    private static RangedTargetOdds? OddsOf(BattlePlanning planning, SubUnit[] units, HexCell target)
    {
        if (planning.Player.Seat is not { } seat)
        {
            return null;
        }

        var view = new AgentWars.Core.Battles.Tools.BattleView(planning.Context, seat);
        string text = new BattleOdds(view).Resolve("ranged", units.Select(unit => unit.Id.ToString()), target);
        Match match = OddsPattern().Match(text);
        if (!match.Success)
        {
            return new RangedTargetOdds(null, null, null, []);
        }

        return new RangedTargetOdds(Number(match, "kill"), Number(match, "loss"), Number(match, "hurt"), []);
    }

    /// <summary>Reads one captured percentage.</summary>
    /// <param name="match">The match.</param>
    /// <param name="group">The group's name.</param>
    private static int Number(Match match, string group) => int.Parse(match.Groups[group].Value, CultureInfo.InvariantCulture);

    /// <summary>Matches the estimate's "Kill: x%, Hurt: y%, Loss: z%".</summary>
    [GeneratedRegex(@"Kill: (?<kill>\d+)%, Hurt: (?<hurt>\d+)%, Loss: (?<loss>\d+)%", RegexOptions.CultureInvariant)]
    private static partial Regex OddsPattern();

    /// <summary>Lists the enemy units on the target hex by side.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="target">The target hex.</param>
    /// <param name="sideName">Names a side.</param>
    private static ImmutableArray<ImmutableArray<TipRun>> RosterOf(BattlePlanning planning, HexCell target, Func<AgentWars.Core.State.Owner, string> sideName)
    {
        if (planning.Player.Seat is not { } viewer)
        {
            return [];
        }

        SubUnit[] enemies = [.. planning.Battle.SubUnits.Where(unit => unit.Cell == target && unit.Owner != planning.Player && unit.EmbarkedOn is null)];
        IEnumerable<RosterUnit> defenders = enemies.Select(unit => new RosterUnit(new LossUnit(unit.Id.ToString(), unit.Type, BattleNames.Of(TacticalLossIds.Encode(unit.Id))), unit.Owner, unit.Origin is { } origin ? origin.SubdivisionCode ?? origin.CountryCode : null));
        IEnumerable<RosterSeat> seats = enemies.Select(unit => unit.Owner).Distinct().Where(owner => owner.Seat is not null).Select(owner => new RosterSeat(owner.Seat!.Value, sideName(owner)));
        return RangedRoster.Lines(defenders, seats, viewer);
    }
}
