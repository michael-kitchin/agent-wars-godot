using AgentWars.Core.Consultations;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Tests.Support;

/// <summary>Makes a tool workspace from an exported consultation.</summary>
/// <remarks>
/// <para>Purpose: Gives tool tests a real map, state and view without building a match by hand.</para>
/// <para>When to use: By tests of the commander tools that need one workspace.</para>
/// <para>Expected outcome: A fresh workspace for the seat of the first consultation of the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ExportedWorkspace
{
    /// <summary>Makes the workspace of the first consultation of a match.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds the state before the consultation and prepares it for the seat.</para>
    /// <para>When to use: At the start of a test.</para>
    /// <para>Expected outcome: A fresh workspace each call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="matchName">The exported match, such as <c>europe</c>.</param>
    public static ConsultWorkspace First(string matchName)
    {
        ExportedAiMatch match = ExportedAi.Match(matchName);
        (GameMap map, MatchState start) = AiStates.Start(match);
        string[] names = AiStates.NamesOf(match);
        ExportedAiStep step = ExportedConsultations.Consultations(match).First();
        MatchState state = AiStates.Build(map, start, names, step.Before);
        SeatId seat = state.Seats[Array.IndexOf(names, step.Json.GetProperty("seat").GetString() ?? string.Empty)].Id;
        return new ConsultWorkspace(map, ConsultPreparation.Prepare(map, state, seat, false), seat);
    }
}
