using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests where the keys move the step slider.</summary>
/// <remarks>
/// <para>Purpose: The expected steps follow the key rule of the browser that draws the reference's slider.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SliderKeysTests
{
    /// <summary>Each key moves the thumb as in a browser and stops at the ends.</summary>
    /// <remarks>
    /// <para>Purpose: Covers one step, a tenth of the range with its rounding, a range shorter than ten steps, both ends and a recording of one turn.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The listed step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The key.</param>
    /// <param name="step">The step under the thumb.</param>
    /// <param name="last">The last step.</param>
    /// <param name="expected">The step that the key moves to.</param>
    [Theory]
    [InlineData(SliderKey.Up, 4, 40, 5)]
    [InlineData(SliderKey.Down, 4, 40, 3)]
    [InlineData(SliderKey.PageUp, 4, 40, 8)]
    [InlineData(SliderKey.PageDown, 4, 40, 0)]
    [InlineData(SliderKey.PageUp, 2, 15, 4)]
    [InlineData(SliderKey.PageDown, 4, 15, 3)]
    [InlineData(SliderKey.PageUp, 2, 5, 3)]
    [InlineData(SliderKey.PageUp, 39, 40, 40)]
    [InlineData(SliderKey.PageDown, 1, 40, 0)]
    [InlineData(SliderKey.Up, 40, 40, 40)]
    [InlineData(SliderKey.Down, 0, 40, 0)]
    [InlineData(SliderKey.PageUp, 0, 0, 0)]
    public void EachKeyMovesTheThumbAsInABrowser(SliderKey key, int step, int last, int expected) =>
        Assert.Equal(expected, SliderKeys.Move(key, step, last));
}
