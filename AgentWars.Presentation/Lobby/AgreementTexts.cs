using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;

namespace AgentWars.Presentation.Lobby;

/// <summary>The words of the options for messages and agreements.</summary>
/// <remarks>
/// <para>Purpose: Says the labels and tips of AI-to-AI messages, the five agreement lists and the two options that only the match's start sets, once, for the new-game screen and the Match tab.</para>
/// <para>When to use: By the Game Options popover and the Match tab.</para>
/// <para>Expected outcome: The reference's words, with the tips of the two options for several humans taken from the multiplayer design.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class AgreementTexts
{
    /// <summary>The label of the AI-to-AI messages check.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's label.</para>
    /// <para>When to use: Beside the check.</para>
    /// <para>Expected outcome: AI-to-AI messages.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AiMessagesLabel = "AI-to-AI messages";

    /// <summary>The tip of the AI-to-AI messages check.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's tip.</para>
    /// <para>When to use: On the check.</para>
    /// <para>Expected outcome: Says what the option does and that it can change during a match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AiMessagesTip = "Leave this checked to let AI commanders send messages to each other and make agreements. Uncheck it and they can still exchange messages with you, but not with each other, and no one can make agreements. You can change this during a match.";

    /// <summary>The tip of an agreement list while AI-to-AI messages are off.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sentence.</para>
    /// <para>When to use: On the five lists, while the check is off.</para>
    /// <para>Expected outcome: Says why they are disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NeedMessagesTip = "Agreements need AI-to-AI messages. Check AI-to-AI messages to use them.";

    /// <summary>The label of the check for messages of knocked-out players.</summary>
    /// <remarks>
    /// <para>Purpose: The multiplayer design's name for the option.</para>
    /// <para>When to use: Beside the read-only check on the Match tab.</para>
    /// <para>Expected outcome: Knocked-out players can message.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string KnockedOutLabel = "Knocked-out players can message";

    /// <summary>The tip of the check for messages of knocked-out players.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the option does, and that the match's start fixes it.</para>
    /// <para>When to use: On the read-only check.</para>
    /// <para>Expected outcome: Says that a player who is out can write to the other humans while one is still in, and not to an AI commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string KnockedOutTip = "Lets a player who is out keep writing to the other humans while one of them is still in the match. A player who is out cannot write to an AI commander. The match's start sets this, and nothing changes it during the match.";

    /// <summary>The label of the check for revealing direct messages.</summary>
    /// <remarks>
    /// <para>Purpose: The multiplayer design's name for the option.</para>
    /// <para>When to use: Beside the read-only check on the Match tab.</para>
    /// <para>Expected outcome: Reveal direct messages after the match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RevealLabel = "Reveal direct messages after the match";

    /// <summary>The tip of the check for revealing direct messages.</summary>
    /// <remarks>
    /// <para>Purpose: Says what the option does, and that the match's start fixes it.</para>
    /// <para>When to use: On the read-only check.</para>
    /// <para>Expected outcome: Says that direct messages between humans stay private unless this was on from the start.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string RevealTip = "Shows every direct message between humans to everyone when the match has ended. Off keeps what two humans wrote to each other private. The match's start sets this, and nothing changes it during the match.";

    /// <summary>The tip of the Auto-start AI check during a match.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's sentence, because the check cannot change then.</para>
    /// <para>When to use: On the locked check.</para>
    /// <para>Expected outcome: Points to the Commanders tab's Start and Stop button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string AutoStartMatchTip = "Use the Commanders Start/Stop button to turn planning on or off during a match.";

    /// <summary>The kinds of agreement in the order of the lists.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's order.</para>
    /// <para>When to use: When building the five lists.</para>
    /// <para>Expected outcome: Non-aggression, ceasefire in place, no-entry zone, joint action, information sharing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<AgreementKind> Kinds { get; } = [AgreementKind.NonAggression, AgreementKind.CeasefireInPlace, AgreementKind.NoEntryZone, AgreementKind.JointAction, AgreementKind.InformationSharing];

    /// <summary>The allowances in the order of a list.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's order.</para>
    /// <para>When to use: When building a list.</para>
    /// <para>Expected outcome: Off, Exclusive, Default, Unlimited.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<AgreementAllowance> Allowances { get; } = [AgreementAllowance.Off, AgreementAllowance.Exclusive, AgreementAllowance.Limited, AgreementAllowance.Unlimited];

    /// <summary>Words an allowance.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's labels, where Default is the allowance that the code calls limited.</para>
    /// <para>When to use: On every entry of a list.</para>
    /// <para>Expected outcome: Off, Exclusive, Default or Unlimited.</para>
    /// <para>Exceptions: An argument out of range exception when the value is not an allowance.</para>
    /// </remarks>
    /// <param name="allowance">The allowance.</param>
    /// <returns>The label.</returns>
    public static string AllowanceLabel(AgreementAllowance allowance) => allowance switch
    {
        AgreementAllowance.Off => "Off",
        AgreementAllowance.Exclusive => "Exclusive",
        AgreementAllowance.Limited => "Default",
        AgreementAllowance.Unlimited => "Unlimited",
        _ => throw new ArgumentOutOfRangeException(nameof(allowance), allowance, "Not an allowance."),
    };

    /// <summary>Words the tip of one agreement list.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's tip: what each allowance allows, and for joint action the third side it needs.</para>
    /// <para>When to use: On a list, while AI-to-AI messages are on.</para>
    /// <para>Expected outcome: A sentence that names the kind.</para>
    /// <para>Exceptions: An argument out of range exception when the value is not a kind.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <returns>The tip.</returns>
    public static string Tip(AgreementKind kind)
    {
        string name = kind switch
        {
            AgreementKind.NonAggression => "hold a non-aggression agreement with",
            AgreementKind.CeasefireInPlace => "hold a ceasefire in place with",
            AgreementKind.NoEntryZone => "hold a no-entry zone with",
            AgreementKind.JointAction => "hold a joint action with",
            AgreementKind.InformationSharing => "share information with",
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not an agreement kind."),
        };
        string tip = $"How many other sides an AI commander may {name} at one time. Off: none. Exclusive: one. Default: all but one. Unlimited: all. Exclusive and Default keep only one such agreement with each side, and act as Off while only one other side is left.";
        return kind == AgreementKind.JointAction ? tip + " A joint action always needs a third side to act against." : tip;
    }
}
