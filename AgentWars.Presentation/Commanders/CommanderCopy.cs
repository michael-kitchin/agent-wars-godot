using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Commanders;

/// <summary>The rules for copying one commander to another.</summary>
/// <remarks>
/// <para>Purpose: The commander popover has a copy button. The first AI row copies from the last game, any other AI row copies from the AI row above it, and a new side starts as the last AI row.</para>
/// <para>When to use: By the new-game screen and the commander popover.</para>
/// <para>Expected outcome: The reference's texts and rules, letter for letter.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class CommanderCopy
{
    /// <summary>Names a row.</summary>
    /// <remarks>
    /// <para>Purpose: The reference calls rows "You", "Opponent 1", "Opponent 2", or "Side 1", "Side 2" while observing.</para>
    /// <para>When to use: In the copy button's text.</para>
    /// <para>Expected outcome: The name, or an empty text for a row that does not exist.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The kind of each row, in order.</param>
    /// <param name="observeOnly">Whether every row is an AI side.</param>
    /// <param name="index">The row's index from zero.</param>
    /// <returns>The row's name.</returns>
    public static string RowLabel(ImmutableArray<SeatKind> kinds, bool observeOnly, int index)
    {
        if (index < 0 || index >= kinds.Length)
        {
            return string.Empty;
        }

        if (observeOnly)
        {
            return $"Side {index + 1}";
        }

        return kinds[index] == SeatKind.Human ? "You" : $"Opponent {kinds.Take(index + 1).Count(kind => kind == SeatKind.Ai)}";
    }

    /// <summary>Finds the AI row above another.</summary>
    /// <remarks>
    /// <para>Purpose: A row copies from the nearest AI row above it.</para>
    /// <para>When to use: By <see cref="ButtonFor"/> and the copy itself.</para>
    /// <para>Expected outcome: That row's index, or null for a human row, a bad index and the first AI row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The kind of each row, in order.</param>
    /// <param name="index">The row's index from zero.</param>
    /// <returns>The index above, or null.</returns>
    public static int? PreviousAiRow(ImmutableArray<SeatKind> kinds, int index)
    {
        if (index < 0 || index >= kinds.Length || kinds[index] != SeatKind.Ai)
        {
            return null;
        }

        for (int cursor = index - 1; cursor >= 0; cursor--)
        {
            if (kinds[cursor] == SeatKind.Ai)
            {
                return cursor;
            }
        }

        return null;
    }

    /// <summary>Says what the copy button shows for a row.</summary>
    /// <remarks>
    /// <para>Purpose: "No previous game" while there is none, "Copy from Last Game (Opponent 1)" for the first AI row, and "Copy from Opponent 2" for the others.</para>
    /// <para>When to use: When a commander popover opens.</para>
    /// <para>Expected outcome: The button, or null for a human row and a bad index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kinds">The kind of each row, in order.</param>
    /// <param name="observeOnly">Whether every row is an AI side.</param>
    /// <param name="index">The row's index from zero.</param>
    /// <param name="hasPreviousGame">Whether a game was started before.</param>
    /// <returns>The button, or null.</returns>
    public static CopyButton? ButtonFor(ImmutableArray<SeatKind> kinds, bool observeOnly, int index, bool hasPreviousGame)
    {
        if (index < 0 || index >= kinds.Length || kinds[index] != SeatKind.Ai)
        {
            return null;
        }

        if (PreviousAiRow(kinds, index) is not { } previous)
        {
            return hasPreviousGame
                ? new CopyButton($"Copy from Last Game ({RowLabel(kinds, observeOnly, index)})", false, CopySource.PreviousGame)
                : new CopyButton("No previous game", true, CopySource.PreviousGame);
        }

        return new CopyButton($"Copy from {RowLabel(kinds, observeOnly, previous)}", false, CopySource.PreviousOpponent);
    }

    /// <summary>Copies a commander and keeps the nickname of the row it goes to.</summary>
    /// <remarks>
    /// <para>Purpose: A copy brings the model, effort, provider and doctrine, but each side keeps its own name.</para>
    /// <para>When to use: When the copy button is pressed.</para>
    /// <para>Expected outcome: The copied choice with the current nickname, or an empty one when there is no current choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="copied">The commander to copy.</param>
    /// <param name="current">The commander of the row that is copied to.</param>
    /// <returns>The new choice.</returns>
    public static CommanderChoice KeepingNickname(CommanderChoice copied, CommanderChoice? current)
    {
        ArgumentNullException.ThrowIfNull(copied);
        return copied with { Nickname = current?.Nickname ?? string.Empty };
    }

    /// <summary>Gives the commander of a side that was just added.</summary>
    /// <remarks>
    /// <para>Purpose: A new side starts as the last AI row, or as the starting commander when there is none. Its nickname is left empty for the screen to fill with the new home's short name.</para>
    /// <para>When to use: When Add another opponent is pressed.</para>
    /// <para>Expected outcome: The model, effort, provider and doctrine of the source.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="lastAi">The commander of the last AI row, or null.</param>
    /// <param name="starting">The commander that a row starts with.</param>
    /// <returns>The new side's commander.</returns>
    public static CommanderChoice ForNewSide(CommanderChoice? lastAi, CommanderChoice starting)
    {
        ArgumentNullException.ThrowIfNull(starting);
        return (lastAi ?? starting) with { Nickname = string.Empty };
    }
}
