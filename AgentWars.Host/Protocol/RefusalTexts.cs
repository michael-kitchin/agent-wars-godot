using System.Globalization;
using AgentWars.Core.Replies;

namespace AgentWars.Host.Protocol;

/// <summary>The one sentence for each reason that a sign-in ends.</summary>
/// <remarks>
/// <para>Purpose: Lets the console print the sentences and the client show them, from the same words.</para>
/// <para>When to use: When a <see cref="Refused"/> arrives, or when the client itself stops a sign-in.</para>
/// <para>Expected outcome: A sentence with no address and nothing the stranger sent.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RefusalTexts
{
    /// <summary>Said when the host's proof is missing or wrong.</summary>
    /// <remarks>
    /// <para>Purpose: A client that cannot tell who answered stops with this sentence and does not retry by itself.</para>
    /// <para>When to use: By the client, when the host's proof does not match.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string WrongHost = "This is not the host you were looking for, or someone is in between.";

    /// <summary>Said when the host did not answer, or the connection ended, before the sign-in was done.</summary>
    /// <remarks>
    /// <para>Purpose: A host that is busy for a moment, such as while it loads a map, is not a wrong program, so the player is told to try again.</para>
    /// <para>When to use: By the client when the greeting or the answer did not come in time or the connection was cut.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoAnswer = "The host did not answer in time. Try again in a moment.";

    /// <summary>Said when the client typed a password and the host needs none.</summary>
    /// <remarks>
    /// <para>Purpose: A false host could otherwise skip the check by not asking.</para>
    /// <para>When to use: By the client before it signs in, and for <see cref="RefusalReason.NoPasswordNeeded"/>.</para>
    /// <para>Expected outcome: One sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoPasswordNeeded = "This host uses no password. Clear the password to join it anyway.";

    /// <summary>Makes the sentence for a refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the facts of a <see cref="Refused"/> into words.</para>
    /// <para>When to use: By the console and the client.</para>
    /// <para>Expected outcome: One sentence. A version refusal names both versions.</para>
    /// </remarks>
    /// <param name="refusal">The refusal that arrived.</param>
    /// <param name="ownProtocol">This program's protocol number.</param>
    /// <param name="ownVersion">This program's version of the game.</param>
    public static string For(Refused refusal, int ownProtocol, string ownVersion)
    {
        ArgumentNullException.ThrowIfNull(refusal);
        return refusal.Reason switch
        {
            RefusalReason.TooManyConnections => "The host has too many connections just now. Try again in a moment.",
            RefusalReason.OtherVersion => string.Create(
                CultureInfo.InvariantCulture,
                $"This host runs another version of Agent Wars. The host has version {Fact(refusal.GameVersion)} (protocol {refusal.ProtocolNumber}) and you have version {ownVersion} (protocol {ownProtocol})."),
            RefusalReason.WrongPassword => "The password is wrong.",
            RefusalReason.NoPasswordNeeded => NoPasswordNeeded,
            RefusalReason.TooManyTries => "Too many wrong passwords were tried from here. Wait a minute and try again.",
            RefusalReason.MissingMap => string.Create(CultureInfo.InvariantCulture, $"This host plays the map {Fact(refusal.Detail)}, and you do not have it installed."),
            RefusalReason.Full => "The host has all the connections it allows.",
            RefusalReason.EverySeatTaken => "Every seat of this match is taken.",
            RefusalReason.SeatNotKept => "Your seat is no longer kept for you.",
            RefusalReason.MatchOver => "The match is over.",
            RefusalReason.NotAHost => "This is not an Agent Wars host.",
            RefusalReason.NoSignIn => NoAnswer,
            _ => "The host refused the connection.",
        };
    }

    /// <summary>Makes a text from the host safe to show and to log.</summary>
    /// <remarks>
    /// <para>Purpose: Anything that answers at the address can send a refusal, before it proved anything, so its text must not add lines to a log or fill the screen.</para>
    /// <para>When to use: For each text of a <see cref="Refused"/>.</para>
    /// <para>Expected outcome: One line of at most 40 characters without control or direction marks.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    private static string Fact(string? text) => SideMessageText.Clean(text ?? string.Empty, 40);

    /// <summary>Makes the sentence for a reason with no further facts.</summary>
    /// <remarks>
    /// <para>Purpose: For the host program's own log of refused connections, which names the reason and nothing else.</para>
    /// <para>When to use: By the log of refused connections.</para>
    /// <para>Expected outcome: A short phrase that names the reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    public static string Phrase(RefusalReason reason) => reason switch
    {
        RefusalReason.TooManyConnections => "too many connections",
        RefusalReason.OtherVersion => "another version",
        RefusalReason.WrongPassword => "wrong password",
        RefusalReason.NoPasswordNeeded => "a password that is not needed",
        RefusalReason.TooManyTries => "too many tries",
        RefusalReason.MissingMap => "missing map",
        RefusalReason.Full => "full",
        RefusalReason.EverySeatTaken => "every seat is taken",
        RefusalReason.SeatNotKept => "the seat is not kept",
        RefusalReason.MatchOver => "the match is over",
        RefusalReason.NoSignIn => "no sign-in in time",
        _ => "not a sign-in",
    };
}
