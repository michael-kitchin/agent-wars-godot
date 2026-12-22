using System.Runtime.InteropServices;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Runner;

/// <summary>Turns the stop signals of the system into the cancellation of a dedicated host.</summary>
/// <remarks>
/// <para>Purpose: Ctrl+C (SIGINT), the stop signal (SIGTERM) and a closed console window (SIGHUP) all ask the host to say goodbye and finish its match file. Windows ends the program when the handler of a closed window returns, so that handler, and the one of the stop signal, wait until the stop has finished, for at most the stop limit.</para>
/// <para>When to use: By <c>Program.cs</c> in the dedicated mode, in place of <see cref="Console.CancelKeyPress"/>.</para>
/// <para>Expected outcome: The first signal cancels the token. The program then ends with exit code 1 after the goodbyes and the file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class DedicatedStop : IDisposable
{
    /// <summary>The longest that a handler waits for the stop to finish.</summary>
    /// <remarks>
    /// <para>Purpose: Windows gives a closed window about 5 seconds, and the stop itself takes at most 4.</para>
    /// <para>When to use: By the handlers of the stop signal and of a closed window.</para>
    /// <para>Expected outcome: 4.5 seconds, so a stop that took its whole time is still waited for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly TimeSpan HandlerWait = TimeSpan.FromSeconds(4.5);

    /// <summary>The registrations of the three signals.</summary>
    private readonly List<PosixSignalRegistration> _registrations = [];

    /// <summary>Registers the three signals.</summary>
    /// <remarks>
    /// <para>Purpose: See the class.</para>
    /// <para>When to use: Before the host starts.</para>
    /// <para>Expected outcome: A signal cancels <paramref name="cancellation"/> and, for the stop and the closed window, waits for <paramref name="finished"/>.</para>
    /// <para>Exceptions: None. A signal that the system cannot register is skipped with a log line.</para>
    /// </remarks>
    /// <param name="cancellation">Cancelled by the first signal.</param>
    /// <param name="finished">Completes when the program's work is done.</param>
    public DedicatedStop(CancellationTokenSource cancellation, Task finished)
    {
        ArgumentNullException.ThrowIfNull(cancellation);
        ArgumentNullException.ThrowIfNull(finished);
        foreach (PosixSignal signal in new[] { PosixSignal.SIGINT, PosixSignal.SIGTERM, PosixSignal.SIGHUP })
        {
            try
            {
                _registrations.Add(PosixSignalRegistration.Create(signal, context =>
                {
                    // The program ends by itself after its goodbyes, so the system's own ending of it is cancelled.
                    context.Cancel = true;
                    GameLog.Info("Stop requested ({0})", context.Signal);
                    cancellation.Cancel();
                    if (context.Signal != PosixSignal.SIGINT)
                    {
                        _ = finished.Wait(HandlerWait);
                    }
                }));
            }
            catch (Exception exception) when (exception is PlatformNotSupportedException or InvalidOperationException)
            {
                GameLog.Info("The signal {0} cannot be handled on this system", signal);
            }
        }
    }

    /// <summary>Removes the registrations.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the system's own handling come back.</para>
    /// <para>When to use: When the program ends.</para>
    /// <para>Expected outcome: No handler remains.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        foreach (PosixSignalRegistration registration in _registrations)
        {
            registration.Dispose();
        }
    }
}
