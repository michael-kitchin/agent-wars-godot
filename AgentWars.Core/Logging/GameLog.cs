using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace AgentWars.Core.Logging;

/// <summary>The port's one logger, shared by every project.</summary>
/// <remarks>
/// <para>Purpose: Gives backend code one place to log, with levels checked before anything is formatted.</para>
/// <para>When to use: Call <see cref="Configure"/> once at program start, then log through <see cref="Trace"/>, <see cref="Debug"/>, <see cref="Info"/> and <see cref="Error"/>. With no sink set, nothing is written.</para>
/// <para>Expected outcome: Lines at or above the minimum reach the sink, formatted with the invariant culture.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class GameLog
{
    /// <summary>The minimum level and sink, swapped as one value so a reader never sees half a change.</summary>
    /// <remarks>
    /// <para>Purpose: Holds both values together, so a thread that logs during a change never sees a new level with an old sink.</para>
    /// <para>When to use: Only <see cref="Configure"/> makes one.</para>
    /// <para>Expected outcome: An immutable pair.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="Minimum">The lowest level that is written.</param>
    /// <param name="Sink">Where lines go, or null to write nothing.</param>
    private sealed record Settings(LogLevel Minimum, ILogSink? Sink);

    /// <summary>The current settings, replaced whole by <see cref="Configure"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Every log call reads it, from any thread, so it is volatile.</para>
    /// <para>When to use: Replace it whole. Read it only once in a log call.</para>
    /// <para>Expected outcome: Info level with no sink until a program calls <see cref="Configure"/>, so nothing is written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static volatile Settings _settings = new(LogLevel.Info, null);

    /// <summary>Sets the minimum level and the sink for the whole program.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each program choose its own output at startup, and lets tests reset it.</para>
    /// <para>When to use: Once at startup, and in tests that must restore the default.</para>
    /// <para>Expected outcome: Later calls use the new settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="minimum">The lowest level that is written.</param>
    /// <param name="sink">Where lines go, or null to write nothing.</param>
    public static void Configure(LogLevel minimum, ILogSink? sink) => _settings = new Settings(minimum, sink);

    /// <summary>Logs a trace line, used for getter-style reads.</summary>
    /// <remarks>
    /// <para>Purpose: Records frequent reads without flooding a normal log.</para>
    /// <para>When to use: In methods that only read state.</para>
    /// <para>Expected outcome: The line is formatted and written only when trace is enabled.</para>
    /// </remarks>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">The values for the format string.</param>
    /// <exception cref="FormatException">The line would be written and the format string does not fit its arguments.</exception>
    public static void Trace([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params ReadOnlySpan<object?> args) =>
        Write(LogLevel.Trace, null, format, args);

    /// <summary>Logs a debug line, used for each public method call.</summary>
    /// <remarks>
    /// <para>Purpose: Records calls with the IDs and counts needed to follow a match.</para>
    /// <para>When to use: At the top of each public method.</para>
    /// <para>Expected outcome: The line is formatted and written only when debug is enabled.</para>
    /// </remarks>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">The values for the format string.</param>
    /// <exception cref="FormatException">The line would be written and the format string does not fit its arguments.</exception>
    public static void Debug([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params ReadOnlySpan<object?> args) =>
        Write(LogLevel.Debug, null, format, args);

    /// <summary>Logs an info line for a notable event.</summary>
    /// <remarks>
    /// <para>Purpose: Records events a person reading a normal log wants to see.</para>
    /// <para>When to use: For a seat going vacant, a match ending, or a listener starting.</para>
    /// <para>Expected outcome: The line is written when the minimum is info or lower.</para>
    /// </remarks>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">The values for the format string.</param>
    /// <exception cref="FormatException">The line would be written and the format string does not fit its arguments.</exception>
    public static void Info([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params ReadOnlySpan<object?> args) =>
        Write(LogLevel.Info, null, format, args);

    /// <summary>Logs an error line that includes the exception.</summary>
    /// <remarks>
    /// <para>Purpose: Records every caught exception with enough context to troubleshoot it.</para>
    /// <para>When to use: In each <c>catch</c> block.</para>
    /// <para>Expected outcome: The line holds the message, then the exception's full text.</para>
    /// </remarks>
    /// <param name="exception">The exception that was caught.</param>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">The values for the format string.</param>
    /// <exception cref="FormatException">The line would be written and the format string does not fit its arguments.</exception>
    public static void Error(Exception exception, [StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params ReadOnlySpan<object?> args) =>
        Write(LogLevel.Error, exception, format, args);

    /// <summary>Logs an error line that holds no exception.</summary>
    /// <remarks>
    /// <para>Purpose: Records a failure whose exception must not be written, such as one of a network connection, whose text can quote an address or the bytes of a stranger. The caller names the failure by its type.</para>
    /// <para>When to use: In a <c>catch</c> block that must not log the exception itself.</para>
    /// <para>Expected outcome: The line holds only the formatted message.</para>
    /// </remarks>
    /// <param name="format">A composite format string.</param>
    /// <param name="args">The values for the format string.</param>
    /// <exception cref="FormatException">The line would be written and the format string does not fit its arguments.</exception>
    public static void Error([StringSyntax(StringSyntaxAttribute.CompositeFormat)] string format, params ReadOnlySpan<object?> args) =>
        Write(LogLevel.Error, null, format, args);

    /// <summary>Checks the level, formats the line with the invariant culture, and hands it to the sink.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every public method cheap when its level is off, because nothing is formatted before the check.</para>
    /// <para>When to use: Only the public methods above call it.</para>
    /// <para>Expected outcome: At most one line reaches the sink. A message with no arguments is written as is, so braces in it survive.</para>
    /// </remarks>
    /// <exception cref="FormatException">The line would be written and the format string does not fit its arguments.</exception>
    private static void Write(LogLevel level, Exception? exception, string format, ReadOnlySpan<object?> args)
    {
        Settings settings = _settings;
        if (settings.Sink is null || level < settings.Minimum)
        {
            return;
        }

        string message = args.IsEmpty ? format : string.Format(CultureInfo.InvariantCulture, format, args);
        settings.Sink.Write(level, exception is null ? message : $"{message}: {exception}");
    }
}
