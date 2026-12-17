using AgentWars.Core.Logging;

namespace AgentWars.Core.Talk;

/// <summary>One side that a seat holds automatic fire against, with what the game knows about it.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>HoldAutomaticFireAgainstSide</c> of the reference, with the shots of a battle's last beat.</para>
/// <para>When to use: By <see cref="HoldFireText.Build"/>.</para>
/// <para>Expected outcome: A label, a code and the turn on which that side last destroyed units of the seat since it was listed, if it did.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Label">The side's name.</param>
/// <param name="Code">The side's code.</param>
/// <param name="StruckSinceListedTurn">The turn of its latest ranged, air or missile attack on the seat since the listing, or null.</param>
/// <param name="ShotsLastBeat">The attack shots the game counted from it last beat in a battle, or null elsewhere.</param>
public sealed record HoldFireSide(string Label, string Code, int? StruckSinceListedTurn, int? ShotsLastBeat = null);

/// <summary>The text of the list of sides that a seat holds automatic fire against.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>holdAutomaticFireAgainstText.ts</c>.</para>
/// <para>When to use: By the Side Records section, the Messages section and the talk prompt.</para>
/// <para>Expected outcome: One line that names the listed sides, then one line for each of them that attacked since it was listed. Null when the list is empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HoldFireText
{
    /// <summary>Writes the text for a list of sides.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildHoldAutomaticFireAgainstText</c>.</para>
    /// <para>When to use: When a prompt shows the stored list.</para>
    /// <para>Expected outcome: The text, or null for an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="spared">The listed sides, in the order to show.</param>
    public static string? Build(IReadOnlyList<HoldFireSide> spared)
    {
        ArgumentNullException.ThrowIfNull(spared);
        GameLog.Trace("Writing the hold fire text for {0} sides", spared.Count);
        if (spared.Count == 0)
        {
            return null;
        }

        static string Name(HoldFireSide side) => $"{side.Label} ({side.Code})";
        return string.Join('\n',
        [
            $"Holding automatic fire: your units do not fire on their own at {string.Join(", ", spared.Select(Name))}. They still return fire, and an attack you order against a listed side still fires. Change the list with \"holdAutomaticFireAgainst\" in your orders reply.",
            .. spared.Where(side => side.ShotsLastBeat is > 0).Select(side => $"{Name(side)} is on this list. Attack shots the game counted from it last beat: {side.ShotsLastBeat}."),
            .. spared.Where(side => side.StruckSinceListedTurn is not null).Select(side => $"{Name(side)} is on this list, and the game's record shows its ranged, air, or missile attacks destroyed units of yours since you listed it, last on turn {side.StruckSinceListedTurn}."),
        ]);
    }
}
