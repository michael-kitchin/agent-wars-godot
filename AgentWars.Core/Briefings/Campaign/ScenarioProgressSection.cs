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
    /// <summary>A hex that holds city cells, with how many.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the two facts the listings and the standings need about a city hex a side holds.</para>
    /// <para>When to use: Inside this class while building the knockout lines.</para>
    /// <para>Expected outcome: One city hex with its urban cell count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Cell">The hex.</param>
    /// <param name="UrbanCells">The urban cells the hex holds now.</param>
    private sealed record CityHex(HexCell Cell, int UrbanCells);

    /// <summary>One side's standing in the knockout and standings lines.</summary>
    /// <remarks>
    /// <para>Purpose: Gathers what the own, enemy and standings lines each need about a side, so each is worked out once.</para>
    /// <para>When to use: Inside this class, made by the row builder of <c>KnockoutLines</c>.</para>
    /// <para>Expected outcome: One side with its city hexes, biggest first, and its home loss progress.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Seat">The side's seat.</param>
    /// <param name="Name">The name of its home, trimmed.</param>
    /// <param name="CityHexes">The hexes with city cells that it controls.</param>
    /// <param name="Loss">How far it is from losing its home.</param>
    /// <param name="ViewerHeldUrbanCells">The city cells of its home that the viewing seat holds, or 0 for the viewer's own side.</param>
    private sealed record SideStatus(MatchSeat Seat, string Name, ImmutableArray<CityHex> CityHexes, HomeLossProgress Loss, int ViewerHeldUrbanCells);

    /// <summary>One row of the standings table.</summary>
    /// <remarks>
    /// <para>Purpose: Pairs a side's place with its name, code and city hex count, and marks the viewer's own side.</para>
    /// <para>When to use: Inside this class, by <c>Standings</c> and <c>Ending</c>.</para>
    /// <para>Expected outcome: One side with its place and city hex count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Place">Its place, with ties sharing a place.</param>
    /// <param name="Name">The name of its home.</param>
    /// <param name="Code">Its seat code.</param>
    /// <param name="Count">The city hexes it controls.</param>
    /// <param name="Own">Whether it is the viewing seat's own side.</param>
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

    /// <summary>Writes one control bullet.</summary>
    /// <remarks>
    /// <para>Purpose: Gives every progress bullet the same shape: a label, a count, a total and a percentage.</para>
    /// <para>When to use: By Build and RegionLine.</para>
    /// <para>Expected outcome: Text such as "- Explored: 10 of 40 land hexes (25%)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The bullet label.</param>
    /// <param name="controlled">The count the seat has.</param>
    /// <param name="total">The total it is counted against.</param>
    /// <param name="subject">What is counted, such as "hexes".</param>
    private static string ControlLine(string label, int controlled, int total, string subject) =>
        string.Create(CultureInfo.InvariantCulture, $"- {label}: {controlled} of {total} {subject} ({Percent(controlled, total)}%)");

    /// <summary>Turns a count into a percentage text.</summary>
    /// <remarks>
    /// <para>Purpose: Rounds the way the reference does and avoids dividing by zero.</para>
    /// <para>When to use: By ControlLine.</para>
    /// <para>Expected outcome: The rounded percentage, or "0" when the total is not positive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="numerator">The count.</param>
    /// <param name="total">The total.</param>
    private static string Percent(int numerator, int total) => total <= 0 ? "0" : ReferenceNumbers.ToText(ReferenceNumbers.Round((double)numerator / total * 100));

    /// <summary>Writes how much of a home region a side controls.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the seat's hold on its own home and on each enemy home, so it can see how far a knockout is.</para>
    /// <para>When to use: By Build, once for the seat's home and once for each active enemy's.</para>
    /// <para>Expected outcome: A control bullet counted over the distinct hexes of the region.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The bullet label.</param>
    /// <param name="hexes">The hexes of the home region.</param>
    /// <param name="owner">The side whose control is counted.</param>
    /// <param name="state">The match state.</param>
    private static string RegionLine(string label, ImmutableArray<HexCell> hexes, Owner owner, MatchState state)
    {
        HexCell[] unique = [.. hexes.Distinct()];
        return ControlLine(label, unique.Count(cell => state.Control.GetValueOrDefault(cell) == owner && state.Control.ContainsKey(cell)), unique.Length, "hexes");
    }

    /// <summary>Reads what one side holds.</summary>
    /// <remarks>
    /// <para>Purpose: Works out the city hexes a side holds and how much of its home the others hold.</para>
    /// <para>When to use: By the knockout lines and the standings body.</para>
    /// <para>Expected outcome: The side's status, with its city hexes by urban cells and then by hex code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="seat">The side to read.</param>
    private static SideStatus RowOf(CommanderView view, MatchSeat seat)
    {
        MatchState state = view.State;
        double? share = view.Map.Profile.HomeLossShare;
        Func<HexCell, int> original = cell => view.Map.Hexes.TryGetValue(cell, out StrategicHex? hex) ? hex.Infrastructure.UrbanCells : 0;
        ImmutableArray<CityHex> cityHexes = [.. state.Control
            .Where(pair => pair.Value == Owner.Of(seat.Id) && state.Infrastructure.GetValueOrDefault(pair.Key).UrbanCells > 0)
            .Select(pair => new CityHex(pair.Key, state.Infrastructure.GetValueOrDefault(pair.Key).UrbanCells))
            .OrderByDescending(hex => hex.UrbanCells)
            .ThenBy(hex => hex.Cell.ToString(), StringComparer.Ordinal)];
        HomeLossProgress loss = HomeLoss.Loss(seat.Home.Hexes, seat.Id, state.Control, original, share);
        int held = seat.Id == view.Seat ? 0 : HomeLoss.Control(seat.Home.Hexes, view.Seat, state.Control, original, share).HeldUrbanCells;
        return new SideStatus(seat, seat.Home.DisplayName.Trim(), cityHexes, loss, held);
    }

    /// <summary>Writes the standings table and the paragraphs under it, for a talk prompt.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildCityHexStandingsBody</c>, which the talk prompt shows under its own heading.</para>
    /// <para>When to use: By the talk prompt, for an active seat.</para>
    /// <para>Expected outcome: The table, the seat's place and the ending sentence, or null when the seat is out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    public static string? StandingsBody(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        MatchSeat ownSeat = view.State.Seats.First(seat => seat.Id == view.Seat);
        if (!ownSeat.IsActive)
        {
            return null;
        }

        List<SideStatus> enemies = [.. view.State.Seats.Where(seat => seat.Id != view.Seat && seat.IsActive).Select(seat => RowOf(view, seat))];
        return Standings(view, RowOf(view, ownSeat), enemies);
    }

    /// <summary>Builds the knockout and standings lines for the seat and its enemies.</summary>
    /// <remarks>
    /// <para>Purpose: Works out for each side the city hexes it holds and how much of its home the others hold, then writes the lines and the standings table.</para>
    /// <para>When to use: By Build when the seat is still active.</para>
    /// <para>Expected outcome: The lines for the seat, then for each enemy, then the Standings heading and table.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="ownSeat">The seat that reads the briefing.</param>
    /// <param name="enemies">The other active seats.</param>
    private static List<string> KnockoutLines(CommanderView view, MatchSeat ownSeat, MatchSeat[] enemies)
    {
        SideStatus own = RowOf(view, ownSeat);
        List<SideStatus> enemyRows = [.. enemies.Select(enemy => RowOf(view, enemy))];
        List<string> lines = [.. OwnLines(view, own), .. enemyRows.SelectMany(row => EnemyLines(view, row))];
        lines.AddRange(["", HeadingText.Sub("Standings"), string.Empty, Standings(view, own, enemyRows)]);
        return lines;
    }

    /// <summary>Writes the lines about the reader's own side.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the seat how many city hexes it holds, how much of its home others hold and what knocks it out, and lists its city hexes when few are left.</para>
    /// <para>When to use: By KnockoutLines.</para>
    /// <para>Expected outcome: The summary line, plus a city hex listing when the seat is near a knockout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="row">The seat's own status.</param>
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

    /// <summary>Writes the lines about one enemy side.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the seat how close an enemy is to a knockout and which of its city hexes the seat knows of.</para>
    /// <para>When to use: By KnockoutLines, once for each active enemy.</para>
    /// <para>Expected outcome: The summary line and, when the enemy is near a knockout, a line that lists its known city hexes or says they are unexplored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view, which decides what is explored.</param>
    /// <param name="row">The enemy's status.</param>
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

    /// <summary>Tells whether a side holds few enough city hexes to list them.</summary>
    /// <remarks>
    /// <para>Purpose: Limits the city hex listings to sides close to losing their last city hex.</para>
    /// <para>When to use: By OwnLines and EnemyLines.</para>
    /// <para>Expected outcome: True when the side holds at least one city hex and no more than the near-knockout maximum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The side's status.</param>
    private static bool IsNearKnockout(SideStatus row) => row.CityHexes.Length >= 1 && row.CityHexes.Length <= CityHexes.NearKnockoutMax;

    /// <summary>Writes a city hex count with the right noun.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the summary lines grammatical for none, one and many.</para>
    /// <para>When to use: By OwnLines and EnemyLines.</para>
    /// <para>Expected outcome: "no city hexes", "1 city hex" or "N city hexes".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="count">The number of city hexes.</param>
    private static string CityHexPhrase(int count) => count == 0 ? "no city hexes" : count == 1 ? "1 city hex" : string.Create(CultureInfo.InvariantCulture, $"{count} city hexes");

    /// <summary>Lists city hexes with their urban cells.</summary>
    /// <remarks>
    /// <para>Purpose: Names the hexes by code so the reader can find them on the map.</para>
    /// <para>When to use: By OwnLines and EnemyLines.</para>
    /// <para>Expected outcome: A comma separated list such as "831f (3 urban cells)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view, which supplies hex codes.</param>
    /// <param name="hexes">The city hexes to list.</param>
    private static string Listing(CommanderView view, ImmutableArray<CityHex> hexes) =>
        string.Join(", ", hexes.Select(hex => string.Create(CultureInfo.InvariantCulture, $"{view.Codes.Code(hex.Cell)} ({hex.UrbanCells} urban {Counted.Word(hex.UrbanCells, "cell", "cells")})")));

    /// <summary>Writes the standings table and what the turn limit means for it.</summary>
    /// <remarks>
    /// <para>Purpose: Ranks all sides by city hexes held, as the most-city-hexes victory rule does, and tells the seat where it stands.</para>
    /// <para>When to use: By KnockoutLines.</para>
    /// <para>Expected outcome: A table of place, side, code and city hexes, the seat's place with any tie, and the ending sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="own">The seat's status.</param>
    /// <param name="enemies">The enemies' statuses.</param>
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
        string placeText = tied == 0 ? line : string.Create(CultureInfo.InvariantCulture, $"{line} You are tied with {tied} other {Counted.Word(tied, "side", "sides")}.");
        return string.Join("\n\n", string.Join('\n', table), placeText, Ending(sides, view.State.Settings.Victory, view.State.TurnNumber));
    }

    /// <summary>Explains how the match ends and who would win now.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the seat whether a turn limit decides the match and, if so, who leads.</para>
    /// <para>When to use: By Standings.</para>
    /// <para>Expected outcome: A sentence saying there is no turn limit, or the turn, the limit and the current winner or the tie for first place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sides">The ranked sides.</param>
    /// <param name="victory">The victory settings.</param>
    /// <param name="turn">The current turn.</param>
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
