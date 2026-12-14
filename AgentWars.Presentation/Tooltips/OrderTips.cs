using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Tooltips;

/// <summary>Chooses the tip for the order that the pointer's hex would give.</summary>
/// <remarks>
/// <para>Purpose: Electron explains a blocked order, and what slows or weakens a legal one, at the pointer. The reasons come from the same rules that the double-click uses, so the tip never promises what the host would refuse.</para>
/// <para>When to use: While a unit is selected and the pointer rests on a hex.</para>
/// <para>Expected outcome: The blocked tip when the order cannot be given, otherwise the effects tip, otherwise null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OrderTips
{
    /// <summary>Describes the order at a hex.</summary>
    /// <remarks>
    /// <para>Purpose: One entry for every aim.</para>
    /// <para>When to use: When the dwell on a hex ends, and again when the selection or the aim changes.</para>
    /// <para>Expected outcome: A tip, or null. A missile launch never has an effects tip.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null map, state or request.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state of the seat.</param>
    /// <param name="seat">The seat that plans.</param>
    /// <param name="request">The selection, the hovered hex and the aim.</param>
    public static OrderTip? Describe(GameMap map, MatchState state, SeatId seat, PlanRequest request)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(request);
        if (request.Selection.IsDefaultOrEmpty)
        {
            return null;
        }

        return request.Mode == AimMode.None ? Movement(map, state, seat, request) : Aimed(map, state, seat, request);
    }

    /// <summary>Describes a march or a ferry.</summary>
    /// <remarks>
    /// <para>Purpose: The route that a double-click would order decides between the blocked tip and the effects tip.</para>
    /// <para>When to use: By <see cref="Describe"/> with no aim on.</para>
    /// <para>Expected outcome: A tip or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="request">The request.</param>
    private static OrderTip? Movement(GameMap map, MatchState state, SeatId seat, PlanRequest request)
    {
        HoverRoute route = HoverRoutes.For(map, state, seat, request.Selection, request.Target);
        if (route.InvalidAt is not null)
        {
            string? reason = OrderBlockTip.ForMarch(route.Refusal, TerrainWord(map, request.Target));
            return reason is null ? null : new OrderTip(OrderBlockTip.Tip(reason), true);
        }

        if (route.Lines.IsEmpty)
        {
            return null;
        }

        OrderEffectsInput input = Input(map, state, seat, request) with { StopWords = StopWords(map, route.ArmorHexes) };
        TipText? text = request.Selection.All(unit => unit.Type == UnitType.Air) ? OrderEffectsTip.Ferry(input) : OrderEffectsTip.March(input);
        return text is null ? null : new OrderTip(text, false);
    }

    /// <summary>Describes a ranged attack, an air strike, an air drop or a missile launch.</summary>
    /// <remarks>
    /// <para>Purpose: The planner's check of the aimed order gives the refusal.</para>
    /// <para>When to use: By <see cref="Describe"/> with an aim on.</para>
    /// <para>Expected outcome: A tip or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="request">The request.</param>
    private static OrderTip? Aimed(GameMap map, MatchState state, SeatId seat, PlanRequest request)
    {
        OrderPlan plan = new OrderPlanner(map, state, seat).Plan(OrderDrafts.Empty, request);
        if (plan.Kind == PlanKind.Refused)
        {
            string? reason = request.Mode switch
            {
                AimMode.Ranged => OrderBlockTip.ForRanged(plan.Refusal),
                AimMode.Launch => OrderBlockTip.ForMissile(plan.Refusal),
                _ => OrderBlockTip.ForAirStrike(plan.Refusal),
            };
            return reason is null ? null : new OrderTip(OrderBlockTip.Tip(reason), true);
        }

        if (plan.Kind != PlanKind.Drafts)
        {
            return null;
        }

        OrderEffectsInput input = Input(map, state, seat, request);
        if (request.Mode == AimMode.Ranged)
        {
            (RangedTargetOdds? odds, ImmutableArray<ImmutableArray<TipRun>> roster) = RangedOddsPreview.Of(map, state, seat, plan.Drafts?.RangedAttacks.Select(order => order.Unit) ?? [], request.Target);
            input = input with { Odds = odds, Roster = roster };
        }

        TipText? text = request.Mode switch
        {
            AimMode.Ranged => OrderEffectsTip.Ranged(input),
            AimMode.Strike => OrderEffectsTip.AirStrike(input),
            _ => null,
        };
        return text is null ? null : new OrderTip(text, false);
    }

    /// <summary>Reads the units, the weather and the cover of the order.</summary>
    /// <remarks>
    /// <para>Purpose: Gathers what the effects tip needs from the planning state.</para>
    /// <para>When to use: For an order that can be given.</para>
    /// <para>Expected outcome: The input of the effects tip, without stop words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="request">The request.</param>
    private static OrderEffectsInput Input(GameMap map, MatchState state, SeatId seat, PlanRequest request)
    {
        MatchBonuses bonuses = state.Settings.Bonuses;
        ImmutableArray<OrderEffectsUnit> units =
        [
            .. request.Selection
                .Select(id => state.Units.FirstOrDefault(unit => unit.Id == id))
                .OfType<MatchUnit>()
                .Select(unit => new OrderEffectsUnit(unit.Type, WeatherRules.StateAt(map, unit.Cell, state.TurnNumber, bonuses.StartMonth), WeatherRules.TagsFor(map, unit.Origin.StrategicCell))),
        ];
        bool enemyHere = state.Units.Any(unit => unit.Cell == request.Target && unit.Owner != Owner.Of(seat));
        return new OrderEffectsInput
        {
            Level = bonuses.Weather,
            Units = units,
            TargetWeather = WeatherRules.StateAt(map, request.Target, state.TurnNumber, bonuses.StartMonth),
            TargetCover = enemyHere && map.Hexes.TryGetValue(request.Target, out StrategicHex? hex)
                ? new TerrainCoverPlace { TerrainKind = TerrainKindNames.Of(hex.Terrain), IsRugged = hex.Traits.IsRugged, IsCity = hex.Traits.IsCity }
                : null,
        };
    }

    /// <summary>Names the stop terrain of the hexes that an armor route enters.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>armorStopTerrainLabels</c>: a city is Urban, a rugged hex Mountain and an arctic hex Arctic.</para>
    /// <para>When to use: For a legal march of armor.</para>
    /// <para>Expected outcome: The distinct words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="hexes">The hexes that armor enters after its own.</param>
    private static ImmutableArray<string> StopWords(GameMap map, ImmutableArray<HexCell> hexes)
    {
        HashSet<string> words = new(StringComparer.Ordinal);
        foreach (HexCell cell in hexes)
        {
            if (!map.Hexes.TryGetValue(cell, out StrategicHex? hex))
            {
                continue;
            }

            if (hex.Traits.IsCity)
            {
                words.Add("Urban");
            }

            if (hex.Traits.IsRugged)
            {
                words.Add("Mountain");
            }

            if (hex.Traits.IsArctic)
            {
                words.Add("Arctic");
            }
        }

        return [.. words];
    }

    /// <summary>Gives the title-case terrain word of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The blocked tip names the hovered terrain when it is why a unit cannot enter.</para>
    /// <para>When to use: For a refused march.</para>
    /// <para>Expected outcome: The word, such as Water, or null for a hex that is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="cell">The hex.</param>
    private static string? TerrainWord(GameMap map, HexCell cell)
    {
        if (!map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            return null;
        }

        string name = TerrainKindNames.Of(hex.Terrain);
        return string.Concat(char.ToUpperInvariant(name[0]).ToString(), name.AsSpan(1));
    }
}
