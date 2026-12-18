using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles.Planning;

namespace AgentWars.Presentation.Battles.Entry;

/// <summary>What the client shows when a battle that the player fought ends.</summary>
/// <remarks>
/// <para>Purpose: The answer of <see cref="HumanBattleSteps.EndOf"/>.</para>
/// <para>When to use: When the last beat has played or the player left.</para>
/// <para>Expected outcome: One of three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum HumanBattleEnd
{
    /// <summary>Leave at once, with no dialog and no summary notice.</summary>
    Leave,

    /// <summary>Show the dialog with the sentence and the summary, and one Exit Battle button.</summary>
    Dialog,

    /// <summary>Leave with no dialog, but file the summary and show it as a toast. The player pressed Exit.</summary>
    NoticeOnly,
}

/// <summary>Decisions of a battle that the player fights, kept apart so each can be tested.</summary>
/// <remarks>
/// <para>Purpose: Which drafts survive which update, and which ending shows what.</para>
/// <para>When to use: By the human battle.</para>
/// <para>Expected outcome: Plain answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HumanBattleSteps
{
    /// <summary>Gives the drafts after a view arrives.</summary>
    /// <remarks>
    /// <para>Purpose: A new beat starts from the marches that go on beyond the beat that was sent, as <see cref="AfterBeat"/> gives them. The same beat again, as after a cargo edit, keeps the drafts of units that are still there.</para>
    /// <para>When to use: When a battle view is shown.</para>
    /// <para>Expected outcome: The new drafts.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="current">The drafts so far.</param>
    /// <param name="carried">The continuing marches that Ready kept.</param>
    /// <param name="shownBeat">The beat that was on screen, or 0 when none was.</param>
    /// <param name="view">The view that arrived.</param>
    public static BattleDrafts NextDrafts(BattleDrafts current, ImmutableArray<BeatMove> carried, int shownBeat, BattleView view)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(view);
        return view.Beat != shownBeat ? AfterBeat(carried, view) : current.Pruned(view);
    }

    /// <summary>Gives the drafts that a resolved beat leaves.</summary>
    /// <remarks>
    /// <para>Purpose: The reference clears the orders as soon as the beat is resolved, and keeps only the marches that go on, of units that are still in the battle. A march of a destroyed unit would make the planner refuse the whole next beat.</para>
    /// <para>When to use: When a beat's playback starts, and when a new beat is shown without one.</para>
    /// <para>Expected outcome: The continuing marches of the units that are left.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null view.</para>
    /// </remarks>
    /// <param name="carried">The continuing marches that Ready kept.</param>
    /// <param name="after">The battle after the beat.</param>
    public static BattleDrafts AfterBeat(ImmutableArray<BeatMove> carried, BattleView after) =>
        BattleDrafts.AfterBeat(carried.IsDefault ? [] : carried).Pruned(after);

    /// <summary>Chooses how a battle that the player fought ends.</summary>
    /// <remarks>
    /// <para>Purpose: After the player's own Exit there is no dialog, as in the reference. A wipe-out shows the dialog, which stays until the player presses Exit Battle. Anything else with no sentence leaves at once.</para>
    /// <para>When to use: When the end notice has arrived and the last beat has played.</para>
    /// <para>Expected outcome: One <see cref="HumanBattleEnd"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="leftByThisClient">Whether the player pressed Exit.</param>
    /// <param name="sentence">The result sentence, or null.</param>
    public static HumanBattleEnd EndOf(bool leftByThisClient, string? sentence)
    {
        if (leftByThisClient)
        {
            return HumanBattleEnd.NoticeOnly;
        }

        return sentence is null ? HumanBattleEnd.Leave : HumanBattleEnd.Dialog;
    }
}
