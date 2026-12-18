namespace AgentWars.Presentation.Battles.Entry;

/// <summary>What the automatic Ready should do now.</summary>
/// <remarks>
/// <para>Purpose: The answer of <see cref="AutomaticReady.Decide"/>.</para>
/// <para>When to use: Each frame while a press is armed.</para>
/// <para>Expected outcome: One of four values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum AutomaticReadyStep
{
    /// <summary>Do nothing yet. Ask again next frame.</summary>
    Wait,

    /// <summary>Press Ready now, once.</summary>
    Press,

    /// <summary>Show the toast that AI planning is still running, then wait.</summary>
    TellAndWait,

    /// <summary>Give up. The press is no longer wanted.</summary>
    Drop,
}

/// <summary>The facts that decide the automatic Ready.</summary>
/// <remarks>
/// <para>Purpose: Keeps the rule pure, so each row can be tested. The Godot side only gathers the facts.</para>
/// <para>When to use: Build one each frame while a press is armed.</para>
/// <para>Expected outcome: Plain values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record AutomaticReadyInput
{
    /// <summary>Whether the match ended.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing is left to press.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True after the last turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool MatchEnded { get; init; }

    /// <summary>Whether the connection to the host closed.</summary>
    /// <remarks>
    /// <para>Purpose: A request could not be sent.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True after a close.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ConnectionClosed { get; init; }

    /// <summary>Whether the seat is knocked out, is no longer this client's, or the client observes.</summary>
    /// <remarks>
    /// <para>Purpose: Only a player's seat presses.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True when this client no longer plays a living seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool SeatLost { get; init; }

    /// <summary>Whether a battle is active or waits to open, a view is held, or the world map plays something.</summary>
    /// <remarks>
    /// <para>Purpose: Another human's battle of the same turn may follow, and the host refuses Ready until it has ended.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True while the screen is busy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Busy { get; init; }

    /// <summary>The turn that the first view after the battle showed, or null while it is not shown yet.</summary>
    /// <remarks>
    /// <para>Purpose: The press belongs to that turn.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A turn number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? ShownTurn { get; init; }

    /// <summary>The turn of the newest view.</summary>
    /// <remarks>
    /// <para>Purpose: A different number means the turn has moved on.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: A turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int CurrentTurn { get; init; }

    /// <summary>Whether the seat is already Ready.</summary>
    /// <remarks>
    /// <para>Purpose: Nothing is left to press.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True when Ready was sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AlreadyReady { get; init; }

    /// <summary>Whether a battles list is open.</summary>
    /// <remarks>
    /// <para>Purpose: The player answers the list first.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True while the list shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OfferOpen { get; init; }

    /// <summary>Whether the player took over after the battle closed.</summary>
    /// <remarks>
    /// <para>Purpose: Gave or cancelled an order, changed a build queue or cargo, staged or cancelled a message, or pressed Ready or Un-ready.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True after such an act. A new view's change of drafts does not count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool TakenOver { get; init; }

    /// <summary>Whether the Ready button is enabled and would send this seat's Ready.</summary>
    /// <remarks>
    /// <para>Purpose: An enabled button means nobody has to be waited for.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True when a press would go through.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ButtonPressable { get; init; }

    /// <summary>Whether the commanders wait for Start.</summary>
    /// <remarks>
    /// <para>Purpose: That wait could last for ever, so the press is dropped when the button is disabled for it.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True while commanders wait for Start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CommandersWait { get; init; }

    /// <summary>Whether the toast about AI planning was shown already.</summary>
    /// <remarks>
    /// <para>Purpose: The toast shows once.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True after the first <see cref="AutomaticReadyStep.TellAndWait"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Told { get; init; }
}

/// <summary>The rule for the Ready that the game presses after a battle.</summary>
/// <remarks>
/// <para>Purpose: The reference presses Ready when the player leaves a battle. The host lets AI sides plan only after the battle, so the press is armed when the battle closes and made when the button unlocks. The first row that fits counts.</para>
/// <para>When to use: Each frame while a press is armed.</para>
/// <para>Expected outcome: One <see cref="AutomaticReadyStep"/>.</para>
/// <para>Exceptions: <see cref="ArgumentNullException"/> for a null input.</para>
/// </remarks>
public static class AutomaticReady
{
    /// <summary>Decides what to do now.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the rows in order: lost seat or match, busy screen, moved-on turn, ready or offer, taken over, pressable, waiting commanders, and otherwise tell and wait.</para>
    /// <para>When to use: Each frame while armed.</para>
    /// <para>Expected outcome: The step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static AutomaticReadyStep Decide(AutomaticReadyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.MatchEnded || input.ConnectionClosed || input.SeatLost)
        {
            return AutomaticReadyStep.Drop;
        }

        if (input.Busy || input.ShownTurn is null)
        {
            return AutomaticReadyStep.Wait;
        }

        if (input.ShownTurn != input.CurrentTurn)
        {
            return AutomaticReadyStep.Drop;
        }

        if (input.AlreadyReady || input.OfferOpen || input.TakenOver)
        {
            return AutomaticReadyStep.Drop;
        }

        if (input.ButtonPressable)
        {
            return AutomaticReadyStep.Press;
        }

        if (input.CommandersWait)
        {
            return AutomaticReadyStep.Drop;
        }

        return input.Told ? AutomaticReadyStep.Wait : AutomaticReadyStep.TellAndWait;
    }
}

/// <summary>Holds whether a press is armed, and makes it at most once.</summary>
/// <remarks>
/// <para>Purpose: <see cref="AutomaticReady"/> is pure, so something has to remember that the press was made or dropped and that the toast was shown.</para>
/// <para>When to use: One instance for a played match. Arm it when a battle that the player fought has closed.</para>
/// <para>Expected outcome: <see cref="Step"/> gives each step once at most for a press, and nothing after a press or a drop.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class AutomaticReadyArm
{
    private bool _told;

    /// <summary>Whether a press is armed.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the caller whether to gather the facts at all.</para>
    /// <para>When to use: Each frame.</para>
    /// <para>Expected outcome: True between <see cref="Arm"/> and a press or a drop.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsArmed { get; private set; }

    /// <summary>Arms a press.</summary>
    /// <remarks>
    /// <para>Purpose: A battle that the player fought has closed.</para>
    /// <para>When to use: After Exit Battle in the dialog, or after a header Exit that the host accepted.</para>
    /// <para>Expected outcome: Armed, with the toast not yet shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Arm()
    {
        IsArmed = true;
        _told = false;
    }

    /// <summary>Drops an armed press.</summary>
    /// <remarks>
    /// <para>Purpose: A match end, a closed connection and Leave match during a battle drop the press.</para>
    /// <para>When to use: At those events.</para>
    /// <para>Expected outcome: Not armed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Disarm() => IsArmed = false;

    /// <summary>Decides the step for this frame and keeps the result.</summary>
    /// <remarks>
    /// <para>Purpose: A press or a drop disarms, and the toast is told once.</para>
    /// <para>When to use: Each frame while <see cref="IsArmed"/>.</para>
    /// <para>Expected outcome: <see cref="AutomaticReadyStep.Wait"/> when not armed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts, without the toast flag.</param>
    public AutomaticReadyStep Step(AutomaticReadyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!IsArmed)
        {
            return AutomaticReadyStep.Wait;
        }

        AutomaticReadyStep step = AutomaticReady.Decide(input with { Told = _told });
        switch (step)
        {
            case AutomaticReadyStep.Press or AutomaticReadyStep.Drop:
                IsArmed = false;
                break;
            case AutomaticReadyStep.TellAndWait:
                _told = true;
                break;
            default:
                break;
        }

        return step;
    }
}
