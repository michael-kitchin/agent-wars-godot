using System.Collections.Immutable;

namespace AgentWars.Presentation.Map;

/// <summary>The names, contexts and rules of the <c>docshot=</c> launch option.</summary>
/// <remarks>
/// <para>Purpose: <c>docshot=&lt;name&gt;</c> puts the client into a named state so that <c>screenshot=</c> can take a documentation picture. It only stages presentation state. It never changes a rule and never touches a player's own data, so a name that does not go with the other options is refused with a problem.</para>
/// <para>When to use: <see cref="MapLaunchOptions.Parse"/> calls <see cref="TryFind"/> and <see cref="Check"/>, and the client's staging code reads <see cref="ContextOf"/>.</para>
/// <para>Expected outcome: A refused option leaves <see cref="MapLaunchOptions.DocShot"/> as <see cref="DocShot.None"/> and adds one problem sentence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DocShots
{
    private static readonly ImmutableArray<(string Name, DocShot Shot, DocShotContext Context)> Catalog =
    [
        ("title-screen", DocShot.TitleScreen, DocShotContext.TitleScreen),
        ("splash-screen", DocShot.SplashScreen, DocShotContext.TitleScreen),
        ("new-game-global", DocShot.NewGameGlobal, DocShotContext.NewGameScreen),
        ("start-button", DocShot.StartButton, DocShotContext.NewGameScreen),
        ("no-model-button", DocShot.NoModelButton, DocShotContext.NewGameScreen),
        ("model-popover", DocShot.ModelPopover, DocShotContext.NewGameScreen),
        ("regional-preview", DocShot.RegionalPreview, DocShotContext.NewGameScreen),
        ("network-lobby", DocShot.NetworkLobby, DocShotContext.HostLobby),
        ("command-tab", DocShot.CommandTab, DocShotContext.LoadedMatch),
        ("ready-done-open", DocShot.ReadyDoneOpen, DocShotContext.LoadedMatch),
        ("save-load-menu", DocShot.SaveLoadMenu, DocShotContext.LoadedMatch),
        ("match-opener", DocShot.MatchOpener, DocShotContext.LoadedMatch),
        ("first-end-game", DocShot.FirstEndGame, DocShotContext.NewGameScreen),
        ("load-confirm", DocShot.LoadConfirm, DocShotContext.LoadedMatch),
        ("messages-whole-screen", DocShot.MessagesWholeScreen, DocShotContext.LoadedMatch),
        ("messages-typing", DocShot.MessagesTyping, DocShotContext.LoadedMatch),
        ("messages-sent", DocShot.MessagesSent, DocShotContext.LoadedMatch),
        ("messages-history", DocShot.MessagesHistory, DocShotContext.LoadedMatch),
        ("status-popup", DocShot.StatusPopup, DocShotContext.StartedMatch),
        ("charts-whole-screen", DocShot.ChartsWholeScreen, DocShotContext.LoadedMatch),
        ("charts-relationship", DocShot.ChartsRelationship, DocShotContext.LoadedMatch),
        ("charts-line-graphs", DocShot.ChartsLineGraphs, DocShotContext.LoadedMatch),
        ("playback-whole-screen", DocShot.PlaybackWholeScreen, DocShotContext.LoadedMatch),
        ("playback-expanded", DocShot.PlaybackExpanded, DocShotContext.LoadedMatch),
        ("playback-last-turn", DocShot.PlaybackLastTurn, DocShotContext.LoadedMatch),
        ("tactical-battle-dialog", DocShot.TacticalBattleDialog, DocShotContext.LoadedMatch),
        ("stack-select-one", DocShot.StackSelectOne, DocShotContext.StartedMatch),
        ("stack-select-several", DocShot.StackSelectSeveral, DocShotContext.StartedMatch),
        ("movement-planning-route", DocShot.MovementPlanningRoute, DocShotContext.StartedMatch),
        ("movement-planning-ordered", DocShot.MovementPlanningOrdered, DocShotContext.StartedMatch),
        ("ranged-attack-panel", DocShot.RangedAttackPanel, DocShotContext.StartedMatch),
        ("air-strike", DocShot.AirStrike, DocShotContext.StartedMatch),
        ("recording-replay", DocShot.RecordingReplay, DocShotContext.RecordedMatch),
        ("unit-building", DocShot.UnitBuilding, DocShotContext.StartedMatch),
        ("fortification-map", DocShot.FortificationMap, DocShotContext.StartedMatch),
        ("hire-panel", DocShot.HirePanel, DocShotContext.StartedMatch),
        ("credits-topbar", DocShot.CreditsTopbar, DocShotContext.StartedMatch),
        ("unit-bonuses-armored", DocShot.UnitBonusesArmored, DocShotContext.StartedMatch),
        ("unit-origin", DocShot.UnitOrigin, DocShotContext.StartedMatch),
        ("terrain-bonus-movement", DocShot.TerrainBonusMovement, DocShotContext.LoadedMatch),
        ("tactical-road-movement", DocShot.TacticalRoadMovement, DocShotContext.LoadedMatch),
        ("tactical-rail-movement", DocShot.TacticalRailMovement, DocShotContext.LoadedMatch),
        ("global-fleet-crossing", DocShot.GlobalFleetCrossing, DocShotContext.StartedMatch),
        ("sealift", DocShot.Sealift, DocShotContext.LoadedMatch),
        ("ranged-attack-target", DocShot.RangedAttackTarget, DocShotContext.LoadedMatch),
        ("missile-launch", DocShot.MissileLaunch, DocShotContext.LoadedMatch),
        ("damage-map-pieces", DocShot.DamageMapPieces, DocShotContext.LoadedMatch),
        ("damage-stack-list", DocShot.DamageStackList, DocShotContext.LoadedMatch),
        ("damage-unit-tip", DocShot.DamageUnitTip, DocShotContext.LoadedMatch),
        ("damage-report", DocShot.DamageReport, DocShotContext.LoadedMatch),
        ("service-old-guard-armor", DocShot.ServiceOldGuardArmor, DocShotContext.LoadedMatch),
        ("service-veteran-air", DocShot.ServiceVeteranAir, DocShotContext.LoadedMatch),
        ("weather-attrition-hex-tip", DocShot.WeatherAttritionHexTip, DocShotContext.LoadedMatch),
        ("weather-attrition-stack-list", DocShot.WeatherAttritionStackList, DocShotContext.LoadedMatch),
        ("token-infantry", DocShot.TokenInfantry, DocShotContext.TitleScreen),
        ("token-armor", DocShot.TokenArmor, DocShotContext.TitleScreen),
        ("token-naval", DocShot.TokenNaval, DocShotContext.TitleScreen),
        ("token-air", DocShot.TokenAir, DocShotContext.TitleScreen),
        ("token-missile", DocShot.TokenMissile, DocShotContext.TitleScreen),
        ("token-mercenary", DocShot.TokenMercenary, DocShotContext.TitleScreen),
        ("token-fortification", DocShot.TokenFortification, DocShotContext.TitleScreen),
    ];

    /// <summary>The options that no shot goes with, because they open the map proof, a measurement or a dialog of their own.</summary>
    private static readonly string[] AlwaysClash = ["panel", "measure", "busy", "map", "select", "battle", "weather"];

    /// <summary>Finds a shot by its name, in any case.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the value of <c>docshot=</c>.</para>
    /// <para>When to use: When the option is parsed.</para>
    /// <para>Expected outcome: True for a name of the catalog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The name.</param>
    /// <param name="shot">The shot, or <see cref="DocShot.None"/>.</param>
    public static bool TryFind(string name, out DocShot shot)
    {
        foreach ((string known, DocShot candidate, _) in Catalog)
        {
            if (string.Equals(known, name, StringComparison.OrdinalIgnoreCase))
            {
                shot = candidate;
                return true;
            }
        }

        shot = DocShot.None;
        return false;
    }

    /// <summary>The name of a shot as the option spells it.</summary>
    /// <remarks>
    /// <para>Purpose: For messages and logs.</para>
    /// <para>When to use: When a shot is named in a sentence.</para>
    /// <para>Expected outcome: The lowercase name, or an empty text for <see cref="DocShot.None"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public static string Name(DocShot shot) => Catalog.FirstOrDefault(entry => entry.Shot == shot).Name ?? string.Empty;

    /// <summary>The context a shot is staged in.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the client what to wait for before it stages the shot.</para>
    /// <para>When to use: By the client's staging code.</para>
    /// <para>Expected outcome: The shot's context. <see cref="DocShot.None"/> gives <see cref="DocShotContext.NewGameScreen"/>, which nothing reads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public static DocShotContext ContextOf(DocShot shot) => Catalog.FirstOrDefault(entry => entry.Shot == shot).Context;

    /// <summary>Checks a good shot name against the other options.</summary>
    /// <remarks>
    /// <para>Purpose: A shot needs <c>screenshot=</c>, and it clashes with the options that open the map proof, a measurement or a dialog. <c>view=</c>, <c>look=</c>, <c>turn=</c> and <c>relief=</c> stay allowed, because some shots aim the camera with them. A shot also clashes with the options that start something other than its context.</para>
    /// <para>When to use: Once, at the end of parsing, after <see cref="LaunchPanels.Check"/>.</para>
    /// <para>Expected outcome: The options with the proof turned off and the new-game screen asked for where the context needs it. For a shot that does not fit, <see cref="MapLaunchOptions.DocShot"/> is reset and one sentence is returned.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options after parsing.</param>
    /// <param name="given">The lowercase names of the options that were given.</param>
    public static (MapLaunchOptions Options, string? Problem) Check(MapLaunchOptions options, IReadOnlySet<string> given)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(given);
        if (options.DocShot == DocShot.None)
        {
            return (options, null);
        }

        string? refusal = Refusal(options, given);
        if (refusal is not null)
        {
            return (options with { DocShot = DocShot.None }, $"Bad option 'docshot={Name(options.DocShot)}'. {refusal} It is ignored.");
        }

        bool newGame = ContextOf(options.DocShot) == DocShotContext.NewGameScreen;
        return (options with { ProofRequested = false, NewGameScreenRequested = newGame }, null);
    }

    private static string? Refusal(MapLaunchOptions options, IReadOnlySet<string> given)
    {
        if (!given.Contains("screenshot"))
        {
            return "It needs screenshot=<file>.";
        }

        DocShotContext context = ContextOf(options.DocShot);
        string? clash = AlwaysClash.FirstOrDefault(given.Contains);
        clash ??= context switch
        {
            DocShotContext.LoadedMatch => First(given, "match", "recording"),
            DocShotContext.RecordedMatch => First(given, "match", "load"),
            DocShotContext.StartedMatch => First(given, "load", "recording"),
            DocShotContext.HostLobby => First(given, "match", "recording", "load"),
            _ => First(given, "match", "load", "recording"),
        };
        clash ??= options.Network.Join is not null ? "join" : options.Network.Host && context != DocShotContext.HostLobby ? "host" : null;
        if (clash is not null)
        {
            return $"It cannot be used with {clash}=.";
        }

        return context switch
        {
            DocShotContext.LoadedMatch when !given.Contains("load") => "It needs load=<file>.",
            DocShotContext.HostLobby when !options.Network.Host => "It needs host=on.",
            DocShotContext.RecordedMatch when !given.Contains("recording") => "It needs recording=<file>.",
            DocShotContext.StartedMatch when !given.Contains("match") => "It needs match=<map>.",
            _ => null,
        };
    }

    private static string? First(IReadOnlySet<string> given, params string[] names) => names.FirstOrDefault(given.Contains);
}
