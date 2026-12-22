using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Settings;

/// <summary>The values the host seat can change on the Match tab.</summary>
/// <remarks>
/// <para>Purpose: Holds the rule, the turn limit, the four bonuses, whether AI sides write to each other and the five allowances, as plain values, so a draft and the settings in force compare field by field.</para>
/// <para>When to use: By <see cref="MatchOptionsEdit"/>, for the draft of the player and for the settings in force.</para>
/// <para>Expected outcome: An immutable value. The turn limit is only meaningful under the turn-limit rule, and a comparison ignores it under the other one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record MatchOptionsDraft
{
    /// <summary>Every option that can change, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller walk all of them.</para>
    /// <para>When to use: When comparing two drafts.</para>
    /// <para>Expected outcome: Every field of <see cref="MatchField"/>, the rule ones first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<MatchField> Fields { get; } = [.. Enum.GetValues<MatchField>()];

    /// <summary>The victory rule.</summary>
    /// <remarks>
    /// <para>Purpose: The rule in force or chosen.</para>
    /// <para>When to use: Read by the Victory rows.</para>
    /// <para>Expected outcome: Deathmatch unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public VictoryRule Rule { get; init; } = VictoryRule.LastSideStanding;

    /// <summary>The turn limit.</summary>
    /// <remarks>
    /// <para>Purpose: The limit under the turn-limit rule.</para>
    /// <para>When to use: Read by the Victory rows.</para>
    /// <para>Expected outcome: The default limit unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TurnLimit { get; init; } = VictorySettings.DefaultTurnLimit;

    /// <summary>The origin bonus.</summary>
    /// <remarks>
    /// <para>Purpose: The level of the origin bonus.</para>
    /// <para>When to use: Read by the Rules rows.</para>
    /// <para>Expected outcome: Default unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BonusLevel Origin { get; init; } = BonusLevel.Low;

    /// <summary>The tech bonus.</summary>
    /// <remarks>
    /// <para>Purpose: The level of the tech bonus.</para>
    /// <para>When to use: Read by the Rules rows.</para>
    /// <para>Expected outcome: Default unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BonusLevel Tech { get; init; } = BonusLevel.Low;

    /// <summary>The terrain bonus.</summary>
    /// <remarks>
    /// <para>Purpose: The level of the terrain bonus.</para>
    /// <para>When to use: Read by the Rules rows.</para>
    /// <para>Expected outcome: Default unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BonusLevel Terrain { get; init; } = BonusLevel.Low;

    /// <summary>The weather bonus.</summary>
    /// <remarks>
    /// <para>Purpose: The level of the weather bonus.</para>
    /// <para>When to use: Read by the Rules rows.</para>
    /// <para>Expected outcome: Default unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BonusLevel Weather { get; init; } = BonusLevel.Low;

    /// <summary>Whether AI commanders write to each other and make agreements.</summary>
    /// <remarks>
    /// <para>Purpose: The option the five allowances depend on.</para>
    /// <para>When to use: Read by the agreement rows.</para>
    /// <para>Expected outcome: On unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AiMessages { get; init; } = true;

    /// <summary>The allowance for each kind of agreement.</summary>
    /// <remarks>
    /// <para>Purpose: The five lists of the Agreements part.</para>
    /// <para>When to use: Read by the agreement rows.</para>
    /// <para>Expected outcome: Default for every kind unless set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AgreementOptions Agreements { get; init; } = AgreementOptions.Default;

    /// <summary>Whether sight cues are on.</summary>
    public bool SightCues { get; init; } = true;

    /// <summary>The turn timer in minutes, with 0 for off.</summary>
    /// <remarks>
    /// <para>Purpose: The draft of the timer that a match between computers runs.</para>
    /// <para>When to use: Read and set through <see cref="Value"/> and <see cref="With"/>.</para>
    /// <para>Expected outcome: 0 or one of the offered timers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int TurnTimerMinutes { get; init; }

    /// <summary>What happens to the side of a player who drops.</summary>
    /// <remarks>
    /// <para>Purpose: The draft of the option for a dropped player.</para>
    /// <para>When to use: Read and set through <see cref="Value"/> and <see cref="With"/>.</para>
    /// <para>Expected outcome: Standing orders unless the settings say otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PlayerDrops PlayerDrops { get; init; } = PlayerDrops.StandingOrders;

    /// <summary>When the match pauses for lack of a human.</summary>
    /// <remarks>
    /// <para>Purpose: The draft of the pause option.</para>
    /// <para>When to use: Read and set through <see cref="Value"/> and <see cref="With"/>.</para>
    /// <para>Expected outcome: Any match unless the settings say otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public PauseOnDisconnect PauseOnDisconnect { get; init; } = PauseOnDisconnect.AnyMatch;

    /// <summary>Which battles between AI sides are offered to an observer.</summary>
    /// <remarks>
    /// <para>Purpose: The draft of the AI-only battle mode.</para>
    /// <para>When to use: Read and set through <see cref="Value"/> and <see cref="With"/>.</para>
    /// <para>Expected outcome: None unless the settings say otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public AiOnlyBattles AiOnlyBattles { get; init; } = AiOnlyBattles.None;

    /// <summary>The most beats of an AI-only battle, or null for no limit.</summary>
    /// <remarks>
    /// <para>Purpose: The draft of the limit. A comparison ignores it while both drafts have no AI-only battles.</para>
    /// <para>When to use: Read and set through <see cref="Value"/> and <see cref="With"/>.</para>
    /// <para>Expected outcome: The default limit unless the settings say otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? BeatLimit { get; init; } = AiOnlyBeatLimit.DefaultLimit;

    /// <summary>Which battles Ready offers to players.</summary>
    /// <remarks>
    /// <para>Purpose: The draft of the option for battles with humans.</para>
    /// <para>When to use: Read and set through <see cref="Value"/> and <see cref="With"/>.</para>
    /// <para>Expected outcome: Off unless the settings say otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HumanBattles HumanBattles { get; init; } = HumanBattles.Off;

    /// <summary>The most beats of a battle between two players, or null for no limit.</summary>
    /// <remarks>
    /// <para>Purpose: The draft of the limit. A comparison ignores it while neither draft offers every battle with a human.</para>
    /// <para>When to use: Read and set through <see cref="Value"/> and <see cref="With"/>.</para>
    /// <para>Expected outcome: The default limit unless the settings say otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? HumanBeatLimit { get; init; } = HumanBeatLimits.DefaultLimit;

    /// <summary>Reads the values from a match's settings.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the settings in force comparable with a draft.</para>
    /// <para>When to use: When a view arrives.</para>
    /// <para>Expected outcome: A draft with the settings' values. Under the other rule, the limit is the default limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The settings in force.</param>
    /// <returns>The draft.</returns>
    public static MatchOptionsDraft Of(MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new MatchOptionsDraft
        {
            Rule = settings.Victory.Rule,
            TurnLimit = settings.Victory.TurnLimit ?? VictorySettings.DefaultTurnLimit,
            Origin = settings.Bonuses.Origin,
            Tech = settings.Bonuses.Tech,
            Terrain = settings.Bonuses.Terrain,
            Weather = settings.Bonuses.Weather,
            AiMessages = settings.Diplomacy.AiMessages,
            Agreements = settings.Diplomacy.Agreements,
            SightCues = settings.SightCues,
            TurnTimerMinutes = settings.Humans.TurnTimerMinutes ?? 0,
            PlayerDrops = settings.Humans.PlayerDrops,
            PauseOnDisconnect = settings.Humans.PauseOnDisconnect,
            AiOnlyBattles = settings.Battles.AiOnly,
            BeatLimit = settings.Battles.BeatLimit,
            HumanBattles = settings.Battles.WithHumans,
            HumanBeatLimit = settings.Battles.HumanBeatLimit,
        };
    }

    /// <summary>Reads one option as a number.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every option one form, so a list of choices names its values the same way for each.</para>
    /// <para>When to use: When building rows, comparing and setting.</para>
    /// <para>Expected outcome: The number of the enum, the limit, or 1 and 0 for the check.</para>
    /// <para>Exceptions: An argument out of range exception when the field is not one.</para>
    /// </remarks>
    /// <param name="field">The option.</param>
    /// <returns>The value.</returns>
    public int Value(MatchField field) => field switch
    {
        MatchField.Rule => (int)Rule,
        MatchField.TurnLimit => TurnLimit,
        MatchField.Origin => (int)Origin,
        MatchField.Tech => (int)Tech,
        MatchField.Terrain => (int)Terrain,
        MatchField.Weather => (int)Weather,
        MatchField.AiMessages => AiMessages ? 1 : 0,
        MatchField.SightCues => SightCues ? 1 : 0,
        MatchField.TurnTimer => TurnTimerMinutes,
        MatchField.PlayerDrops => (int)PlayerDrops,
        MatchField.PauseOnDisconnect => (int)PauseOnDisconnect,
        MatchField.AiOnlyBattles => (int)AiOnlyBattles,
        MatchField.BeatLimit => LimitValue(BeatLimit),
        MatchField.HumanBattles => (int)HumanBattles,
        MatchField.HumanBeatLimit => LimitValue(HumanBeatLimit),
        MatchField.NonAggression => (int)Agreements.NonAggression,
        MatchField.CeasefireInPlace => (int)Agreements.CeasefireInPlace,
        MatchField.NoEntryZone => (int)Agreements.NoEntryZone,
        MatchField.JointAction => (int)Agreements.JointAction,
        MatchField.InformationSharing => (int)Agreements.InformationSharing,
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Not an option."),
    };

    /// <summary>Sets one option from a number.</summary>
    /// <remarks>
    /// <para>Purpose: The inverse of <see cref="Value"/>.</para>
    /// <para>When to use: When the player picks an entry.</para>
    /// <para>Expected outcome: A copy with the option set.</para>
    /// <para>Exceptions: An argument out of range exception when the field is not one.</para>
    /// </remarks>
    /// <param name="field">The option.</param>
    /// <param name="value">The value, as <see cref="Value"/> reads it.</param>
    /// <returns>The new draft.</returns>
    public MatchOptionsDraft With(MatchField field, int value) => field switch
    {
        MatchField.Rule => this with { Rule = (VictoryRule)value },
        MatchField.TurnLimit => this with { TurnLimit = value },
        MatchField.Origin => this with { Origin = (BonusLevel)value },
        MatchField.Tech => this with { Tech = (BonusLevel)value },
        MatchField.Terrain => this with { Terrain = (BonusLevel)value },
        MatchField.Weather => this with { Weather = (BonusLevel)value },
        MatchField.AiMessages => this with { AiMessages = value != 0 },
        MatchField.SightCues => this with { SightCues = value != 0 },
        MatchField.TurnTimer => this with { TurnTimerMinutes = value },
        MatchField.PlayerDrops => this with { PlayerDrops = (PlayerDrops)value },
        MatchField.PauseOnDisconnect => this with { PauseOnDisconnect = (PauseOnDisconnect)value },
        MatchField.AiOnlyBattles => this with { AiOnlyBattles = (AiOnlyBattles)value },
        MatchField.BeatLimit => this with { BeatLimit = LimitOf(value) },
        MatchField.HumanBattles => this with { HumanBattles = (HumanBattles)value },
        MatchField.HumanBeatLimit => this with { HumanBeatLimit = LimitOf(value) },
        MatchField.NonAggression => this with { Agreements = Agreements with { NonAggression = (AgreementAllowance)value } },
        MatchField.CeasefireInPlace => this with { Agreements = Agreements with { CeasefireInPlace = (AgreementAllowance)value } },
        MatchField.NoEntryZone => this with { Agreements = Agreements with { NoEntryZone = (AgreementAllowance)value } },
        MatchField.JointAction => this with { Agreements = Agreements with { JointAction = (AgreementAllowance)value } },
        MatchField.InformationSharing => this with { Agreements = Agreements with { InformationSharing = (AgreementAllowance)value } },
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Not an option."),
    };

    /// <summary>Tells whether one option differs from another draft's.</summary>
    /// <remarks>
    /// <para>Purpose: Compares a draft with the settings in force. The turn limit counts only when either side has the turn-limit rule, because Deathmatch has none. The AI-only beat limit counts only when either side has AI-only battles, and the beat limit between players only when either side offers every battle with a human.</para>
    /// <para>When to use: When marking edited fields and choosing what to send.</para>
    /// <para>Expected outcome: True when the values differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The draft to compare with.</param>
    /// <param name="field">The option.</param>
    /// <returns>Whether it differs.</returns>
    public bool Differs(MatchOptionsDraft other, MatchField field)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (field == MatchField.TurnLimit && Rule != VictoryRule.MostCityHexesAtTurnLimit && other.Rule != VictoryRule.MostCityHexesAtTurnLimit)
        {
            return false;
        }

        if (field == MatchField.BeatLimit && AiOnlyBattles == AiOnlyBattles.None && other.AiOnlyBattles == AiOnlyBattles.None)
        {
            return false;
        }

        if (field == MatchField.HumanBeatLimit && HumanBattles != HumanBattles.Every && other.HumanBattles != HumanBattles.Every)
        {
            return false;
        }

        return Value(field) != other.Value(field);
    }

    /// <summary>Writes a beat limit as the number of <see cref="Value"/>.</summary>
    /// <remarks>
    /// <para>Purpose: One mapping for both limits, with 0 for no limit.</para>
    /// <para>When to use: When reading a limit field.</para>
    /// <para>Expected outcome: The limit, or 0 for null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="limit">The limit, or null for none.</param>
    /// <returns>The number.</returns>
    private static int LimitValue(int? limit) => limit ?? 0;

    /// <summary>Reads a beat limit from the number of <see cref="Value"/>.</summary>
    /// <remarks>
    /// <para>Purpose: The inverse of <see cref="LimitValue"/>.</para>
    /// <para>When to use: When setting a limit field.</para>
    /// <para>Expected outcome: Null for 0, otherwise the number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The number.</param>
    /// <returns>The limit.</returns>
    private static int? LimitOf(int value) => value == 0 ? null : value;
}
