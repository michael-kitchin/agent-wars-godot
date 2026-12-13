using System.Globalization;

namespace AgentWars.Presentation.Panels;

/// <summary>Which tab of the console is open, and whether the console is folded.</summary>
/// <remarks>
/// <para>Purpose: Holds the console's own state and its header and footer words, so the Godot frame only copies them.</para>
/// <para>When to use: The client keeps one and replaces it with the result of each click.</para>
/// <para>Expected outcome: An immutable value. A click on the selected tab folds the console, and a click on any tab while folded unfolds it on that tab. The console starts folded.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ConsoleState
{
    /// <summary>The console as the client opens it: folded, on the Orders tab.</summary>
    /// <remarks>
    /// <para>Purpose: The start state.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: Folded, Orders selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ConsoleState Start { get; } = new() { IsFolded = true };

    /// <summary>The selected tab.</summary>
    /// <remarks>
    /// <para>Purpose: Shows which tab's content is open.</para>
    /// <para>When to use: When drawing the rail and the content.</para>
    /// <para>Expected outcome: Orders by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsoleTab Selected { get; init; } = ConsoleTab.Orders;

    /// <summary>Whether only the rail shows.</summary>
    /// <remarks>
    /// <para>Purpose: A folded console gives its width back to the map.</para>
    /// <para>When to use: When laying out the console.</para>
    /// <para>Expected outcome: False by default, true in <see cref="Start"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsFolded { get; init; }

    /// <summary>Tells whether a tab can be clicked.</summary>
    /// <remarks>
    /// <para>Purpose: Only Orders works, and it is off while observing.</para>
    /// <para>When to use: When drawing the rail and handling a click.</para>
    /// <para>Expected outcome: True for Orders when not observing, else false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    /// <param name="observing">Whether this client observes.</param>
    public static bool IsEnabled(ConsoleTab tab, bool observing) => tab == ConsoleTab.Orders && !observing;

    /// <summary>Applies a click on a tab.</summary>
    /// <remarks>
    /// <para>Purpose: A disabled tab does nothing. Another tab is shown. The selected tab folds the console, and any enabled tab unfolds a folded one.</para>
    /// <para>When to use: On each click on the rail.</para>
    /// <para>Expected outcome: The new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab clicked.</param>
    /// <param name="observing">Whether this client observes.</param>
    public ConsoleState Click(ConsoleTab tab, bool observing)
    {
        if (!IsEnabled(tab, observing))
        {
            return this;
        }

        if (IsFolded)
        {
            return this with { Selected = tab, IsFolded = false };
        }

        return tab == Selected ? this with { IsFolded = true } : this with { Selected = tab };
    }

    /// <summary>Gives the header's subtitle for the Orders tab.</summary>
    /// <remarks>
    /// <para>Purpose: "N queued for turn T", where N counts every row of the four order groups.</para>
    /// <para>When to use: When the header is drawn.</para>
    /// <para>Expected outcome: The subtitle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="queued">The number of queued orders.</param>
    /// <param name="turn">The current turn.</param>
    public static string OrdersSubtitle(int queued, int turn) => string.Create(CultureInfo.InvariantCulture, $"{queued} queued for turn {turn}");

    /// <summary>Gives the status line of the console footer.</summary>
    /// <remarks>
    /// <para>Purpose: "Commanders ready", or "Commanders planning · {ready} of {active} ready", and while observing "Planning · {ready} of {active} ready".</para>
    /// <para>When to use: When the footer is drawn.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ready">How many seats still in the match are ready.</param>
    /// <param name="active">How many seats are still in the match.</param>
    /// <param name="observing">Whether this client observes.</param>
    public static string CommanderStatus(int ready, int active, bool observing) =>
        !observing && ready >= active
            ? "Commanders ready"
            : string.Create(CultureInfo.InvariantCulture, $"{(observing ? "Planning" : "Commanders planning")} · {ready} of {active} ready");
}
