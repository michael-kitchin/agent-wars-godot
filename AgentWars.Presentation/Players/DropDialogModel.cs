using System.Collections.Immutable;
using System.Globalization;

namespace AgentWars.Presentation.Players;

/// <summary>Words the question about a player who dropped.</summary>
/// <remarks>
/// <para>Purpose: The choices of the host when a seat's player drops under "Pause and ask the host", and the same question for another player after 2 minutes on a dedicated host.</para>
/// <para>When to use: When the host says that a question about a seat is open and this client may answer.</para>
/// <para>Expected outcome: A <see cref="DropDialogView"/> with the three choices. Stand-in is disabled, with a tip, when none is set up.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class DropDialogModel
{
    /// <summary>The words under the stand-in choice when none is set up.</summary>
    public const string NoStandInBody = "Set up a stand-in commander in the lobby to use this. It would play the seat until the player returns.";

    /// <summary>The tip of the disabled stand-in answer.</summary>
    public const string NoStandInTip = "No stand-in commander is set up";

    /// <summary>Why another player is asked.</summary>
    public const string OtherReason = "The host has not answered for 2 minutes, so any player with a seat may answer. The first answer counts.";

    /// <summary>What the other players read meanwhile.</summary>
    /// <remarks>
    /// <para>Purpose: Words the banner line that goes with the question.</para>
    /// <para>When to use: By <see cref="Of"/> and by the banners.</para>
    /// <para>Expected outcome: For example "Halyard dropped out. The host is deciding."</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The player's name.</param>
    public static string OthersSee(string name) => $"{name} dropped out. The host is deciding.";

    /// <summary>Works out the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the question's words.</para>
    /// <para>When to use: Whenever the dialog opens.</para>
    /// <para>Expected outcome: The view. A seat in a paused battle says that standing orders leave the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static DropDialogView Of(DropDialogInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        string name = input.Name;
        string body = string.Create(CultureInfo.InvariantCulture, $"The game is paused. Orders that {name} already committed for turn {input.Turn} stay. Choose what their seat does until they come back.");
        string standing = input.InBattle
            ? "Their units keep their standing orders and build queues keep building. Their seat leaves the battle that waits for it, so the turn can go on. No LLM cost."
            : "Their units keep their standing orders and build queues keep building. No LLM cost.";
        ImmutableArray<DropOption> options =
        [
            new(DropAnswerKind.Wait, $"Wait for {name}", "Stay paused until they come back, or until the answer changes. Anyone can leave and resume from the host's save.", true, null),
            new(DropAnswerKind.StandingOrders, "Run standing orders", standing, true, null),
            new(DropAnswerKind.StandIn, "Hand the seat to an AI commander", input.StandInAvailable ? (input.StandInDescription is { Length: > 0 } text ? text + $". {name} takes it back on rejoin." : $"{name} takes it back on rejoin.") : NoStandInBody, input.StandInAvailable, input.StandInAvailable ? null : NoStandInTip),
        ];
        return new DropDialogView($"{name} dropped out", body, options, input.Asker == DropAsker.Control ? OthersSee(name) : null, input.Asker == DropAsker.OtherAfterWait ? OtherReason : null);
    }
}
