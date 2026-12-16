namespace AgentWars.Presentation.Forces;

/// <summary>How the Forces tab orders the rows inside each group.</summary>
/// <remarks>
/// <para>Purpose: Groups always stay by unit type, and this orders what is inside them.</para>
/// <para>When to use: By the Forces tab's sort button and <see cref="ForcesTabModel"/>.</para>
/// <para>Expected outcome: Type is the default.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum ForcesSort
{
    /// <summary>By unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: The default order, which the sort button names Type because the groups follow the type.</para>
    /// <para>When to use: Chosen at the start and from the sort button.</para>
    /// <para>Expected outcome: Rows in unit ID order inside each group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Type,

    /// <summary>By hex code, then unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Puts units on the same hex together.</para>
    /// <para>When to use: Chosen from the sort button.</para>
    /// <para>Expected outcome: Rows by hex code, then unit ID, inside each group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Hex,

    /// <summary>By status kind, then unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: Puts units that do the same kind of thing together.</para>
    /// <para>When to use: Chosen from the sort button.</para>
    /// <para>Expected outcome: Rows by status kind, then unit ID, inside each group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    Status,
}
