using System.Collections.Immutable;
using AgentWars.Core.Text;
using AgentWars.Presentation.Players;

namespace AgentWars.Presentation.Battles;

/// <summary>The words of a battle that a player looks on at.</summary>
/// <remarks>
/// <para>Purpose: A seat that sees another player's battle may watch it. These are the tag, the button that goes back to the world map, the note about sight and the paused sentence.</para>
/// <para>When to use: By the battle header, the order panel's note and the Ready line.</para>
/// <para>Expected outcome: Plain sentences with no markup.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleWatchText
{
    /// <summary>The tag in a watcher's header.</summary>
    public const string Tag = "Watching";

    /// <summary>The button that a watcher presses in place of Exit Battle.</summary>
    public const string ExitLabel = "World map (view only)";

    /// <summary>The button that a party presses.</summary>
    public const string PartyExitLabel = "Exit Battle";

    /// <summary>The tip of a watcher's button.</summary>
    public const string ExitTip = "Go back to the world map. Escape does the same. Nothing is sent to the host, and the battle goes on.";

    /// <summary>What a watcher is told about their sight and their orders.</summary>
    public const string Note = "You see only what your own seat can see of this battle. A watcher gives no orders.";

    /// <summary>The Ready line of a watcher.</summary>
    public const string ReadyLine = "Watching";

    /// <summary>Says whom a battle that nobody plays waits for.</summary>
    /// <remarks>
    /// <para>Purpose: A battle whose human parties have all dropped plays no beat, and everyone must read why.</para>
    /// <para>When to use: While the view says the battle is paused.</para>
    /// <para>Expected outcome: A sentence that names the players, or a general one when none is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="names">The names of the players whose return it waits for.</param>
    public static string Paused(ImmutableArray<string> names) =>
        names.IsDefaultOrEmpty
            ? "The battle is paused until its players are back."
            : $"The battle is paused until {ProseList.WithAnd(names)} {Counted.Word(names.Length, "is", "are")} back.";
}
