using AgentWars.Host.Commanders;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Recording;

/// <summary>Connects a session's recorder to the log of its model runs and, in full-detail mode, to its random draws.</summary>
/// <remarks>
/// <para>Purpose: Keeps the session's constructor short while the recorder gets everything it empties into each step.</para>
/// <para>When to use: Once, when a session is made.</para>
/// <para>Expected outcome: Every model commander of the roster reports to the log, and the recorder reads it at each write.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SessionRecording
{
    /// <summary>Connects the parts.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the consultation log, gives it to the roster and the recorder, and gives the recorder the recording random sources.</para>
    /// <para>When to use: Once, when a session is made.</para>
    /// <para>Expected outcome: The log keeps exchanges only when <paramref name="detail"/> is not null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="keeper">The session's keeper.</param>
    /// <param name="roster">The session's roster.</param>
    /// <param name="detail">The full-detail choice, or null.</param>
    public static void Attach(SessionKeeper keeper, CommanderRoster roster, FullDetail? detail)
    {
        var records = new ConsultRecords(detail is not null);
        roster.Log = records;
        keeper.Recorder.Consults = records;
        keeper.Recorder.Draws = detail?.Sources;
    }
}
