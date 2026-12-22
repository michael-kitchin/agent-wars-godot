using AgentWars.Core.Battles;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Board;
using AgentWars.Godot.Play;

namespace AgentWars.Godot.Battles;

/// <summary>Decides and shows how a battle that has ended is left.</summary>
/// <remarks>
/// <para>Purpose: Applies <see cref="BattleEndRules"/>: leave at once, show a notice that a timer closes, or wait for Ok. It owns the clock of the timed notice and closes the Settings dialog when the result opens.</para>
/// <para>When to use: One for each match, owned by <see cref="BattleHost"/>.</para>
/// <para>Expected outcome: <see cref="Showing"/> is true from <see cref="Begin"/> until Ok, the timer or <see cref="Reset"/>. The finish callback runs once when the player is done.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="parts">The host's inputs.</param>
/// <param name="finish">What the host does when the result has been read.</param>
/// <param name="human">The part of the battle that belongs to a player who fights it.</param>
/// <param name="watching">The held battle of other players.</param>
/// <param name="desk">What this client has said about the beat on screen.</param>
/// <param name="world">What the newest world view says.</param>
internal sealed class BattleEnding(BattleHostParts parts, Action finish, HumanBattle human, BattleWatching watching, BeatDesk desk, BattleWorld world)
{
    /// <summary>The clock of the timed notice.</summary>
    private readonly BattleNoticeClock _clock = new();

    /// <summary>Whether Ok is wired.</summary>
    private bool _wired;

    /// <summary>Tells whether a result shows.</summary>
    public bool Showing { get; private set; }

    /// <summary>Starts the end of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses between leaving now and showing the result.</para>
    /// <para>When to use: When the ending notice has arrived and its last beat has played.</para>
    /// <para>Expected outcome: True when a result now shows and the host waits. False when the battle is to close now.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="notice">The ending notice.</param>
    /// <param name="last">The battle's last view.</param>
    /// <param name="world">The newest world view, which names the sides.</param>
    /// <param name="left">Whether this client left the battle.</param>
    public bool Begin(BattleNotice notice, BattleView last, MatchView? world, bool left)
    {
        bool auto = parts.Chrome.AutoAdvanceTicked;
        BattleEndStep step = BattleEndRules.For(notice.EndReason, auto, left);
        string? winner = notice.Winner is { } owner && world is not null ? SideNames.Of(parts.Map, world, owner) : null;
        // The last view names the beat to be played next, so the beats completed are one fewer, as the reference's turn number minus one.
        string? sentence = BattleResultTexts.Of(notice.EndReason, winner, Math.Max(0, last.Beat - 1), left);
        if (step == BattleEndStep.LeaveNow || sentence is null)
        {
            return false;
        }

        Wire();

        parts.Chrome.Options.Dialog.Close();
        parts.Chrome.Ends.BattleResult.Ask(sentence, step == BattleEndStep.TimedNotice);
        if (step == BattleEndStep.TimedNotice)
        {
            _clock.Start((long)global::Godot.Time.GetTicksMsec());
        }

        Showing = true;
        return true;
    }

    /// <summary>Shows how the battle ended, or closes it at once.</summary>
    /// <remarks>
    /// <para>Purpose: Files what the battle destroyed and chooses the ending of a watcher, of a party and of an observer.</para>
    /// <para>When to use: When the ending notice has arrived and the last beat has played.</para>
    /// <para>Expected outcome: A result shows, or the finish callback runs at once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="notice">The ending notice.</param>
    /// <param name="last">The battle's last view, or null when none was shown.</param>
    public void Conclude(BattleNotice notice, BattleView? last)
    {
        if (watching.Wanted)
        {
            parts.Reports()?.AddDestroyed(notice.Destroyed);
            finish();
            return;
        }

        if (last is not null && human.IsParty(last))
        {
            if (!human.Conclude(notice, last, desk.ExitSent, this))
            {
                finish();
            }

            return;
        }

        parts.Reports()?.AddDestroyed(notice.Destroyed);
        if (last is null || !Begin(notice, last, world.View, desk.ExitSent))
        {
            finish();
        }
    }

    /// <summary>Closes a timed notice when its time is up.</summary>
    /// <remarks>
    /// <para>Purpose: A notice that a timer closes ends after three seconds, unless the player unticks the start of the next turn.</para>
    /// <para>When to use: Each frame while <see cref="Showing"/>.</para>
    /// <para>Expected outcome: Runs the finish callback once when the time is up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Tick()
    {
        if (_clock.Update((long)global::Godot.Time.GetTicksMsec(), parts.Chrome.AutoAdvanceTicked))
        {
            finish();
        }
    }

    /// <summary>Hides the result and stops the clock.</summary>
    /// <remarks>
    /// <para>Purpose: The battle is over, however the result was left.</para>
    /// <para>When to use: When the battle closes.</para>
    /// <para>Expected outcome: <see cref="Showing"/> is false and the window is hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reset()
    {
        _clock.Stop();
        Showing = false;
        parts.Chrome.Ends.BattleResult.Close();
    }

    /// <summary>Shows the result of a battle that the player fought.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's human form: the sentence, the summary and one Exit Battle button. There is no timer, whatever the "Start the next turn…" box says, and nothing but the button closes it.</para>
    /// <para>When to use: After the last beat of a battle that the player fought was wiped out.</para>
    /// <para>Expected outcome: The dialog shows until the player presses its button, which finishes the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The result sentence.</param>
    /// <param name="summary">The summary lines joined with line feeds.</param>
    public void BeginHuman(string sentence, string summary)
    {
        Wire();
        parts.Chrome.Options.Dialog.Close();
        parts.Chrome.Ends.BattleResult.AskHuman(sentence, summary);
        Showing = true;
    }

    private void Wire()
    {
        if (_wired)
        {
            return;
        }

        parts.Chrome.Ends.BattleResult.OkPressed += () =>
        {
            if (Showing)
            {
                finish();
            }
        };
        _wired = true;
    }
}
