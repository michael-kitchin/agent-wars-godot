using System.Globalization;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Commanders;

/// <summary>One line of the AI activity log.</summary>
/// <remarks>
/// <para>Purpose: Holds what the host reported or what the client copied, with the time it was written and, for a consultation line, the seat and the turn.</para>
/// <para>When to use: Made by <see cref="ActivityLog"/> and drawn by the console's log.</para>
/// <para>Expected outcome: An immutable value whose <see cref="Text"/> is the time, the turn tag and the seat's name when there is a seat, and the line.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="At">When the line was written.</param>
/// <param name="Seat">The seat the line belongs to, or null.</param>
/// <param name="Turn">The turn of the match when it was written, or null before the first view.</param>
/// <param name="Name">The seat's name when it was written, or null.</param>
/// <param name="Message">The line, which is plain text and never markup.</param>
/// <param name="IsError">Whether the line is an error.</param>
public sealed record ActivityLine(DateTimeOffset At, SeatId? Seat, int? Turn, string? Name, string Message, bool IsError)
{
    /// <summary>The line as the log shows it.</summary>
    /// <remarks>
    /// <para>Purpose: The local time, then "T7 name " for a line with a seat, then the message.</para>
    /// <para>When to use: When the log draws or copies the line.</para>
    /// <para>Expected outcome: One line of text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Text
    {
        get
        {
            string time = At.ToLocalTime().ToString("h:mm:ss tt", CultureInfo.InvariantCulture);
            if (Seat is not { } seat)
            {
                return $"{time} {Message}";
            }

            string tag = Turn is > 0 ? string.Create(CultureInfo.InvariantCulture, $"T{Turn} ") : string.Empty;
            return $"{time} {tag}{Name ?? string.Create(CultureInfo.InvariantCulture, $"Side {seat.Number}")} {Message}";
        }
    }
}
