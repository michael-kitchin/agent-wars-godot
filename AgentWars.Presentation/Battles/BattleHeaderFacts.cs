using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Briefings;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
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
/// <param name="Watching">Whether the viewer looks on at a battle of two other sides.</param>
public sealed record BattleMoment(bool Playing, int Beat, bool Watching = false);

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
    /// <param name="yours">The seat this client plays, or null when it only watches. A party's own side stands on the left, so a seat that is the opposing party swaps the sides, and the header then says it is a party's.</param>
    public static BattleHeaderInput Of(GameMap map, MatchView world, BattleView view, BattleMoment moment, SeatId? yours = null)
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

        bool IsHuman(Owner owner) => owner.Seat is { } id && world.Seats.Any(row => row.Id == id && row.Kind == SeatKind.Human);
        bool betweenHumans = view.Shape == BattleShape.TwoParty && IsHuman(view.Lead) && IsHuman(view.Opposing);
        bool aiOnly = view.Shape == BattleShape.TwoParty && !betweenHumans;
        bool party = yours is { } seat && (view.Lead.Seat == seat || view.Opposing.Seat == seat);
        bool swap = party && view.Opposing.Seat == yours;
        (Owner lead, Owner opposing) = swap ? (view.Opposing, view.Lead) : (view.Lead, view.Opposing);
        return new BattleHeaderInput
        {
            Code = MapCodes.For(map).TryCode(view.Hex),
            Caption = map.Places.TryGetValue(view.Hex, out HexPlace? place) ? place.CaptionText : string.Empty,
            Beat = moment.Beat,
            BeatLimit = betweenHumans ? world.Settings.Battles.HumanBeatLimit : world.Settings.Battles.BeatLimit,
            AiOnly = aiOnly,
            Playing = moment.Playing,
            QuietStreak = aiOnly ? view.QuietBeatStreak ?? 0 : 0,
            Ended = view.EndReason is not null,
            DateText = TopBarModel.DateText(map, world),
            GarrisonDefends = opposing.Seat is null,
            WeatherWord = word,
            WeatherIcon = icon,
            Lead = lead,
            Opposing = opposing,
            LeadName = SideNames.Of(map, world, lead),
            OpposingName = SideNames.Of(map, world, opposing),
            LeadCount = view.Units.Count(unit => unit.Owner == lead),
            OpposingCount = view.Units.Count(unit => unit.Owner == opposing),
            IsParty = party,
            Watching = moment.Watching,
            BetweenHumans = betweenHumans,
            CaptionFlagCodes = [.. SelectionPlace.Runs(map, view.Hex).Select(run => run.FlagCode).OfType<string>().Distinct(StringComparer.Ordinal)],
            Flags = AgentWars.Presentation.Style.FlagAtlas.For(map),
        };
    }
}
