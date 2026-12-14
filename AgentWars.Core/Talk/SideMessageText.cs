using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Talk;

/// <summary>The text of message threads and stances.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>formatSideMessageThreads</c> and <c>formatStanceScores</c> of the reference's talk prompt.</para>
/// <para>When to use: By the Messages section of the orders prompt and by the talk prompt.</para>
/// <para>Expected outcome: Blocks of text with the reference's words.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SideMessageText
{
    /// <summary>The word that stands for a score that was not reported.</summary>
    private const string ScoreNotReported = "not reported";

    /// <summary>Writes the threads, each under a heading of its own.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatSideMessageThreads</c>. The quotes inside a message turn into single quotes, and lines that are new carry a mark.</para>
    /// <para>When to use: By the Messages section and the talk prompt.</para>
    /// <para>Expected outcome: One block for each thread, joined with a blank line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="threads">The threads.</param>
    /// <param name="sides">The sides, which give the names.</param>
    /// <param name="headingLevel">The number of marks of a thread's heading.</param>
    public static string FormatThreads(IReadOnlyList<TalkThread> threads, IReadOnlyList<TalkSide> sides, int headingLevel)
    {
        ArgumentNullException.ThrowIfNull(threads);
        ArgumentNullException.ThrowIfNull(sides);
        GameLog.Trace("Formatting {0} message threads", threads.Count);
        string marks = new('#', Math.Max(1, headingLevel));
        return string.Join("\n\n", threads.Select(thread =>
        {
            TalkSide? side = sides.FirstOrDefault(row => string.Equals(row.Code, thread.SideCode, StringComparison.Ordinal));
            string departed = side?.OutTurn is not null ? " (out of the match)" : string.Empty;
            string heading = $"{marks} With {side?.Label ?? thread.SideCode} ({thread.SideCode}){departed}";
            if (thread.Lines.IsDefaultOrEmpty)
            {
                return $"{heading}\n- No messages yet.";
            }

            IEnumerable<string> bullets = thread.Lines.Select(line => $"- Turn {line.TurnNumber}, {(line.FromOwnSide ? "you said" : "they said")}: \"{line.Text.Replace('"', '\'')}\"{(line.IsNew ? " (new)" : string.Empty)}");
            return $"{heading}\n{string.Join('\n', bullets)}";
        }));
    }

    /// <summary>Writes the trust and threat scores of a stance.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatStanceScores</c>.</para>
    /// <para>When to use: By the stance lines.</para>
    /// <para>Expected outcome: "trust N, threat M", with "not reported" for a missing score.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="trust">The trust score.</param>
    /// <param name="threat">The threat score.</param>
    public static string StanceScores(int? trust, int? threat) =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"trust {(trust is { } t ? t.ToString(System.Globalization.CultureInfo.InvariantCulture) : ScoreNotReported)}, threat {(threat is { } h ? h.ToString(System.Globalization.CultureInfo.InvariantCulture) : ScoreNotReported)}");

    /// <summary>Writes the line about the reader's stance toward a side.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the stance line of <c>ordersMessagesBlock.ts</c>.</para>
    /// <para>When to use: By the Messages section.</para>
    /// <para>Expected outcome: The bullet, with a space after the reason's full stop even when the reason is empty, as the reference writes it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="side">The side, which must have a stance.</param>
    public static string StanceLine(TalkSide side)
    {
        ArgumentNullException.ThrowIfNull(side);
        return $"- {side.Label} ({side.Code}): {(side.Stance is { } stance ? StanceNames.Of(stance) : string.Empty)}, {StanceScores(side.Trust, side.Threat)}. {side.StanceReason ?? string.Empty}";
    }
}
