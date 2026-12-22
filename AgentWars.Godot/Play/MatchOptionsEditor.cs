using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Views;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Settings;

namespace AgentWars.Godot.Play;

/// <summary>Drives the Match tab of Settings: the player's edit of the match options.</summary>
/// <remarks>
/// <para>Purpose: Keeps the <see cref="MatchOptionsEdit"/> beside the dialog, builds the tab's model for every view, playback and pick, sends what changed on Apply, and shows a refusal in the dialog's note line.</para>
/// <para>When to use: One for each chrome, made with it.</para>
/// <para>Expected outcome: The rows are open only while the host seat plans a turn. Apply sends only what changed, the dialog closes when a view holds the new values, and a refusal puts the fields back and says why.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class MatchOptionsEditor
{
    /// <summary>Whether the options are changed during a match.</summary>
    private readonly bool _live;

    /// <summary>The edit in progress, or none.</summary>
    private MatchOptionsEdit? _edit;

    /// <summary>The latest view of the match.</summary>
    private MatchView? _view;

    /// <summary>Whether the match is being played.</summary>
    private bool _playing;

    /// <summary>Makes the editor of a dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Wires the dialog's opening, picks and Apply to the edit.</para>
    /// <para>When to use: Once, when the chrome is made.</para>
    /// <para>Expected outcome: An editor with no match yet, so the tab says that none is in play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="dialog">The Settings dialog.</param>
    /// <param name="live">Whether the chrome is of a match in play and not a replay.</param>
    public MatchOptionsEditor(SettingsDialog dialog, bool live)
    {
        Dialog = dialog;
        _live = live;
        dialog.Opened += Reopened;
        dialog.MatchChosen += Pick;
        dialog.MatchApplied += Apply;
    }

    /// <summary>The Settings dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client reach the dialog's other choices.</para>
    /// <para>When to use: When the client subscribes to the relief choice.</para>
    /// <para>Expected outcome: The dialog of the chrome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SettingsDialog Dialog { get; }

    /// <summary>Whether the view says that this client may change options.</summary>
    /// <remarks>
    /// <para>Purpose: Only the host seat, or the local observer of a match with no human, may.</para>
    /// <para>When to use: Set by the client for each view, before the chrome shows it.</para>
    /// <para>Expected outcome: False until set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanChange { get; set; }

    /// <summary>Sends what the player changed.</summary>
    /// <remarks>
    /// <para>Purpose: The client sends it to the host through the match session.</para>
    /// <para>When to use: Set by the client when the match starts.</para>
    /// <para>Expected outcome: Called once for each Apply with the draft and which requests to send.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Action<MatchOptionsDraft, bool, bool>? Send { get; set; }

    /// <summary>Tells whether opponent planning is on.</summary>
    /// <remarks>
    /// <para>Purpose: The locked Auto-start AI check shows it, as the reference's dialog does.</para>
    /// <para>When to use: Set by the client when the match starts.</para>
    /// <para>Expected outcome: Read each time the tab is drawn. Without it the check shows Off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool>? Planning { get; set; }

    /// <summary>Tells the tab whether the match is played between computers, and whether a dedicated host runs it.</summary>
    /// <remarks>
    /// <para>Purpose: The options for several humans have a section only in a match between computers, and a dedicated host locks them for everyone.</para>
    /// <para>When to use: The played match sets it once the match has a connection.</para>
    /// <para>Expected outcome: Null for a match in this process, which has no section for them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<(bool Network, bool Dedicated)>? Hosting { get; set; }

    /// <summary>Takes in the view on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Meets the edit with the view's settings and closes the dialog when an Apply is done.</para>
    /// <para>When to use: When the chrome draws a view, and when a playback starts or ends.</para>
    /// <para>Expected outcome: The tab shows the view's settings, locked while a playback runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view on screen.</param>
    /// <param name="playing">Whether a playback runs.</param>
    public void Show(MatchView view, bool playing)
    {
        ArgumentNullException.ThrowIfNull(view);
        _view = view;
        _playing = playing;
        bool done = false;
        if (_edit is null)
        {
            _edit = new MatchOptionsEdit(view.Settings, view.TurnNumber);
        }
        else
        {
            done = _edit.Meet(view.Settings, view.TurnNumber);
        }

        if (done)
        {
            Dialog.Close();
        }

        Refresh();
    }

    /// <summary>Takes in a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the host's reason in the dialog's note line and puts the fields back, instead of a toast.</para>
    /// <para>When to use: When the host refuses a request.</para>
    /// <para>Expected outcome: True when an Apply was waiting and the refusal was its answer. Otherwise nothing happens and the caller shows the refusal as usual.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="detail">The host's reason.</param>
    /// <returns>Whether the refusal was taken.</returns>
    public bool Refused(string detail)
    {
        if (_edit is not { Applying: true })
        {
            return false;
        }

        _edit.Refuse(detail);
        Refresh();
        return true;
    }

    /// <summary>Drops the edits when the dialog opens.</summary>
    /// <remarks>
    /// <para>Purpose: The reference restores the controls when its dialog closes.</para>
    /// <para>When to use: When the dialog opens.</para>
    /// <para>Expected outcome: The draft equals the settings in force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Reopened()
    {
        _edit?.Reset();
        Refresh();
    }

    /// <summary>Takes a pick.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the option in the draft and draws the tab again.</para>
    /// <para>When to use: When the player picks on an open row.</para>
    /// <para>Expected outcome: The draft holds the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="field">The option.</param>
    /// <param name="value">The value.</param>
    private void Pick(MatchField field, int value)
    {
        _edit?.Set(field, value);
        Refresh();
    }

    /// <summary>Sends the changes and waits for the host.</summary>
    /// <remarks>
    /// <para>Purpose: Apply sends only what changed. With nothing changed it just closes.</para>
    /// <para>When to use: When Apply is pressed.</para>
    /// <para>Expected outcome: The requests are sent and the buttons are locked until the host answers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Apply()
    {
        if (_edit is null || _edit.Applying || !Input().Editable)
        {
            return;
        }

        if (!_edit.Changed)
        {
            Dialog.Close();
            return;
        }

        GameLog.Info("Applying changed match options");
        Send?.Invoke(_edit.Draft, _edit.RulesChanged, _edit.TalkChanged);
        _edit.BeginApply();
        Refresh();
    }

    /// <summary>Says what the client may do now.</summary>
    /// <remarks>
    /// <para>Purpose: The host seat may change options only while it plans a turn: not during a playback, not while a turn resolves, not after the match.</para>
    /// <para>When to use: When building the tab.</para>
    /// <para>Expected outcome: The input of the tab's model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The input.</returns>
    private MatchTabInput Input() => new()
    {
        Live = _live,
        CanChange = CanChange && _live,
        Locked = _playing || _view is not { Phase: MatchPhase.Planning, Result: null },
        AutoStart = Planning?.Invoke() == true,
        Network = Hosting?.Invoke().Network == true,
        Dedicated = Hosting?.Invoke().Dedicated == true,
    };

    /// <summary>Draws the tab.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the dialog the model of the edit.</para>
    /// <para>When to use: After every change.</para>
    /// <para>Expected outcome: The dialog shows the tab, or says that no match is in play.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Refresh() => Dialog.ShowMatch(_edit is null ? null : MatchTabModel.Of(_edit, Input()));
}
