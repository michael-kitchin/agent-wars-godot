using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>What one key has taught the host about its account.</summary>
/// <remarks>
/// <para>Purpose: Remembers the reply size a key can afford and whether it is out of credits, for that key only. The reference kept both for the whole program.</para>
/// <para>When to use: The client makes one for each <see cref="ApiKey"/> and shares it between that key's calls.</para>
/// <para>Expected outcome: Safe to use from several threads.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="time">The clock for the out-of-credits window.</param>
public sealed class KeyLimits(TimeProvider time)
{
    /// <summary>The reply size used when the caller has no preference. Same as the reference's default completion budget.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps <c>max_tokens</c> inside typical prepaid headroom.</para>
    /// <para>When to use: By <see cref="EffectiveMaxTokens"/>.</para>
    /// <para>Expected outcome: 2048.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int DefaultMaxTokens = 2048;

    /// <summary>The lowest reply size that a credit limit lowers a larger request to. Same as the reference's minimum.</summary>
    /// <remarks>
    /// <para>Purpose: Avoids replies too small for a tool call.</para>
    /// <para>When to use: By <see cref="EffectiveMaxTokens"/> and the resend after a 402.</para>
    /// <para>Expected outcome: 512.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MinMaxTokens = 512;

    /// <summary>How long an out-of-credits note lasts. Same as the reference's fast-fail window.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a player add credits and try again within a minute.</para>
    /// <para>When to use: By <see cref="IsOutOfCredits"/>.</para>
    /// <para>Expected outcome: 60 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan OutOfCreditsWindow = TimeSpan.FromSeconds(60);

    /// <summary>Guards both remembered values.</summary>
    /// <remarks>
    /// <para>Purpose: Calls with the same key can run at the same time.</para>
    /// <para>When to use: Around every read and write of the two values.</para>
    /// <para>Expected outcome: Held only for a moment and never across an await.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Lock _gate = new();

    /// <summary>The smallest affordable size noted so far, or null.</summary>
    /// <remarks>
    /// <para>Purpose: A 402 names the size, and the smallest one is the safest to ask for.</para>
    /// <para>When to use: By <see cref="EffectiveMaxTokens"/>.</para>
    /// <para>Expected outcome: Only shrinks until <see cref="Clear"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int? _affordable;

    /// <summary>When the account was last found empty, or null.</summary>
    /// <remarks>
    /// <para>Purpose: The start of the window in which calls are not sent.</para>
    /// <para>When to use: By <see cref="IsOutOfCredits"/>.</para>
    /// <para>Expected outcome: An instant of the given clock.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private DateTimeOffset? _outOfCreditsAt;

    /// <summary>Remembers the reply size that a 402 reply named.</summary>
    /// <remarks>
    /// <para>Purpose: Later calls with this key start at a size the account can afford.</para>
    /// <para>When to use: After a 402 that says "can only afford N".</para>
    /// <para>Expected outcome: The smallest size noted wins. Zero and negative sizes are ignored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tokens">The affordable size.</param>
    public void NoteAffordableTokens(int tokens)
    {
        GameLog.Debug("Noting affordable tokens {0}", tokens);
        if (tokens <= 0)
        {
            return;
        }

        lock (_gate)
        {
            _affordable = _affordable is { } known ? Math.Min(known, tokens) : tokens;
        }
    }

    /// <summary>Gives the reply size to ask for now.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the remembered size to the caller's preference, as the reference does.</para>
    /// <para>When to use: Before every send.</para>
    /// <para>Expected outcome: The preference (or 2048 when it is missing or not positive), lowered to the remembered size but never below 512 unless the preference is itself smaller.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="preferred">The size the caller would like, or null.</param>
    public int EffectiveMaxTokens(int? preferred)
    {
        GameLog.Trace("Resolving max tokens for preference {0}", preferred);
        int configured = preferred is > 0 ? preferred.Value : DefaultMaxTokens;
        int? known;
        lock (_gate)
        {
            known = _affordable;
        }

        return known is null
            ? configured
            : Math.Min(configured, Math.Max(MinMaxTokens, Math.Min(configured, known.Value)));
    }

    /// <summary>Starts the out-of-credits window.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client fail fast while the account is known to be empty.</para>
    /// <para>When to use: After a 402 that says credits are insufficient.</para>
    /// <para>Expected outcome: <see cref="IsOutOfCredits"/> is true for 60 seconds.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void NoteOutOfCredits()
    {
        GameLog.Debug("Noting that this key is out of credits");
        lock (_gate)
        {
            _outOfCreditsAt = time.GetUtcNow();
        }
    }

    /// <summary>Whether the account was found empty less than a minute ago.</summary>
    /// <remarks>
    /// <para>Purpose: The fast-fail check before a request.</para>
    /// <para>When to use: At the start of every chat call.</para>
    /// <para>Expected outcome: True from the note until the window ends or <see cref="Clear"/> runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOutOfCredits
    {
        get
        {
            lock (_gate)
            {
                return _outOfCreditsAt is { } at && time.GetUtcNow() - at < OutOfCreditsWindow;
            }
        }
    }

    /// <summary>Forgets both remembered values.</summary>
    /// <remarks>
    /// <para>Purpose: A player who enters the key again must reach OpenRouter at once.</para>
    /// <para>When to use: When a key is entered again.</para>
    /// <para>Expected outcome: Sizes are unlimited and the account is not empty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        GameLog.Debug("Clearing the remembered limits of a key");
        lock (_gate)
        {
            _affordable = null;
            _outOfCreditsAt = null;
        }
    }
}
