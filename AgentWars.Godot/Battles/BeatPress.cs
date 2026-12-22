using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Panels;

namespace AgentWars.Godot.Battles;

/// <summary>Works out the Ready button of a battle and presses it for the beat on screen.</summary>
/// <remarks>
/// <para>Purpose: Takes the Ready rules out of <see cref="BattleHost"/>, so the host stays under the size limit.</para>
/// <para>When to use: One for each <see cref="BattleHost"/>.</para>
/// <para>Expected outcome: A party's press sends its orders, a watcher presses nothing and an observer's press sends a bare Ready.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class BeatPress(BattleHostParts parts, BattleWorld world, BeatDesk desk, HumanBattle human, BattleOthersLinks links)
{
    /// <summary>Gives the Ready state while a battle is active.</summary>
    public ReadyState? ReadyNow()
    {
        if (!links.Active())
        {
            return null;
        }

        int planning = 0;
        if (links.Shown() is { } view)
        {
            planning = parts.Cards().Count(card => card.Phase == CommanderPhase.Planning && (card.Seat == view.Lead.Seat || card.Seat == view.Opposing.Seat));
        }

        return BattleReady.Of(new BattleReadyInput(links.Stage(), planning, desk.Pressed, (int)desk.Planning) { IsParty = human.IsParty(links.Shown()), Watching = BattleViewer.Watches(world.Observing, world.Viewer, links.Shown()) });
    }

    /// <summary>Gives the beat whose orders are being given on screen, before Ready is pressed for it.</summary>
    /// <remarks>
    /// <para>Purpose: Save game… may be used while a battle's orders are given, as in the reference, and its suggested name says " battle turn {T}".</para>
    /// <para>When to use: By the game menu's file entries.</para>
    /// <para>Expected outcome: The beat on screen while it is planned and this client has not pressed Ready for it, and otherwise null, also while the battle opens, plays a beat or shows its result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? PlannedBeat() => links.Stage() == BattleStage.Planning && !desk.Pressed && links.Shown() is { } view ? view.Beat : null;

    /// <summary>Presses Ready for the beat on screen.</summary>
    public void Press()
    {
        if (links.Shown() is not { } view || links.Stage() != BattleStage.Planning || desk.Pressed)
        {
            return;
        }

        bool party = human.IsParty(view);
        if (party && !human.Press(view))
        {
            return;
        }

        desk.Asked = (view.Id, view.Beat);
        desk.Pressed = true;
        if (!party)
        {
            parts.Session.ReadyBeat(view.Beat);
        }
    }
}
