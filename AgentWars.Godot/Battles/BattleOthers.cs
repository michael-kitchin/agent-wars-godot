using AgentWars.Core.Battles.Beats;
using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Players;

namespace AgentWars.Godot.Battles;

/// <summary>What <see cref="BattleHost"/> lets the battle's surroundings ask of it.</summary>
/// <remarks>
/// <para>Purpose: Names the parts of the battle host that a watcher, the banner strip and the clock handler use.</para>
/// <para>When to use: Built by <see cref="BattleHost"/>.</para>
/// <para>Expected outcome: Plain delegates.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Shown">The battle view on screen, or null.</param>
/// <param name="Stage">The stage of the battle on screen.</param>
/// <param name="MapOpen">Whether a battle scene is open.</param>
/// <param name="Active">Whether any battle is queued, loading or open.</param>
internal sealed record BattleOthersLinks(Func<BattleView?> Shown, Func<BattleStage> Stage, Func<bool> MapOpen, Func<bool> Active);

/// <summary>What a player who does not fight, or whose clock ran out, can do with a battle.</summary>
/// <remarks>
/// <para>Purpose: Opens a held battle for Watch, says what the banner offers, and hands over the drafts of a beat whose clock ran out.</para>
/// <para>When to use: One for each <see cref="BattleHost"/>.</para>
/// <para>Expected outcome: Watch opens the battle at its newest beat and sends nothing to the host.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BattleOthers(BattleHostParts parts, BattleWorld world, BattleWatching watching, BeatDesk desk, HumanBattle human, List<BattleArrived> items, BattleOthersLinks links)
{
    /// <summary>Opens the battle of other players that the banner offered.</summary>
    /// <remarks>
    /// <para>Purpose: Watch on the banner.</para>
    /// <para>When to use: When Watch is pressed.</para>
    /// <para>Expected outcome: The held view opens as a battle screen with no orders. Nothing is sent to the host.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Watch()
    {
        if (!links.MapOpen() && !links.Active())
        {
            watching.Begin(items);
        }
    }

    /// <summary>What the waiting strip says about a battle that others fight.</summary>
    /// <remarks>
    /// <para>Purpose: The battle banner.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: Null for a party, an observer, no battle or a battle on screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BannerBattleInput? Banner() =>
        world.View is { } view && BattleBannerFacts.Of(parts.Map, view, world.Observing ? null : world.Viewer, links.MapOpen(), watching.Continent) is { } input
            ? input with { CanWatch = input.CanWatch && watching.HasHeld }
            : null;

    /// <summary>Takes the drafts of the beat for a clock that ran out.</summary>
    /// <remarks>
    /// <para>Purpose: At zero the host asks each party that is not ready for the orders it has.</para>
    /// <para>When to use: When the beat clock's send-now message arrives.</para>
    /// <para>Expected outcome: The orders to send, with Ready marked as pressed, or null when this client has no open beat of that number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat that the host asked for.</param>
    public BeatOrders? TimedBeat(int beat)
    {
        if (links.Shown() is not { } view || view.Beat != beat || !human.IsParty(view) || links.Stage() != BattleStage.Planning || desk.Pressed)
        {
            return null;
        }

        BeatOrders orders = human.Draft();
        desk.Asked = (view.Id, view.Beat);
        desk.Pressed = true;
        return orders;
    }

    /// <summary>Applies the rule for a refusal that belongs to a battle that this client has already left.</summary>
    /// <remarks>
    /// <para>Purpose: Applies <see cref="BattleRefusalRule"/>. A refused exit gives Exit Battle back, with a toast.</para>
    /// <para>When to use: When the host refuses a request.</para>
    /// <para>Expected outcome: True when the toast is not wanted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="refused">The refusal.</param>
    public bool Refusal(RequestRefused refused)
    {
        bool notIn = refused.Reason == RejectionReason.NotInBattle;
        bool beat = notIn || refused.Reason is RejectionReason.StaleTurn or RejectionReason.InvalidOrders;
        BattleRefusal step = BattleRefusalRule.Of(notIn, beat, links.Active(), desk.ExitSent, links.MapOpen(), items.Any(item => item.Notice is { Ended: true }));
        desk.Pressed &= !step.GivesBackReady;
        desk.ExitSent &= !step.GivesBackExit;
        if (step.GivesBackExit)
        {
            parts.Chrome.Toast("Could not exit tactical battle.");
        }

        return step.Swallow;
    }
}
