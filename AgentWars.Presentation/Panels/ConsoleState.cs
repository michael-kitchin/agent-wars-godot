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

    /// <summary>Whether no human seat plays, so there is nothing to order.</summary>
    /// <remarks>
    /// <para>Purpose: The reference disables Orders while observing and moves the console to Commanders.</para>
    /// <para>When to use: Set with <see cref="Observing"/>.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsObserving { get; init; }

    /// <summary>Whether the match has several people, so the Players tab works.</summary>
    /// <remarks>
    /// <para>Purpose: Solo play keeps the Players tab shown disabled, and a match between computers turns it on.</para>
    /// <para>When to use: Set once, when the match's interface is built.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasPlayers { get; init; }

    /// <summary>Whether a replay of the match is on.</summary>
    /// <remarks>
    /// <para>Purpose: The reference skips the Orders tab while it replays, because a past turn has no orders to give.</para>
    /// <para>When to use: Set through <see cref="Replay"/>.</para>
    /// <para>Expected outcome: False by default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsReplaying { get; init; }

    /// <summary>Whether the Orders tab was selected when the replay began.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving the replay selects Orders again, as the reference's <c>ordersTabWasSelected</c> does.</para>
    /// <para>When to use: Set through <see cref="Replay"/>.</para>
    /// <para>Expected outcome: False outside a replay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool OrdersWasSelected { get; init; }

    /// <summary>Tells whether a tab can be clicked.</summary>
    /// <remarks>
    /// <para>Purpose: Orders, Reports, Command, Build and Forces work. Orders is off while observing, as the reference's is, and Build and Forces are off then too, because they list only this seat's own hexes and units.</para>
    /// <para>When to use: When drawing the rail and handling a click.</para>
    /// <para>Expected outcome: True for Reports and Command, and for Orders, Build and Forces unless observing. False for Players unless the match is between computers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    /// <param name="observing">Whether no human plays.</param>
    /// <param name="players">Whether the match is between computers, which turns Players on.</param>
    /// <param name="replaying">Whether a replay is on, which turns Orders off.</param>
    public static bool IsEnabled(ConsoleTab tab, bool observing = false, bool players = false, bool replaying = false) =>
        tab is ConsoleTab.Reports or ConsoleTab.Command || (tab == ConsoleTab.Players && players) || (tab is ConsoleTab.Orders or ConsoleTab.Build or ConsoleTab.Forces && !observing && !(replaying && tab == ConsoleTab.Orders));

    /// <summary>Turns the replay state on or off.</summary>
    /// <remarks>
    /// <para>Purpose: Entering a replay moves a console that shows Orders to Command and notes it, and leaving puts Orders back. A folded console stays folded.</para>
    /// <para>When to use: When a replay of the running match starts or ends.</para>
    /// <para>Expected outcome: The same state when nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="on">Whether the replay is on.</param>
    public ConsoleState Replay(bool on)
    {
        if (on == IsReplaying)
        {
            return this;
        }

        if (on)
        {
            bool orders = Selected == ConsoleTab.Orders;
            return this with { IsReplaying = true, OrdersWasSelected = orders, Selected = orders ? ConsoleTab.Command : Selected };
        }

        return this with { IsReplaying = false, OrdersWasSelected = false, Selected = OrdersWasSelected && IsEnabled(ConsoleTab.Orders, IsObserving, HasPlayers) ? ConsoleTab.Orders : Selected };
    }

    /// <summary>Tells the console whether a human plays.</summary>
    /// <remarks>
    /// <para>Purpose: While observing, Orders, Build and Forces are off and a console on any of them moves to Commanders. A folded console stays folded.</para>
    /// <para>When to use: When a match starts, with the first view's answer.</para>
    /// <para>Expected outcome: The same state when nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="observing">Whether no human plays.</param>
    public ConsoleState Observing(bool observing)
    {
        bool leaves = observing && Selected is ConsoleTab.Orders or ConsoleTab.Build or ConsoleTab.Forces;
        return observing == IsObserving && !leaves ? this : this with { IsObserving = observing, Selected = leaves ? ConsoleTab.Command : Selected };
    }

    /// <summary>Folds the console and keeps the selected tab.</summary>
    /// <remarks>
    /// <para>Purpose: Starting planning from the Commanders tab folds the console, and the tab stays selected so the next click on Command opens it again.</para>
    /// <para>When to use: When Start is pressed.</para>
    /// <para>Expected outcome: Folded, with the same tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsoleState Folded() => this with { IsFolded = true };

    /// <summary>Applies a click on a tab.</summary>
    /// <remarks>
    /// <para>Purpose: A disabled tab does nothing. Another tab is shown. The selected tab folds the console, and any enabled tab unfolds a folded one.</para>
    /// <para>When to use: On each click on the rail.</para>
    /// <para>Expected outcome: The new state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab clicked.</param>
    public ConsoleState Click(ConsoleTab tab)
    {
        if (!IsEnabled(tab, IsObserving, HasPlayers, IsReplaying))
        {
            return this;
        }

        if (IsFolded)
        {
            return this with { Selected = tab, IsFolded = false };
        }

        return tab == Selected ? this with { IsFolded = true } : this with { Selected = tab };
    }

    /// <summary>Gives the console unfolded on a tab.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>expandedConsoleTabState</c>. Unlike <see cref="Click"/> it never folds the console.</para>
    /// <para>When to use: When the console is opened on a tab by the program and not by a click.</para>
    /// <para>Expected outcome: Unfolded on the tab. A disabled tab leaves the state as it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="tab">The tab.</param>
    public ConsoleState OpenedOn(ConsoleTab tab) => IsEnabled(tab, IsObserving, HasPlayers, IsReplaying) && (IsFolded || Selected != tab) ? this with { Selected = tab, IsFolded = false } : this;

    /// <summary>Gives the header's subtitle for the Orders tab.</summary>
    /// <remarks>
    /// <para>Purpose: "N queued for turn T", where N counts every row of the four order groups.</para>
    /// <para>When to use: When the header is drawn.</para>
    /// <para>Expected outcome: The subtitle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="queued">The number of queued orders.</param>
    /// <param name="turn">The current turn.</param>
    /// <param name="beat">The beat of the battle on screen, or null on the world map, where the subtitle names the turn as the reference does ("2 queued for beat 3" during a battle).</param>
    public static string OrdersSubtitle(int queued, int turn, int? beat = null) => beat is { } inBattle ? string.Create(CultureInfo.InvariantCulture, $"{queued} queued for beat {inBattle}") : string.Create(CultureInfo.InvariantCulture, $"{queued} queued for turn {turn}");
}
