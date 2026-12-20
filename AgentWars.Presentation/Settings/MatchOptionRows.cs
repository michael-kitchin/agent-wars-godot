using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Settings;

/// <summary>The rows of the options for several humans in the Match tab of Settings.</summary>
/// <remarks>
/// <para>Purpose: A match between computers has a turn timer, a rule for a player who drops, a rule for the pause and a rule for what a knocked-out player sees. The host seat changes the first three while it plans a turn. Every other seat, and every seat of a dedicated host, sees them locked. What a knocked-out player sees is fixed when the match starts, so its row is always locked.</para>
/// <para>When to use: By <see cref="MatchTabModel"/> for a match with <see cref="MatchTabInput.Network"/> set.</para>
/// <para>Expected outcome: Four rows, with the three that can change open exactly when the tab's rows are open.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MatchOptionRows
{
    /// <summary>Makes the rows.</summary>
    /// <remarks>
    /// <para>Purpose: The same pick-and-apply flow as the other rows, with the draft's values and the marks for a change that arrived while the player edited.</para>
    /// <para>When to use: When the tab is built.</para>
    /// <para>Expected outcome: The turn timer, the dropped-player rule and the pause rule as choices, and the knocked-out view as a fixed row.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the edit is null.</para>
    /// </remarks>
    /// <param name="edit">The edit that holds the draft and the settings in force.</param>
    /// <param name="open">Whether the player may pick.</param>
    /// <returns>The rows.</returns>
    public static ImmutableArray<MatchTabRow> Of(MatchOptionsEdit edit, bool open)
    {
        ArgumentNullException.ThrowIfNull(edit);
        return
        [
            MatchTabModel.Choice(edit, MatchField.TurnTimer, "TurnTimer", HumanOptionTexts.TurnTimerLabel, HumanOptionTexts.TurnTimerTip, open, [.. HumanOptionTexts.TurnTimers.Select(minutes => new MatchChoice(HumanOptionTexts.TurnTimerShort(minutes), minutes ?? 0))]),
            MatchTabModel.Choice(edit, MatchField.PlayerDrops, "PlayerDrops", HumanOptionTexts.PlayerDropsLabel, HumanOptionTexts.PlayerDropsTip, open, [.. HumanOptionTexts.DropChoices.Select(drops => new MatchChoice(HumanOptionTexts.DropsValue(drops), (int)drops))]),
            MatchTabModel.Choice(edit, MatchField.PauseOnDisconnect, "PauseOnDisconnect", HumanOptionTexts.PauseLabel, HumanOptionTexts.PauseTip, open, [.. HumanOptionTexts.PauseChoices.Select(pause => new MatchChoice(HumanOptionTexts.PauseValue(pause), (int)pause))]),
            new("KnockedOutSee", HumanOptionTexts.KnockedOutSeeLabel, HumanOptionTexts.KnockedOutValue(edit.Settings.Humans.KnockedOutSee), HumanOptionTexts.KnockedOutSeeTip + " The match's start sets this, and nothing changes it during the match."),
        ];
    }
}
