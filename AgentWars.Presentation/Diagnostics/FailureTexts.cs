using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Storage;

namespace AgentWars.Presentation.Diagnostics;

/// <summary>The sentences that the client shows when something fails.</summary>
/// <remarks>
/// <para>Purpose: Each failure says what went wrong in a sentence, and every one except a cancel points to the log, which has the details.</para>
/// <para>When to use: The loading screen, the match-stopped dialog and the notice take their words from here.</para>
/// <para>Expected outcome: Plain sentences with no path, no key and no exception text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class FailureTexts
{
    /// <summary>The player cancelled the start.</summary>
    public const string StartCancelled = "The start was cancelled.";

    /// <summary>The match file could not be written.</summary>
    public const string MatchFileProblem = "The match could not be started, because its match file could not be written. The log has the details.";

    /// <summary>Any other start failure.</summary>
    public const string MapProblem = "The match could not be started. The map's data may be missing or damaged. The log has the details.";

    /// <summary>An error ended a match in play.</summary>
    public const string MatchStopped = "An error ended this match, and it cannot go on. The log has the details.";

    /// <summary>The first unexpected error of a run.</summary>
    public const string Unexpected = "Something went wrong. The log has the details.";

    /// <summary>The sentence for a load that failed in a way with no sentence of its own.</summary>
    public const string LoadProblem = "The saved game could not be loaded. The log has the details.";

    /// <summary>The sentence for a file with more than one active human seat.</summary>
    public const string MoreThanOnePlayer = "This match has more than one player. Choose the seats for the AI with ai-seats=.";

    /// <summary>Words the sentence for seats that would still have players.</summary>
    /// <remarks>
    /// <para>Purpose: Names the seats and suggests the <c>ai-seats=</c> list that fits.</para>
    /// <para>When to use: By <c>SoloLoadSeats.Refusal</c>.</para>
    /// <para>Expected outcome: A sentence such as "Seats 1 and 3 would still have players, and solo play keeps one. Choose the seats for the AI with ai-seats=, such as ai-seats=2,3."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="still">The seats that would still have players, ascending.</param>
    /// <param name="suggestion">The seats of the suggested list, ascending.</param>
    public static string SeatsStillHuman(ImmutableArray<int> still, ImmutableArray<int> suggestion) =>
        string.Create(CultureInfo.InvariantCulture, $"Seats {SeatList(still)} would still have players, and solo play keeps one. Choose the seats for the AI with ai-seats=, such as ai-seats={string.Join(',', suggestion)}.");

    /// <summary>Words the sentence for more than one seat given back to a person.</summary>
    /// <remarks>
    /// <para>Purpose: No <c>ai-seats=</c> list can fix two seats given back, so the sentence points at <c>human-seats=</c>.</para>
    /// <para>When to use: By <c>SoloLoadSeats.Refusal</c>.</para>
    /// <para>Expected outcome: A sentence that names the seats and asks for at most one with human-seats=.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="still">The seats that would still have players, ascending.</param>
    public static string TooManySeatsGivenBack(ImmutableArray<int> still) =>
        string.Create(CultureInfo.InvariantCulture, $"Seats {SeatList(still)} would still have players, and solo play keeps one. Give back at most one seat with human-seats=.");

    /// <summary>Writes seat numbers as "1 and 3" or "1, 3 and 4".</summary>
    private static string SeatList(ImmutableArray<int> seats)
    {
        string[] texts = [.. seats.Select(seat => seat.ToString(CultureInfo.InvariantCulture))];
        return texts.Length <= 1 ? string.Concat(texts) : $"{string.Join(", ", texts[..^1])} and {texts[^1]}";
    }

    /// <summary>The sentence for a seat list that does not fit the file.</summary>
    public const string SeatsDoNotFit = "The seats named for this match do not fit it.";

    /// <summary>The parameter that the host names when a file holds more than one active human seat.</summary>
    private const string PlayersParameter = "load";

    /// <summary>The caption of the button that shows the log folder.</summary>
    public const string OpenLogFolder = "Open log folder";

    /// <summary>The deepest chain that is followed, against an exception that holds itself.</summary>
    private const int DepthLimit = 32;

    /// <summary>Chooses the sentence for a start that failed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a cancel, a match-file failure and a map failure apart. The match file wraps the system's own error, so a match-file failure is found anywhere in the chain, through every inner exception of an aggregate too.</para>
    /// <para>When to use: When the load screen shows a failed start.</para>
    /// <para>Expected outcome: <see cref="StartCancelled"/> when the base exception is a cancel, <see cref="MatchFileProblem"/> when a <see cref="MatchStorageException"/> is in the chain, else <see cref="MapProblem"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="failure">The failure, or null.</param>
    /// <returns>The sentence.</returns>
    public static string ForStart(Exception? failure)
    {
        if (failure?.GetBaseException() is OperationCanceledException)
        {
            return StartCancelled;
        }

        return HoldsMatchStorage(failure, 0) ? MatchFileProblem : MapProblem;
    }

    /// <summary>Gives the sentence for a load that failed.</summary>
    /// <remarks>
    /// <para>Purpose: A load fails for reasons that the player can act on: the file, its seats, or the map. None of them names the file's path.</para>
    /// <para>When to use: When the start task of <c>load=</c> failed.</para>
    /// <para>Expected outcome: The sentence of the match file problem, the sentence for more than one player or for seats that do not fit, the cancelled sentence, or the general one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="failure">The failure, which may be an aggregate.</param>
    public static string ForLoad(Exception? failure)
    {
        int depth = 0;
        for (Exception? cause = failure; cause is not null && depth <= DepthLimit; cause = (cause as AggregateException)?.InnerExceptions.FirstOrDefault() ?? cause.InnerException, depth++)
        {
            switch (cause)
            {
                case OperationCanceledException:
                    return StartCancelled;
                case LoadSeatsException seats:
                    return seats.Sentence;
                case MatchStorageException { Problem: { } problem }:
                    return MatchFileMessages.For(problem);
                case ArgumentException { ParamName: PlayersParameter }:
                    return MoreThanOnePlayer;
                case ArgumentException:
                    return SeatsDoNotFit;
            }
        }

        return LoadProblem;
    }

    /// <summary>Looks for a match-file failure in the chain.</summary>
    /// <remarks>
    /// <para>Purpose: Walks inner exceptions from the outside in.</para>
    /// <para>When to use: Only <see cref="ForStart"/> calls it.</para>
    /// <para>Expected outcome: True when one is found within the depth limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exception">The exception to look at, or null.</param>
    /// <param name="depth">How deep the walk is.</param>
    /// <returns>True when a <see cref="MatchStorageException"/> is in the chain.</returns>
    private static bool HoldsMatchStorage(Exception? exception, int depth)
    {
        if (exception is null || depth > DepthLimit)
        {
            return false;
        }

        if (exception is MatchStorageException)
        {
            return true;
        }

        if (exception is AggregateException aggregate)
        {
            return aggregate.InnerExceptions.Any(inner => HoldsMatchStorage(inner, depth + 1));
        }

        return HoldsMatchStorage(exception.InnerException, depth + 1);
    }
}
