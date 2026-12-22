using AgentWars.Host.Clients;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Clients;

/// <summary>Pins the goodbye reasons that the game client words.</summary>
/// <remarks>
/// <para>Purpose: The client maps each reason to the cause of the same name in a presentation enumeration that this project cannot see. The same list is pinned there, so a reason added on one side only fails a test on that side.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: The names are exactly the six that a client words, and each has its own sentence.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class GoodbyeReasonPinTests
{
    /// <summary>The names match the list in the presentation tests.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the two enumerations in step.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The six names, and a sentence for each that no other reason shares.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryGoodbyeReasonIsPinnedAndHasItsOwnSentence()
    {
        GoodbyeReason[] reasons = Enum.GetValues<GoodbyeReason>();
        Assert.Equal(["HostLeft", "MatchOver", "Removed", "Replaced", "HostStopped", "NoSeat", "HostFailed"], reasons.Select(reason => reason.ToString()));
        Assert.Equal(reasons.Length, reasons.Select(RemoteTexts.For).Distinct(StringComparer.Ordinal).Count());
    }
}
