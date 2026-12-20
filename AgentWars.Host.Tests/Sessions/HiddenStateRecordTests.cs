namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks that the comparison of two runs ignores what timing decides and finds what a hidden fact changes.</summary>
/// <remarks>
/// <para>Purpose: A comparison that cannot fail proves nothing, and one that fails on timing proves nothing either.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Views that coalesced or moved are not a difference, and a changed letter in any view of a shared moment, or in any other message, is.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HiddenStateRecordTests
{
    private static (string? Moment, string Text) View(int moment, string text = "") => ($"moment {moment}", $$"""{"kind":"seatView","moment":{{moment}}{{text}}}""");

    private static (string? Moment, string Text) Other(string kind) => (null, $$"""{"kind":"{{kind}}"}""");

    private static HiddenStateRecord Plain() => HiddenStateRecord.FromParts([View(1), View(2), Other("turnPlayed"), View(3), View(4)]);

    /// <summary>A run whose writer replaced views, repeated one, and sent a view before the playback gives no difference.</summary>
    /// <remarks>
    /// <para>Purpose: The three ways that coalescing changes what a client receives.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CoalescedViewsAreNotADifference()
    {
        HiddenStateRecord skipped = HiddenStateRecord.FromParts([View(1), Other("turnPlayed"), View(3), View(4)]);
        HiddenStateRecord repeated = HiddenStateRecord.FromParts([View(1), View(1), View(2), View(2), Other("turnPlayed"), View(3), View(4)]);
        HiddenStateRecord earlier = HiddenStateRecord.FromParts([View(1), View(2), View(3), Other("turnPlayed"), View(4)]);

        Assert.Null(Plain().DifferenceFrom(skipped));
        Assert.Null(Plain().DifferenceFrom(repeated));
        Assert.Null(Plain().DifferenceFrom(earlier));
    }

    /// <summary>A hidden fact in a view of a moment that both runs have, or in another message, is a difference.</summary>
    /// <remarks>
    /// <para>Purpose: Proves that the comparison can fail, also for a view that is not the last.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The moment or the message is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChangedLetterIsADifference()
    {
        HiddenStateRecord inView = HiddenStateRecord.FromParts([View(1), View(2, ",\"treasury\":7"), Other("turnPlayed"), View(3), View(4)]);
        HiddenStateRecord inMessage = HiddenStateRecord.FromParts([View(1), View(2), Other("turnPlayed"), Other("battle"), View(3), View(4)]);

        HiddenStateRecord extraInEarlier = HiddenStateRecord.FromParts([View(1), View(1, ",\"treasury\":7"), View(2), Other("turnPlayed"), View(3), View(4)]);
        HiddenStateRecord changedEarlier = HiddenStateRecord.FromParts([View(1, ",\"treasury\":7"), View(1, ",\"treasury\":8"), View(2), Other("turnPlayed"), View(3), View(4)]);
        HiddenStateRecord swapped = HiddenStateRecord.FromParts([View(2), View(1), Other("turnPlayed"), View(3), View(4)]);

        Assert.Null(Plain().DifferenceFrom(extraInEarlier));
        Assert.Contains("moment 1", Plain().DifferenceFrom(changedEarlier), StringComparison.Ordinal);
        Assert.Contains("another order", Plain().DifferenceFrom(swapped), StringComparison.Ordinal);
        Assert.Contains("moment 2", Plain().DifferenceFrom(inView), StringComparison.Ordinal);
        Assert.Contains("Messages that are not views", Plain().DifferenceFrom(inMessage), StringComparison.Ordinal);
    }

    /// <summary>Two records that share almost no moment prove nothing, so they are reported.</summary>
    /// <remarks>
    /// <para>Purpose: A comparison that skips every moment must not pass.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: A text that says too few moments are shared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TooFewSharedMomentsAreReported()
    {
        HiddenStateRecord other = HiddenStateRecord.FromParts([View(7), Other("turnPlayed"), View(8)]);

        Assert.Contains("too few", Plain().DifferenceFrom(other), StringComparison.Ordinal);
    }
}
