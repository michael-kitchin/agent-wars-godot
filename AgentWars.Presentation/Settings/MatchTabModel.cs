using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Settings;

/// <summary>What the Match tab of Settings shows: the options of the match in play, open for the host seat while it plans a turn.</summary>
/// <remarks>
/// <para>Purpose: Reads every option from the edit and words it with <see cref="LobbyOptionTexts"/> and <see cref="AgreementTexts"/>, so the new-game screen and this tab say the same. Only what the view really carries is shown: a replay's view holds the size, the rule, the turn limit, the fog and the bonuses of its recording and nothing else, so its tab has no row of the options for messages and agreements.</para>
/// <para>When to use: When a view, a playback, an edit or a refusal changes what the tab shows.</para>
/// <para>Expected outcome: An immutable value. The rows are open only for a client that may change options, while a turn is planned. Everyone else sees every row locked, with a note that says why.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Note">The line under the tabs, or null when there is nothing to say.</param>
/// <param name="Editable">Whether the rows that can change are open, so the page offers Cancel and Apply and not Close.</param>
/// <param name="Applying">Whether an Apply waits for the host.</param>
/// <param name="Sections">The groups in order.</param>
public sealed record MatchTabModel(string? Note, bool Editable, bool Applying, ImmutableArray<MatchTabSection> Sections)
{
    /// <summary>The line under the tabs while no option can change and the player may not change them.</summary>
    /// <remarks>
    /// <para>Purpose: Says whose settings these are.</para>
    /// <para>When to use: For a client that is not the host seat.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string InForce = "These are the settings in force.";

    /// <summary>The line under the tabs while the host seat cannot change options.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sentence, for a playback or a turn that resolves.</para>
    /// <para>When to use: For the host seat, outside planning.</para>
    /// <para>Expected outcome: Says when they can change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string ReadOnlyNote = "These are the settings in force. They can be changed while you plan a turn on the world map.";

    /// <summary>The line under the tabs for a client that is not the host seat.</summary>
    /// <remarks>
    /// <para>Purpose: With several humans only the host seat changes options.</para>
    /// <para>When to use: For every client that may not change them.</para>
    /// <para>Expected outcome: Says who can.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NotHostNote = "These are the settings in force. Only the host seat can change them.";

    /// <summary>The note of the tab in a match that a dedicated host runs.</summary>
    /// <remarks>
    /// <para>Purpose: Says why no row can change, since no seat holds the host's control.</para>
    /// <para>When to use: When the match has a dedicated host.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string DedicatedNote = "These are the settings in force. A dedicated host keeps them as they are while it runs.";

    /// <summary>The words of the tab when no match is in play.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the tab before a match starts.</para>
    /// <para>When to use: When there is no view.</para>
    /// <para>Expected outcome: A sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoMatch = "No match is in play.";

    /// <summary>Reads an edit.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the rows of Forces, Victory, Rules, Agreements and Other from the draft, the settings in force and what the client may do.</para>
    /// <para>When to use: For every view, playback, edit and refusal; the model is equal while what it shows is.</para>
    /// <para>Expected outcome: Rows with value equality, so an unchanged tab does not rebuild.</para>
    /// <para>Exceptions: An argument null exception when an argument is null.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    /// <param name="input">What the client may do.</param>
    /// <returns>The model.</returns>
    public static MatchTabModel Of(MatchOptionsEdit edit, MatchTabInput input)
    {
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(input);
        bool open = input.Editable && !edit.Applying;
        MatchOptionsDraft draft = edit.Draft;
        bool limited = draft.Rule == VictoryRule.MostCityHexesAtTurnLimit;
        var sections = ImmutableArray.CreateBuilder<MatchTabSection>();
        sections.Add(new("FORCES",
        [
            new("GameSize", "Game size", LobbyOptionTexts.SizeLabel(edit.Settings.Size), LobbyOptionTexts.SizeTip),
            new("StartMonth", "Starting month", MonthName(edit.Settings.Bonuses.StartMonth), LobbyOptionTexts.MonthTip),
        ]));
        sections.Add(new("VICTORY",
        [
            Choice(edit, MatchField.Rule, "Rule", "Rule", LobbyOptionTexts.RuleTip, open, [Pick(VictoryRule.LastSideStanding), Pick(VictoryRule.MostCityHexesAtTurnLimit) with { Enabled = !edit.OpenLimits.IsEmpty }]),
            limited
                ? Choice(edit, MatchField.TurnLimit, "TurnLimit", "Turn limit", LobbyOptionTexts.TurnLimitTip, open, [.. LobbyOptionTexts.TurnLimits.Select(turns => new MatchChoice(LobbyOptionTexts.TurnLimitLabel(turns), turns, turns >= edit.Turn))])
                : Choice(edit, MatchField.TurnLimit, "TurnLimit", "Turn limit", LobbyOptionTexts.TurnLimitTip, false, [new MatchChoice(LobbyOptionTexts.Unlimited, draft.TurnLimit)]),
            Choice(edit, MatchField.AiOnlyBattles, "AiOnlyBattles", "AI-only battles", LobbyOptionTexts.AiOnlyBattlesTip, open, [.. LobbyOptionTexts.AiOnlyModes.Select(mode => new MatchChoice(AiOnlyBattleModes.Label(mode), (int)mode))]),
            draft.AiOnlyBattles == AiOnlyBattles.None
                ? Choice(edit, MatchField.BeatLimit, "BeatLimit", "Beat limit", LobbyOptionTexts.BeatLimitTip, false, [new MatchChoice(LobbyOptionTexts.Unlimited, 0)])
                : Choice(edit, MatchField.BeatLimit, "BeatLimit", "Beat limit", LobbyOptionTexts.BeatLimitTip, open, [.. LobbyOptionTexts.BeatLimits.Select(beats => new MatchChoice(LobbyOptionTexts.BeatLimitLabel(beats), beats ?? 0))]),
        ]));
        sections.Add(new("RULES",
        [
            Level(edit, MatchField.Origin, "Origin", open),
            Level(edit, MatchField.Tech, "Tech", open),
            Level(edit, MatchField.Terrain, "Terrain", open),
            Level(edit, MatchField.Weather, "Weather", open),
        ]));
        if (input.Live)
        {
            sections.Add(new("AGREEMENTS", [.. AgreementTexts.Kinds.Select(kind => Agreement(edit, kind, open))]));
        }

        ImmutableArray<MatchTabRow>.Builder other = ImmutableArray.CreateBuilder<MatchTabRow>();
        other.Add(new("Fog", "Fog of war", edit.Settings.FogOfWar ? MatchTabRow.OnValue : MatchTabRow.OffValue, LobbyOptionTexts.FogTip, true));
        other.Add(SightCuesRow(edit, open));
        if (input.Live)
        {
            other.Add(Check(edit, MatchField.AiMessages, "AiMessages", AgreementTexts.AiMessagesLabel, AgreementTexts.AiMessagesTip, open));
            other.Add(new("KnockedOut", AgreementTexts.KnockedOutLabel, edit.Settings.Diplomacy.KnockedOutMayMessage ? MatchTabRow.OnValue : MatchTabRow.OffValue, AgreementTexts.KnockedOutTip, true));
            other.Add(new("RevealDirect", AgreementTexts.RevealLabel, edit.Settings.Diplomacy.RevealDirectMessages ? MatchTabRow.OnValue : MatchTabRow.OffValue, AgreementTexts.RevealTip, true));
            other.Add(new("AutoStart", "Auto-start AI", input.AutoStart ? MatchTabRow.OnValue : MatchTabRow.OffValue, AgreementTexts.AutoStartMatchTip, true));
        }

        if (input.Live && input.Network)
        {
            sections.Add(new("PLAYERS", MatchOptionRows.Of(edit, open)));
        }

        sections.Add(new("OTHER", other.ToImmutable()));
        return new MatchTabModel(NoteOf(edit, input), input.Editable, edit.Applying, sections.ToImmutable());
    }

    /// <summary>Chooses the line under the tabs.</summary>
    /// <remarks>
    /// <para>Purpose: An open tab says nothing unless the host refused; the others say why they are locked.</para>
    /// <para>When to use: When making the model.</para>
    /// <para>Expected outcome: A sentence, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    /// <param name="input">What the client may do.</param>
    /// <returns>The note.</returns>
    private static string? NoteOf(MatchOptionsEdit edit, MatchTabInput input)
    {
        if (!input.Live)
        {
            return InForce;
        }

        if (input.Dedicated)
        {
            return DedicatedNote;
        }

        if (!input.CanChange)
        {
            return NotHostNote;
        }

        return input.Locked ? ReadOnlyNote : edit.Refusal;
    }

    /// <summary>Names a rule as an entry.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the rule list its entries.</para>
    /// <para>When to use: When making the Rule row.</para>
    /// <para>Expected outcome: An entry whose value is the rule's number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rule">The rule.</param>
    /// <returns>The entry.</returns>
    private static MatchChoice Pick(VictoryRule rule) => new(LobbyOptionTexts.RuleLabel(rule), (int)rule);

    /// <summary>Names a month.</summary>
    /// <remarks>
    /// <para>Purpose: Words the starting month.</para>
    /// <para>When to use: When making the Forces rows.</para>
    /// <para>Expected outcome: The month's name, or January for a number that is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="month">The month from 1 to 12.</param>
    /// <returns>The name.</returns>
    private static string MonthName(int month) => LobbyOptionTexts.Months[month is >= 1 and <= 12 ? month - 1 : 0];

    /// <summary>Makes the row of a list.</summary>
    /// <remarks>
    /// <para>Purpose: Selects the draft's value, marks the row when its value in force changed, and says so in the tip.</para>
    /// <para>When to use: For every row that can change.</para>
    /// <para>Expected outcome: A row with its entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    /// <param name="field">The option.</param>
    /// <param name="name">The node name.</param>
    /// <param name="label">The label.</param>
    /// <param name="tip">The tip.</param>
    /// <param name="open">Whether the player may pick.</param>
    /// <param name="choices">The entries.</param>
    /// <returns>The row.</returns>
    internal static MatchTabRow Choice(MatchOptionsEdit edit, MatchField field, string name, string label, string tip, bool open, ImmutableArray<MatchChoice> choices)
    {
        int selected = edit.Draft.Value(field);
        MatchChoice shown = choices.FirstOrDefault(choice => choice.Value == selected) ?? choices[0];
        bool marked = edit.IsMarked(field);
        return new MatchTabRow(name, label, shown.Label, marked ? tip + Changed(choices.FirstOrDefault(choice => choice.Value == edit.Live.Value(field))?.Label) : tip)
        {
            Field = field,
            IsOpen = open,
            Marked = marked,
            Choices = choices,
            Selected = shown.Value,
        };
    }

    /// <summary>Makes the row of a bonus.</summary>
    /// <remarks>
    /// <para>Purpose: Off, Default and High, in the words of the new-game screen.</para>
    /// <para>When to use: For the four bonus rows.</para>
    /// <para>Expected outcome: A row with the three entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    /// <param name="field">The option.</param>
    /// <param name="name">The bonus's name.</param>
    /// <param name="open">Whether the player may pick.</param>
    /// <returns>The row.</returns>
    private static MatchTabRow Level(MatchOptionsEdit edit, MatchField field, string name, bool open) =>
        Choice(edit, field, name + "Bonus", name + " bonus", LobbyOptionTexts.BonusTip(name), open, [.. LobbyOptionTexts.Levels.Select(level => new MatchChoice(LobbyOptionTexts.LevelLabel(level), (int)level))]);

    /// <summary>Makes the row of an agreement list.</summary>
    /// <remarks>
    /// <para>Purpose: A list is open only while AI-to-AI messages are on in the draft, and says so in its tip when they are not.</para>
    /// <para>When to use: For the five agreement rows.</para>
    /// <para>Expected outcome: A row with the four allowances.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    /// <param name="kind">The kind of agreement.</param>
    /// <param name="open">Whether the player may pick at all.</param>
    /// <returns>The row.</returns>
    private static MatchTabRow Agreement(MatchOptionsEdit edit, AgreementKind kind, bool open)
    {
        MatchField field = kind switch
        {
            AgreementKind.NonAggression => MatchField.NonAggression,
            AgreementKind.CeasefireInPlace => MatchField.CeasefireInPlace,
            AgreementKind.NoEntryZone => MatchField.NoEntryZone,
            AgreementKind.JointAction => MatchField.JointAction,
            _ => MatchField.InformationSharing,
        };
        bool messages = edit.Draft.AiMessages;
        MatchTabRow row = Choice(edit, field, "Agreement" + kind, AgreementNames.Label(kind), AgreementTexts.Tip(kind), open && messages, [.. AgreementTexts.Allowances.Select(allowance => new MatchChoice(AgreementTexts.AllowanceLabel(allowance), (int)allowance))]);
        return messages ? row : row with { Tip = AgreementTexts.NeedMessagesTip };
    }

    /// <summary>Makes the Sight cues row.</summary>
    /// <remarks>
    /// <para>Purpose: With fog of war off, which a match cannot change, the row shows Off, locked, with the reference's sentence. Otherwise it is a check like AI-to-AI messages.</para>
    /// <para>When to use: When making the model.</para>
    /// <para>Expected outcome: A check row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    /// <param name="open">Whether the player may pick.</param>
    /// <returns>The row.</returns>
    private static MatchTabRow SightCuesRow(MatchOptionsEdit edit, bool open)
    {
        SightCuesFogRule rule = SightCuesFogRule.Of(edit.Settings.FogOfWar, true);
        return rule.Disabled
            ? new MatchTabRow("SightCues", "Sight cues", MatchTabRow.OffValue, rule.Tip, true)
            : Check(edit, MatchField.SightCues, "SightCues", "Sight cues", rule.Tip, open);
    }

    /// <summary>Makes the row of a check that can change.</summary>
    /// <remarks>
    /// <para>Purpose: Shows On or Off, marks the row when its value in force changed, and says so in the tip.</para>
    /// <para>When to use: For the AI-to-AI messages check.</para>
    /// <para>Expected outcome: A check row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    /// <param name="field">The option.</param>
    /// <param name="name">The node name.</param>
    /// <param name="label">The label.</param>
    /// <param name="tip">The tip.</param>
    /// <param name="open">Whether the player may pick.</param>
    /// <returns>The row.</returns>
    private static MatchTabRow Check(MatchOptionsEdit edit, MatchField field, string name, string label, string tip, bool open)
    {
        int selected = edit.Draft.Value(field);
        bool marked = edit.IsMarked(field);
        return new MatchTabRow(name, label, selected == 1 ? MatchTabRow.OnValue : MatchTabRow.OffValue, marked ? tip + Changed(edit.Live.Value(field) == 1 ? MatchTabRow.OnValue : MatchTabRow.OffValue) : tip, true)
        {
            Field = field,
            IsOpen = open,
            Marked = marked,
            Selected = selected,
        };
    }

    /// <summary>Words the sentence that a row carries when its value in force changed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player what the value is now.</para>
    /// <para>When to use: When a row is marked.</para>
    /// <para>Expected outcome: A sentence that names the value in force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="now">The label of the value in force.</param>
    /// <returns>The sentence.</returns>
    private static string Changed(string? now) => $" While you were editing, the value in force changed to {now}.";
}
