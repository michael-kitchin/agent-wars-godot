using AgentWars.Core.Logging;

namespace AgentWars.Core.Units;

/// <summary>The most units of each type that one side may have.</summary>
/// <remarks>
/// <para>Purpose: Holds the caps of the reference's <c>MAX_UNITS_PER_TYPE</c>, scaled by the match size.</para>
/// <para>When to use: Look up a cap with <see cref="For"/>, and make the table for a size with <see cref="ForSize"/>.</para>
/// <para>Expected outcome: Small is 12, 8, 8, 6 and 2. Medium doubles it and large triples it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Infantry">The cap on infantry.</param>
/// <param name="Armor">The cap on armor.</param>
/// <param name="Naval">The cap on naval units.</param>
/// <param name="Air">The cap on air units.</param>
/// <param name="Missile">The cap on missiles.</param>
public sealed record UnitCaps(int Infantry, int Armor, int Naval, int Air, int Missile)
{
    /// <summary>The caps of the small size, which the other sizes multiply.</summary>
    /// <remarks>
    /// <para>Purpose: The one place the baseline numbers are written.</para>
    /// <para>When to use: By <see cref="ForSize"/>.</para>
    /// <para>Expected outcome: 12, 8, 8, 6 and 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitCaps Baseline = new(12, 8, 8, 6, 2);

    /// <summary>Looks up the cap of one unit type.</summary>
    /// <remarks>
    /// <para>Purpose: Lets rules ask by type instead of by property.</para>
    /// <para>When to use: When trimming or checking a side's unit count.</para>
    /// <para>Expected outcome: The cap for the type.</para>
    /// </remarks>
    /// <param name="type">The unit type.</param>
    /// <exception cref="ArgumentOutOfRangeException">The type is not one of the five.</exception>
    public int For(UnitType type)
    {
        GameLog.Trace("Looking up the cap of {0}", type);
        return type switch
        {
            UnitType.Infantry => Infantry,
            UnitType.Armor => Armor,
            UnitType.Naval => Naval,
            UnitType.Air => Air,
            UnitType.Missile => Missile,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not a unit type."),
        };
    }

    /// <summary>Gives the factor of a game size.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>GAME_SIZE_MULTIPLIER</c>: small 1, medium 2 and large 3. The unit caps and the operation slots scale with it.</para>
    /// <para>When to use: When a limit grows with the game size.</para>
    /// <para>Expected outcome: 1, 2 or 3.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a size.</para>
    /// </remarks>
    /// <param name="size">The game size.</param>
    public static int Multiplier(GameSize size) => size switch
    {
        GameSize.Small => 1,
        GameSize.Medium => 2,
        GameSize.Large => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(size), size, "Not a game size."),
    };

    /// <summary>Makes the caps for a match size.</summary>
    /// <remarks>
    /// <para>Purpose: Multiplies the baseline by 1, 2 or 3.</para>
    /// <para>When to use: When a match is created.</para>
    /// <para>Expected outcome: The scaled caps.</para>
    /// </remarks>
    /// <param name="size">The match size.</param>
    /// <exception cref="ArgumentOutOfRangeException">The size is not one of the three.</exception>
    public static UnitCaps ForSize(GameSize size)
    {
        GameLog.Trace("Looking up the unit caps of {0}", size);
        int factor = Multiplier(size);
        return new UnitCaps(
            Baseline.Infantry * factor, Baseline.Armor * factor, Baseline.Naval * factor, Baseline.Air * factor, Baseline.Missile * factor);
    }
}
