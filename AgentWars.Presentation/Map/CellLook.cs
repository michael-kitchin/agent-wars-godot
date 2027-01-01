using AgentWars.Core.Terrain;

namespace AgentWars.Presentation.Map;

/// <summary>How one hex looks on the ground.</summary>
/// <remarks>
/// <para>Purpose: The ground color, the territory border's color and presence, the home line's color, and whether the hex is explored or selected. The ground color is never a side's color, although the border glow lays that color over the edges of a territory. The terrain class picks the ground's material.</para>
/// <para>When to use: One for each cell of a surface, passed to <see cref="CellLookTable.EncodeColors"/>.</para>
/// <para>Expected outcome: A value that compares by its fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public readonly record struct CellLook
{
    /// <summary>The color of the hex's ground.</summary>
    /// <remarks>
    /// <para>Purpose: Paints the hex's ground in the map shader.</para>
    /// <para>When to use: Set by <see cref="Board.MapBoard.LookOf"/> in a match, and by the sample and lobby preview boards. <see cref="CellLookTable.EncodeColors"/> writes it to the first row of the color texture.</para>
    /// <para>Expected outcome: The terrain's ground color for an explored hex, the unexplored color for a hex the seat has not explored, and the off-map color for a cell that is not on the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RgbColor Ground { get; init; }

    /// <summary>The color of the hex's territory border.</summary>
    /// <remarks>
    /// <para>Purpose: Shows which side controls the hex, as the reference's territory outline does.</para>
    /// <para>When to use: Set by <see cref="Board.MapBoard.LookOf"/> in a match, and by the sample and lobby preview boards. <see cref="CellLookTable.EncodeColors"/> writes it to the second row of the color texture.</para>
    /// <para>Expected outcome: The controller's map color, the Neutral outline color for Neutral, or gray on a home hex whose holder the seat does not know. Ignored when <see cref="HasBorder"/> is false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required RgbColor Side { get; init; }

    /// <summary>Whether the hex has a territory border.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the shader whether to draw <see cref="Side"/> at all.</para>
    /// <para>When to use: Set by <see cref="Board.MapBoard.LookOf"/> in a match, and by the sample and lobby preview boards. <see cref="CellLookTable.EncodeColors"/> writes it as the alpha of the border row.</para>
    /// <para>Expected outcome: True on a hex whose controller the seat knows and on every home hex, written as 255. False, written as 0, draws no border.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool HasBorder { get; init; }

    /// <summary>Whether the seat has explored the hex. An unexplored hex has a neutral ground and nothing that tells its terrain.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the fog of war from showing an unexplored hex's terrain through its ground, material or trees.</para>
    /// <para>When to use: Set by <see cref="Board.MapBoard.LookOf"/> in a match, and by the sample and lobby preview boards. <see cref="CellLookTable.EncodeFlags"/> writes it to the flag texture, and the Godot client's <c>MapScene</c> hides the trees of unexplored hexes.</para>
    /// <para>Expected outcome: True when fog is off or the seat has explored the hex. False is written as 255 in the red channel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Explored { get; init; }

    /// <summary>Whether the hex is the selected hex.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the shader mark the selected hex.</para>
    /// <para>When to use: Set by <see cref="Board.MapBoard.LookOf"/> in a match, and by the sample and lobby preview boards, again whenever the selection changes. <see cref="CellLookTable.EncodeFlags"/> writes it to the green channel of the flag texture.</para>
    /// <para>Expected outcome: True is written as 255, false as 0.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Selected { get; init; }

    /// <summary>The color of the dashed line inside a home hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shows whose home the hex is.</para>
    /// <para>When to use: Set by <see cref="Board.MapBoard.LookOf"/> on a home hex. <see cref="CellLookTable.EncodeColors"/> writes it to the third row of the color texture.</para>
    /// <para>Expected outcome: The home seat's map color, or dark gray when several homes share the hex. The default color when <see cref="HasHome"/> is false.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public RgbColor Home { get; init; }

    /// <summary>Whether the hex is a home hex.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the shader whether to draw the home line in <see cref="Home"/>.</para>
    /// <para>When to use: Set by <see cref="Board.MapBoard.LookOf"/>. <see cref="CellLookTable.EncodeColors"/> writes it as the alpha of the home row.</para>
    /// <para>Expected outcome: True, written as 255, on a hex that is a seat's home. False, the default, draws no home line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasHome { get; init; }

    /// <summary>Whether the hex is explored and out of the seat's sight now, which draws it darker and grayer.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a player which explored hexes the seat cannot see now, so what stands there may have changed.</para>
    /// <para>When to use: Set by <see cref="Board.MapBoard.LookOf"/> in a match with fog of war, for a board that has a viewer. <see cref="CellLookTable.EncodeFlags"/> writes it to the alpha of the flag texture.</para>
    /// <para>Expected outcome: False, the default, on a hex in sight, on an unexplored hex, without fog and on a board of every side. True is written as 255.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Dimmed { get; init; }

    /// <summary>The terrain class whose material the ground has, or null where the ground is not a class's color: an unexplored hex, the ground off the map, and while T hides the fill.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the terrain class's ground material that the shader draws on the hex.</para>
    /// <para>When to use: Set by <see cref="Board.MapBoard.LookOf"/> in a match, and by the sample and lobby preview boards. <see cref="CellLookTable.EncodeColors"/> writes its code with <see cref="TerrainMaterials.CodeOf"/> as the alpha of the ground row, and always 0 for the ground off the map.</para>
    /// <para>Expected outcome: A <see cref="TerrainKind"/>. Null is written as 0, which draws the ground with no material.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TerrainKind? Terrain { get; init; }
}
