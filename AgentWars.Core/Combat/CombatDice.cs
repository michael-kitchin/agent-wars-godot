using AgentWars.Core.Randomness;

namespace AgentWars.Core.Combat;

/// <summary>Rolls the dice of one turn's combat from its one random stream.</summary>
/// <remarks>
/// <para>Purpose: A roll is the floor of the next value times 20, plus 1, and a hit is a roll at or below the number. The raw value is kept for picks.</para>
/// <para>When to use: By the combat ledger of a turn.</para>
/// <para>Expected outcome: Every draw comes from the one source, in the order of the reference.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="source">The turn's combat stream.</param>
internal sealed class CombatDice(IRandomSource source)
{
    /// <summary>The number of values drawn so far.</summary>
    /// <remarks>
    /// <para>Purpose: A turn that pauses before melee resumes its stream after this many draws.</para>
    /// <para>When to use: When the turn pauses.</para>
    /// <para>Expected outcome: The count of <see cref="Next"/> and <see cref="Roll"/> calls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Drawn { get; private set; }

    /// <summary>Draws the next raw value in the range 0 up to 1.</summary>
    /// <remarks>
    /// <para>Purpose: Used for picks, such as which fortified cell is lost.</para>
    /// <para>When to use: Whenever the reference draws without rolling a die.</para>
    /// <para>Expected outcome: The next value of the stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double Next()
    {
        Drawn++;
        return source.NextDouble();
    }

    /// <summary>Rolls one die.</summary>
    /// <remarks>
    /// <para>Purpose: Draws one value and turns it into a face from 1 to 20.</para>
    /// <para>When to use: For every attack roll.</para>
    /// <para>Expected outcome: The face and the raw value it came from.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (int Face, double Value) Roll()
    {
        Drawn++;
        double value = source.NextDouble();
        return ((int)Math.Floor(value * CombatValues.DieSides) + 1, value);
    }
}
