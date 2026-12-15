using System.Collections.Immutable;

namespace AgentWars.Presentation.Messages;

/// <summary>The sections of a tab.</summary>
/// <remarks>
/// <para>Purpose: Ports `buildAiStrategyToastSections`: Messages first, when there is a broadcast or a line, then Strategy.</para>
/// <para>When to use: By the window, to know what to draw.</para>
/// <para>Expected outcome: Static functions with no state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MessageSections
{
    /// <summary>The title of the Messages section.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's word.</para>
    /// <para>When to use: By the window.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string MessagesTitle = "Messages";

    /// <summary>The title of the Strategy section.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's word.</para>
    /// <para>When to use: By the window.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string StrategyTitle = "Strategy";

    /// <summary>The mark before a broadcast.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's megaphone.</para>
    /// <para>When to use: By the window.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string BroadcastIcon = "\U0001F4E3";

    /// <summary>The arrow before a line to another side.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's arrow.</para>
    /// <para>When to use: By the window.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string Arrow = "\u2192";

    /// <summary>Builds the sections of what a commander said.</summary>
    /// <remarks>
    /// <para>Purpose: The lines are in side order, as the reference sorts them, and a line with no text is left out.</para>
    /// <para>When to use: By the window.</para>
    /// <para>Expected outcome: Zero, one or two sections.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="spoken">What the commander said, or null.</param>
    /// <returns>The sections.</returns>
    public static ImmutableArray<MessageSection> Of(CommanderDispatch? spoken)
    {
        if (spoken is null)
        {
            return [];
        }

        ImmutableArray<SpokenLine> lines = [.. spoken.Lines.Where(line => line.Text.Trim().Length > 0).OrderBy(line => line.To.Number)];
        ImmutableArray<MessageSection>.Builder sections = ImmutableArray.CreateBuilder<MessageSection>();
        if (!lines.IsEmpty || spoken.Broadcast is not null)
        {
            sections.Add(new MessageSection(MessagesTitle, string.Empty, spoken.Broadcast, lines));
        }

        if (spoken.Strategy is not null)
        {
            sections.Add(new MessageSection(StrategyTitle, spoken.Strategy, null, []));
        }

        return sections.ToImmutable();
    }
}
