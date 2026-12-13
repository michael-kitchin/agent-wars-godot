using System.Globalization;

namespace AgentWars.Presentation.Panels;

/// <summary>What the Ready button shows and does.</summary>
/// <remarks>
/// <para>Purpose: Holds the four states of the Ready button of the console command bar, and Next turn for an observer, so the Godot button only copies the label.</para>
/// <para>When to use: Build with <see cref="Of"/> each time the inputs change, and at least once a second while an AI seat plans.</para>
/// <para>Expected outcome: A label, an optional second line, whether the button can be pressed, and what pressing it means. Every count leaves out the seats that the view lists as knocked out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Mode">The state.</param>
/// <param name="Label">The first line.</param>
/// <param name="SecondLine">The second line, or null.</param>
/// <param name="IsEnabled">Whether the button can be pressed.</param>
/// <param name="Press">What pressing it does.</param>
public sealed record ReadyState(ReadyMode Mode, string Label, string? SecondLine, bool IsEnabled, ReadyPress Press)
{
    /// <summary>Works out the button for the current facts.</summary>
    /// <remarks>
    /// <para>Purpose: Playback and Resolving win over everything. An observer gets Next turn, enabled when every commander that is still in is ready. A seat that is ready gets Un-ready with the number of seats it waits on, or the AI wait when only AI seats are left. A seat that is not ready gets Ready, with "{ready} of {humans} ready" when the match has more than one human, or the AI wait while an AI seat still plans.</para>
    /// <para>When to use: Each time the inputs change.</para>
    /// <para>Expected outcome: The state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static ReadyState Of(ReadyInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.PlaybackRunning)
        {
            return new ReadyState(ReadyMode.Playback, "Playback", string.Create(CultureInfo.InvariantCulture, $"Turn {input.PlaybackTurn}"), false, ReadyPress.None);
        }

        if (input.IsResolving)
        {
            return new ReadyState(ReadyMode.Resolving, "Resolving", null, false, ReadyPress.None);
        }

        SeatReadiness[] active = [.. input.Seats.Where(seat => !seat.IsKnockedOut)];
        if (input.Viewer is not { } viewer)
        {
            bool allReady = active.All(seat => seat.IsReady);
            return new ReadyState(ReadyMode.NextTurn, "Next turn", null, allReady, allReady ? ReadyPress.NextTurn : ReadyPress.None);
        }

        SeatReadiness[] others = [.. active.Where(seat => seat.Seat != viewer && !seat.IsReady)];
        bool isReady = active.Any(seat => seat.Seat == viewer && seat.IsReady);
        if (isReady)
        {
            string second = others.Length > 0 && others.All(seat => seat.Kind == AgentWars.Core.Seats.SeatKind.Ai)
                ? AiWait(input.AiWaitSeconds, others.Length)
                : string.Create(CultureInfo.InvariantCulture, $"Waiting on {others.Length}");
            return new ReadyState(ReadyMode.Unready, "Un-ready", second, true, ReadyPress.TakeBack);
        }

        SeatReadiness[] thinking = [.. others.Where(seat => seat.Kind == AgentWars.Core.Seats.SeatKind.Ai)];
        if (thinking.Length > 0)
        {
            return new ReadyState(ReadyMode.AiThinking, AiWait(input.AiWaitSeconds, thinking.Length), null, false, ReadyPress.None);
        }

        SeatReadiness[] humans = [.. active.Where(seat => seat.Kind == AgentWars.Core.Seats.SeatKind.Human)];
        string? count = humans.Length > 1 ? string.Create(CultureInfo.InvariantCulture, $"{humans.Count(seat => seat.IsReady)} of {humans.Length} ready") : null;
        return new ReadyState(ReadyMode.Ready, "Ready", count, true, ReadyPress.SendReady);
    }

    /// <summary>Formats the wait of the AI seats.</summary>
    /// <remarks>
    /// <para>Purpose: The text "AI: m:ss (xn)".</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Minutes, two-digit seconds and the number of AI seats still planning.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seconds">The longest wait in whole seconds.</param>
    /// <param name="count">How many AI seats still plan.</param>
    public static string AiWait(int seconds, int count) =>
        string.Create(CultureInfo.InvariantCulture, $"AI: {Math.Max(0, seconds) / 60}:{Math.Max(0, seconds) % 60:00} (x{count})");
}
