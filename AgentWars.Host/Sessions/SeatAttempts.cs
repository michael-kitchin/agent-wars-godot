using AgentWars.Core.Seats;

namespace AgentWars.Host.Sessions;

/// <summary>Numbers each model-led seat's consultation and gives it a token of its own.</summary>
/// <remarks>
/// <para>Purpose: Every consultation of a turn runs under the session's token, so one seat could not be stopped without stopping all. Each seat gets an attempt number and a token linked to the session's, and cancelling the seat's attempt leaves the others alone. An answer that comes late carries the old number and is dropped.</para>
/// <para>When to use: By <see cref="AiConsultations"/>, on the session loop.</para>
/// <para>Expected outcome: At most one attempt of a seat is current and running. Cancelling it ends its token at once and makes its number stale.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class SeatAttempts
{
    private sealed class Attempt
    {
        public int Number { get; set; }

        public bool Running { get; set; }

        public CancellationTokenSource? Source { get; set; }
    }

    private readonly Dictionary<SeatId, Attempt> _seats = [];

    /// <summary>Starts a new attempt of a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Each turn's consultation of a seat is a new attempt, and starting one cancels the one before it.</para>
    /// <para>When to use: When a turn's consultations start, once for each led seat.</para>
    /// <para>Expected outcome: A higher number, a token that ends with the session's or when the attempt is cancelled, and the seat marked as running.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="session">The session's token.</param>
    public (int Number, CancellationToken Token) Begin(SeatId seat, CancellationToken session)
    {
        if (!_seats.TryGetValue(seat, out Attempt? attempt))
        {
            attempt = new Attempt();
            _seats[seat] = attempt;
        }

        Retire(attempt);
        attempt.Source = CancellationTokenSource.CreateLinkedTokenSource(session);
        attempt.Running = true;
        return (attempt.Number, attempt.Source.Token);
    }

    /// <summary>Gives a seat's current attempt number.</summary>
    /// <remarks>
    /// <para>Purpose: A settlement is accepted only when it carries this number.</para>
    /// <para>When to use: When an answer arrives, and when a stand-in plan is made.</para>
    /// <para>Expected outcome: The number, or 0 for a seat that never had an attempt.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public int Current(SeatId seat) => _seats.TryGetValue(seat, out Attempt? attempt) ? attempt.Number : 0;

    /// <summary>Tells whether a seat's attempt is running.</summary>
    /// <remarks>
    /// <para>Purpose: A cancel after the plan was committed does nothing.</para>
    /// <para>When to use: By <see cref="AiConsultations"/>.</para>
    /// <para>Expected outcome: True from <see cref="Begin"/> until the attempt settles or is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool IsRunning(SeatId seat) => _seats.TryGetValue(seat, out Attempt? attempt) && attempt.Running;

    /// <summary>Takes an answer, or turns it away.</summary>
    /// <remarks>
    /// <para>Purpose: Lets only the seat's current, running attempt settle.</para>
    /// <para>When to use: When a model's answer reaches the session loop.</para>
    /// <para>Expected outcome: True once for the current attempt, after which the seat is no longer running. False for a stale number or a seat already settled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="number">The attempt number of the answer.</param>
    public bool Settle(SeatId seat, int number)
    {
        if (!_seats.TryGetValue(seat, out Attempt? attempt) || attempt.Number != number || !attempt.Running)
        {
            return false;
        }

        attempt.Running = false;
        return true;
    }

    /// <summary>Cancels a seat's running attempt.</summary>
    /// <remarks>
    /// <para>Purpose: The Stop of one commander. Its token ends at once, and its number becomes stale, so a late answer is dropped.</para>
    /// <para>When to use: On the session loop, when one commander is stopped.</para>
    /// <para>Expected outcome: True when an attempt was running. The new current number is then the one for the stand-in plan. Other seats are untouched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public bool Cancel(SeatId seat)
    {
        if (!_seats.TryGetValue(seat, out Attempt? attempt) || !attempt.Running)
        {
            return false;
        }

        Retire(attempt);
        return true;
    }

    /// <summary>Releases every token.</summary>
    /// <remarks>
    /// <para>Purpose: The session has ended.</para>
    /// <para>When to use: After the last consultation finished.</para>
    /// <para>Expected outcome: Every source is cancelled and disposed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ReleaseAll()
    {
        foreach (Attempt attempt in _seats.Values)
        {
            attempt.Source?.Cancel();
            attempt.Source?.Dispose();
            attempt.Source = null;
        }
    }

    private static void Retire(Attempt attempt)
    {
        attempt.Source?.Cancel();
        attempt.Source?.Dispose();
        attempt.Source = null;
        attempt.Running = false;
        attempt.Number++;
    }
}
