using System.Collections.Immutable;
using AgentWars.Core.Losses;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Presentation.Reports;

/// <summary>Keeps where each unit came from, so a unit in a report has its flag.</summary>
/// <remarks>
/// <para>Purpose: A lost unit is gone from the view that reports it, so its flag comes from the views before and from the birth records that the host sends beside a view. The records also name casualties that no view ever showed, such as the units of a match that was loaded, which the client had not watched before.</para>
/// <para>When to use: Once for each played match. Note every view and every list of birth records, then ask for a unit's code.</para>
/// <para>Expected outcome: A code for each unit that a view or a record named, and none for any other.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitOriginLedger
{
    /// <summary>The origin code of each unit that was named.</summary>
    private readonly Dictionary<UnitId, string?> _origins = [];

    /// <summary>Notes the origin of every unit in a view.</summary>
    /// <param name="view">The view, or null.</param>
    public void Note(MatchView? view)
    {
        if (view is null)
        {
            return;
        }

        foreach (OwnUnit unit in view.Own.Units)
        {
            _origins[unit.Id] = unit.OriginCode;
        }

        foreach (SeenUnit unit in view.OtherUnits)
        {
            _origins[unit.Id] = unit.OriginCode;
        }
    }

    /// <summary>Notes the origin that the host's birth records give.</summary>
    /// <remarks>
    /// <para>Purpose: A casualty of the last turn has a record even when the client never saw the unit.</para>
    /// <para>When to use: For each view that arrives, before its turn summary is made.</para>
    /// <para>Expected outcome: A record with a code sets that unit's code. A record without one leaves what is known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="births">The records, or the default array.</param>
    public void Note(ImmutableArray<UnitBirth> births)
    {
        if (births.IsDefaultOrEmpty)
        {
            return;
        }

        foreach (UnitBirth birth in births.Where(birth => birth.OriginCode is not null))
        {
            _origins[birth.Unit] = birth.OriginCode;
        }
    }

    /// <summary>Gives the origin code of a unit, or of the parent of a sub-unit lost in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's loss lines name a sub-unit by the id that <see cref="TacticalLossIds.Encode"/> gives it, and a sub-unit was raised where its parent was, so a beat report shows the parent's flag.</para>
    /// <para>When to use: As the lookup of <see cref="ReportText.WithOrigins"/>, for a turn's report and a beat's.</para>
    /// <para>Expected outcome: The unit's own code when it is known, else the parent's code when the id is a sub-unit's, else null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit, or the encoded id of a sub-unit.</param>
    /// <returns>The code, or null when none is known.</returns>
    public string? OriginOf(UnitId unit) =>
        _origins.TryGetValue(unit, out string? code) ? code : TacticalLossIds.Decode(unit) is { } sub ? _origins.GetValueOrDefault(sub.Parent) : null;
}
