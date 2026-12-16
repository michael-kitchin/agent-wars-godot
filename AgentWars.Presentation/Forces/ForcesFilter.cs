namespace AgentWars.Presentation.Forces;

/// <summary>Which units the Forces tab lists.</summary>
/// <remarks>
/// <para>Purpose: Narrows the rows by status or by hire. One is chosen at a time.</para>
/// <para>When to use: By the Forces tab's filter row and <see cref="ForcesTabModel"/>.</para>
/// <para>Expected outcome: All shows every unit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ForcesFilter
{
    /// <summary>Every unit.</summary>
    /// <remarks>
    /// <para>Purpose: The tab's first view.</para>
    /// <para>When to use: Chosen at the start and by its button.</para>
    /// <para>Expected outcome: Every row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    All,

    /// <summary>Units whose status kind is Idle.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the units that wait for orders.</para>
    /// <para>When to use: Chosen by its button.</para>
    /// <para>Expected outcome: The rows whose status kind is Idle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Idle,

    /// <summary>Units whose status kind is Moving.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the units on the way somewhere.</para>
    /// <para>When to use: Chosen by its button.</para>
    /// <para>Expected outcome: The rows whose status kind is Moving.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Moving,

    /// <summary>Units whose status kind is Embarked.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the units that ride in another.</para>
    /// <para>When to use: Chosen by its button.</para>
    /// <para>Expected outcome: The rows whose status kind is Embarked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Embarked,

    /// <summary>Hired units.</summary>
    /// <remarks>
    /// <para>Purpose: Finds the hired units.</para>
    /// <para>When to use: Chosen by its button.</para>
    /// <para>Expected outcome: The rows of mercenaries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Mercenary,
}
