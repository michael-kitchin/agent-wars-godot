using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>What one commander said in one turn.</summary>
/// <remarks>
/// <para>Purpose: Electron's `CommanderDispatch`: the broadcast, the lines to other sides and the strategy note, which the window, the Reports tab and the activity log all read.</para>
/// <para>When to use: By <see cref="CommanderSpeech.Dispatch"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The commander's side.</param>
/// <param name="Turn">The turn.</param>
/// <param name="Broadcast">The broadcast, trimmed, or null.</param>
/// <param name="Strategy">The strategy note, trimmed, or null.</param>
/// <param name="Lines">The lines to other sides, in the order they arrived.</param>
public sealed record CommanderDispatch(SeatId Seat, int Turn, string? Broadcast, string? Strategy, ImmutableArray<SpokenLine> Lines)
{
    /// <summary>Whether the commander said anything.</summary>
    /// <remarks>
    /// <para>Purpose: A tab is enabled only for words, and the reference calls that prose.</para>
    /// <para>When to use: By <see cref="MessageTabs"/> and the Reports tab.</para>
    /// <para>Expected outcome: True when the broadcast, the strategy or a line has text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasProse => Broadcast is not null || Strategy is not null || !Lines.IsDefaultOrEmpty;

    /// <summary>Cleans a text the way the reference does.</summary>
    /// <remarks>
    /// <para>Purpose: Words that are only blank space are no words.</para>
    /// <para>When to use: By the code that builds a dispatch.</para>
    /// <para>Expected outcome: The trimmed text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The text.</param>
    /// <returns>The trimmed text, or null when nothing is left.</returns>
    public static string? Prose(string? value)
    {
        string trimmed = value?.Trim() ?? string.Empty;
        return trimmed.Length > 0 ? trimmed : null;
    }
}
