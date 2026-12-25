using AgentWars.Presentation.Forms;

namespace AgentWars.Presentation.Tests.Forms;

/// <summary>Tests the room that a scrolling form keeps at its right.</summary>
/// <remarks>
/// <para>Purpose: A form that does not scroll has equal margins.</para>
/// <para>When to use: After a change to the form scroll.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class FormScrollRoomTests
{
    /// <summary>Room is kept only for a form taller than the space.</summary>
    [Theory]
    [InlineData(300, 500, 0)]
    [InlineData(500, 500, 0)]
    [InlineData(501, 500, 16)]
    public void RoomIsKeptOnlyWhileTheFormScrolls(float height, float room, float expected) =>
        Assert.Equal(expected, FormScrollRoom.RightRoom(height, room, 8f, 8f));
}
