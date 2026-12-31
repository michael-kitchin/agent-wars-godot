using AgentWars.Presentation.Map;

namespace AgentWars.Godot.DocShots;

/// <summary>Picks the staging of a documentation shot.</summary>
/// <remarks>
/// <para>Purpose: One place that maps each <see cref="DocShot"/> to the scene class that stages it.</para>
/// <para>When to use: By <see cref="DocShotDirector"/>.</para>
/// <para>Expected outcome: A scene for every shot of the catalog.</para>
/// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for <see cref="DocShot.None"/>.</para>
/// </remarks>
internal static class DocShotScenes
{
    /// <summary>Makes the scene of a shot.</summary>
    /// <remarks>
    /// <para>Purpose: Chooses the class by the shot's context.</para>
    /// <para>When to use: Once, by the director.</para>
    /// <para>Expected outcome: A scene that has staged nothing.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for <see cref="DocShot.None"/>.</para>
    /// </remarks>
    /// <param name="shot">The shot.</param>
    public static IDocShotScene For(DocShot shot) => shot switch
    {
        DocShot.TitleScreen or DocShot.SplashScreen or DocShot.NewGameGlobal or DocShot.StartButton or DocShot.NoModelButton or DocShot.ModelPopover or DocShot.RegionalPreview or DocShot.NetworkLobby => new ScreenDocShots(shot),
        DocShot.CommandTab or DocShot.ReadyDoneOpen or DocShot.SaveLoadMenu or DocShot.MatchOpener => new MatchDocShots(shot),
        DocShot.FirstEndGame or DocShot.LoadConfirm => new FlowDocShots(shot),
        DocShot.MessagesWholeScreen or DocShot.MessagesTyping or DocShot.MessagesSent or DocShot.MessagesHistory => new MessageDocShots(shot),
        DocShot.ChartsWholeScreen or DocShot.ChartsRelationship or DocShot.ChartsLineGraphs => new ChartDocShots(shot),
        DocShot.PlaybackWholeScreen or DocShot.PlaybackExpanded or DocShot.PlaybackLastTurn or DocShot.RecordingReplay => new ReplayDocShots(shot),
        DocShot.TacticalBattleDialog => new BattleDocShots(),
        DocShot.StackSelectOne or DocShot.StackSelectSeveral or DocShot.MovementPlanningRoute or DocShot.MovementPlanningOrdered or DocShot.StatusPopup or DocShot.RangedAttackPanel or DocShot.AirStrike => new OrderDocShots(shot),
        DocShot.UnitBuilding or DocShot.FortificationMap or DocShot.HirePanel or DocShot.CreditsTopbar => new EconomyDocShots(shot),
        DocShot.TokenInfantry or DocShot.TokenArmor or DocShot.TokenNaval or DocShot.TokenAir or DocShot.TokenMissile or DocShot.TokenMercenary or DocShot.TokenFortification => new TokenDocShots(shot),
        DocShot.UnitBonusesArmored or DocShot.UnitOrigin or DocShot.ServiceOldGuardArmor or DocShot.ServiceVeteranAir => new TipDocShots(shot),
        DocShot.DamageMapPieces or DocShot.DamageStackList or DocShot.DamageUnitTip or DocShot.DamageReport or DocShot.WeatherAttritionHexTip or DocShot.WeatherAttritionStackList => new DamageDocShots(shot),
        DocShot.TerrainBonusMovement or DocShot.TacticalRoadMovement or DocShot.TacticalRailMovement => new BattleMoveDocShots(shot),
        DocShot.GlobalFleetCrossing => new FleetDocShots(),
        DocShot.Sealift or DocShot.RangedAttackTarget or DocShot.MissileLaunch => new LoadedOrderDocShots(shot),
        _ => throw new ArgumentOutOfRangeException(nameof(shot), shot, "There is no shot to stage."),
    };
}
