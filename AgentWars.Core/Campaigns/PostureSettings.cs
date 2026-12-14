using System.Collections.Immutable;
using AgentWars.Core.Operations;
using AgentWars.Core.State;

namespace AgentWars.Core.Campaigns;

/// <summary>The settings that one posture applies.</summary>
/// <remarks>
/// <para>Purpose: A decision reads a field and does not branch on the posture name.</para>
/// <para>When to use: Through <see cref="For"/> for the posture of a seat.</para>
/// <para>Expected outcome: The eight fields below, with overland equal to the constants that the decisions used before postures existed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record PostureSettings
{
    /// <summary>Share of the naval cap that Production Priorities still asks for.</summary>
    /// <remarks>
    /// <para>Purpose: Multiplies the naval cap inside the naval line.</para>
    /// <para>When to use: The naval condition of the production priorities.</para>
    /// <para>Expected outcome: 0.5 for overland, 1 for maritime.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double NavalPriorityCapShare { get; init; }

    /// <summary>Whether a missile line is still offered after one city has a missile queued.</summary>
    /// <remarks>
    /// <para>Purpose: True skips the global queued-missile gate and skips only the city that already has one queued.</para>
    /// <para>When to use: The missile branch of the production priorities.</para>
    /// <para>Expected outcome: True only for strangle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool MissilePriorityEveryCity { get; init; }

    /// <summary>Multiplier on the smallest city that Production Priorities will name for credits.</summary>
    /// <remarks>
    /// <para>Purpose: Multiplies the minimum urban hexes for each size, and the treasury ceiling uses that product.</para>
    /// <para>When to use: The credits branch of the production priorities.</para>
    /// <para>Expected outcome: 1, or 2 for strangle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int CreditsCityUrbanFactor { get; init; }

    /// <summary>Share of the ground units that a sea lift may take while a campaign plan exists.</summary>
    /// <remarks>
    /// <para>Purpose: Passed as the campaign share of the lift cap.</para>
    /// <para>When to use: The sea candidates of the operation menu.</para>
    /// <para>Expected outcome: 0.25, or 0.5 for maritime.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double LiftGroundShare { get; init; }

    /// <summary>Multiplier on how many air operations may be active.</summary>
    /// <remarks>
    /// <para>Purpose: Multiplies the operation slots for air only, and does not change how many air rows one menu shows.</para>
    /// <para>When to use: The operation slots and a named air launch.</para>
    /// <para>Expected outcome: 1, or 2 for blitz.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int AirOperationSlotFactor { get; init; }

    /// <summary>The order of land, sea and air rows after the menu budget is applied.</summary>
    /// <remarks>
    /// <para>Purpose: Each of the three methods appears once, and a method with no row is skipped.</para>
    /// <para>When to use: The end of the operation candidates of a seat.</para>
    /// <para>Expected outcome: Land, sea, air for overland and strangle, sea, air, land for maritime, and air, land, sea for blitz.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<OperationChoiceMethod> MenuMethodOrder { get; init; }

    /// <summary>How many defenders a sea objective may have and still count as clear for the engine's launch.</summary>
    /// <remarks>
    /// <para>Purpose: A land-free row counts when it is clear or has at most this many defenders.</para>
    /// <para>When to use: The offer clock and the launch of the turn advance.</para>
    /// <para>Expected outcome: 0, or 1 for blitz.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int EngineLaunchMaxDefenders { get; init; }

    /// <summary>Multiplier on how many ground units must be massed before the campaign assaults.</summary>
    /// <remarks>
    /// <para>Purpose: Turns into the threshold of the campaign resolve, the plan and the ready check.</para>
    /// <para>When to use: Whenever the assault threshold is computed.</para>
    /// <para>Expected outcome: 1, or 0.5 for blitz, which masses 3 instead of 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double CampaignAssaultFactor { get; init; }

    /// <summary>Returns the settings of a seat's posture.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>postureSettingsForSeat</c>: the stored posture, or the default for a seat with none.</para>
    /// <para>When to use: When a decision needs the settings of a seat.</para>
    /// <para>Expected outcome: The row for the seat's posture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    public static PostureSettings ForSeat(MatchSeat seat)
    {
        ArgumentNullException.ThrowIfNull(seat);
        return For(seat.Memory.Posture?.Posture ?? Postures.Default);
    }

    /// <summary>Returns the settings of one posture.</summary>
    /// <remarks>
    /// <para>Purpose: One table, so a decision reads a field and never branches on the name.</para>
    /// <para>When to use: When a decision needs the settings of a seat's posture.</para>
    /// <para>Expected outcome: The row for the posture. Overland repeats the constants that the decisions used before postures existed.</para>
    /// <para>Exceptions: <see cref="KeyNotFoundException"/> for a value that is not a posture.</para>
    /// </remarks>
    public static PostureSettings For(Posture posture) => posture switch
    {
        Posture.Overland => Overland,
        Posture.Maritime => Maritime,
        Posture.Strangle => Strangle,
        Posture.Blitz => Blitz,
        _ => throw new KeyNotFoundException("Unknown posture " + posture),
    };

    /// <summary>The settings of the overland posture.</summary>
    /// <remarks>
    /// <para>Purpose: The default, which matches the constants that existed before postures.</para>
    /// <para>When to use: As the default and through <see cref="For"/>.</para>
    /// <para>Expected outcome: Naval share 0.5, lift share 0.25 and every factor 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PostureSettings Overland { get; } = new()
    {
        NavalPriorityCapShare = 0.5,
        MissilePriorityEveryCity = false,
        CreditsCityUrbanFactor = 1,
        LiftGroundShare = 0.25,
        AirOperationSlotFactor = 1,
        MenuMethodOrder = [OperationChoiceMethod.Land, OperationChoiceMethod.Sea, OperationChoiceMethod.Air],
        EngineLaunchMaxDefenders = 0,
        CampaignAssaultFactor = 1,
    };

    /// <summary>The settings of the maritime posture.</summary>
    /// <remarks>
    /// <para>Purpose: Asks for the full naval cap and lets lifts take half the ground units.</para>
    /// <para>When to use: Through <see cref="For"/>.</para>
    /// <para>Expected outcome: Naval share 1, lift share 0.5 and sea first in the menu.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PostureSettings Maritime { get; } = Overland with
    {
        NavalPriorityCapShare = 1,
        LiftGroundShare = 0.5,
        MenuMethodOrder = [OperationChoiceMethod.Sea, OperationChoiceMethod.Air, OperationChoiceMethod.Land],
    };

    /// <summary>The settings of the strangle posture.</summary>
    /// <remarks>
    /// <para>Purpose: Offers a missile line for every city and asks more of a credits city.</para>
    /// <para>When to use: Through <see cref="For"/>.</para>
    /// <para>Expected outcome: Missile line for every city and a credits factor of 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PostureSettings Strangle { get; } = Overland with
    {
        MissilePriorityEveryCity = true,
        CreditsCityUrbanFactor = 2,
    };

    /// <summary>The settings of the blitz posture.</summary>
    /// <remarks>
    /// <para>Purpose: Doubles the air operations, accepts one defender and masses half the force.</para>
    /// <para>When to use: Through <see cref="For"/>.</para>
    /// <para>Expected outcome: Air factor 2, one defender and an assault factor of 0.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static PostureSettings Blitz { get; } = Overland with
    {
        AirOperationSlotFactor = 2,
        MenuMethodOrder = [OperationChoiceMethod.Air, OperationChoiceMethod.Land, OperationChoiceMethod.Sea],
        EngineLaunchMaxDefenders = 1,
        CampaignAssaultFactor = 0.5,
    };
}
