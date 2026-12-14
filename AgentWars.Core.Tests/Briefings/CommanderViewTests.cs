using AgentWars.Core.Briefings;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Briefings;

/// <summary>Tests what a commander is shown against the intel the reference stored for the seat.</summary>
/// <remarks>
/// <para>Purpose: With fog on, no unit of another side may be in a commander's view unless the seat's <c>player_unit_intel</c> rows hold it, and with fog off the view holds everything.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderViewTests
{
    /// <summary>Every consultation of the four exported matches shows a seat only what its intel rows hold.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the fog filter on 140 real states, and the contacts against the stored rows.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference, and at least one consultation with fog and one without.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACommanderSeesOnlyWhatItsIntelHolds()
    {
        List<string> differences = [];
        int foggy = 0;
        int open = 0;
        foreach (string name in ExportedAi.MatchNames)
        {
            ExportedAiMatch match = ExportedAi.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "consult"))
            {
                string seatName = step.Json.GetProperty("seat").GetString() ?? string.Empty;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                SeatId seat = state.Seats[Array.IndexOf(names, seatName)].Id;
                CommanderView view = CommanderView.For(map, state, seat);
                string label = $"{name} turn {step.Json.GetProperty("turn").GetInt32()} {seatName}";
                if (state.Settings.FogOfWar)
                {
                    foggy++;
                    differences.AddRange(FoggyDifferences(label, step, seatName, state, view));
                }
                else
                {
                    open++;
                    if (!view.Units.SequenceEqual(state.Units) || view.Contacts.Length != state.Units.Count(unit => unit.Owner.Seat != seat))
                    {
                        differences.Add($"{label}: an open map hides something");
                    }
                }
            }
        }

        Assert.True(foggy > 0 && open > 0, $"{foggy} consultations with fog, {open} without.");
        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join(" || ", differences.Take(6)));
    }

    /// <summary>Lists what a fogged view shows that the stored intel does not hold.</summary>
    /// <remarks>
    /// <para>Purpose: The comparison of one consultation.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: No text when the view is right.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="label">The consultation.</param>
    /// <param name="step">The exported step.</param>
    /// <param name="seatName">The seat's name.</param>
    /// <param name="state">The state.</param>
    /// <param name="view">The view.</param>
    private static List<string> FoggyDifferences(string label, ExportedAiStep step, string seatName, MatchState state, CommanderView view)
    {
        List<string> differences = [];
        string[] stored = [.. step.Before.Of("player_unit_intel").Where(row => AiStates.Text(row, "player_id") == seatName).Select(row => AiStates.Text(row, "enemy_unit_id")).Order(StringComparer.Ordinal)];
        string[] contacts = [.. view.Contacts.Select(intel => intel.Unit.ToString())];
        if (!stored.SequenceEqual(contacts, StringComparer.Ordinal))
        {
            differences.Add($"{label}: contacts [{string.Join(",", contacts)}] but the rows hold [{string.Join(",", stored)}]");
        }

        HashSet<string> known = [.. stored];
        foreach (MatchUnit unit in view.Units.Where(candidate => candidate.Owner.Seat != view.Seat && !known.Contains(candidate.Id.ToString())))
        {
            differences.Add($"{label}: {unit.Id} of {unit.Owner} is in the view without an intel row");
        }

        int own = state.Units.Count(unit => unit.Owner.Seat == view.Seat);
        if (view.Units.Count(unit => unit.Owner.Seat == view.Seat) != own)
        {
            differences.Add($"{label}: the seat's own units are not all in the view");
        }

        if (view.StaleHexes.Any(cell => view.Perspective.Visible.Contains(cell)))
        {
            differences.Add($"{label}: a stale hex is in sight");
        }

        return differences;
    }

    /// <summary>A hex that the seat has not explored hides its controller and shows the printed infrastructure.</summary>
    /// <remarks>
    /// <para>Purpose: Control and infrastructure follow the fog, as in the reference's briefing.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Unknown controllers are null, known ones are not, and no hex is both known and unexplored unless it belongs to a home region.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ControlAndInfrastructureFollowTheFog()
    {
        ExportedAiMatch match = ExportedAi.Match("europe");
        (GameMap map, MatchState start) = AiStates.Start(match);
        string[] names = AiStates.NamesOf(match);
        ExportedAiStep step = match.Steps.First(candidate => candidate.Kind == "consult");
        MatchState state = AiStates.Build(map, start, names, step.Before);
        CommanderView view = CommanderView.For(map, state, state.Seats[0].Id);

        int unknown = map.Hexes.Keys.Count(cell => view.KnownController(cell) is null);

        Assert.True(unknown > 0);
        Assert.All(map.Hexes.Keys.Where(cell => view.KnownController(cell) is not null), cell => Assert.True(view.Perspective.KnowsController(cell)));
        Assert.All(map.Hexes.Keys.Where(cell => !view.Perspective.KnowsFortifications(cell)), cell => Assert.Equal(map.Hexes[cell].Infrastructure, view.KnownInfrastructure(cell)));
        Assert.True(state.Settings.FogOfWar);
    }
}
