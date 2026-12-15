using System.Collections.Immutable;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Settings;

/// <summary>The player's edit of the match's options while the Settings dialog is open.</summary>
/// <remarks>
/// <para>Purpose: Keeps the draft beside the settings in force. A view that arrives while the player edits changes only the fields the player has not touched, and marks a touched field whose value in force changed meanwhile. Apply sends what differs.</para>
/// <para>When to use: One for a match, made when its first view arrives. It follows every view.</para>
/// <para>Expected outcome: The draft equals the settings in force until the player picks something. A turn limit before the current turn is never chosen, because the reference offers only the limits that are not before it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MatchOptionsEdit
{
    /// <summary>The words that the note shows when the host has no better reason to refuse.</summary>
    public const string SaveFailed = "The settings could not be saved.";

    /// <summary>The fields that the player has edited and that wait for approval.</summary>
    private ImmutableHashSet<MatchField> _marked = [];

    /// <summary>Starts an edit on a view's settings.</summary>
    /// <remarks>
    /// <para>Purpose: Makes a draft equal to the settings in force.</para>
    /// <para>When to use: When the first view of a match arrives.</para>
    /// <para>Expected outcome: An edit with no change.</para>
    /// <para>Exceptions: An argument null exception when the settings are null.</para>
    /// </remarks>
    /// <param name="settings">The settings in force.</param>
    /// <param name="turn">The current turn.</param>
    public MatchOptionsEdit(MatchSettings settings, int turn)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Settings = settings;
        Turn = turn;
        Live = MatchOptionsDraft.Of(settings);
        Draft = Live;
    }

    /// <summary>The settings in force.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the options that never change, such as the size and the fog.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: The settings of the last view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchSettings Settings { get; private set; }

    /// <summary>The current turn.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which turn limits are offered.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: The turn of the last view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Turn { get; private set; }

    /// <summary>The options in force.</summary>
    /// <remarks>
    /// <para>Purpose: What a field falls back to.</para>
    /// <para>When to use: When comparing.</para>
    /// <para>Expected outcome: The values of the last view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchOptionsDraft Live { get; private set; }

    /// <summary>The player's draft.</summary>
    /// <remarks>
    /// <para>Purpose: What the rows show.</para>
    /// <para>When to use: When building the rows and on Apply.</para>
    /// <para>Expected outcome: The settings in force with the player's edits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MatchOptionsDraft Draft { get; private set; }

    /// <summary>Whether an Apply waits for the host.</summary>
    /// <remarks>
    /// <para>Purpose: Locks the dialog's buttons until the host answers.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: True between Apply and the answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Applying { get; private set; }

    /// <summary>The reason the host gave for its last refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Shown in the dialog's note line.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: Null until a refusal, and again after the next pick.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Refusal { get; private set; }

    /// <summary>The turn limits that are not before the current turn.</summary>
    /// <remarks>
    /// <para>Purpose: The reference offers only these.</para>
    /// <para>When to use: When building the list and choosing a limit.</para>
    /// <para>Expected outcome: Some of 20, 30, 40, 50 and 100, none once the turn passes 100.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<int> OpenLimits => [.. LobbyOptionTexts.TurnLimits.Where(limit => limit >= Turn)];

    /// <summary>Whether any option differs from the settings in force.</summary>
    /// <remarks>
    /// <para>Purpose: Tells Apply whether there is anything to send.</para>
    /// <para>When to use: When building the rows and on Apply.</para>
    /// <para>Expected outcome: True when the player changed something.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Changed => RulesChanged || TalkChanged;

    /// <summary>Whether the rule, the limit or a bonus differs.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether Apply sends a change of the rules.</para>
    /// <para>When to use: On Apply.</para>
    /// <para>Expected outcome: True when one of the six differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool RulesChanged => MatchOptionsDraft.Fields.Any(option => IsRule(option) && IsEdited(option));

    /// <summary>Whether AI-to-AI messages or an allowance differs.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether Apply sends a change of the options for messages.</para>
    /// <para>When to use: On Apply.</para>
    /// <para>Expected outcome: True when one of the six differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TalkChanged => MatchOptionsDraft.Fields.Any(option => !IsRule(option) && IsEdited(option));

    /// <summary>Tells whether an option belongs to the change of the rules.</summary>
    /// <remarks>
    /// <para>Purpose: Splits the twelve fields between the two requests.</para>
    /// <para>When to use: On Apply and in tests.</para>
    /// <para>Expected outcome: True for the rule, the limit and the four bonuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="field">The option.</param>
    /// <returns>Whether it is a rule.</returns>
    public static bool IsRule(MatchField field) => field <= MatchField.Weather;

    /// <summary>Tells whether the player has changed an option.</summary>
    /// <remarks>
    /// <para>Purpose: Marks an edited field and decides what Apply sends.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: True when the draft differs from the settings in force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="field">The option.</param>
    /// <returns>Whether it was edited.</returns>
    public bool IsEdited(MatchField field) => Draft.Differs(Live, field);

    /// <summary>Tells whether an option's value in force changed while the player edited it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the row carry a mark.</para>
    /// <para>When to use: When building the rows.</para>
    /// <para>Expected outcome: True until the player picks it again or the dialog opens afresh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="field">The option.</param>
    /// <returns>Whether it is marked.</returns>
    public bool IsMarked(MatchField field) => _marked.Contains(field);

    /// <summary>Takes in a new view.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the player's edits, takes the new value for every field the player has not touched, and marks a touched field whose value in force changed.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: True when an Apply was waiting and the host has now made the draft the settings in force.</para>
    /// <para>Exceptions: An argument null exception when the settings are null.</para>
    /// </remarks>
    /// <param name="settings">The settings in force.</param>
    /// <param name="turn">The current turn.</param>
    /// <returns>Whether the Apply finished.</returns>
    public bool Meet(MatchSettings settings, int turn)
    {
        ArgumentNullException.ThrowIfNull(settings);
        MatchOptionsDraft next = MatchOptionsDraft.Of(settings);
        ImmutableHashSet<MatchField>.Builder marked = _marked.ToBuilder();
        foreach (MatchField field in MatchOptionsDraft.Fields.Where(field => next.Differs(Live, field)))
        {
            if (Draft.Differs(Live, field))
            {
                marked.Add(field);
            }
            else
            {
                Draft = Draft.With(field, next.Value(field));
            }
        }

        Settings = settings;
        Turn = turn;
        Live = next;
        _marked = [.. marked.Where(field => IsEdited(field))];
        Fit();
        if (!Applying || Changed)
        {
            return false;
        }

        Applying = false;
        return true;
    }

    /// <summary>Sets one option.</summary>
    /// <remarks>
    /// <para>Purpose: Records a pick of the player. Picking the turn-limit rule while the limit is no longer offered takes the first limit that is.</para>
    /// <para>When to use: When the player picks an entry.</para>
    /// <para>Expected outcome: The draft holds the value, the field's mark and the last refusal are gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="field">The option.</param>
    /// <param name="value">The value, as <see cref="MatchOptionsDraft.Value"/> reads it.</param>
    public void Set(MatchField field, int value)
    {
        Draft = Draft.With(field, value);
        _marked = _marked.Remove(field);
        Refusal = null;
        Fit();
    }

    /// <summary>Drops every edit.</summary>
    /// <remarks>
    /// <para>Purpose: Returns the draft to the settings in force, as the reference's dialog does when it opens or closes.</para>
    /// <para>When to use: When the dialog opens or Cancel is pressed.</para>
    /// <para>Expected outcome: The draft equals the settings in force, with no mark, no note and nothing waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Reset()
    {
        Draft = Live;
        _marked = [];
        Refusal = null;
        Applying = false;
    }

    /// <summary>Notes that Apply sent its requests.</summary>
    /// <remarks>
    /// <para>Purpose: Locks the buttons until the host answers.</para>
    /// <para>When to use: On Apply, after the requests were sent.</para>
    /// <para>Expected outcome: Applying is true and the note is gone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void BeginApply()
    {
        Applying = true;
        Refusal = null;
    }

    /// <summary>Takes in the host's refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the reason in the note line and puts every field back to its value in force.</para>
    /// <para>When to use: When the host refused a request while Apply waited.</para>
    /// <para>Expected outcome: The draft equals the settings in force, and the note holds the reason, or the words of <see cref="SaveFailed"/> when the host gave none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="detail">The host's reason.</param>
    public void Refuse(string? detail)
    {
        Draft = Live;
        _marked = [];
        Applying = false;
        Refusal = string.IsNullOrWhiteSpace(detail) ? SaveFailed : detail;
    }

    /// <summary>Keeps the drafted turn limit among the offered ones.</summary>
    /// <remarks>
    /// <para>Purpose: Under the turn-limit rule, a limit that is before the current turn is replaced by the first one that is not, as the reference does.</para>
    /// <para>When to use: After any change to the draft or the turn.</para>
    /// <para>Expected outcome: The draft's limit is offered, unless none is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Fit()
    {
        ImmutableArray<int> open = OpenLimits;
        if (Draft.Rule == VictoryRule.MostCityHexesAtTurnLimit && !open.IsEmpty && !open.Contains(Draft.TurnLimit))
        {
            Draft = Draft with { TurnLimit = open[0] };
        }
    }
}
