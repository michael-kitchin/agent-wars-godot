using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Stores the exported rounds of talks and compares the result with the export.</summary>
/// <remarks>
/// <para>Purpose: Proves that storing a round, with the exported results and the exported draws, gives the messages, stances, agreements and limit notes of the reference for all 36 talk steps.</para>
/// <para>When to use: Run with the Talk tests.</para>
/// <para>Expected outcome: No difference, no draw left over and none missing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedTalkRoundTests
{
    /// <summary>Stores every talk step.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the exported results into talk results, stores them and compares the six diplomacy tables.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: 36 steps with 119 messages, 132 stances and 134 agreement entries, and no difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryExportedRoundStoresAsInTheReference()
    {
        List<string> differences = [];
        int steps = 0;
        int messages = 0;
        int stances = 0;
        int agreements = 0;
        foreach (string name in ExportedTalk.MatchNames)
        {
            ExportedAiMatch match = ExportedTalk.Match(name);
            (GameMap map, MatchState start) = AiStates.Start(match);
            string[] names = AiStates.NamesOf(match);
            foreach (ExportedAiStep step in match.Steps.Where(candidate => candidate.Kind == "talk"))
            {
                steps++;
                MatchState state = AiStates.Build(map, start, names, step.Before);
                int turn = step.Json.GetProperty("turn").GetInt32();
                ImmutableSortedDictionary<int, TalkResult> results = ResultsOf(step, state, names);
                messages += results.Values.Sum(result => result.Reply?.Messages.Length ?? 0);
                stances += results.Values.Sum(result => result.Reply?.Stances.Length ?? 0);
                agreements += results.Values.Sum(result => result.Reply?.Agreements.Length ?? 0);
                var draws = new ListedSources(step.Json.GetProperty("limitDraws").EnumerateArray().Select(draw => draw.GetDouble()));

                TalkStored stored = TalkResults.Store(map, state, turn, results, draws);

                string label = $"{name} turn {turn}";
                differences.AddRange(AiComparison.Differences(label, map, stored.State, names, step.After, AiDiplomacyStates.Tables));
                if (draws.Left != 0)
                {
                    differences.Add($"{label}: {draws.Left} exported draws were left over");
                }
            }
        }

        Assert.Equal(36, steps);
        Assert.Equal((119, 132, 134), (messages, stances, agreements));
        Assert.True(differences.Count == 0, $"{differences.Count} differences:\n{string.Join("\n", differences.Take(12))}");
    }

    /// <summary>Turns the exported results of a step into talk results.</summary>
    /// <remarks>
    /// <para>Purpose: The export names seats by their words and the port by their numbers.</para>
    /// <para>When to use: By the test above.</para>
    /// <para>Expected outcome: A result for each seat that talked, by seat number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The exported step.</param>
    /// <param name="state">The state, for its seats.</param>
    /// <param name="names">The reference's seat names.</param>
    internal static ImmutableSortedDictionary<int, TalkResult> ResultsOf(ExportedAiStep step, MatchState state, string[] names)
    {
        SeatId Seat(JsonElement element) => state.Seats[Array.IndexOf(names, element.GetString())].Id;
        ImmutableSortedDictionary<int, TalkResult>.Builder results = ImmutableSortedDictionary.CreateBuilder<int, TalkResult>();
        foreach (JsonElement entry in step.Json.GetProperty("spoken").EnumerateArray())
        {
            JsonElement result = entry.GetProperty("result");
            SeatId seat = Seat(entry.GetProperty("seat"));
            if (result.GetProperty("kind").GetString() != "spoke")
            {
                results[seat.Number] = TalkResult.Silent(TalkSilence.Unparsed);
                continue;
            }

            JsonElement reply = result.GetProperty("reply");
            results[seat.Number] = TalkResult.Spoke(
                new ParsedTalkReply(
                    [.. reply.GetProperty("messages").EnumerateArray().Select(message => new TalkMessage(Seat(message.GetProperty("toSeatId")), message.GetProperty("text").GetString() ?? string.Empty))],
                    [.. reply.GetProperty("stances").EnumerateArray().Select(stance => new TalkStance(Seat(stance.GetProperty("towardSeatId")), StanceNames.TryParse(stance.GetProperty("stance").GetString())!.Value, stance.GetProperty("reason").GetString() ?? string.Empty, Score(stance, "trust"), Score(stance, "threat")))],
                    [.. reply.GetProperty("agreements").EnumerateArray().Select(deal => Offered(deal, Seat))],
                    reply.GetProperty("droppedCount").GetInt32()),
                0);
        }

        return results.ToImmutable();
    }

    /// <summary>Reads a score that may be null.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the conversion short.</para>
    /// <para>When to use: By <see cref="ResultsOf"/>.</para>
    /// <para>Expected outcome: The whole number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stance">The exported stance.</param>
    /// <param name="name">The field name.</param>
    private static int? Score(JsonElement stance, string name) => stance.GetProperty(name).ValueKind == JsonValueKind.Number ? stance.GetProperty(name).GetInt32() : null;

    /// <summary>Turns an exported agreement entry into an offered agreement.</summary>
    /// <remarks>
    /// <para>Purpose: The export names the sides by words.</para>
    /// <para>When to use: By <see cref="ResultsOf"/>.</para>
    /// <para>Expected outcome: The offered agreement.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="deal">The exported entry.</param>
    /// <param name="seat">Finds the seat of a name.</param>
    private static OfferedAgreement Offered(JsonElement deal, Func<JsonElement, SeatId> seat) => new()
    {
        Id = deal.GetProperty("agreementId").GetInt32(),
        With = seat(deal.GetProperty("withSeatId")),
        Kind = AgreementNames.TryParseKind(deal.GetProperty("kind").GetString())!.Value,
        Terms = deal.GetProperty("terms").GetString() ?? string.Empty,
        ZoneCodes = [.. deal.GetProperty("zoneCodes").EnumerateArray().Select(code => code.GetString() ?? string.Empty)],
        Against = deal.GetProperty("againstSeatId").ValueKind == JsonValueKind.String ? seat(deal.GetProperty("againstSeatId")) : null,
        EndTurn = deal.GetProperty("endTurn").GetInt32(),
        Status = AgreementNames.TryParseStatus(deal.GetProperty("status").GetString())!.Value,
        Intent = AgreementNames.TryParseIntent(deal.GetProperty("intent").GetString())!.Value,
        Reason = deal.GetProperty("reason").GetString() ?? string.Empty,
    };
}
