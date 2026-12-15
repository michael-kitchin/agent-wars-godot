namespace AgentWars.Presentation.Tooltips;

/// <summary>Words the reason why the pointer's order is blocked.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>orderPreviewBlockingCopy.ts</c>: a march, a ferry, a ranged attack, an air strike or a missile launch that cannot be given shows a short Blocked line, so the player need not give it to learn why.</para>
/// <para>When to use: On the refusal of the order that a double-click would give.</para>
/// <para>Expected outcome: A tip that reads Blocked, then the reason, or null when the reason has no wording.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class OrderBlockTip
{
    /// <summary>The words before every reason.</summary>
    private const string Prefix = "Blocked:";

    /// <summary>The reason that a missing route or an unknown cause gets.</summary>
    private const string Unreachable = "Unreachable";

    /// <summary>Words a refused march or ferry.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain's name is the reason when a land unit has no land mass at the hex or a ship cannot berth there. Every other missing route is Unreachable, and a ferry names its range or its airport.</para>
    /// <para>When to use: On the refusal of a march or a ferry.</para>
    /// <para>Expected outcome: The reason after Blocked, or null when the text is empty or means nothing to a player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="refusal">The refusal text.</param>
    /// <param name="hoveredTerrain">The title-case terrain of the hovered hex, or null when it has none.</param>
    public static string? ForMarch(string? refusal, string? hoveredTerrain)
    {
        if (string.IsNullOrEmpty(refusal))
        {
            return null;
        }

        switch (AgentWars.Core.Movement.RouteRefusals.Classify(refusal))
        {
            case AgentWars.Core.Movement.RouteRefusalKind.Terrain:
                return hoveredTerrain ?? Unreachable;
            case AgentWars.Core.Movement.RouteRefusalKind.Unreachable:
                return Unreachable;
            default:
                break;
        }

        string low = refusal.ToLowerInvariant();
        if (low.Contains("unavailable", StringComparison.Ordinal) || low.Contains("no selected units", StringComparison.Ordinal))
        {
            return null;
        }

        if (low.Contains("out of range", StringComparison.Ordinal) || low.Contains("out of ferry range", StringComparison.Ordinal) || low.Contains("within ferry range", StringComparison.Ordinal))
        {
            return "Range";
        }

        return low.Contains("controlled by unit owner", StringComparison.Ordinal)
            || low.Contains("intact airport", StringComparison.Ordinal)
            || low.Contains("airport is not intact", StringComparison.Ordinal)
            ? "Invalid"
            : null;
    }

    /// <summary>Words a refused ranged attack.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>blockingHoverMessageFromRangedReason</c>.</para>
    /// <para>When to use: On the refusal of a ranged attack.</para>
    /// <para>Expected outcome: Range, Mountain or No Target, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The refusal text.</param>
    public static string? ForRanged(string? reason)
    {
        string low = (reason ?? string.Empty).ToLowerInvariant();
        if (low.Contains("out of range", StringComparison.Ordinal) || low.Contains("out of ferry range", StringComparison.Ordinal))
        {
            return "Range";
        }

        if (low.Contains("line of sight blocked", StringComparison.Ordinal) || low.Contains("blocked by mountains", StringComparison.Ordinal))
        {
            return "Mountain";
        }

        return low.Contains("no enemy", StringComparison.Ordinal) || low.Contains("no eligible", StringComparison.Ordinal) ? "No Target" : null;
    }

    /// <summary>Words a refused air strike.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>blockingHoverMessageFromAirStrikeReason</c>, without the tactical cases.</para>
    /// <para>When to use: On the refusal of an air strike or an air drop.</para>
    /// <para>Expected outcome: A short reason for each kind of failure, and Cannot strike here for any other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The refusal text.</param>
    public static string? ForAirStrike(string? reason)
    {
        string raw = (reason ?? string.Empty).Trim();
        if (raw.Length == 0)
        {
            return null;
        }

        string tail = StripUnitLabel(raw).ToLowerInvariant();
        string all = raw.ToLowerInvariant();
        if (tail.Contains("target out of range", StringComparison.Ordinal) || all.Contains("target out of range", StringComparison.Ordinal))
        {
            return "Range";
        }

        (string Needle, string Message)[] known =
        [
            ("must be based at an intact airport", "No base airport"),
            ("based at an intact airport to strike", "No base airport"),
            ("only air units can strike", "Not an air unit"),
            ("no enemy units", "No enemies at target"),
            ("no urban infrastructure", "No urban at target"),
            ("target hex has no airport", "No airport at target"),
            ("target hex has no seaport", "No seaport at target"),
            ("not on map", "Hex not on map"),
            ("only air units can execute strikes", "Not an air unit"),
            ("must belong to", "Wrong owner"),
        ];
        foreach ((string needle, string message) in known)
        {
            if (tail.Contains(needle, StringComparison.Ordinal))
            {
                return message;
            }
        }

        return "Cannot strike here";
    }

    /// <summary>Words a refused missile launch.</summary>
    /// <remarks>
    /// <para>Purpose: Electron shows a missile's reason as the rules wrote it.</para>
    /// <para>When to use: On the refusal of a missile launch.</para>
    /// <para>Expected outcome: The reason without the unit's name, or null for an empty one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The refusal text.</param>
    public static string? ForMissile(string? reason) => string.IsNullOrWhiteSpace(reason) ? null : StripUnitLabel(reason.Trim());

    /// <summary>Draws a reason as a tip.</summary>
    /// <remarks>
    /// <para>Purpose: Blocked is bold, and a terrain word has its chip.</para>
    /// <para>When to use: After one of the wording methods found a reason.</para>
    /// <para>Expected outcome: A one-line tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason after Blocked.</param>
    public static TipText Tip(string reason)
    {
        ArgumentNullException.ThrowIfNull(reason);
        return TipText.Of([new TipRun(Prefix, TipRunStyle.Bold), new TipRun(" "), .. OrderTipLabels.List(reason.Split(", "))]);
    }

    /// <summary>Removes the leading unit label of a grouped refusal.</summary>
    /// <remarks>
    /// <para>Purpose: Grouped checks start with the unit's name, which says nothing about the cause.</para>
    /// <para>When to use: Before a reason is matched or shown.</para>
    /// <para>Expected outcome: The text after the first colon and space, or the whole text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The refusal text.</param>
    private static string StripUnitLabel(string reason)
    {
        int colon = reason.IndexOf(": ", StringComparison.Ordinal);
        return colon > 0 && !reason[..colon].Contains(':', StringComparison.Ordinal) && reason[(colon + 2)..].Trim().Length > 0 ? reason[(colon + 2)..].Trim() : reason;
    }
}
