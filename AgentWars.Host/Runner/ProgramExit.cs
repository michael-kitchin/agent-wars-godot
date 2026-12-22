using AgentWars.Core.Logging;

namespace AgentWars.Host.Runner;

/// <summary>Maps the ways the host program ends to one line and an exit code.</summary>
/// <remarks>
/// <para>Purpose: Every way a run can end gets one sentence for the operator and a fixed code, and a fault that was already logged with its stack is not logged again. The top-level statements of the program can only be tested by starting a process, so the mapping lives here.</para>
/// <para>When to use: In the one catch of the program's run.</para>
/// <para>Expected outcome: The code is 2 for a match that cannot be loaded, and 1 for every other end that is not a normal finish.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ProgramExit
{
    /// <summary>Logs the end and gives the exit code.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the rows in the order that decides them, because a refused load is a <see cref="FormatException"/> and a refused join, a refused listener and a failed dedicated run are <see cref="InvalidOperationException"/>s.</para>
    /// <para>When to use: In the catch of the program's run.</para>
    /// <para>Expected outcome: A refused load logs its sentence and the usage and gives 2. A refused join or listener logs its sentence and gives 1. A cancel logs one line with no stack and gives 1. A fault that was logged already is noted in one line. Anything else is logged whole.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exception">The exception that ended the run.</param>
    public static int Report(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        switch (exception)
        {
            case LoadRefusedException:
                GameLog.Info("The match cannot be loaded: {0}", exception.Message);
                GameLog.Info("{0}", RunnerOptions.UsageText);
                return 2;
            case JoinRefusedException or ListenRefusedException:
                GameLog.Error("{0}", exception.Message);
                return 1;
            case OperationCanceledException:
                GameLog.Info("The match was cancelled");
                return 1;
            case Exception when LoggedFaults.IsMarked(exception):
                GameLog.Info("The program stops because of the fault logged above");
                return 1;
            default:
                GameLog.Error(exception, "The match failed");
                return 1;
        }
    }
}
