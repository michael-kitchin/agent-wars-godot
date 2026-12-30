using AgentWars.Core.Bonuses;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Host.Protocol;

/// <summary>The game options of a match that the lobby shows and the host player edits.</summary>
/// <remarks>
/// <para>Purpose: Carries what the solo new-game screen sets besides the seats (game size, starting month, victory, fog of war, step losses, bonuses and agreements), so that every guest reads it before the start and the host builds the match from it.</para>
/// <para>When to use: In <see cref="LobbySettings.Setup"/>, in the lobby state and in the request that changes the options.</para>
/// <para>Expected outcome: The host checks each value with <see cref="IsOffered"/> before it keeps it, and a saved match shows its own, which cannot change.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Size">The game size.</param>
/// <param name="StartMonth">The starting month, 1 to 12.</param>
/// <param name="Rule">The victory rule.</param>
/// <param name="TurnLimit">The turn limit of the city-hex rule, or null.</param>
/// <param name="FogOfWar">Whether sides see only what their units see.</param>
/// <param name="SightCues">Whether observers get the sight cue lines.</param>
/// <param name="Bonuses">The four bonus levels.</param>
/// <param name="AiMessages">Whether AI commanders talk to each other.</param>
/// <param name="Agreements">What each kind of agreement allows.</param>
public sealed record LobbyGameSetup(GameSize Size, int StartMonth, VictoryRule Rule, int? TurnLimit, bool FogOfWar, bool SightCues, MatchBonusLevels Bonuses, bool AiMessages, AgreementOptions Agreements)
{
    /// <summary>Whether units take more than one hit to destroy.</summary>
    /// <remarks>
    /// <para>Purpose: The Step losses option, which the match keeps from its creation.</para>
    /// <para>When to use: With the other options of the setup.</para>
    /// <para>Expected outcome: The host player's choice, which a new match starts with on, and the match's own value for a saved match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool StepLosses { get; init; }

    /// <summary>Reads the setup of a set of match settings.</summary>
    /// <remarks>
    /// <para>Purpose: A new lobby and a saved match show the options that the match has.</para>
    /// <para>When to use: When a lobby opens.</para>
    /// <para>Expected outcome: A setup that <see cref="Apply"/> turns back into the same settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The match settings.</param>
    public static LobbyGameSetup Of(MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        MatchBonuses bonuses = settings.Bonuses;
        return new LobbyGameSetup(
            settings.Size,
            bonuses.StartMonth,
            settings.Victory.Rule,
            settings.Victory.TurnLimit,
            settings.FogOfWar,
            settings.SightCues,
            new MatchBonusLevels(bonuses.Origin, bonuses.Terrain, bonuses.Weather, bonuses.Tech),
            settings.Diplomacy.AiMessages,
            settings.Diplomacy.Agreements)
        {
            StepLosses = settings.StepLosses,
        };
    }

    /// <summary>Tells whether every value is one that the match offers.</summary>
    /// <remarks>
    /// <para>Purpose: A request from the network is hostile until each value is checked.</para>
    /// <para>When to use: Before the host keeps a setup.</para>
    /// <para>Expected outcome: False for an undefined enum value, a month outside 1 to 12, a turn limit that is not offered or a missing field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOffered() =>
        Enum.IsDefined(Size) && StartMonth is >= 1 and <= 12 && Enum.IsDefined(Rule)
        && (TurnLimit is null || VictorySettings.IsOffered(TurnLimit.Value))
        && Bonuses is not null && Enum.IsDefined(Bonuses.Origin) && Enum.IsDefined(Bonuses.Terrain) && Enum.IsDefined(Bonuses.Weather) && Enum.IsDefined(Bonuses.Tech)
        && Agreements is not null
        && Enum.IsDefined(Agreements.NonAggression) && Enum.IsDefined(Agreements.CeasefireInPlace) && Enum.IsDefined(Agreements.NoEntryZone)
        && Enum.IsDefined(Agreements.JointAction) && Enum.IsDefined(Agreements.InformationSharing);

    /// <summary>Puts the setup over a set of match settings.</summary>
    /// <remarks>
    /// <para>Purpose: The host builds the match from the settings that the lobby showed.</para>
    /// <para>When to use: When the host builds a new match.</para>
    /// <para>Expected outcome: The settings with these options and the rest as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settings">The settings to change.</param>
    public MatchSettings Apply(MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings with
        {
            Size = Size,
            Victory = VictorySettings.ForRequest(Rule, TurnLimit),
            FogOfWar = FogOfWar,
            SightCues = FogOfWar && SightCues,
            StepLosses = StepLosses,
            Bonuses = new MatchBonuses(Bonuses.Origin, Bonuses.Terrain, Bonuses.Weather, Bonuses.Tech, StartMonth),
            Diplomacy = settings.Diplomacy with { AiMessages = AiMessages, Agreements = Agreements },
        };
    }
}
