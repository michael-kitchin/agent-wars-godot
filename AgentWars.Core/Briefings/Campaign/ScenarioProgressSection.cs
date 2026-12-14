using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Prompts;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Text;

namespace AgentWars.Core.Briefings.Campaign;

/// <summary>Writes the Scenario Progress section.</summary>
/// <remarks>
/// <para>Purpose: Ports the progress lines of <c>consultPromptParts.ts</c>, <c>buildScenarioProgressLines</c>, <c>buildKnockoutStatus</c> and <c>cityHexStandingsText.ts</c>: how much land the seat has explored and holds, how much of each home region it controls, how close each side is to being knocked out, and the standings.</para>
/// <para>When to use: Once for each briefing of a strategic consultation.</para>
/// <para>Expected outcome: The section text with a first level heading.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ScenarioProgressSection
{
    private sealed record CityHex(HexCell Cell, int UrbanCells);

    private sealed record SideStatus(MatchSeat Seat, string Name, ImmutableArray<CityHex> CityHexes, HomeLossProgress Loss, int ViewerHeldUrbanCells);

    private sealed record Ranked(int Place, string Name, string Code, int Count, bool Own);

    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's order of lines.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static string Build(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        MatchState state = view.State;
        HashSet<HexCell> land = [.. view.Map.Hexes.Where(pair => TerrainKindNames.Passability(pair.Value.Terrain) == "land").Select(pair => pair.Key)];
        Owner own = Owner.Of(view.Seat);
        List<string> lines =
        [
            ControlLine("Explored", view.Perspective.Explored.Count(land.Contains), land.Count, "land hexes"),
            ControlLine("Controlled", state.Control.Count(pair => pair.Value == own && land.Contains(pair.Key)), land.Count, "land hexes"),
        ];
        MatchSeat ownSeat = state.Seats.First(seat => seat.Id == view.Seat);
        MatchSeat[] enemies = [.. state.Seats.Where(seat => seat.Id != view.Seat && seat.IsActive)];
        if (enemies.Length > 0)
        {
            lines.Add(RegionLine("Your home region control", ownSeat.Home.Hexes, own, state));
            lines.AddRange(enemies.Select(enemy => RegionLine($"Your control of {enemy.Home.DisplayName}'s home region", enemy.Home.Hexes, own, state)));
        }

        if (ownSeat.IsActive)
        {
            lines.AddRange(KnockoutLines(view, ownSeat, enemies));
        }

        return $"{HeadingText.TopLevel(SectionHeadings.ScenarioProgress)}\n\n{string.Join('\n', lines)}";
    }

    private static string ControlLine(string label, int controlled, int total, string subject) =>
        string.Create(CultureInfo.InvariantCulture, $"- {label}: {controlled} of {total} {subject} ({Percent(controlled, total)}%)");

    private static string Percent(int numerator, int total) => total <= 0 ? "0" : ReferenceNumbers.ToText(ReferenceNumbers.Round((double)numerator / total * 100));

    private static string RegionLine(string label, ImmutableArray<HexCell> hexes, Owner owner, MatchState state)
    {
        HexCell[] unique = [.. hexes.Distinct()];
        return ControlLine(label, unique.Count(cell => state.Control.GetValueOrDefault(cell) == owner && state.Control.ContainsKey(cell)), unique.Length, "hexes");
    }

    private static List<string> KnockoutLines(CommanderView view, MatchSeat ownSeat, MatchSeat[] enemies)
    {
        MatchState state = view.State;
        double? share = view.Map.Profile.HomeLossShare;
        Func<HexCell, int> original = cell => view.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Infrastructure.UrbanCells : 0;
        SideStatus Row(MatchSeat seat)
        {
            ImmutableArray<CityHex> cityHexes = [.. state.Control
                .Where(pair => pair.Value == Owner.Of(seat.Id) && state.Infrastructure.GetValueOrDefault(pair.Key).UrbanCells > 0)
                .Select(pair => new CityHex(pair.Key, state.Infrastructure.GetValueOrDefault(pair.Key).UrbanCells))
                .OrderByDescending(hex => hex.UrbanCells)
                .ThenBy(hex => hex.Cell.ToString(), StringComparer.Ordinal)];
            HomeLossProgress loss = HomeLoss.Loss(seat.Home.Hexes, seat.Id, state.Control, original, share);
            int held = seat.Id == view.Seat ? 0 : HomeLoss.Control(seat.Home.Hexes, view.Seat, state.Control, original, share).HeldUrbanCells;
            return new SideStatus(seat, seat.Home.DisplayName.Trim(), cityHexes, loss, held);
        }

        SideStatus own = Row(ownSeat);
        List<SideStatus> enemyRows = [.. enemies.Select(Row)];
        List<string> lines = [.. OwnLines(view, own), .. enemyRows.SelectMany(row => EnemyLines(view, row))];
        lines.AddRange(["", HeadingText.Sub("Standings"), string.Empty, Standings(view, own, enemyRows)]);
        return lines;
    }

    private static IEnumerable<string> OwnLines(CommanderView view, SideStatus row)
    {
        HomeLossProgress loss = row.Loss;
        string held = CityHexPhrase(row.CityHexes.Length);
        yield return loss.EveryHexRule
            ? string.Create(CultureInfo.InvariantCulture, $"- Your side: you hold {held}. Other sides and Neutral hold {loss.LostHexes} of your {loss.TotalHexes} home hexes. You are knocked out if they hold all of them, or if you lose every city hex.")
            : string.Create(CultureInfo.InvariantCulture, $"- Your side: you hold {held}. Other sides and Neutral hold {loss.LostUrbanCells} of your home's {loss.TotalUrbanCells} original urban cells. You are knocked out if they reach {loss.NeededUrbanCells}, or if you lose every city hex.");
        if (IsNearKnockout(row))
        {
            yield return $"  Your city hexes: {Listing(view, row.CityHexes)}.";
        }
    }

    private static IEnumerable<string> EnemyLines(CommanderView view, SideStatus row)
    {
        HomeLossProgress loss = row.Loss;
        string held = CityHexPhrase(row.CityHexes.Length);
        yield return loss.EveryHexRule
            ? string.Create(CultureInfo.InvariantCulture, $"- {row.Name}: holds {held}. Other sides and Neutral hold {loss.LostHexes} of its {loss.TotalHexes} home hexes. It is knocked out if they hold all of them, or if it loses every city hex.")
            : string.Create(CultureInfo.InvariantCulture, $"- {row.Name}: holds {held}. Other sides and Neutral hold {loss.LostUrbanCells} of its home's {loss.TotalUrbanCells} original urban cells, {row.ViewerHeldUrbanCells} of them yours. It is knocked out if they reach {loss.NeededUrbanCells}, or if it loses every city hex.");
        if (!IsNearKnockout(row))
        {
            yield break;
        }

        ImmutableArray<CityHex> known = [.. row.CityHexes.Where(hex => view.Perspective.Explored.Contains(hex.Cell))];
        if (known.Length == row.CityHexes.Length)
        {
            yield return $"  Its city hexes: {Listing(view, known)}. Taking all of them knocks it out.";
        }
        else if (known.Length > 0)
        {
            yield return $"  Its known city hexes: {Listing(view, known)}. Some of its city hexes are unexplored.";
        }
        else
        {
            yield return "  Its city hexes are unexplored.";
        }
    }

    private static bool IsNearKnockout(SideStatus row) => row.CityHexes.Length >= 1 && row.CityHexes.Length <= CityHexes.NearKnockoutMax;

    private static string CityHexPhrase(int count) => count == 0 ? "no city hexes" : count == 1 ? "1 city hex" : string.Create(CultureInfo.InvariantCulture, $"{count} city hexes");

    private static string Listing(CommanderView view, ImmutableArray<CityHex> hexes) =>
        string.Join(", ", hexes.Select(hex => string.Create(CultureInfo.InvariantCulture, $"{view.Codes.Code(hex.Cell)} ({hex.UrbanCells} urban {(hex.UrbanCells == 1 ? "cell" : "cells")})")));

    private static string Standings(CommanderView view, SideStatus own, List<SideStatus> enemies)
    {
        List<SideStatus> rows = [own, .. enemies];
        Dictionary<SeatId, int> counts = rows.ToDictionary(row => row.Seat.Id, row => row.CityHexes.Length);
        ImmutableArray<SeatPlace> places = CityHexes.Rank([.. rows.Select(row => row.Seat.Id)], counts);
        List<Ranked> sides = [.. rows
            .Select((row, index) => new Ranked(places.First(place => place.Seat == row.Seat.Id).Place, row.Name, row.Seat.Code.ToString(), row.CityHexes.Length, index == 0))
            .OrderByDescending(side => side.Count)];
        IEnumerable<string> table =
        [
            "| Place | Side | Code | City hexes |",
            "| --- | --- | --- | --- |",
            .. sides.Select(side => string.Create(CultureInfo.InvariantCulture, $"| {side.Place} | {(side.Own ? $"{side.Name} (you)" : side.Name)} | {side.Code} | {side.Count} |")),
        ];
        int ownPlace = sides.First(side => side.Own).Place;
        string line = string.Create(CultureInfo.InvariantCulture, $"City hexes are counted by the game. Your place: {ownPlace} of {sides.Count}.");
        int tied = sides.Count(side => !side.Own && side.Place == ownPlace);
        string placeText = tied == 0 ? line : string.Create(CultureInfo.InvariantCulture, $"{line} You are tied with {tied} other {(tied == 1 ? "side" : "sides")}.");
        return string.Join("\n\n", string.Join('\n', table), placeText, Ending(sides, view.State.Settings.Victory, view.State.TurnNumber));
    }

    private static string Ending(List<Ranked> sides, VictorySettings victory, int turn)
    {
        if (victory.Rule != VictoryRule.MostCityHexesAtTurnLimit || victory.TurnLimit is not { } limit)
        {
            return "This match has no turn limit. It ends when one side is left, or when every side would be knocked out on the same turn.";
        }

        string timing = string.Create(CultureInfo.InvariantCulture, $"This is turn {turn} of {limit}. The match ends after turn {limit}, and the side holding the most city hexes then wins.");
        Ranked[] leaders = [.. sides.Where(side => side.Place == 1)];
        if (leaders.Length != 1)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{timing} If the match ended now, no single side would win, because {leaders.Length} sides are tied for first place.");
        }

        string winner = leaders[0].Own ? "you" : $"{leaders[0].Name} ({leaders[0].Code})";
        return $"{timing} If the match ended now, {winner} would win.";
    }
}
