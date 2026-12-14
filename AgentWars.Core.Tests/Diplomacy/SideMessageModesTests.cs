using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Tests.Diplomacy;

/// <summary>Checks the mode and the pair rule for messages between sides.</summary>
/// <remarks>
/// <para>Purpose: Checks the mode and the pair rule for messages between sides.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The three cases of <c>sideMessageMode.test.ts</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SideMessageModesTests
{
    /// <summary>The mode follows the talk flag, the AI-to-AI option, and the human seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of <c>sideMessageMode.test.ts</c>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every combination of the three inputs maps to the documented mode.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheModeFollowsTheFlagTheOptionAndTheHumanSeat()
    {
        (bool Talk, bool Ai, bool Human, SideMessageMode Expected)[] cases =
        [
            (false, true, true, SideMessageMode.Off),
            (false, true, false, SideMessageMode.Off),
            (false, false, true, SideMessageMode.Off),
            (false, false, false, SideMessageMode.Off),
            (true, true, true, SideMessageMode.All),
            (true, true, false, SideMessageMode.All),
            (true, false, true, SideMessageMode.HumanOnly),
            (true, false, false, SideMessageMode.Off),
        ];
        foreach ((bool talk, bool ai, bool human, SideMessageMode expected) in cases)
        {
            Assert.Equal(expected, SideMessageModes.For(talk, ai, human));
        }
    }

    /// <summary>A pair of seats may exchange messages according to the mode.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case, with seats of the new type.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The all mode lets every pair write, the human-only mode needs a human of the pair, and the off mode lets nobody write.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void APairMayExchangeMessagesAccordingToTheMode()
    {
        SeatId human = new(1);
        SeatId a = new(2);
        SeatId b = new(3);
        bool Pair(SideMessageMode mode, SeatId first, SeatId second, SeatId? activeHuman) => SideMessageModes.MayExchange(mode, first, second, seat => seat == activeHuman);

        Assert.True(Pair(SideMessageMode.All, human, a, human));
        Assert.True(Pair(SideMessageMode.All, a, b, human));
        Assert.False(Pair(SideMessageMode.All, a, a, human));
        Assert.True(Pair(SideMessageMode.HumanOnly, human, a, human));
        Assert.True(Pair(SideMessageMode.HumanOnly, a, human, human));
        Assert.False(Pair(SideMessageMode.HumanOnly, a, b, human));
        Assert.False(Pair(SideMessageMode.HumanOnly, a, b, null));
        Assert.False(Pair(SideMessageMode.Off, human, a, human));
    }

    /// <summary>The chat panel has something to offer unless nobody can message.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the case with AI messages off and no human is unavailable.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheChatHasSomethingToOfferUnlessNobodyCanMessage()
    {
        Assert.True(SideMessageModes.ChatAvailable(true, true));
        Assert.True(SideMessageModes.ChatAvailable(true, false));
        Assert.True(SideMessageModes.ChatAvailable(false, true));
        Assert.False(SideMessageModes.ChatAvailable(false, false));
    }

}
