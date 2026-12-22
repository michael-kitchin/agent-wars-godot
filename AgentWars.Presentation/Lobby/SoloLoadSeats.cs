using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage;
using AgentWars.Presentation.Diagnostics;

namespace AgentWars.Presentation.Lobby;

/// <summary>Checks the seat lists of a solo load against the file's header.</summary>
/// <remarks>
/// <para>Purpose: The client plays one human seat, so a load that would leave two or more active human seats is refused before the map is loaded, with a sentence that names the seats.</para>
/// <para>When to use: After a file is inspected and before its map is loaded, with the lists of <c>ai-seats=</c> and <c>human-seats=</c> or the seat dialog's answers.</para>
/// <para>Expected outcome: The seats that would still have players, and the refusal sentence when there is more than one.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null header.</para>
/// </remarks>
public static class SoloLoadSeats
{
    /// <summary>Lists the active human seats that the lists leave.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the header's seats as <see cref="LoadHandoverModel.Rows"/> does: only active seats count.</para>
    /// <para>When to use: By <see cref="Refusal"/>, and by tests.</para>
    /// <para>Expected outcome: Seat numbers in ascending order: an active human seat that is not handed to the AI, and every seat given back to a person. A finished match gives none, because it only shows its result.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null header.</para>
    /// </remarks>
    /// <param name="header">The match file's header.</param>
    /// <param name="toAi">The seats handed to the AI.</param>
    /// <param name="toHuman">The seats given back to a person.</param>
    public static ImmutableArray<int> StillHuman(MatchFileHeader header, ImmutableArray<int> toAi, ImmutableArray<int> toHuman)
    {
        ArgumentNullException.ThrowIfNull(header);
        if (header.IsFinished)
        {
            return [];
        }

        IEnumerable<int> held = header.Seats
            .Where(seat => seat.IsActive && seat.Kind == SeatKind.Human && !toAi.Contains(seat.Id.Number))
            .Select(seat => seat.Id.Number);
        return [.. held.Concat(toHuman).Distinct().Order()];
    }

    /// <summary>Gives the sentence that refuses the lists, or null.</summary>
    /// <remarks>
    /// <para>Purpose: One check for every path that starts a solo load.</para>
    /// <para>When to use: Before the map of a saved match is loaded.</para>
    /// <para>Expected outcome: Null when at most one human seat is left. Otherwise the sentence of <see cref="FailureTexts.SeatsStillHuman"/>, which suggests the <c>ai-seats=</c> list that fits, or of <see cref="FailureTexts.TooManySeatsGivenBack"/> when two or more seats are given back.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null header.</para>
    /// </remarks>
    /// <param name="header">The match file's header.</param>
    /// <param name="toAi">The seats handed to the AI.</param>
    /// <param name="toHuman">The seats given back to a person.</param>
    public static string? Refusal(MatchFileHeader header, ImmutableArray<int> toAi, ImmutableArray<int> toHuman)
    {
        ImmutableArray<int> still = StillHuman(header, toAi, toHuman);
        if (still.Length <= 1)
        {
            return null;
        }

        if (toHuman.Distinct().Count() > 1)
        {
            return FailureTexts.TooManySeatsGivenBack(still);
        }

        int keep = toHuman.Length == 1 ? toHuman[0] : still[0];
        ImmutableArray<int> suggestion = [.. toAi.Concat(still.Where(seat => seat != keep)).Distinct().Order()];
        return FailureTexts.SeatsStillHuman(still, suggestion);
    }
}
