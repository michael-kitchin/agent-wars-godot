using System.Collections.Immutable;
using System.Text.RegularExpressions;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Tests prompts and tools in matches with three, five and six sides, human and AI.</summary>
/// <remarks>
/// <para>Purpose: Proves that a prompt is built for every seat of a crowded match under fog, that it does not name a unit the seat cannot see, and that a tool answers about a hidden unit exactly as it answers about one that does not exist.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ManySidesTests
{
    public static TheoryData<string> Lineups => new() { "HHA", "HAAHA", "HAHAAH" };

    private static MatchState Start(GameMap map, string kinds)
    {
        var settings = new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), true);
        return MatchSetup.Create(map, new NewMatchRequest(settings, [.. kinds.Select(letter => new SeatRequest(letter == 'H' ? SeatKind.Human : SeatKind.Ai))], 7), new SeededRandomSources());
    }

    [Theory]
    [MemberData(nameof(Lineups))]
    public void APromptIsBuiltForEverySeatAndNamesNoHiddenUnit(string kinds)
    {
        GameMap map = RecordedStates.MapOf("global");
        MatchState state = Start(map, kinds);

        foreach (MatchSeat seat in state.Seats)
        {
            var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat.Id, true), seat.Id);
            ConsultMessages messages = ConsultPrompt.Build(workspace, new ConsultSettings());
            string text = string.Join('\n', messages.Users);
            HashSet<string> visible = [.. workspace.View.Units.Select(unit => StoredText.Of(unit.Id))];
            foreach (MatchUnit hidden in state.Units.Where(unit => unit.Owner != Owner.Of(seat.Id) && !visible.Contains(StoredText.Of(unit.Id))))
            {
                Assert.DoesNotMatch(new Regex($@"(?<![A-Za-z0-9-]){Regex.Escape(StoredText.Of(hidden.Id))}(?![A-Za-z0-9-])"), text);
            }

            Assert.NotEmpty(messages.System);
            Assert.NotEmpty(text);
        }
    }

    [Theory]
    [MemberData(nameof(Lineups))]
    public void AToolAnswersAboutAHiddenUnitAsAboutOneThatDoesNotExist(string kinds)
    {
        GameMap map = RecordedStates.MapOf("global");
        MatchState state = Start(map, kinds);
        HashSet<string> tools = ["assess_unit"];
        int checkedUnits = 0;

        foreach (MatchSeat seat in state.Seats)
        {
            var workspace = new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat.Id, true), seat.Id);
            HashSet<string> visible = [.. workspace.View.Units.Select(unit => StoredText.Of(unit.Id))];
            foreach (MatchUnit hidden in state.Units.Where(unit => unit.Owner != Owner.Of(seat.Id) && !visible.Contains(StoredText.Of(unit.Id))).Take(6))
            {
                string name = StoredText.Of(hidden.Id);
                string real = ToolRunner.Run(workspace, tools, "assess_unit", $$"""{"unitId":"{{name}}"}""");
                string missing = ToolRunner.Run(workspace, tools, "assess_unit", """{"unitId":"ZZ-nothing-99"}""");
                Assert.Equal(missing.Replace("ZZ-nothing-99", "#", StringComparison.Ordinal), real.Replace(name, "#", StringComparison.Ordinal));
                checkedUnits++;
            }
        }

        Assert.True(checkedUnits > 0, "No hidden unit was found to ask about.");
    }
}
