using AgentWars.Core.Outcomes;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Presentation.Tests.Support;

/// <summary>The match options of a test that is not about an option.</summary>
/// <remarks>
/// <para>Purpose: Gives the price rules settings with step losses off, and with them on for the tests of that rule.</para>
/// <para>When to use: By tests that call a rule without a match state of their own.</para>
/// <para>Expected outcome: Settings with every bonus off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class PlainSettings
{
    /// <summary>Settings with step losses off.</summary>
    public static MatchSettings Off { get; } = new(GameSize.Medium, VictorySettings.ForRequest(VictoryRule.LastSideStanding, null), false);

    /// <summary>The same settings with step losses on.</summary>
    public static MatchSettings On { get; } = Off with { StepLosses = true };
}
