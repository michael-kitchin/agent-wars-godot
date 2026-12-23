using System.Globalization;

namespace AgentWars.Presentation.Players;

/// <summary>Words a time that has passed, as the Players tab shows it.</summary>
/// <remarks>
/// <para>Purpose: One format for "Away 0:41" and "last consult 0:12 ago": m:ss under an hour, h:mm:ss from an hour, with the seconds floored.</para>
/// <para>When to use: By the Players tab's rows.</para>
/// <para>Expected outcome: A short clock text. A negative time reads 0:00.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class ElapsedText
{
    /// <summary>Writes a time as a clock.</summary>
    /// <remarks>
    /// <para>Purpose: Words one elapsed time.</para>
    /// <para>When to use: Each time the tab is drawn.</para>
    /// <para>Expected outcome: For example 0:41, 59:59 or 1:00:00.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="milliseconds">The time that passed.</param>
    public static string Clock(long milliseconds)
    {
        long seconds = Math.Max(0, milliseconds) / 1000;
        long hours = seconds / 3600;
        long minutes = seconds % 3600 / 60;
        long rest = seconds % 60;
        return hours < 1
            ? string.Create(CultureInfo.InvariantCulture, $"{minutes}:{rest:00}")
            : string.Create(CultureInfo.InvariantCulture, $"{hours}:{minutes:00}:{rest:00}");
    }
}
