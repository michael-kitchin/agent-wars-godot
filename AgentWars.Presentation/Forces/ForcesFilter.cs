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
    All,

    /// <summary>Units whose status kind is Idle.</summary>
    Idle,

    /// <summary>Units whose status kind is Moving.</summary>
    Moving,

    /// <summary>Units whose status kind is Embarked.</summary>
    Embarked,

    /// <summary>Hired units.</summary>
    Mercenary,
}
