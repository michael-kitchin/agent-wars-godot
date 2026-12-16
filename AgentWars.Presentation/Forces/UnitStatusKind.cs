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
    /// <summary>Not embarked, nothing drafted, and no standing order or one holding on its own hex.</summary>
    Idle,

    /// <summary>On the way somewhere: a march, a ferry or a defend order that is not holding.</summary>
    Moving,

    /// <summary>Carried by another unit.</summary>
    Embarked,

    /// <summary>Holding by a Defend or Hold fire order.</summary>
    Holding,

    /// <summary>Firing, striking, launching, pursuing or patrolling.</summary>
    Acting,
}
