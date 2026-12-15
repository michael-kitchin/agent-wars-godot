using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Tests.Tooltips;

/// <summary>Checks how every tip icon is drawn.</summary>
/// <remarks>
/// <para>Purpose: The client draws the icons, so every icon must have a picture or a color.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: No icon is left without a way to draw it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TipIconsTests
{


    /// <summary>Each icon but None is a chip with a color or has a file.</summary>
    /// <remarks>
    /// <para>Purpose: A missing mapping would draw nothing in a tooltip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Chips have colors, the others have files.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryIconIsAChipOrAPicture()
    {
        foreach (TipIcon icon in Enum.GetValues<TipIcon>().Where(icon => icon != TipIcon.None))
        {
            if (TipIcons.IsSwatch(icon))
            {
                Assert.Null(TipIcons.AssetOf(icon));
                _ = TipIcons.SwatchColor(icon);
            }
            else
            {
                Assert.NotNull(TipIcons.AssetOf(icon));
            }
        }
    }
}
