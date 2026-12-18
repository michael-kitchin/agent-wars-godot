namespace AgentWars.Presentation.Battles.Entry;

/// <summary>What the opening of a battle does next.</summary>
/// <remarks>
/// <para>Purpose: The answer of <see cref="BattleOpening.Decide"/>.</para>
/// <para>When to use: Each frame while a battle has arrived and not yet opened.</para>
/// <para>Expected outcome: One of three values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum BattleOpeningStep
{
    /// <summary>Do nothing yet. Ask again next frame.</summary>
    Wait,

    /// <summary>Start loading the battle's scene now.</summary>
    Begin,

    /// <summary>Forget the battle: it must not open.</summary>
    Drop,
}

/// <summary>The facts that decide whether a battle that has arrived may open.</summary>
/// <remarks>
/// <para>Purpose: Keeps the rule pure, so each point can be tested.</para>
/// <para>When to use: Build one for the oldest battle that has not opened.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="StrategicTurn">The turn that the battle began in.</param>
/// <param name="NewestReleasedTurn">The turn of the newest world view that was released to the screen, or null when none was yet (a first view after a load).</param>
/// <param name="WorldBusy">Whether the world map still plays something or the camera moves.</param>
/// <param name="MatchOver">Whether the match ended or the connection closed.</param>
/// <param name="EndNoticeFirst">Whether the battle's end notice arrived before its scene opened.</param>
public sealed record BattleOpeningInput(int StrategicTurn, int? NewestReleasedTurn, bool WorldBusy, bool MatchOver, bool EndNoticeFirst);

/// <summary>Says when a battle opens, and which world views may pass while it waits.</summary>
/// <remarks>
/// <para>Purpose: The host sends a battle's first view before the playback of the turn that led to it, but the player should watch that turn first. The battle waits for its turn, the turn's views pass, and the battle opens when they have played. The reference opens it at once; this is a stated difference.</para>
/// <para>When to use: By the battle host, for each arriving battle and each arriving world view.</para>
/// <para>Expected outcome: An ordinary turn, with no battle waiting, is never touched.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
/// </remarks>
public static class BattleOpening
{
    /// <summary>Whether the battle already has its turn on screen.</summary>
    /// <remarks>
    /// <para>Purpose: A battle from a marker, and a first view after a load, have their turn. So does a battle whose turn was released.</para>
    /// <para>When to use: By <see cref="Decide"/> and <see cref="Waiting"/>.</para>
    /// <para>Expected outcome: True when the newest released view is not older than the battle's turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static bool HasItsTurn(BattleOpeningInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return input.NewestReleasedTurn is not { } newest || newest >= input.StrategicTurn;
    }

    /// <summary>Whether the battle is waiting for its turn to be released.</summary>
    /// <remarks>
    /// <para>Purpose: While it is, and only then, a world view that is not later than the battle's turn goes to the screen.</para>
    /// <para>When to use: When a world view arrives.</para>
    /// <para>Expected outcome: False once the battle's turn was released, and for a battle that is dropped.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static bool Waiting(BattleOpeningInput input) => !HasItsTurn(input) && !input.MatchOver && !input.EndNoticeFirst;

    /// <summary>Whether a world view that arrives now goes to the screen.</summary>
    /// <remarks>
    /// <para>Purpose: While a battle waits for its turn, views up to that turn pass, and the caller releases the views that are held before each of them, in their order, so a view never overtakes another. Any other view is held, as today. Held views never stop a battle from opening, because they are released when it closes.</para>
    /// <para>When to use: When a world view arrives and a battle is active or waiting.</para>
    /// <para>Expected outcome: True when the view, after the held ones, is released.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts about the battle.</param>
    /// <param name="viewTurn">The turn of the arriving view.</param>
    public static bool Passes(BattleOpeningInput input, int viewTurn) => Waiting(input) && viewTurn <= input.StrategicTurn;

    /// <summary>Decides what the opening does now.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that has not opened is dropped when the match ends, the connection closes or its end notice arrives first; its turn still plays. Otherwise it waits for its turn, then for the world to be idle, then begins.</para>
    /// <para>When to use: Each frame while a battle has arrived and has not opened.</para>
    /// <para>Expected outcome: One step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static BattleOpeningStep Decide(BattleOpeningInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.MatchOver || input.EndNoticeFirst)
        {
            return BattleOpeningStep.Drop;
        }

        if (!HasItsTurn(input) || input.WorldBusy)
        {
            return BattleOpeningStep.Wait;
        }

        return BattleOpeningStep.Begin;
    }
}
