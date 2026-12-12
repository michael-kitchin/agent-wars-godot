namespace AgentWars.Core.Production;

/// <summary>What a hex can build.</summary>
/// <remarks>
/// <para>Purpose: Names the seven things a build queue can hold: five unit types, fortifications and credits.</para>
/// <para>When to use: In a build queue entry and as the item that a hex keeps building.</para>
/// <para>Expected outcome: One of seven values.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum QueueItem
{
    /// <summary>Infantry.</summary>
    /// <remarks>
    /// <para>Purpose: Builds an infantry unit.</para>
    /// <para>When to use: As a queue entry.</para>
    /// <para>Expected outcome: A new infantry unit when its points are paid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Infantry,

    /// <summary>Armor.</summary>
    /// <remarks>
    /// <para>Purpose: Builds an armor unit.</para>
    /// <para>When to use: As a queue entry.</para>
    /// <para>Expected outcome: A new armor unit when its points are paid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Armor,

    /// <summary>Ship.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a naval unit, which needs sea access.</para>
    /// <para>When to use: As a queue entry.</para>
    /// <para>Expected outcome: A new naval unit when its points are paid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Naval,

    /// <summary>Aircraft.</summary>
    /// <remarks>
    /// <para>Purpose: Builds an air unit.</para>
    /// <para>When to use: As a queue entry.</para>
    /// <para>Expected outcome: A new air unit when its points are paid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Air,

    /// <summary>Missile.</summary>
    /// <remarks>
    /// <para>Purpose: Builds a missile.</para>
    /// <para>When to use: As a queue entry.</para>
    /// <para>Expected outcome: A new missile when its points are paid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Missile,

    /// <summary>Fortification.</summary>
    /// <remarks>
    /// <para>Purpose: Fortifies one urban tactical cell of the hex.</para>
    /// <para>When to use: As a queue entry.</para>
    /// <para>Expected outcome: One more fortified cell when its points are paid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Fortification,

    /// <summary>Credits.</summary>
    /// <remarks>
    /// <para>Purpose: Turns production points into credits for the seat.</para>
    /// <para>When to use: As a queue entry.</para>
    /// <para>Expected outcome: Credits for the seat when its points are paid.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Credits,
}
