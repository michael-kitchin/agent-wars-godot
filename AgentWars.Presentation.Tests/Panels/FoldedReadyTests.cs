using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks what the folded Ready button shows.</summary>
/// <remarks>
/// <para>Purpose: Checks that the folded rail gets an icon and a short count, with the full words in the tip.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FoldedReadyTests
{
    /// <summary>A count of ready people shortens to n/m under the check.</summary>
    /// <remarks>
    /// <para>Purpose: A count of ready people shortens to n/m under the check.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ReadyWithACountShowsTheCheckAndTheShortCount()
    {
        FoldedReady folded = FoldedReady.Of(new ReadyState(ReadyMode.Ready, "Ready", "1 of 3 ready", true, ReadyPress.SendReady));

        Assert.Equal(FoldedReadyIcon.Check, folded.Icon);
        Assert.Equal("1/3", folded.Count);
        Assert.Equal("Ready: 1 of 3 ready", folded.Tip);
    }

    /// <summary>Un-ready shows the undo arrow over the number of seats left.</summary>
    /// <remarks>
    /// <para>Purpose: Un-ready shows the undo arrow over the number of seats left.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnreadyShowsTheUndoArrowAndTheNumberWaitedOn()
    {
        FoldedReady folded = FoldedReady.Of(new ReadyState(ReadyMode.Unready, "Un-ready", "Waiting on 2", true, ReadyPress.TakeBack));

        Assert.Equal(FoldedReadyIcon.Undo, folded.Icon);
        Assert.Equal("2", folded.Count);
        Assert.Equal("Un-ready: Waiting on 2", folded.Tip);
    }

    /// <summary>A state with no count shows its icon alone, and an AI wait keeps its text.</summary>
    /// <remarks>
    /// <para>Purpose: A state with no count shows its icon alone, and an AI wait keeps its text.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AloneAndAiWaitStatesKeepTheirOwnLook()
    {
        FoldedReady alone = FoldedReady.Of(new ReadyState(ReadyMode.Ready, "Ready", null, true, ReadyPress.SendReady));
        FoldedReady ai = FoldedReady.Of(new ReadyState(ReadyMode.AiThinking, ReadyState.AiWait(30, 2), null, false, ReadyPress.None));
        FoldedReady unreadyAi = FoldedReady.Of(new ReadyState(ReadyMode.Unready, "Un-ready", ReadyState.AiWait(30, 2), true, ReadyPress.TakeBack));

        Assert.Equal((FoldedReadyIcon.Check, (string?)null), (alone.Icon, alone.Count));
        Assert.Equal((FoldedReadyIcon.None, "AI: 00:30 (x2)"), (ai.Icon, ai.Count));
        Assert.Equal((FoldedReadyIcon.Undo, (string?)null), (unreadyAi.Icon, unreadyAi.Count));
    }
}
