using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Orders;

namespace AgentWars.Core.Storage;

/// <summary>The database text of the enums of combat and bonuses, and its parse.</summary>
/// <remarks>
/// <para>Purpose: Does for combat what <see cref="StoredText"/> does for the rest of the state.</para>
/// <para>When to use: By the bonus settings and by <see cref="StoredEnumConverter"/>, for the turn reports.</para>
/// <para>Expected outcome: Each <c>Of</c> and its <c>Parse</c> round-trip every value that has text. An unknown text throws.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for an unknown text.</para>
/// </remarks>
internal static class StoredCombatText
{
    /// <summary>The text of a bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a bonus level.</para>
    /// <para>When to use: For the match settings. A bonus that is off is stored by its own flag, so <see cref="BonusLevel.Off"/> has no text here.</para>
    /// <para>Expected outcome: <c>low</c> or <c>high</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is <see cref="BonusLevel.Off"/> or is not a level.</exception>
    /// <param name="level">The level.</param>
    public static string Of(BonusLevel level) => level switch
    {
        BonusLevel.Low => "low",
        BonusLevel.High => "high",
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "This bonus level has no stored text."),
    };

    /// <summary>The text of a cause of a loss.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a cause of a loss.</para>
    /// <para>When to use: For the stored turn reports.</para>
    /// <para>Expected outcome: <c>missile</c> and its siblings.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a cause.</exception>
    /// <param name="cause">The cause.</param>
    public static string Of(LossCause cause) => cause switch
    {
        LossCause.Missile => "missile",
        LossCause.AirStrike => "air_strike",
        LossCause.AntiAir => "anti_air",
        LossCause.RangedAttack => "ranged_attack",
        LossCause.ReturnFire => "return_fire",
        LossCause.Melee => "melee",
        LossCause.CarrierLost => "carrier_lost",
        LossCause.AirBaseLost => "air_base_lost",
        LossCause.DropLost => "drop_lost",
        LossCause.FerryFailed => "ferry_failed",
        _ => throw new ArgumentOutOfRangeException(nameof(cause), cause, "Not a cause of a loss."),
    };

    /// <summary>The text of a strike target.</summary>
    /// <remarks>
    /// <para>Purpose: Stores a strike target.</para>
    /// <para>When to use: For the stored turn reports.</para>
    /// <para>Expected outcome: <c>units</c> and its siblings.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a target.</exception>
    /// <param name="target">The target.</param>
    public static string Of(StrikeTarget target) => target switch
    {
        StrikeTarget.Units => "units",
        StrikeTarget.Urban => "urban",
        StrikeTarget.Airport => "airport",
        StrikeTarget.Seaport => "seaport",
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, "Not a strike target."),
    };

    /// <summary>Reads a bonus level.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(BonusLevel)"/>.</para>
    /// <para>When to use: On the match settings.</para>
    /// <para>Expected outcome: <see cref="BonusLevel.Low"/> or <see cref="BonusLevel.High"/>.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static BonusLevel ParseBonusLevel(string text) => StoredText.Find<BonusLevel>(text, level => level == BonusLevel.Off ? string.Empty : Of(level));

    /// <summary>Reads a cause of a loss.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(LossCause)"/>.</para>
    /// <para>When to use: On the stored turn reports.</para>
    /// <para>Expected outcome: The cause.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static LossCause ParseLossCause(string text) => StoredText.Find<LossCause>(text, Of);

    /// <summary>Reads a strike target.</summary>
    /// <remarks>
    /// <para>Purpose: Reverses <see cref="Of(StrikeTarget)"/>.</para>
    /// <para>When to use: On the stored turn reports.</para>
    /// <para>Expected outcome: The target.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The text is unknown.</exception>
    /// <param name="text">The stored text.</param>
    public static StrikeTarget ParseStrikeTarget(string text) => StoredText.Find<StrikeTarget>(text, Of);
}
