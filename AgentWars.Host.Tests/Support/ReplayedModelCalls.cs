using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage.Records;
using AgentWars.Core.Views;
using AgentWars.Host.Recording;

namespace AgentWars.Host.Tests.Support;

/// <summary>Model calls that answer from the exchanges that an earlier run logged, and report every request that is not the logged one.</summary>
/// <remarks>
/// <para>Purpose: Proves that a loaded match asks its commanders the same questions as the match that was never interrupted, because it answers only a request that is word for word in the log.</para>
/// <para>When to use: In a test that loads a model-led match and plays it on.</para>
/// <para>Expected outcome: Each logged exchange from the open point on is asked for exactly once, and <see cref="Problems"/> is empty after the run.</para>
/// <para>Exceptions: None. A request that is not in the log gets a failed call and a line in <see cref="Problems"/>, never a made-up reply.</para>
/// </remarks>
internal sealed class ReplayedModelCalls : IModelCalls
{
    /// <summary>Guards the waiting exchanges and the problems.</summary>
    /// <remarks>
    /// <para>Purpose: Calls of different seats arrive together.</para>
    /// <para>When to use: Around every read or write of the lists.</para>
    /// <para>Expected outcome: One caller at a time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Lock _gate = new();

    /// <summary>The logged exchanges that nobody asked for yet, in the order they were logged.</summary>
    /// <remarks>
    /// <para>Purpose: Holds what is left to ask.</para>
    /// <para>When to use: Read and changed under the lock.</para>
    /// <para>Expected outcome: Empty at the end of a run that matched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<(SeatId Seat, ConsultationExchangeFacts Facts)> _waiting;

    /// <summary>The differences found.</summary>
    /// <remarks>
    /// <para>Purpose: The report of the run.</para>
    /// <para>When to use: Read through <see cref="Problems"/>.</para>
    /// <para>Expected outcome: Empty for a faithful load.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<string> _problems = [];

    /// <summary>How many requests of each label each seat has made.</summary>
    /// <remarks>
    /// <para>Purpose: A problem names the number of the request among the seat's requests of its kind, so that a request that comes twice shows as the second one.</para>
    /// <para>When to use: Read and changed under the lock.</para>
    /// <para>Expected outcome: One count for each seat and label that asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<(SeatId Seat, string Label), int> _askedOf = [];

    /// <summary>Makes calls over the given exchanges.</summary>
    /// <remarks>
    /// <para>Purpose: Takes what the earlier run logged after the point that the load starts from.</para>
    /// <para>When to use: Once for each loaded run.</para>
    /// <para>Expected outcome: Calls that wait for exactly these exchanges.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for null.</para>
    /// </remarks>
    /// <param name="logged">The exchanges with the seat that asked each.</param>
    public ReplayedModelCalls(IEnumerable<(SeatId Seat, ConsultationExchangeFacts Facts)> logged)
    {
        ArgumentNullException.ThrowIfNull(logged);
        _waiting = [.. logged];
    }

    /// <summary>Gets what went wrong, with the end of the run included.</summary>
    /// <remarks>
    /// <para>Purpose: A test asserts that this is empty.</para>
    /// <para>When to use: After the run ended.</para>
    /// <para>Expected outcome: Empty when every logged exchange was asked once and nothing else was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IReadOnlyList<string> Problems
    {
        get
        {
            lock (_gate)
            {
                return
                [
                    .. _problems,
                    .. _waiting.Select(item => $"Seat {item.Seat.Number} was never asked for the logged {Describe(item.Facts)}."),
                ];
            }
        }
    }

    /// <summary>Reads the exchanges that a load of a state asks for again, from the log of a run.</summary>
    /// <remarks>
    /// <para>Purpose: A loaded match plans its open turn afresh and plays on, so it asks for the turn's own exchanges again although the log wrote them before the state was stored. In an open battle it asks only from the open beat on.</para>
    /// <para>When to use: To make the input of the constructor.</para>
    /// <para>Expected outcome: The exchanges of the log in its order, from the first one of the open turn, or of the open beat of the open battle. This mirrors what the host decides after a load: <c>HostedMatch.EvaluateConsultation</c> asks <c>ConsultOpening.Evaluate</c> and <c>ConsultEvents.Evaluate</c> about each led seat, and a seat whose memory shows the turn as consulted is not asked again. The facts of the last turn are not kept, so a seat that the uninterrupted run skipped is asked after a load. The log then lacks the request, and the replay reports it as a request that the log does not hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="operations">The writes of the run that logged the exchanges.</param>
    /// <param name="opened">The state that the load starts from.</param>
    public static IEnumerable<(SeatId Seat, ConsultationExchangeFacts Facts)> ExchangesFrom(IReadOnlyList<StoredOperation> operations, AgentWars.Core.State.MatchState opened)
    {
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(opened);
        List<(SeatId Seat, ConsultationExchangeFacts Facts)> all = [.. operations
            .Where(operation => operation.Step is not null)
            .SelectMany(operation => operation.Step!.Records)
            .Where(record => record is { Type: RecordTypes.ConsultationExchange, Seat: not null, Payload: ConsultationExchangeFacts })
            .Select(record => (record.Seat!.Value, (ConsultationExchangeFacts)record.Payload))];
        // A seat that the state shows as consulted for the turn is not consulted for it again, as in the run that was not interrupted.
        bool Done((SeatId Seat, ConsultationExchangeFacts Facts) item) =>
            (item.Facts.Place is { Battle: not null } fought && fought.Turn == opened.TurnNumber && opened.Battle is null && opened.ChosenBattles.IsDefaultOrEmpty) ||
            item.Facts.Place is { Battle: null } place && place.Turn == opened.TurnNumber && opened.Seats.First(seat => seat.Id == item.Seat).Memory.LastConsultationTurn >= place.Turn;
        // The turn's own consultations may still be pending while a battle is open, so they count whenever the seat is not shown as consulted. The beats count from the open one on.
        bool Asked((SeatId Seat, ConsultationExchangeFacts Facts) item) => item.Facts.Place switch
        {
            { Turn: var turn } when turn < opened.TurnNumber => false,
            { Turn: var turn } when turn > opened.TurnNumber => true,
            { Battle: null } => !Done(item),
            { Battle: { } fought } when opened.Battle is { } battle => fought == battle.Id && item.Facts.Place.Beat >= battle.Beat,
            _ => !Done(item),
        };
        return all.Where(Asked);
    }

    /// <summary>Writes a request the way the log keeps it.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the text to compare with a logged request.</para>
    /// <para>When to use: By <see cref="SendAsync"/>, and by a test that changes a logged request.</para>
    /// <para>Expected outcome: The label, the messages, the tools, the tool choice and the response format as JSON, as the host's own logging writes them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The request.</param>
    public static string Text(ChatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var node = new JsonObject
        {
            ["label"] = request.Label,
            ["messages"] = new JsonArray([.. request.Messages.Select(message => (JsonNode?)message.DeepClone())]),
        };
        if (request.Tools is not null)
        {
            node["tools"] = request.Tools.DeepClone();
        }

        if (request.ToolChoice is { } choice)
        {
            node["toolChoice"] = choice.ToString();
        }

        if (request.ResponseFormat is not null)
        {
            node["responseFormat"] = request.ResponseFormat.DeepClone();
        }

        return node.ToJsonString(ViewJson.Options);
    }

    /// <inheritdoc />
    public Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(request);
        SeatId seat = ModelPlay.SeatOf(model.ModelId);
        string text = Text(request);
        lock (_gate)
        {
            int number = _askedOf[(seat, request.Label)] = _askedOf.GetValueOrDefault((seat, request.Label)) + 1;
            string counted = $"(request {number.ToString(CultureInfo.InvariantCulture)} of this kind from seat {seat.Number.ToString(CultureInfo.InvariantCulture)} in this run)";
            int found = _waiting.FindIndex(item => item.Seat == seat && string.Equals(item.Facts.Request, text, StringComparison.Ordinal));
            if (found < 0)
            {
                int nearest = _waiting.FindIndex(item => item.Seat == seat && string.Equals(LabelOf(item.Facts.Request), request.Label, StringComparison.Ordinal));
                _problems.Add(nearest < 0
                    ? $"Seat {seat.Number} asked for a {request.Label} that the log does not hold {counted}."
                    : $"Seat {seat.Number} asked for a {request.Label} that differs from {Describe(_waiting[nearest].Facts)} at {FirstDifference(_waiting[nearest].Facts.Request, text)} {counted}.");
                return Task.FromResult(ChatResult.Failure("The request is not in the log.", 599));
            }

            ConsultationExchangeFacts facts = _waiting[found].Facts;
            _waiting.RemoveAt(found);
            return Task.FromResult(facts.Reply is { } reply
                ? ChatResult.Success(JsonSerializer.Deserialize<ChatCompletion>(reply, ViewJson.Options) ?? throw new InvalidOperationException("A logged reply did not read."))
                : ChatResult.Failure("The logged call failed.", facts.HttpStatus));
        }
    }

    /// <inheritdoc />
    public ModelFacts FactsOf(SeatModel model) => new(RequestProfile.Baseline, false, false);

    /// <summary>Names a logged exchange for a problem line.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the place and the label.</para>
    /// <para>When to use: When writing a problem.</para>
    /// <para>Expected outcome: For example <c>consultation of turn 3 (strategy)</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="facts">The exchange.</param>
    private static string Describe(ConsultationExchangeFacts facts) =>
        $"{LabelOf(facts.Request)} of turn {facts.Place.Turn.ToString(CultureInfo.InvariantCulture)}{(facts.Place.Battle is { } battle ? $" in battle {battle}, beat {facts.Place.Beat.ToString(CultureInfo.InvariantCulture)}" : string.Empty)}";

    /// <summary>Reads the label out of a logged request.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the logged exchange that a changed request most likely stands for.</para>
    /// <para>When to use: When a request has no exact match.</para>
    /// <para>Expected outcome: The label, or an empty text for a request that does not read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The logged request text.</param>
    private static string LabelOf(string request)
    {
        try
        {
            return JsonNode.Parse(request)?["label"]?.GetValue<string>() ?? string.Empty;
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    /// <summary>Finds where two texts first differ, by line.</summary>
    /// <remarks>
    /// <para>Purpose: Points at the difference without printing both requests.</para>
    /// <para>When to use: When a request has a near match. The texts are scripted, so they may be printed.</para>
    /// <para>Expected outcome: The first line that differs, with both versions cut to 160 characters.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="logged">The logged text.</param>
    /// <param name="asked">The text of the request.</param>
    private static string FirstDifference(string logged, string asked)
    {
        string[] left = JsonNode.Parse(logged)?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }).Split('\n') ?? [];
        string[] right = JsonNode.Parse(asked)?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }).Split('\n') ?? [];
        for (int index = 0; index < Math.Max(left.Length, right.Length); index++)
        {
            string one = index < left.Length ? left[index] : "(no line)";
            string two = index < right.Length ? right[index] : "(no line)";
            if (!string.Equals(one, two, StringComparison.Ordinal))
            {
                int at = 0;
                while (at < one.Length && at < two.Length && one[at] == two[at])
                {
                    at++;
                }

                return $"line {(index + 1).ToString(CultureInfo.InvariantCulture)}, column {(at + 1).ToString(CultureInfo.InvariantCulture)}: logged `{Around(one, at)}`, asked `{Around(two, at)}`";
            }
        }

        return "no line";
    }

    /// <summary>Cuts a window out of a line, around the place where it first differs.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps problem lines short and shows the difference itself.</para>
    /// <para>When to use: By <see cref="FirstDifference"/>.</para>
    /// <para>Expected outcome: At most 160 characters that start 40 characters before the place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <param name="at">The place where it differs.</param>
    private static string Around(string line, int at)
    {
        int start = Math.Max(0, at - 40);
        return line[start..Math.Min(line.Length, start + 160)].Trim();
    }
}
