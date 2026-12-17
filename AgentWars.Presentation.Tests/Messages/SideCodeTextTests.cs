using AgentWars.Core.Seats;
using AgentWars.Presentation.Messages;

namespace AgentWars.Presentation.Tests.Messages;

/// <summary>Tests that side codes become names from the stored codes.</summary>
/// <remarks>
/// <para>Purpose: A seat that changed hands keeps its first code, so the names must follow the codes and not the kinds.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SideCodeTextTests
{
    /// <summary>An AI seat that holds the code <c>h2</c> is named by it, and <c>a1</c> still names the first AI side.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the table uses the stored codes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: <c>h2</c> becomes Borea, and <c>a1</c> becomes Cinder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StoredCodeNamesTheSeatWhateverItsKind()
    {
        IReadOnlyDictionary<string, string> names = SideCodeText.Names([(new SideCode(SeatKind.Human, 1), "Aurora"), (new SideCode(SeatKind.Human, 2), "Borea"), (new SideCode(SeatKind.Ai, 1), "Cinder")]);
        Assert.Equal("Borea warns Cinder.", SideCodeText.Replace("h2 warns a1.", names));
        Assert.Equal("a2 is not in the match.", SideCodeText.Replace("a2 is not in the match.", names));
    }
}
