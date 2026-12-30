namespace AgentWars.Core.Randomness;

/// <summary>What one random number generator decides.</summary>
/// <remarks>
/// <para>Purpose: Names each stream of random numbers, so a replay can check that a draw belongs to the rule that owns it.</para>
/// <para>When to use: Passed in a <see cref="RandomSequence"/> whenever a rule opens a generator.</para>
/// <para>Expected outcome: One of the eight reference purposes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RandomPurpose
{
    /// <summary>Combat rolls.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the generator that resolves battles.</para>
    /// <para>When to use: When a battle is resolved.</para>
    /// <para>Expected outcome: A seeded stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Combat,

    /// <summary>The head-on contact roll between two moving units.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the generator that picks who is hit first.</para>
    /// <para>When to use: When two units meet head on.</para>
    /// <para>Expected outcome: A seeded stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HeadOnContact,

    /// <summary>Fortification placement.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the generator that places fortifications.</para>
    /// <para>When to use: When fortified positions are placed.</para>
    /// <para>Expected outcome: A seeded stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    FortificationPlacement,

    /// <summary>The order in which mercenaries are hired.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the generator that orders competing mercenary hires.</para>
    /// <para>When to use: When mercenary hires are resolved.</para>
    /// <para>Expected outcome: A seeded stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MercenaryOrder,

    /// <summary>The random doctrine of an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the generator that picks a doctrine for a seat that asked for a random one.</para>
    /// <para>When to use: When a match is created.</para>
    /// <para>Expected outcome: A seeded stream, one for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Doctrine,

    /// <summary>Placement of units inside a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the generator that places units in a battle area.</para>
    /// <para>When to use: When a battle starts.</para>
    /// <para>Expected outcome: A seeded stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BattlePlacement,

    /// <summary>The seed of a new match, when the request has none.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the one unseeded generator that starts a match.</para>
    /// <para>When to use: When a match is created without a seed.</para>
    /// <para>Expected outcome: An unseeded stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    GameSeed,

    /// <summary>The limits on agreements between sides.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the generator that sets how many agreements a side may hold.</para>
    /// <para>When to use: When agreement limits are drawn.</para>
    /// <para>Expected outcome: An unseeded stream.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AgreementLimits,

    /// <summary>The rolls of weather attrition.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the generator that decides which units the weather wears down, apart from the combat dice.</para>
    /// <para>When to use: At the end of a turn with step losses on and a unit exposed to the weather.</para>
    /// <para>Expected outcome: A seeded stream, one for each turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    WeatherAttrition,
}
