using AgentWars.Presentation.Names;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the merge of the boxes that names keep clear of.</summary>
/// <remarks>
/// <para>Purpose: Proves that each layer replaces only its own boxes and the names layer always gets both.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReservedBoxesTests
{
    private static readonly PlaceNameBox Code = new(10, 10, 20, 8);
    private static readonly PlaceNameBox Marker = new(50, 50, 30, 12);
    private static readonly PlaceNameBox Moved = new(60, 50, 30, 12);

    /// <summary>The union holds both sources, and a change in one keeps the other.</summary>
    [Fact]
    public void EachSourceReplacesOnlyItsOwnBoxes()
    {
        IReadOnlyList<PlaceNameBox> last = [];
        var boxes = new ReservedBoxes(union => last = union);

        boxes.SetInspection([Code]);
        Assert.Equal([Code], last);
        boxes.SetMarkers([Marker]);
        Assert.Equal([Code, Marker], last);
        boxes.SetMarkers([Moved]);
        Assert.Equal([Code, Moved], last);
        boxes.SetInspection([]);
        Assert.Equal([Moved], last);
    }
}
