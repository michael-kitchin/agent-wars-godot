namespace AgentWars.Presentation.Forces;

/// <summary>What kind of status a unit has on the Forces tab.</summary>
/// <remarks>
/// <para>Purpose: Sorts statuses, and drives the Idle, Moving and Embarked filters. The order of the values is the Status sort order.</para>
/// <para>When to use: In <see cref="UnitStatus"/>.</para>
/// <para>Expected outcome: Exactly one kind for each unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum UnitStatusKind
{
    /// <summary>Not embarked, nothing drafted, and no standing order or one holding on its own hex that is not Defend or Hold fire.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the units that Next idle unit and the Idle filter find.</para>
    /// <para>When to use: Given by the status table when no other rule matches.</para>
    /// <para>Expected outcome: The row shows in amber and joins the idle ring.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Idle,

    /// <summary>On the way somewhere: a march, a ferry or a defend order that is not holding.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the units the Moving filter finds.</para>
    /// <para>When to use: Given by the status table to a drafted ferry, and to a march or defend order on its way.</para>
    /// <para>Expected outcome: The row counts under Moving.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Moving,

    /// <summary>Carried by another unit.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the units the Embarked filter finds.</para>
    /// <para>When to use: Given by the status table before any other rule.</para>
    /// <para>Expected outcome: The row counts under Embarked and selects nothing when pressed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Embarked,

    /// <summary>Holding by a Defend or Hold fire order.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a unit that was told to stay out of the idle ring.</para>
    /// <para>When to use: Given by the status table to Defend and Hold fire.</para>
    /// <para>Expected outcome: The row names its order and is not idle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Holding,

    /// <summary>Firing, striking, launching, pursuing or patrolling.</summary>
    /// <remarks>
    /// <para>Purpose: Marks a unit that has something to do this turn or every turn.</para>
    /// <para>When to use: Given by the status table to drafted fire, strikes, drops and launches, and to pursuit and patrol orders.</para>
    /// <para>Expected outcome: The row is neither idle nor moving.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Acting,
}
