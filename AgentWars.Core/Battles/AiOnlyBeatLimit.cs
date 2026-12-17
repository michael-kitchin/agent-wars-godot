using System.Globalization;
using AgentWars.Core.Logging;
using AgentWars.Core.Outcomes;

namespace AgentWars.Core.Battles;

/// <summary>Reads, words and counts the beat limit of an AI-only battle.</summary>
/// <remarks>
/// <para>Purpose: Ported from the reference's <c>src/shared/aiOnlyBeatLimit.ts</c>: the listed limits, the request and stored readings, the end sentences and the count of beats left, which a model reads in its prompt. The three functions that choose how the screen shows the end of a battle belong to the client and are not ported.</para>
/// <para>When to use: When a match opens, a match file is read or written, a beat ends and a prompt is made.</para>
/// <para>Expected outcome: The listed limits are the turn limits, 20, 30, 40, 50 and 100, and null means no limit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AiOnlyBeatLimit
{
    /// <summary>The limit of a request that names none.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>DEFAULT_AI_ONLY_BEAT_LIMIT</c>.</para>
    /// <para>When to use: By <see cref="ForRequest"/> and by the default settings.</para>
    /// <para>Expected outcome: 30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int DefaultLimit = 30;

    /// <summary>The stored text of no limit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>AI_ONLY_BEAT_LIMIT_UNLIMITED</c>.</para>
    /// <para>When to use: By <see cref="ToStored"/> and <see cref="FromStored"/>.</para>
    /// <para>Expected outcome: <c>unlimited</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Unlimited = "unlimited";

    /// <summary>The beats left at which the count is shown as urgent.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>AI_ONLY_BEATS_LEFT_URGENT_AT</c>.</para>
    /// <para>When to use: By <see cref="IsUrgent"/>.</para>
    /// <para>Expected outcome: 5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int UrgentAt = 5;

    /// <summary>Reads the limit of a request.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiOnlyBeatLimitForRequest</c>. A request that names no limit and one that names an unlisted number both give 30, and an explicit null gives no limit.</para>
    /// <para>When to use: When a client or a command line names a limit.</para>
    /// <para>Expected outcome: Null for an explicit null, the number when it is listed and 30 otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="isGiven">Whether the request names a limit at all, null included.</param>
    /// <param name="limit">The named limit, or null for no limit.</param>
    public static int? ForRequest(bool isGiven, int? limit)
    {
        GameLog.Trace("Reading an AI-only beat limit request");
        if (!isGiven)
        {
            return DefaultLimit;
        }

        return limit is null ? null : VictorySettings.IsOffered(limit.Value) ? limit : DefaultLimit;
    }

    /// <summary>Reads a stored limit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiOnlyBeatLimitFromStored</c>.</para>
    /// <para>When to use: When a match file is read.</para>
    /// <para>Expected outcome: The listed number in the text, and null, which is no limit, for anything else.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The stored text, or null.</param>
    public static int? FromStored(string? text)
    {
        GameLog.Trace("Reading a stored AI-only beat limit");
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) && VictorySettings.IsOffered(parsed) ? parsed : null;
    }

    /// <summary>Gives the stored text of a limit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiOnlyBeatLimitToStored</c>.</para>
    /// <para>When to use: When a match file is written.</para>
    /// <para>Expected outcome: <c>unlimited</c> or the digits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="limit">The limit, or null for none.</param>
    public static string ToStored(int? limit) => limit is { } number ? number.ToString(CultureInfo.InvariantCulture) : Unlimited;

    /// <summary>Tells whether the completed beats have met the limit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiOnlyBeatLimitReached</c>.</para>
    /// <para>When to use: After each beat of an AI-only battle.</para>
    /// <para>Expected outcome: True only for a numbered limit that the beats have reached.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="completedBeats">The beats already fought.</param>
    /// <param name="limit">The limit, or null for none.</param>
    public static bool Reached(int completedBeats, int? limit) => limit is { } number && completedBeats >= number;

    /// <summary>Counts the beats left before the battle ends on its own.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiOnlyBeatsLeft</c>. The count is 0 on the last beat, which still resolves.</para>
    /// <para>When to use: When a prompt or a screen shows the count.</para>
    /// <para>Expected outcome: The limit minus the beat, never below 0, and null when there is no limit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The current beat, from 1.</param>
    /// <param name="limit">The limit, or null for none.</param>
    public static int? BeatsLeft(int beat, int? limit) => limit is { } number ? Math.Max(0, number - beat) : null;

    /// <summary>Tells whether a count of beats left is urgent.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>aiOnlyBeatsLeftIsUrgent</c>.</para>
    /// <para>When to use: When a screen colors the count.</para>
    /// <para>Expected outcome: True at 5 and below.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The beats left.</param>
    public static bool IsUrgent(int left) => left <= UrgentAt;

    /// <summary>Words the end of a battle at its limit.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>formatAiOnlyBeatLimitSentence</c>.</para>
    /// <para>When to use: When an AI-only battle ends at its limit.</para>
    /// <para>Expected outcome: <c>The battle reached its maximum of 30 beats.</c> for 30.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beats">The limit.</param>
    public static string LimitSentence(int beats) => string.Create(CultureInfo.InvariantCulture, $"The battle reached its maximum of {beats} beats.");

    /// <summary>Words the end of a battle that both commanders left.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>formatAiOnlyExitSentence</c>.</para>
    /// <para>When to use: When both drafts ask to leave.</para>
    /// <para>Expected outcome: <c>Disengaged: both commanders left the battle.</c></para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string ExitSentence() => "Disengaged: both commanders left the battle.";

    /// <summary>Words the end of a battle with no fighting.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>formatAiOnlyQuietSentence</c>.</para>
    /// <para>When to use: When a quiet streak ends the battle.</para>
    /// <para>Expected outcome: <c>Disengaged: 3 beats passed with no fighting.</c> for 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beats">The length of the quiet streak.</param>
    public static string QuietSentence(int beats) => string.Create(CultureInfo.InvariantCulture, $"Disengaged: {beats} beats passed with no fighting.");

    /// <summary>Words the count of beats left beside a beat number.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>formatAiOnlyBeatsLeftLabel</c>.</para>
    /// <para>When to use: When a screen shows the count.</para>
    /// <para>Expected outcome: <c> (5 left)</c> for 5, with its leading space.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The beats left.</param>
    public static string LeftLabel(int left) => string.Create(CultureInfo.InvariantCulture, $" ({left} left)");

    /// <summary>Words the count of beats left for a model's prompt.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>formatAiOnlyBeatsLeftPrompt</c>, which a model reads, so its words are frozen.</para>
    /// <para>When to use: When a prompt of an AI-only battle has a limit.</para>
    /// <para>Expected outcome: The reference's sentence with the count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="left">The beats left.</param>
    public static string LeftPrompt(int left) => string.Create(
        CultureInfo.InvariantCulture,
        $"Beats left before this battle ends on its own: {left}. This count is 0 on the last beat. This beat still resolves, and the battle ends after the beat where the count is 0. Use the beats you have on the fight in front of you.");
}
