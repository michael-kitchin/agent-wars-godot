namespace AgentWars.Presentation.Messages;

/// <summary>The type and spacing that the message window and the turn toast share.</summary>
/// <remarks>
/// <para>Purpose: Both show titled sections of short lines, so they read alike.</para>
/// <para>When to use: By both.</para>
/// <para>Expected outcome: One title size, one line size and one gap between sections.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MessageTypeLook
{
    /// <summary>The size of a section's bold title.</summary>
    public const int TitleFontSize = 13;

    /// <summary>The size of a line under it.</summary>
    public const int LineFontSize = 12;

    /// <summary>The gap between sections.</summary>
    public const int SectionGap = 4;
}
