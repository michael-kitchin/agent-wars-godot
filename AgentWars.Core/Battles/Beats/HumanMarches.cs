using System.Collections.Immutable;
using AgentWars.Core.Battles.Movement;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Battles.Beats;

/// <summary>One march of a beat, as it will be played.</summary>
/// <remarks>
/// <para>Purpose: Holds where a sub-unit starts, where it stops this beat and the cells it passes.</para>
/// <para>When to use: In <see cref="HumanMarchPlan.Legs"/>.</para>
/// <para>Expected outcome: A stop that differs from the start.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The sub-unit.</param>
/// <param name="From">The cell it starts on.</param>
/// <param name="Stop">The cell it stops on, which is the ordered cell when it has no budget.</param>
/// <param name="Path">The cells from the start to the stop, or null when none is known.</param>
public readonly record struct MarchLeg(SubUnitId Unit, HexCell From, HexCell Stop, ImmutableArray<HexCell>? Path)
{
    /// <summary>Gets the cells from the stop to the ordered cell, or null when the march ends this beat.</summary>
    /// <remarks>
    /// <para>Purpose: The map draws the beats after this one along the planned path.</para>
    /// <para>When to use: For drawing only. No rule and no playback reads it.</para>
    /// <para>Expected outcome: The stop first and the ordered cell last, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell>? Rest { get; init; }
}

/// <summary>The marches of a human party, checked and trimmed to this beat.</summary>
/// <remarks>
/// <para>Purpose: The reference's draft preparation of <c>commitHumanTacticalDraftOrders</c>: each march is clipped to its first stop and the rest of the way is kept as a continuation.</para>
/// <para>When to use: Before <see cref="BattleBeat.Resolve"/>, on the battle as it stood before the beat.</para>
/// <para>Expected outcome: The applied moves, the continuations and the legs, or a failure text and nothing else.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Failure">The reason the whole draft is refused, or null.</param>
/// <param name="Applied">The moves to resolve this beat.</param>
/// <param name="Continuations">The marches that go on after this beat, as the ordered destination.</param>
/// <param name="Legs">The marches in order, for playback.</param>
public sealed record HumanMarchPlan(string? Failure, ImmutableArray<BeatMove> Applied, ImmutableArray<BeatMove> Continuations, ImmutableArray<MarchLeg> Legs)
{
    /// <summary>Gets the plan of a draft with no marches.</summary>
    /// <remarks>
    /// <para>Purpose: The plan of a party that does not march.</para>
    /// <para>When to use: When there are no marches.</para>
    /// <para>Expected outcome: No failure and empty lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static HumanMarchPlan Empty { get; } = new(null, [], [], []);
}

/// <summary>Checks and trims the marches that a human party orders.</summary>
/// <remarks>
/// <para>Purpose: Ports the all-or-nothing march validation of the battle session and the first-stop clipping of the commit.</para>
/// <para>When to use: When a human party commits its orders for a beat.</para>
/// <para>Expected outcome: The reference's failure texts, and its applied stops.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HumanMarches
{
    /// <summary>Gives the text of a refused march.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>humanTacticalMarchBlockMessage</c>.</para>
    /// <para>When to use: When a march of a human is refused.</para>
    /// <para>Expected outcome: One sentence for each block.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="block">The reason.</param>
    public static string MessageOf(MovementBlock block) => block switch
    {
        MovementBlock.UnknownUnit => "One or more selected units are not part of this tactical battle.",
        MovementBlock.NotOwned => "Only your tactical sub-units can receive march orders here.",
        MovementBlock.OutsideFootprint => "That destination lies outside the tactical battle footprint.",
        MovementBlock.OutOfRange => "No valid march path to that destination for one or more selected units (terrain, transport links, or blocked cells).",
        MovementBlock.AirNoMarch => "Air units cannot receive tactical march orders.",
        MovementBlock.MissileNoMarch => "Missiles cannot move.",
        MovementBlock.EmbarkedCargo => "Embarked land units cannot receive independent movement orders. Debark first.",
        MovementBlock.FortifiedCell => FerryAirportRules.FortifiedCellBlocked,
        _ => $"Movement order rejected ({block}).",
    };

    /// <summary>Checks every march and clips each to its first stop.</summary>
    /// <remarks>
    /// <para>Purpose: A draft is refused whole when one march is illegal. Otherwise each march from its cell goes to the first stop of its plan, a march with no budget goes to its ordered cell, and a march that stops short is kept as a continuation.</para>
    /// <para>When to use: Once for each human party, before the beat.</para>
    /// <para>Expected outcome: See <see cref="HumanMarchPlan"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="context">The battle before the beat.</param>
    /// <param name="cache">The memory of march plans.</param>
    /// <param name="side">The human party.</param>
    /// <param name="moves">The marches the party ordered.</param>
    public static HumanMarchPlan Plan(BattleContext context, MarchPlanCache cache, Owner side, IReadOnlyList<BeatMove> moves)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(cache);
        ArgumentNullException.ThrowIfNull(moves);
        foreach (BeatMove order in moves)
        {
            MovementOutcome outcome = MovementOutcomes.ForSide(context, cache, side, order);
            if (outcome.Block is { } block)
            {
                return new HumanMarchPlan(MessageOf(block), [], [], []);
            }
        }

        ImmutableArray<BeatMove>.Builder applied = ImmutableArray.CreateBuilder<BeatMove>();
        ImmutableArray<BeatMove>.Builder continued = ImmutableArray.CreateBuilder<BeatMove>();
        ImmutableArray<MarchLeg>.Builder legs = ImmutableArray.CreateBuilder<MarchLeg>();
        foreach (BeatMove order in moves)
        {
            if (context.Find(order.Unit) is not { } unit || unit.Owner != side || unit.Cell == order.To)
            {
                continue;
            }

            UnitType moveType = EnterCosts.MovesAs(unit);
            MarchSet set = MarchSet.ForMover(context.Battle, context.Cells, side, unit.Cell);
            MarchQuery query = MovementOutcomes.QueryOf(context, unit, moveType, set, order.To);
            if (query.Budget <= 0)
            {
                applied.Add(order);
                legs.Add(new MarchLeg(order.Unit, unit.Cell, order.To, null));
                continue;
            }

            MarchStop stop = MarchStops.FirstStop(context.Battle, context.Terrain, cache, query);
            if (stop.Stop != unit.Cell)
            {
                applied.Add(order with { To = stop.Stop });
                legs.Add(new MarchLeg(order.Unit, unit.Cell, stop.Stop, stop.Prefix) { Rest = stop.Rest });
            }

            if (!stop.ConsumedFullPath && order.To != stop.Stop)
            {
                continued.Add(order);
            }
        }

        return new HumanMarchPlan(null, applied.ToImmutable(), continued.ToImmutable(), legs.ToImmutable());
    }
}
