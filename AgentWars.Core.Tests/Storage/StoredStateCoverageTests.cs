using AgentWars.Core.Bonuses;
using AgentWars.Core.Commanders;
using AgentWars.Core.Edits;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Storage;

/// <summary>Tests that every member of the match state is stored.</summary>
/// <remarks>
/// <para>Purpose: Two tests work together. The first needs every member of the state, and of every type it holds, to vary across the sample states. The second needs every sample to survive a write and a read. A new member fails the first until a sample sets it, and then fails the second until a table or a config group stores it. Both run over every member, so neither needs a list that someone could forget to update.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StoredStateCoverageTests
{
    /// <summary>Members that cannot vary, each with the reason. Aim for an empty list.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a member be left out on purpose and never by accident.</para>
    /// <para>When to use: Add a line only with a reason that a reviewer can check.</para>
    /// <para>Expected outcome: Only the members that the match file does not store yet.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<string, string> CannotVary = new(StringComparer.Ordinal)
    {
        ["Battle.DestroyedParents#count"] = "Kept in memory only until the match file stores battle notes, by the user's decision, so a stored sample cannot hold a value.",
        ["CommanderMemory.BattleBeats#count"] = "Kept in memory only until the match file stores battle notes, by the user's decision, so a stored sample cannot hold a value.",
        ["CommanderMemory.BattleLosses#count"] = "Kept in memory only until the match file stores battle notes, by the user's decision, so a stored sample cannot hold a value.",
        ["SideMessage.Battle"] = "Kept in memory only until the match file stores battle notes, by the user's decision, so a stored sample cannot hold a value.",
        ["SideMessage.Beat"] = "Kept in memory only until the match file stores battle notes, by the user's decision, so a stored sample cannot hold a value.",
    };

    /// <summary>Every member varies across the samples.</summary>
    /// <remarks>
    /// <para>Purpose: A member that is the same in every sample would pass the round trip without proving it is stored.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Each member has two different values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryMemberVariesAcrossTheSamples()
    {
        Dictionary<string, HashSet<string>> values = new(StringComparer.Ordinal);
        foreach ((_, _, MatchState state) in StoredStates.All())
        {
            foreach (StateLeaf leaf in StateWalker.Walk(state))
            {
                if (!values.TryGetValue(leaf.Member, out HashSet<string>? seen))
                {
                    values[leaf.Member] = seen = new HashSet<string>(StringComparer.Ordinal);
                }

                seen.Add(leaf.Text);
            }
        }

        string[] fixedMembers = [.. values.Where(pair => pair.Value.Count < 2 && !CannotVary.ContainsKey(pair.Key)).Select(pair => pair.Key).Order(StringComparer.Ordinal)];
        Assert.True(
            fixedMembers.Length == 0,
            "These members have one value in every sample. Give each a value in StoredStates, and store it in a table or a config group: " + string.Join(", ", fixedMembers));
        Assert.Contains("StandingOrder.WaypointIndex", values.Keys);
        Assert.Contains("HireOrder.ReservedCredits", values.Keys);
        Assert.Contains("TurnReport.Refunded", values.Keys);
        Assert.Contains("HexIntel.LastSeenTurn", values.Keys);
        Assert.Contains("MatchUnit.IsMercenary", values.Keys);
        Assert.Contains("SideMessage.IsSeen", values.Keys);
        Assert.Contains("SideStance.Trust", values.Keys);
        Assert.Contains("MessageDraft.Text", values.Keys);
    }

    /// <summary>Every sample survives a write and a read.</summary>
    /// <remarks>
    /// <para>Purpose: A member that is not stored fails with its path.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No leaf differs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EverySampleSurvivesAWriteAndARead()
    {
        foreach ((string name, GameMap map, MatchState state) in StoredStates.All())
        {
            MatchState read = StoredStates.RoundTrip(map, state);
            string? difference = StateWalker.FirstDifference(state, read);
            Assert.True(difference is null, $"{name}: {difference}. A member that is not stored needs a table or a config group.");
        }
    }

    /// <summary>A match with combat that is played for several turns survives, and the next turn resolves the same from the copy.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a real state, with losses, damage and reports it earned, carries everything the rules read.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The state has a damaged cell and losses, the copy equals it, and the turn after it equals the turn after the original.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void PlayedMatchResolvesTheSameFromItsCopy()
    {
        GameMap map = StoredStates.Map("western_europe");
        SeatRequest[] seats = [new(SeatKind.Human), new(SeatKind.Ai), new(SeatKind.Human), new(SeatKind.Ai)];
        MatchState played = StoredStates.Start("western_europe", StoredStates.Settings(true) with { Bonuses = MatchBonuses.Default }, 424242, seats);
        played = InfrastructureDamage.Destroy(map, played, map.TacticalCells.Where(pair => pair.Value.IsUrban).Min(pair => pair.Key), new TacticalFeatures(true, false, false));
        int lost = 0;
        for (int turn = 1; turn <= 10; turn++)
        {
            TurnResult result = PlayScriptedTurn(map, played);
            lost += result.Reports.Sum(report => report.Combat.OwnLosses.Length);
            played = result.State;
        }

        Assert.True(lost > 0, "No unit was lost, so the match proves nothing about combat.");
        MatchState copy = StoredStates.RoundTrip(map, played);
        Assert.Null(StateWalker.FirstDifference(played, copy));
        TurnResult fromOriginal = PlayScriptedTurn(map, played);
        TurnResult fromCopy = PlayScriptedTurn(map, copy);
        Assert.Null(StateWalker.FirstDifference(fromOriginal.State, fromCopy.State));
        Assert.Null(StateWalker.FirstDifference(fromOriginal.Reports, fromCopy.Reports));
    }

    /// <summary>Plays one turn with the scripted plan of every seat.</summary>
    /// <remarks>
    /// <para>Purpose: The scripted plan fires, strikes and launches, so the turns change everything that combat changes.</para>
    /// <para>When to use: By the played match test.</para>
    /// <para>Expected outcome: The result of the turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The match, in planning.</param>
    private static TurnResult PlayScriptedTurn(GameMap map, MatchState state)
    {
        Dictionary<SeatId, OrderSet> orders = [];
        foreach (SeatId seat in state.Seats.Where(candidate => candidate.IsActive).Select(candidate => candidate.Id))
        {
            CommanderPlan plan = ScriptedPlay.Plan(MatchViewProjection.For(map, state, seat), map);
            state = plan.Edits.Aggregate(state, (edited, edit) => SeatEdits.Apply(map, edited, seat, edit).State);
            orders[seat] = plan.Orders;
        }

        return StrategicTurn.Resolve(state, map, orders, new SeededRandomSources());
    }
}
