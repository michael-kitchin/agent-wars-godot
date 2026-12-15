namespace AgentWars.Presentation.Names;

/// <summary>The six kinds of place name that the name pack holds.</summary>
/// <remarks>
/// <para>Purpose: Port of <c>MapLabelKind</c>. The order of the members is the order in which names are placed and painted (<c>KIND_ORDER</c> of the reference), so comparing two kinds compares their draw order.</para>
/// <para>When to use: Wherever a name's kind decides its rules, size, color or order.</para>
/// <para>Expected outcome: One member for each kind of the pack.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum PlaceNameKind
{
    /// <summary>A continent, such as Europe.</summary>
    /// <remarks>
    /// <para>Purpose: The broadest land name, shown from the widest zoom.</para>
    /// <para>When to use: For features of kind <c>continent</c>.</para>
    /// <para>Expected outcome: Placed first.</para>
    /// </remarks>
    Continent,

    /// <summary>A country.</summary>
    /// <remarks>
    /// <para>Purpose: Shown from the country zoom on, and in the detail view.</para>
    /// <para>When to use: For features of kind <c>country</c>.</para>
    /// <para>Expected outcome: Placed after continents.</para>
    /// </remarks>
    Country,

    /// <summary>A state or province.</summary>
    /// <remarks>
    /// <para>Purpose: Shown in the detail view when its area is large enough on the screen.</para>
    /// <para>When to use: For features of kind <c>state</c>.</para>
    /// <para>Expected outcome: Placed after countries, and painted over them.</para>
    /// </remarks>
    State,

    /// <summary>An ocean.</summary>
    /// <remarks>
    /// <para>Purpose: The broadest water name.</para>
    /// <para>When to use: For features of kind <c>ocean</c>.</para>
    /// <para>Expected outcome: Placed with the water names, after the land names.</para>
    /// </remarks>
    Ocean,

    /// <summary>A large sea or gulf.</summary>
    /// <remarks>
    /// <para>Purpose: Water that is shown from the country zoom on and in the detail view.</para>
    /// <para>When to use: For features of kind <c>major_water</c>.</para>
    /// <para>Expected outcome: Placed after oceans.</para>
    /// </remarks>
    MajorWater,

    /// <summary>A small water, such as a strait or a bay.</summary>
    /// <remarks>
    /// <para>Purpose: Water that is shown in the detail view only.</para>
    /// <para>When to use: For features of kind <c>minor_water</c>.</para>
    /// <para>Expected outcome: Placed last.</para>
    /// </remarks>
    MinorWater,
}
