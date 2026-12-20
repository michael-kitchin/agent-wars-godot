using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Host.Protocol;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Clocks;

/// <summary>Helpers that the clock tests share.</summary>
/// <remarks>
/// <para>Purpose: Sets the turn timer in a match's opening state and moves a clock by hand until something happens, in steps small enough that no countdown is overshot.</para>
/// <para>When to use: By the tests of the turn, beat and offer clocks.</para>
/// <para>Expected outcome: No test waits for a real duration.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ClockTestKit
{
    /// <summary>The longest real time that a step which fired a timer waits for what the timer caused, before the clock moves on.</summary>
    private static readonly TimeSpan FiredTimerPause = TimeSpan.FromMilliseconds(500);

    /// <summary>Turns the timer on in a state.</summary>
    /// <remarks>
    /// <para>Purpose: A match starts with the option set, as the new-game choice does.</para>
    /// <para>When to use: In the prepare function of a harness.</para>
    /// <para>Expected outcome: The state with the turn timer at the given minutes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    /// <param name="minutes">The option.</param>
    public static MatchState TimerOn(MatchState state, int minutes = 2) =>
        state with { Settings = state.Settings with { Humans = state.Settings.Humans with { TurnTimerMinutes = minutes } } };

    /// <summary>Moves the clock one second at a time until a condition holds.</summary>
    /// <remarks>
    /// <para>Purpose: A countdown registers its timer on another task, so a test cannot know when to move the clock. Small steps never pass the time that a test wants to stop at by more than a second.</para>
    /// <para>When to use: Whenever a test waits for a clock to run out.</para>
    /// <para>Expected outcome: Returns when the condition is true, with the number of seconds that were advanced.</para>
    /// <para>Exceptions: An assertion failure after five minutes of real time.</para>
    /// </remarks>
    /// <param name="clock">The clock to move.</param>
    /// <param name="condition">The condition.</param>
    /// <param name="stepSeconds">How far each step moves the clock. A test that waits through a whole turn clock takes a larger step, so that a slow machine does not run out of real time.</param>
    public static async Task<int> AdvanceUntilAsync(ManualTimeProvider clock, Func<bool> condition, int stepSeconds = 1)
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(5);
        int seconds = 0;
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < limit, "The condition did not come true.");
            await Task.Delay(5, TestContext.Current.CancellationToken);

            // A countdown registers its timer on another task, so the clock moves only once a timer waits, and then by one second.
            if (clock.WaitingTimers > 0 && !condition())
            {
                // A large step may carry the clock past a timer that a firing one starts, such as the five seconds that follow a turn clock.
                // Near a timer the step is one second, and the client gets time to receive what the first timer sent.
                bool near = stepSeconds > 1 && clock.TimersDueWithin(TimeSpan.FromSeconds(stepSeconds)) > 0;
                int step = near ? 1 : stepSeconds;
                bool fires = clock.TimersDueWithin(TimeSpan.FromSeconds(step)) > 0;
                clock.Advance(TimeSpan.FromSeconds(step));
                seconds += step;

                // On a slow machine the clock would otherwise run on while the session still handles the timer, and the count would be too high.
                DateTime settled = DateTime.UtcNow + FiredTimerPause;
                while (fires && !condition() && DateTime.UtcNow < settled)
                {
                    await Task.Delay(5, TestContext.Current.CancellationToken);
                }
            }
        }

        return seconds;
    }

    /// <summary>Waits for a message that a client received.</summary>
    /// <remarks>
    /// <para>Purpose: Reads what the client has so far without consuming it.</para>
    /// <para>When to use: When a test looks for a message that may already be there.</para>
    /// <para>Expected outcome: Returns when a message of the type that fits is in the client's list.</para>
    /// <para>Exceptions: An assertion failure after two minutes.</para>
    /// </remarks>
    /// <typeparam name="TMessage">The message type.</typeparam>
    /// <param name="client">The client.</param>
    /// <param name="condition">Which message counts.</param>
    public static async Task<TMessage> ReceivedAsync<TMessage>(TestClient client, Func<TMessage, bool> condition)
        where TMessage : HostMessage
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(2);
        while (true)
        {
            TMessage? found = client.Received.OfType<TMessage>().FirstOrDefault(condition);
            if (found is not null)
            {
                return found;
            }

            Assert.True(DateTime.UtcNow < limit, "The message did not arrive. Received: " + string.Join(", ", client.Received.Select(message => message is RequestRejected rejected ? "rejected " + rejected.Reason : message.GetType().Name)));
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }
}
