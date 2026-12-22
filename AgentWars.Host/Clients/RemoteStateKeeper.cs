using System.Collections.Concurrent;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>Holds the state of a <see cref="RemoteConnection"/> and the changes that a screen has not read.</summary>
/// <remarks>
/// <para>Purpose: Keeps the newest state and a short list of changes apart from the supervisor that makes them, and keeps the final state final.</para>
/// <para>When to use: One for each <see cref="RemoteConnection"/>.</para>
/// <para>Expected outcome: Safe from any thread. At most 64 changes wait; the oldest are dropped first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class RemoteStateKeeper
{
    /// <summary>The most changes of state that wait for a screen.</summary>
    private const int MaxChanges = 64;

    /// <summary>Guards the state, which the supervisor, the sign-in and the screen share.</summary>
    private readonly object _gate = new();

    /// <summary>The changes of state that a screen has not read.</summary>
    private readonly ConcurrentQueue<RemoteState> _changes = new();

    /// <summary>The state now.</summary>
    private RemoteState _state = new(RemoteStage.Connecting, 0, RemoteEnd.None, null, string.Empty);

    /// <summary>The state now.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a screen draw its banner.</para>
    /// <para>When to use: From any thread.</para>
    /// <para>Expected outcome: The newest state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RemoteState Current
    {
        get
        {
            lock (_gate)
            {
                return _state;
            }
        }
    }

    /// <summary>Sets the state and queues the change for the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the newest state and a short list of changes. An ended state is not replaced by another ended state, so the first reason stands.</para>
    /// <para>When to use: At every step.</para>
    /// <para>Expected outcome: Never more than 64 changes wait.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The new state.</param>
    public void Set(RemoteState state)
    {
        lock (_gate)
        {
            if (_state.Stage == RemoteStage.Ended && state.Stage == RemoteStage.Ended)
            {
                return;
            }

            _state = state;
            _changes.Enqueue(state);
            while (_changes.Count > MaxChanges)
            {
                _changes.TryDequeue(out _);
            }
        }
    }

    /// <summary>Takes the next change, if there is one.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a screen react to each step.</para>
    /// <para>When to use: Once each frame, until it returns false.</para>
    /// <para>Expected outcome: True with the oldest change that was not read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">Receives the state.</param>
    public bool TryRead(out RemoteState? state)
    {
        bool found = _changes.TryDequeue(out RemoteState? change);
        state = change;
        return found;
    }

    /// <summary>Ends the connection.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the final state.</para>
    /// <para>When to use: Once, when nothing more will be tried.</para>
    /// <para>Expected outcome: The state is ended with the reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="end">Why.</param>
    /// <param name="message">The sentence.</param>
    /// <param name="goodbye">The host's reason, or null.</param>
    /// <param name="refusal">The refusal's reason, or null.</param>
    public RemoteState End(RemoteEnd end, string message, GoodbyeReason? goodbye = null, RefusalReason? refusal = null)
    {
        var state = new RemoteState(RemoteStage.Ended, 0, end, goodbye, message) { Refusal = refusal };
        Set(state);
        return state;
    }

    /// <summary>Ends the connection for the reason a sign-in gave.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a failed sign-in into the final state.</para>
    /// <para>When to use: When a sign-in did not succeed and will not be tried again.</para>
    /// <para>Expected outcome: The state names the reason, and the message is the sentence of the sign-in.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The result of the sign-in.</param>
    public RemoteState EndFor(SignInResult result)
    {
        RemoteEnd end = result.Outcome switch
        {
            SignInOutcome.WrongHost => RemoteEnd.WrongHost,
            SignInOutcome.OtherRun => RemoteEnd.OtherRun,
            SignInOutcome.NotAHost => RemoteEnd.NotAHost,
            SignInOutcome.NoAnswer => RemoteEnd.NoAnswer,
            SignInOutcome.PasswordNotUsed => RemoteEnd.PasswordNotUsed,
            _ => RemoteEnd.Refused,
        };
        return End(end, result.Message, null, result.Refusal?.Reason);
    }
}
