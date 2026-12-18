using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Battles;

/// <summary>What the client knows about a battle's moment.</summary>
/// <remarks>
/// <para>Purpose: Keeps <see cref="BattleHeaderFacts.Of"/> within the limit on arguments.</para>
/// <para>When to use: Made by the battle screen each time the header is drawn.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Playing">Whether a beat plays back.</param>
/// <param name="Beat">The beat that the header names.</param>
public sealed record BattleMoment(bool Playing, int Beat);

/// <summary>Gathers the facts of the battle header from the newest world view and the battle view on screen.</summary>
/// <remarks>
/// <para>Purpose: A battle view holds no date, weather, names or beat limit, so they come from the newest world view. The counts come from the battle view on screen, which keeps the numbers from before a beat until the beat has played.</para>
/// <para>When to use: Whenever the header is drawn.</para>
/// <para>Expected outcome: The input of <see cref="BattleHeaderModel.Create"/>. Nothing is read from the opening of the battle, because its shape, sides and quiet streak can change between two views.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
/// </remarks>
public static class BattleHeaderFacts
{
    /// <summary>Builds the input of the header.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the rules that the facts follow. A battle between two parties counts its beats and quiet beats as an AI-only battle, also against a Neutral garrison, because the reference reads its lead party and the engine applies the beat limit by the shape. The weather is left out when its bonus is off. The place has no hex code, because this port gives hexes none, and the caption is the hex's place name without its flags.</para>
    /// <para>When to use: Whenever the header is drawn.</para>
    /// <para>Expected outcome: The header's facts.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
    /// </remarks>
    /// <param name="map">The match's map.</param>
    /// <param name="world">The newest world view.</param>
    /// <param name="view">The battle view on screen.</param>
    /// <param name="moment">The battle's moment.</param>
    public static BattleHeaderInput Of(GameMap map, MatchView world, BattleView view, BattleMoment moment)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(moment);
        MatchBonuses bonuses = world.Settings.Bonuses;
        string? word = null;
        string? icon = null;
        if (bonuses.Weather != BonusLevel.Off)
        {
            WeatherState weather = WeatherRules.StateAt(map, view.Hex, world.TurnNumber, bonuses.StartMonth);
            word = weather.ToString();
            icon = HexTooltipTerrain.WeatherIcon(weather).ToString();
        }

        bool aiOnly = view.Shape == BattleShape.TwoParty;
        return new BattleHeaderInput(
            null,
            map.Places.TryGetValue(view.Hex, out HexPlace? place) ? place.CaptionText : string.Empty,
            moment.Beat,
            world.Settings.Battles.BeatLimit,
            aiOnly,
            moment.Playing,
            aiOnly ? view.QuietBeatStreak ?? 0 : 0,
            view.EndReason is not null,
            TopBarModel.DateText(map, world),
            view.Opposing.Seat is null,
            word,
            icon,
            view.Lead,
            view.Opposing,
            SideNames.Of(map, world, view.Lead),
            SideNames.Of(map, world, view.Opposing),
            view.Units.Count(unit => unit.Owner == view.Lead),
            view.Units.Count(unit => unit.Owner == view.Opposing));
    }
}
