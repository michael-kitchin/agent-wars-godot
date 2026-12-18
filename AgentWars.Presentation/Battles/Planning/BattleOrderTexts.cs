namespace AgentWars.Presentation.Battles.Planning;

/// <summary>The refusals of the battle's order planner that the core has no text for.</summary>
/// <remarks>
/// <para>Purpose: Keeps the reference's words in one place, apart from the texts that the core's checks give.</para>
/// <para>When to use: By <see cref="BattleOrderPlanner"/> and its tests.</para>
/// <para>Expected outcome: Constants.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BattleOrderTexts
{
    /// <summary>A click or a double-click outside the area of the battle.</summary>
    public const string OutsideFootprint = "That hex is outside the active tactical battle.";

    /// <summary>A march ordered for a selection with a missile in it.</summary>
    public const string MissileMarch = "Missiles cannot move. Deselect them to plan a march.";

    /// <summary>A march ordered for a selection of air and ground units.</summary>
    public const string MixedAir = "Cannot issue grouped movement for mixed air and non-air units.";

    /// <summary>A shot or a launch aimed with a missile in the selection.</summary>
    public const string MissileFire = "Missiles cannot fire or launch during a battle.";

    /// <summary>A strike aimed with a unit that is not an aircraft in the selection.</summary>
    public const string StrikeNeedsAir = "Strike needs a selection of air units only.";

    /// <summary>A drop aimed with a unit that is not an aircraft in the selection.</summary>
    public const string DropNeedsAir = "Air drop needs a selection of air units only.";

    /// <summary>A selection with no unit of the player's in the battle.</summary>
    public const string NoUnits = "No selected units for this battle.";

    /// <summary>The reason of a strike that is not allowed on a hex.</summary>
    public const string CannotStrikeHere = "Cannot strike here";
}
