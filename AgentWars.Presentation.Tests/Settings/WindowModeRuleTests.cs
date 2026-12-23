using AgentWars.Presentation.Settings;

namespace AgentWars.Presentation.Tests.Settings;

/// <summary>Tests which window states a Window choice accepts.</summary>
/// <remarks>
/// <para>Purpose: Proves that Windowed leaves a maximized window alone and that a full screen choice sets its mode.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WindowModeRuleTests
{
    /// <summary>Checks the table of choices and states.</summary>
    /// <remarks>
    /// <para>Purpose: Windowed accepts Windowed, Maximized and Minimized.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Each row gives its state or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="choice">The choice.</param>
    /// <param name="current">The current state.</param>
    /// <param name="expected">The state to set, or null.</param>
    [Theory]
    [InlineData(WindowChoice.Windowed, WindowState.Windowed, null)]
    [InlineData(WindowChoice.Windowed, WindowState.Maximized, null)]
    [InlineData(WindowChoice.Windowed, WindowState.Minimized, null)]
    [InlineData(WindowChoice.Windowed, WindowState.Fullscreen, WindowState.Windowed)]
    [InlineData(WindowChoice.Windowed, WindowState.ExclusiveFullscreen, WindowState.Windowed)]
    [InlineData(WindowChoice.Borderless, WindowState.Windowed, WindowState.Fullscreen)]
    [InlineData(WindowChoice.Borderless, WindowState.Maximized, WindowState.Fullscreen)]
    [InlineData(WindowChoice.Borderless, WindowState.Fullscreen, null)]
    [InlineData(WindowChoice.Borderless, WindowState.ExclusiveFullscreen, WindowState.Fullscreen)]
    [InlineData(WindowChoice.FullScreen, WindowState.Windowed, WindowState.ExclusiveFullscreen)]
    [InlineData(WindowChoice.FullScreen, WindowState.Fullscreen, WindowState.ExclusiveFullscreen)]
    [InlineData(WindowChoice.FullScreen, WindowState.ExclusiveFullscreen, null)]
    public void ChoiceNeedsTheExpectedState(WindowChoice choice, WindowState current, WindowState? expected)
    {
        Assert.Equal(expected, WindowModeRule.Needs(choice, current));
    }

    /// <summary>Checks that only a change of the Window value asks again.</summary>
    /// <remarks>
    /// <para>Purpose: A relief or palette change keeps the same Window value and must not touch the window.</para>
    /// <para>When to use: Runs with the class.</para>
    /// <para>Expected outcome: Same value is no change, a new value or none applied is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyANewWindowValueIsAChange()
    {
        Assert.False(WindowModeRule.Changed(WindowChoice.Windowed, WindowChoice.Windowed));
        Assert.True(WindowModeRule.Changed(WindowChoice.Windowed, WindowChoice.Borderless));
        Assert.True(WindowModeRule.Changed(null, WindowChoice.Windowed));
    }
}
