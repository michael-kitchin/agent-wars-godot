using System.Collections.Immutable;

namespace AgentWars.Presentation.Chat;

/// <summary>Every line the host has sent this seat.</summary>
/// <remarks>
/// <para>Purpose: Keeps the history in delivery order and says which lines are new.</para>
/// <para>When to use: Inside <see cref="ChatPanelState"/>.</para>
/// <para>Expected outcome: An immutable store. A restart of the feed replaces it, and any other batch is appended.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Lines">The lines, oldest first.</param>
public sealed record ChatThread(ImmutableArray<ChatLine> Lines)
{
    /// <summary>The thread with no lines.</summary>
    /// <remarks>
    /// <para>Purpose: The start of every match.</para>
    /// <para>When to use: As the first thread of a panel.</para>
    /// <para>Expected outcome: A thread with no lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ChatThread Empty { get; } = new([]);

    /// <summary>Takes in a batch of lines.</summary>
    /// <remarks>
    /// <para>Purpose: A restart carries the whole history again, so it replaces what is held and adds nothing new. Other batches are numbered on from the last line.</para>
    /// <para>When to use: For every messages update of the host.</para>
    /// <para>Expected outcome: The new thread and the lines that were added, which are none after a restart.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for null messages.</para>
    /// </remarks>
    /// <param name="isRestart">Whether the batch is the whole history.</param>
    /// <param name="messages">The lines, in delivery order.</param>
    public (ChatThread Thread, ImmutableArray<ChatLine> Added) Take(bool isRestart, IEnumerable<ChatMessage> messages)
    {
        ArgumentNullException.ThrowIfNull(messages);
        int next = isRestart ? 0 : Lines.Length;
        ImmutableArray<ChatLine> numbered = [.. messages.Select(message => new ChatLine(next++, message))];
        return isRestart ? (new ChatThread(numbered), []) : (new ChatThread([.. Lines, .. numbered]), numbered);
    }
}
