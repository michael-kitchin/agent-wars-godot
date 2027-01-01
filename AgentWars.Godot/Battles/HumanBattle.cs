using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Godot.Play;
using AgentWars.Host.Protocol;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Battles.Reports;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Reports;
using AgentWars.Core.Battles.Beats;

namespace AgentWars.Godot.Battles;

/// <summary>The part of a battle host that belongs to a battle that the player fights, and the report of every beat.</summary>
/// <remarks>
/// <para>Purpose: Sends Ready with the drafted orders, counts each beat, reports it to every viewer, and ends the battle with the result and the summary. It keeps the decisions in <see cref="HumanBattleSteps"/> and the texts in the presentation project.</para>
/// <para>When to use: One for a battle host. The host calls it at a few points and asks it first whether the client is a party.</para>
/// <para>Expected outcome: An observer's battle reaches it for the question and for the beat reports only.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parts">The match's parts.</param>
/// <param name="wiring">The battle's wiring, which holds the order input.</param>
/// <param name="world">What the match knows around the battle.</param>
internal sealed class HumanBattle(BattleHostParts parts, BattleWiring wiring, BattleWorld world)
{
    private BattleTally _tally = BattleTally.Empty;

    /// <summary>Whether the client is a party of the battle.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the battle's parties from the view each time, never from a flag set at the opening.</para>
    /// <para>When to use: Before each human step.</para>
    /// <para>Expected outcome: True for a client that is not observing and holds a side of the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The newest view, or null.</param>
    public bool IsParty(BattleView? view) => view is not null && BattleParty.Of(view, world.Viewer, world.Observing);

    /// <summary>Sends Ready with the drafted orders.</summary>
    /// <remarks>
    /// <para>Purpose: Plans the marches again, keeps the rest of the longer ones for the next beat and sends the beat's orders. It never goes through the world map's Ready.</para>
    /// <para>When to use: When the player presses Ready, or the box to start the next beat is ticked.</para>
    /// <para>Expected outcome: True when the orders were sent. A failure is a toast and nothing is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view that is on screen.</param>
    public bool Press(BattleView view)
    {
        if (wiring.Orders is not { Planning: { } planning } orders)
        {
            return false;
        }

        BattleReadyOrders ready = BattleOrderPlanner.ForReady(planning, orders.Drafts);
        if (ready.Failure is { } failure)
        {
            parts.Chrome.Toast(failure);
            return false;
        }

        orders.Carry(ready.Continuations);
        parts.Session.ReadyBeat(view.Beat, ready.Orders);
        return true;
    }

    /// <summary>Notes that a view was shown.</summary>
    /// <remarks>
    /// <para>Purpose: The tally learns whether it saw every beat.</para>
    /// <para>When to use: Each time a battle view is shown, also a repeat of the same beat.</para>
    /// <para>Expected outcome: The tally follows the views.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <summary>Takes the orders drafted so far for a beat whose clock ran out.</summary>
    /// <remarks>
    /// <para>Purpose: The host asks for what the player has, and drops what is not valid. The client does the same check as Ready and sends no orders when it fails.</para>
    /// <para>When to use: When the beat clock's send-now message arrives.</para>
    /// <para>Expected outcome: The orders, or none with a toast that says why.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BeatOrders Draft()
    {
        if (wiring.Orders is not { Planning: { } planning } orders)
        {
            return BeatOrders.None;
        }

        BattleReadyOrders ready = BattleOrderPlanner.ForReady(planning, orders.Drafts);
        if (ready.Failure is { } failure)
        {
            parts.Chrome.Toast(failure + " The orders for this beat were dropped.");
            return BeatOrders.None;
        }

        orders.Carry(ready.Continuations);
        return ready.Orders;
    }

    public void Shown(BattleView view) => _tally = _tally.Saw(view.Beat);

    /// <summary>Reports a beat when its playback starts, and counts it for a party.</summary>
    /// <remarks>
    /// <para>Purpose: Files the beat's losses under its own number, and for a party also clears the orders that the beat used and counts it for the summary.</para>
    /// <para>When to use: When the playback of a beat starts, for every viewer of the battle.</para>
    /// <para>Expected outcome: The Reports tab and a toast show the losses of the beat that was just resolved, under the side names for an observer. Nothing is filed for a beat that cost nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="before">The view that the beat was played from.</param>
    /// <param name="after">The view that follows it.</param>
    /// <param name="playback">What the beat did.</param>
    public void BeatStarts(BattleView before, BattleView after, BeatPlayback playback)
    {
        if (IsParty(before))
        {
            _tally = _tally.Fought(before, playback);
            wiring.Orders?.Resolved(after);
        }

        if (world.View is not { } strategic)
        {
            return;
        }

        ImmutableArray<SeatId> order = [.. strategic.Seats.Select(seat => seat.Id)];
        ReportText? text = BeatReport.Build(new BeatReportInput(before, after, playback, world.Observing ? null : world.Viewer, order, owner => SideNames.Of(parts.Map, strategic, owner)));
        if (text is not null)
        {
            parts.Reports()?.FileBeat(ReportKind.Turn, ReportLog.BeatTag(before.Beat), text, true);
        }
    }

    /// <summary>Ends the battle for a party and says whether a dialog is needed.</summary>
    /// <remarks>
    /// <para>Purpose: Files the units that the battle destroyed and the summary, and works out how the battle ends: a dialog for a wipe-out, none after the player's own Exit.</para>
    /// <para>When to use: When the end notice has arrived and the last beat has played.</para>
    /// <para>Expected outcome: True when the dialog is shown, so the battle stays until the player presses Exit Battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="notice">The end notice.</param>
    /// <param name="last">The units that are left after the last beat.</param>
    /// <param name="left">Whether the player pressed Exit.</param>
    /// <param name="ending">The ending dialog.</param>
    public bool Conclude(BattleNotice notice, BattleView last, bool left, BattleEnding ending)
    {
        parts.Reports()?.AddDestroyed(notice.Destroyed);
        Owner player = Owner.Of(world.Viewer ?? throw new InvalidOperationException("A party has a seat."));
        string? sentence = left ? null : HumanBattleResult.Of(last.Units.Select(unit => unit.Owner), player);
        HumanBattleEnd end = HumanBattleSteps.EndOf(left, sentence);
        BattleSummaryText summary = BattleSummary.Build(_tally, player, owner => world.View is { } strategic ? SideNames.Of(parts.Map, strategic, owner) : owner.ToString());
        ReportText text = new([new ReportSection(summary.Title, null, [.. summary.Lines.Select(ReportLine.Of)])]);
        parts.Reports()?.FileBeat(ReportKind.Notice, ReportLog.BeatTag(Math.Max(_tally.LastPlayed, 1)), text, end != HumanBattleEnd.Dialog);
        if (end != HumanBattleEnd.Dialog)
        {
            return false;
        }

        ending.BeginHuman(sentence!, summary.Body);
        return true;
    }

    /// <summary>Starts the next battle's tally.</summary>
    /// <remarks>
    /// <para>Purpose: The tally and the summary belong to one battle.</para>
    /// <para>When to use: When the battle closes.</para>
    /// <para>Expected outcome: An empty tally.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reset() => _tally = BattleTally.Empty;
}
