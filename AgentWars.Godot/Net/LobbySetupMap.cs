using AgentWars.Host.Protocol;
using AgentWars.Presentation.Lobby;

namespace AgentWars.Godot.Net;

/// <summary>Converts the lobby's game options between the wire's record and the screen's.</summary>
/// <remarks>
/// <para>Purpose: The protocol names the options in <see cref="LobbyGameSetup"/> and the screens edit them as <see cref="LobbyOptions"/>, so one place maps each field both ways.</para>
/// <para>When to use: When a lobby state arrives and when the host player changes a game option.</para>
/// <para>Expected outcome: A round trip keeps every field the lobby carries. The screen-only fields (AI-only battles, beat limit, auto-start, nickname) keep their defaults.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class LobbySetupMap
{
    /// <summary>Reads the options that the host sent.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the screen the options as its own record.</para>
    /// <para>When to use: By <see cref="LobbyAdapter"/>.</para>
    /// <para>Expected outcome: Null when the host sent none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="setup">The wire's setup, or null.</param>
    public static LobbyOptions? ToOptions(LobbyGameSetup? setup) => setup is null
        ? null
        : new LobbyOptions
        {
            Size = setup.Size,
            StartMonth = setup.StartMonth,
            Rule = setup.Rule,
            TurnLimit = setup.TurnLimit ?? AgentWars.Core.Outcomes.VictorySettings.DefaultTurnLimit,
            FogOfWar = setup.FogOfWar,
            SightCues = setup.SightCues,
            StepLosses = setup.StepLosses,
            Origin = setup.Bonuses.Origin,
            Terrain = setup.Bonuses.Terrain,
            Weather = setup.Bonuses.Weather,
            Tech = setup.Bonuses.Tech,
            AiMessages = setup.AiMessages,
            Agreements = setup.Agreements,
        };

    /// <summary>Makes the wire's setup from the screen's options.</summary>
    /// <remarks>
    /// <para>Purpose: The host player's edit goes to the host as a request.</para>
    /// <para>When to use: When a game option changes.</para>
    /// <para>Expected outcome: The turn limit is sent only for the rule that has one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The screen's options.</param>
    public static LobbyGameSetup ToSetup(LobbyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return new LobbyGameSetup(
            options.Size,
            options.StartMonth,
            options.Rule,
            options.Rule == AgentWars.Core.Outcomes.VictoryRule.MostCityHexesAtTurnLimit ? options.TurnLimit : null,
            options.FogOfWar,
            options.FogOfWar && options.SightCues,
            new MatchBonusLevels(options.Origin, options.Terrain, options.Weather, options.Tech),
            options.AiMessages,
            options.Agreements)
        {
            StepLosses = options.StepLosses,
        };
    }
}
