using AgentWars.Presentation.Diagnostics;

namespace AgentWars.Presentation.Tests.Diagnostics;

/// <summary>Checks how the build's version is read.</summary>
/// <remarks>
/// <para>Purpose: The title screen, the log header and the About tab share one rule.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Build metadata is cut off, and no version reads as null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildVersionTests
{
    /// <summary>The text after a plus sign is dropped.</summary>
    /// <remarks>
    /// <para>Purpose: The commit id is not part of the version.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The preview version.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBuildMetadataIsDropped()
    {
        Assert.Equal("0.1.0-preview.1", BuildVersion.Of("0.1.0-preview.1+abc"));
    }

    /// <summary>No version, a blank one and the default give null.</summary>
    /// <remarks>
    /// <para>Purpose: A build with no version must not show a made-up number.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">An informational version that holds no version.</param>
    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("1.0.0+abc")]
    public void NoVersionGivesNull(string? text)
    {
        Assert.Null(BuildVersion.Of(text));
    }
}
