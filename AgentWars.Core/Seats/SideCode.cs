using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Seats;

/// <summary>The short code of a side in unit IDs and AI prompts, <c>h1</c> to <c>h6</c> or <c>a1</c> to <c>a6</c>.</summary>
/// <remarks>
/// <para>Purpose: Names a side by its kind and by its number among the sides of that kind. A seat that a stand-in takes over keeps its code, so a match stores the codes and never works them out again.</para>
/// <para>When to use: Make the codes of a new match with <see cref="ForSeats"/>.</para>
/// <para>Expected outcome: A value that compares by kind and number and prints as <c>h1</c> and so on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct SideCode
{
    /// <summary>Makes a side code.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps every code inside the range that the port supports.</para>
    /// <para>When to use: When building codes by hand, for a test or a parser.</para>
    /// <para>Expected outcome: A code with the given kind and number.</para>
    /// </remarks>
    /// <param name="kind">Human for <c>h</c>, AI for <c>a</c>.</param>
    /// <param name="number">The number among sides of that kind, from 1 to 6.</param>
    /// <exception cref="ArgumentOutOfRangeException">The number is outside 1 to 6.</exception>
    public SideCode(SeatKind kind, int number)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(number, SeatList.MaxSeats);
        Kind = kind;
        Number = number;
    }

    /// <summary>Whether the side is a human or an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the letter of the code.</para>
    /// <para>When to use: When printing or ordering codes.</para>
    /// <para>Expected outcome: The kind given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public SeatKind Kind { get; }

    /// <summary>The number among sides of the same kind, from 1 to 6.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the digit of the code.</para>
    /// <para>When to use: When printing or ordering codes.</para>
    /// <para>Expected outcome: The number given to the constructor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Number { get; }

    /// <summary>The letter of the code, <c>h</c> or <c>a</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Lets ID printing and ordering share one letter rule.</para>
    /// <para>When to use: When printing or ordering codes.</para>
    /// <para>Expected outcome: <c>h</c> for a human, <c>a</c> for an AI.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public char Letter => Kind == SeatKind.Human ? 'h' : 'a';

    /// <summary>Numbers each kind of seat in seat order.</summary>
    /// <remarks>
    /// <para>Purpose: Gives <c>human, ai, human</c> the codes <c>h1, a1, h2</c>.</para>
    /// <para>When to use: When a new match is created.</para>
    /// <para>Expected outcome: One code for each kind, in the same order.</para>
    /// </remarks>
    /// <param name="kinds">The kind of each seat, in seat order.</param>
    /// <exception cref="ArgumentOutOfRangeException">More than six seats of one kind.</exception>
    public static ImmutableArray<SideCode> ForSeats(IReadOnlyList<SeatKind> kinds)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        GameLog.Debug("Numbering the side codes of {0} seats", kinds.Count);
        var counts = new Dictionary<SeatKind, int>();
        ImmutableArray<SideCode>.Builder codes = ImmutableArray.CreateBuilder<SideCode>(kinds.Count);
        foreach (SeatKind kind in kinds)
        {
            int number = counts.GetValueOrDefault(kind) + 1;
            counts[kind] = number;
            codes.Add(new SideCode(kind, number));
        }

        return codes.MoveToImmutable();
    }

    /// <summary>Prints the code as <c>h1</c> and so on.</summary>
    /// <returns>The letter and the number.</returns>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Letter}{Number}");
}
