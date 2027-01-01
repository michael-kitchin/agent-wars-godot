using AgentWars.Core.Maps;
using AgentWars.Core.Prompts;

namespace AgentWars.Core.Tests.Prompts;

/// <summary>Tests the exit bullet of a battle's coaching with step losses on and off.</summary>
/// <remarks>
/// <para>Purpose: With step losses a battle wears its units down, so the bullet must not say that weakened units are destroyed.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The old sentence with the option off and the wear-down sentence with it on.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleExitStepLossTests
{
    private const string Weakened = "Either ending still destroys every world-map unit, on both sides, that has fewer than half of its sub-units left";
    private const string WornDown = "Either ending keeps every world-map unit that still has a sub-unit standing: it loses hits to match the hits its sub-units lost, but it is not removed.";

    /// <summary>Joins every bullet of a battle's coaching.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the coaching of a battle whose answer has the exit field.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The text of all bullets.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stepLosses">The option.</param>
    private static string Bullets(bool stepLosses)
    {
        var gates = new CoachingGates
        {
            Rules = MapCatalog.Global.Rules,
            PlanningEnabled = true,
            OrdersEnabled = false,
            MemoryEnabled = false,
            ProductionEnabled = false,
            HasAirUnits = false,
            HasNavalUnits = false,
            HomeRegionsOverlap = false,
            Battle = true,
            IncludeExitBattle = true,
            StepLosses = stepLosses,
        };
        return string.Join("\n", BattleCoachingText.Sections(gates).SelectMany(section => section.Bullets));
    }

    /// <summary>Without step losses the bullet keeps the sentence about weakened units.</summary>
    [Fact]
    public void WithoutStepLossesTheExitBulletWarnsOfWeakenedUnits()
    {
        string text = Bullets(false);
        Assert.Contains(Weakened, text, StringComparison.Ordinal);
        Assert.DoesNotContain(WornDown, text, StringComparison.Ordinal);
    }

    /// <summary>With step losses the bullet says units are worn down and not removed.</summary>
    [Fact]
    public void WithStepLossesTheExitBulletSaysUnitsAreWornDown()
    {
        string text = Bullets(true);
        Assert.Contains(WornDown, text, StringComparison.Ordinal);
        Assert.DoesNotContain(Weakened, text, StringComparison.Ordinal);
    }
}
