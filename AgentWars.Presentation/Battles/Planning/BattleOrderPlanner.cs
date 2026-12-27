using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Battles.Air;
using AgentWars.Core.Units;
using AgentWars.Presentation.Orders;

namespace AgentWars.Presentation.Battles.Planning;

/// <summary>What Ready sends for a beat, after the marches are planned again.</summary>
/// <remarks>
/// <para>Purpose: The marches are planned again right before Ready, because other marches and the enemy's moves change the way.</para>
/// <para>When to use: Returned by <see cref="BattleOrderPlanner.ForReady"/>.</para>
/// <para>Expected outcome: Either a failure text, or the orders and the rest of the longer marches.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Failure">The reason the beat cannot be sent, or null.</param>
/// <param name="Orders">The orders to send.</param>
/// <param name="Continuations">The marches that go on after this beat, as ordered destinations.</param>
public sealed record BattleReadyOrders(string? Failure, BeatOrders Orders, ImmutableArray<BeatMove> Continuations);

/// <summary>Plans what a double-click does in a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's tactical double-click decisions with the core's checks, so a refusal reads as the host's would. The client never decides a rule: the host checks the whole beat again.</para>
/// <para>When to use: When the player double-clicks a hex of the battle with units selected, and when Ready is pressed.</para>
/// <para>Expected outcome: A <see cref="BattlePlanResult"/>. Nothing changes when a group has one unit that fails.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleOrderPlanner
{
    /// <summary>Plans a gesture.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the order of decisions of the reference: outside the footprint, aiming, already there, missiles, mixed air, ferry, march.</para>
    /// <para>When to use: On a double-click in a battle.</para>
    /// <para>Expected outcome: See <see cref="BattlePlanResult"/>.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="planning">The battle as the rules see it.</param>
    /// <param name="current">The drafts so far.</param>
    /// <param name="request">The gesture.</param>
    public static BattlePlanResult Plan(BattlePlanning planning, BattleDrafts current, PlanRequest request)
    {
        ArgumentNullException.ThrowIfNull(planning);
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(request);
        if (request.Selection.IsDefaultOrEmpty)
        {
            return new BattlePlanResult(PlanKind.Ignore);
        }

        if (!planning.Context.Cells.Contains(request.Target))
        {
            return request.Mode != AimMode.None ? new BattlePlanResult(PlanKind.Ignore) : Refuse(BattleOrderTexts.OutsideFootprint);
        }

        SubUnit[] units = [.. request.Selection.Select(planning.Find).OfType<SubUnit>().Where(unit => unit.Owner == planning.Player)];
        if (units.Length == 0)
        {
            return new BattlePlanResult(PlanKind.Ignore);
        }

        return request.Mode == AimMode.None ? PlanMovement(planning, current, request, units) : PlanAimed(planning, current, request, units);
    }

    /// <summary>Plans the orders that Ready sends.</summary>
    /// <remarks>
    /// <para>Purpose: Plans every march again together, because the way of one depends on the others, and clips each to its first stop.</para>
    /// <para>When to use: When the player presses Ready.</para>
    /// <para>Expected outcome: The orders with the first stops, and the rest of each longer march.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="planning">The battle as the rules see it.</param>
    /// <param name="drafts">The drafts.</param>
    public static BattleReadyOrders ForReady(BattlePlanning planning, BattleDrafts drafts)
    {
        ArgumentNullException.ThrowIfNull(planning);
        ArgumentNullException.ThrowIfNull(drafts);
        HumanMarchPlan plan = HumanMarches.Plan(planning.Context, planning.Cache, planning.Player, drafts.Moves);
        if (plan.Failure is { } failure)
        {
            return new BattleReadyOrders(failure, BeatOrders.None, []);
        }

        return new BattleReadyOrders(null, (drafts with { Moves = plan.Applied }).ToBeatOrders(), plan.Continuations);
    }

    /// <summary>Plans a gesture with no aim.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="current">The drafts.</param>
    /// <param name="request">The gesture.</param>
    /// <param name="units">The selected sub-units of the player.</param>
    private static BattlePlanResult PlanMovement(BattlePlanning planning, BattleDrafts current, PlanRequest request, SubUnit[] units)
    {
        if (units.All(unit => unit.Cell == request.Target))
        {
            return new BattlePlanResult(request.OnPiece ? PlanKind.Ignore : PlanKind.Deselect);
        }

        if (units.Any(unit => unit.Type == UnitType.Missile))
        {
            return units.All(unit => unit.Type == UnitType.Missile)
                ? new BattlePlanResult(request.OnPiece ? PlanKind.Ignore : PlanKind.Deselect)
                : Refuse(BattleOrderTexts.MissileMarch);
        }

        bool anyAir = units.Any(unit => unit.Type == UnitType.Air);
        if (anyAir && units.Any(unit => unit.Type != UnitType.Air))
        {
            return Refuse(BattleOrderTexts.MixedAir);
        }

        return anyAir ? PlanFerry(planning, current, request, units) : PlanMarch(planning, current, request, units);
    }

    /// <summary>Plans a ferry flight.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="current">The drafts.</param>
    /// <param name="request">The gesture.</param>
    /// <param name="units">The selected aircraft.</param>
    private static BattlePlanResult PlanFerry(BattlePlanning planning, BattleDrafts current, PlanRequest request, SubUnit[] units)
    {
        SubUnit[] moving = [.. units.Where(unit => unit.Cell != request.Target)];
        BattleCheck check = FerryAirportRules.ValidateGroup(planning.Battle, planning.Context.Cells, moving.Select(unit => unit.Id), request.Target, planning.Player);
        if (!check.IsValid)
        {
            return request.OnPiece ? Refuse(check.Reason!) : new BattlePlanResult(PlanKind.Deselect);
        }

        BattleDrafts drafts = current;
        foreach (SubUnit unit in moving)
        {
            drafts = drafts.With(new BeatFerry(unit.Id, request.Target));
        }

        return new BattlePlanResult(PlanKind.Drafts) { Drafts = drafts };
    }

    /// <summary>Plans a march of the selected ground units together.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="current">The drafts.</param>
    /// <param name="request">The gesture.</param>
    /// <param name="units">The selected ground units.</param>
    private static BattlePlanResult PlanMarch(BattlePlanning planning, BattleDrafts current, PlanRequest request, SubUnit[] units)
    {
        BattleDrafts drafts = current;
        foreach (SubUnit unit in units)
        {
            drafts = drafts.With(new BeatMove(unit.Id, request.Target));
        }

        HumanMarchPlan plan = HumanMarches.Plan(planning.Context, planning.Cache, planning.Player, drafts.Moves);
        return plan.Failure is { } failure ? Refuse(failure) : new BattlePlanResult(PlanKind.March) { Drafts = drafts };
    }

    /// <summary>Plans a shot, a strike or a drop aimed at a cell.</summary>
    /// <param name="planning">The battle.</param>
    /// <param name="current">The drafts.</param>
    /// <param name="request">The gesture.</param>
    /// <param name="units">The selected units of the player.</param>
    private static BattlePlanResult PlanAimed(BattlePlanning planning, BattleDrafts current, PlanRequest request, SubUnit[] units)
    {
        if (units.Any(unit => unit.Type == UnitType.Missile) || request.Mode == AimMode.Launch)
        {
            return Refuse(BattleOrderTexts.MissileFire);
        }

        IEnumerable<SubUnitId> ids = units.Select(unit => unit.Id);
        BattleDrafts drafts = current;
        switch (request.Mode)
        {
            case AimMode.Ranged:
                if (RangedTargetValidation.Validate(planning.Context, ids, request.Target, planning.Player) is { IsValid: false } shot)
                {
                    return Refuse(shot.Reason!);
                }

                foreach (SubUnit unit in units)
                {
                    drafts = drafts.With(new BeatFire(unit.Id, request.Target));
                }

                break;
            case AimMode.Strike:
                if (units.Any(unit => unit.Type != UnitType.Air))
                {
                    return Refuse(BattleOrderTexts.StrikeNeedsAir);
                }

                if (StrikeChecks.ValidateGroup(planning.Context, ids, request.Target, request.StrikeTarget, planning.Player) is { IsValid: false } strike)
                {
                    return Refuse(strike.Reason!);
                }

                foreach (SubUnit unit in units)
                {
                    drafts = drafts.With(new BeatStrike(unit.Id, request.Target, request.StrikeTarget));
                }

                break;
            default:
                if (units.Any(unit => unit.Type != UnitType.Air))
                {
                    return Refuse(BattleOrderTexts.DropNeedsAir);
                }

                if (BattleAirDrops.ValidateGroup(planning.Context, ids, request.Target, planning.Player) is { IsValid: false } drop)
                {
                    return Refuse(drop.Reason!);
                }

                foreach (SubUnit unit in units)
                {
                    drafts = drafts.With(new BeatDrop(unit.Id, request.Target));
                }

                break;
        }

        return new BattlePlanResult(PlanKind.Drafts) { Drafts = drafts };
    }

    /// <summary>Makes a refusal.</summary>
    /// <param name="text">The text.</param>
    private static BattlePlanResult Refuse(string text) => new(PlanKind.Refused) { Refusal = text };
}
