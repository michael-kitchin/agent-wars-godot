using AgentWars.Core.Battles;
using AgentWars.Core.Units;

namespace AgentWars.Core.Losses;

/// <summary>Carries a battle sub-unit's ID through the loss rules, which key every row by <see cref="UnitId"/>.</summary>
/// <remarks>
/// <para>Purpose: The reference keys a loss by a text ID, and a battle's IDs name a sub-unit, such as <c>h1-i3-s6</c>. The port keys strategic losses by <see cref="UnitId"/>, so a sub-unit becomes a stand-in whose ordinal holds the parent's ordinal times a thousand plus the slot.</para>
/// <para>When to use: When a battle beat's losses are sorted and attributed, and when a battle loss note is written or read.</para>
/// <para>Expected outcome: A stand-in must never reach a text or a strategic rule as it is. Its text form comes from <see cref="TextOf"/>.</para>
/// <para>Exceptions: A slot of a thousand or more cannot be carried and throws.</para>
/// </remarks>
public static class TacticalLossIds
{
    /// <summary>The number of slots a parent can have inside a stand-in.</summary>
    /// <remarks>
    /// <para>Purpose: Splits the ordinal of a stand-in into the parent's ordinal and the slot.</para>
    /// <para>When to use: By <see cref="Encode"/> and <see cref="Decode"/> only.</para>
    /// <para>Expected outcome: 1000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int SlotsPerParent = 1000;

    /// <summary>Gives the stand-in of a sub-unit.</summary>
    /// <remarks>
    /// <para>Purpose: See the type.</para>
    /// <para>When to use: When a loss row names a sub-unit.</para>
    /// <para>Expected outcome: A unit ID of the parent's side and type that no strategic unit has.</para>
    /// <para>Exceptions: Throws <see cref="ArgumentOutOfRangeException"/> for a slot of a thousand or more.</para>
    /// </remarks>
    /// <param name="id">The sub-unit.</param>
    public static UnitId Encode(SubUnitId id)
    {
        if (id.Slot is < 1 or >= SlotsPerParent)
        {
            throw new ArgumentOutOfRangeException(nameof(id), id.Slot, "A slot is from 1 to 999.");
        }

        return new UnitId(id.Parent.Side, id.Parent.Type, checked((id.Parent.Ordinal * SlotsPerParent) + id.Slot));
    }

    /// <summary>Gives back the sub-unit of a stand-in.</summary>
    /// <remarks>
    /// <para>Purpose: The reverse of <see cref="Encode"/>.</para>
    /// <para>When to use: When a stand-in is written as text.</para>
    /// <para>Expected outcome: The sub-unit, or null for an ID that holds no slot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The stand-in.</param>
    public static SubUnitId? Decode(UnitId id) =>
        id.Ordinal >= SlotsPerParent && id.Ordinal % SlotsPerParent != 0
            ? new SubUnitId(new UnitId(id.Side, id.Type, id.Ordinal / SlotsPerParent), id.Ordinal % SlotsPerParent)
            : null;

    /// <summary>Gives the reference's text of a stand-in.</summary>
    /// <remarks>
    /// <para>Purpose: A battle loss note holds sub-unit IDs such as <c>h1-i3-s6</c>.</para>
    /// <para>When to use: As the ID writer of <see cref="LossSummaryJson"/> for a battle's losses.</para>
    /// <para>Expected outcome: The sub-unit's text, or the plain unit text for an ID that holds no slot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The stand-in.</param>
    public static string TextOf(UnitId id) => Decode(id)?.ToString() ?? id.ToString();

    /// <summary>Reads the stand-in of a sub-unit's text.</summary>
    /// <remarks>
    /// <para>Purpose: The reverse of <see cref="TextOf"/>.</para>
    /// <para>When to use: As the ID reader of <see cref="LossSummaryJson"/> for a battle's losses.</para>
    /// <para>Expected outcome: The stand-in, or null when the text names no sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, such as <c>h1-i3-s6</c>.</param>
    public static UnitId? ParseText(string? text) => SubUnitId.TryParse(text) is { } id ? Encode(id) : null;
}
