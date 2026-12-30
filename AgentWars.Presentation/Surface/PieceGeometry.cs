namespace AgentWars.Presentation.Surface;

/// <summary>The sizes and places of a hovering unit piece.</summary>
/// <remarks>
/// <para>Purpose: Every number of the piece's Dimension Reference, at a radius of 2 world units, so the engine only draws them. A hex is 10 units across on every map and in every battle.</para>
/// <para>When to use: Wherever a piece is drawn, picked or pointed at.</para>
/// <para>Expected outcome: Lengths in world units. The piece's own frame has +X to the viewer's right, +Z toward the camera and its origin at the middle of the underside. The far side is -Z.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class PieceGeometry
{
    /// <summary>The radius of a layer: 0.4 of the nominal hex edge of 5 units, on the owner's decision.</summary>
    public const double Radius = 2.0;

    /// <summary>The thickness of a layer.</summary>
    public const double LayerThickness = 0.19 * Radius;

    /// <summary>The chamfer of a layer's top edge.</summary>
    public const double Chamfer = 0.04 * Radius;

    /// <summary>The most layers a piece shows. Its count tab still reads the true number.</summary>
    public const int MaxLayers = 20;

    /// <summary>How far a heavily cracked disk below the top sits to the side.</summary>
    public const double Slip = 0.09 * Radius;

    /// <summary>The radius of the gold band of a selected layer, just outside the rim so the two do not fight.</summary>
    public const double BandRadius = Radius * 1.01;

    /// <summary>The bottom of the gold band, from the layer's foot.</summary>
    public const double BandBottom = LayerThickness * 0.3;

    /// <summary>The top of the gold band, from the layer's foot.</summary>
    public const double BandTop = LayerThickness * 0.75;

    /// <summary>The height of the underside above the ground at the hex center.</summary>
    public const double Lift = 1.6 * Radius;

    /// <summary>The height of the sample pieces of the map proof above the highest ground under them, which have no stalk.</summary>
    public const double SampleHover = 1.7;

    /// <summary>The radius of the stalk.</summary>
    public const double StalkRadius = 0.05 * Radius;

    /// <summary>The radius of the foot ball.</summary>
    public const double FootRadius = 0.13 * Radius;

    /// <summary>The diameter of the soft shadow on the ground.</summary>
    public const double ShadowDiameter = 2.7 * Radius;

    /// <summary>How black the middle of the ground shadow is.</summary>
    public const double ShadowDarkness = 0.55;

    /// <summary>The radius of the center line of the top face's ring.</summary>
    public const double RingCenter = 0.84 * Radius;

    /// <summary>The width of the top face's ring.</summary>
    public const double RingWidth = 0.06 * Radius;

    /// <summary>The side of the square that the whole symbol file fits into.</summary>
    public const double SymbolSquare = 1.45 * Radius;

    /// <summary>The radius of a count tab or a marker tab.</summary>
    public const double TabRadius = 0.45 * Radius;

    /// <summary>The thickness of a tab.</summary>
    public const double TabThickness = LayerThickness;

    /// <summary>How far above the top face its ring lies, so that they don't fight over depth.</summary>
    public const double RingGap = 0.002 * Radius;

    /// <summary>How far above the top face the symbol lies, over the ring.</summary>
    public const double SymbolGap = 0.004 * Radius;

    /// <summary>The radius of the center line of a tab's ring.</summary>
    public const double TabRingCenter = 0.84 * TabRadius;

    /// <summary>The height of a digit or a marker character on a tab: half the tab's diameter.</summary>
    public const double DigitHeight = TabRadius;

    /// <summary>The widest that a tab's text may be, inside its ring.</summary>
    public const double TabTextRoom = 1.4 * TabRadius;

    /// <summary>The radius of the gold selection ring's inner edge on the ground.</summary>
    public const double GroundRingInner = 1.04 * Radius;

    /// <summary>The radius of the gold selection ring's outer edge on the ground.</summary>
    public const double GroundRingOuter = 1.28 * Radius;

    /// <summary>The angle of the count tab round the rim, from the viewer's right toward the far side, in degrees.</summary>
    private const double CountAngle = 45.0;

    /// <summary>The angle between two marker tabs, in degrees, which keeps their disks apart.</summary>
    private const double MarkerStep = 60.0;

    /// <summary>The camera distance up to which a piece keeps its own size: the close view.</summary>
    public const double GrowFromDistance = 60.0;

    /// <summary>The camera distance from which a piece is at its largest.</summary>
    public const double FullGrowthDistance = 120.0;

    /// <summary>The largest scale of a piece: a disk 0.7 of the hex's width of 10 units, on the owner's request of December 28, 2026.</summary>
    public const double FarScale = 1.75;

    /// <summary>How much a piece is grown at a camera distance.</summary>
    /// <remarks>
    /// <para>Purpose: At the farthest views a piece of 0.4 of a hex is hard to tell apart, so it grows to 0.7 of a hex. The growth runs along the logarithm of the distance, which is how the wheel steps, so each step out grows it by the same share.</para>
    /// <para>When to use: Each frame, for every piece of the world map and of a battle's map.</para>
    /// <para>Expected outcome: 1 up to <see cref="GrowFromDistance"/>, <see cref="FarScale"/> from <see cref="FullGrowthDistance"/> on, and a smooth rise between them.</para>
    /// <para>Exceptions: None. A distance that is not a number gives 1.</para>
    /// </remarks>
    /// <param name="distance">The camera's distance from its target, in world units.</param>
    public static double ScaleAt(double distance)
    {
        if (!(distance > GrowFromDistance))
        {
            return 1.0;
        }

        double share = Math.Min(1.0, Math.Log(distance / GrowFromDistance) / Math.Log(FullGrowthDistance / GrowFromDistance));
        return 1.0 + ((FarScale - 1.0) * share);
    }

    /// <summary>The layers of a piece that stands for a number of units.</summary>
    /// <param name="count">The units.</param>
    public static int LayersOf(int count) => Math.Clamp(count, 1, MaxLayers);

    /// <summary>How much a tab's text is shrunk so that it fits inside the ring.</summary>
    /// <param name="width">The text's width at its usual size.</param>
    public static double TextFit(double width) => width <= TabTextRoom ? 1.0 : TabTextRoom / width;

    /// <summary>The height of a stack of layers.</summary>
    /// <param name="layers">The layers.</param>
    public static double StackHeight(int layers) => layers * LayerThickness;

    /// <summary>The height of the underside of a piece that rests.</summary>
    /// <param name="groundAtCenter">The height of the ground, or the water, at the hex center.</param>
    public static double UndersideHeight(double groundAtCenter) => groundAtCenter + Lift;

    /// <summary>The turn of a piece about the vertical axis that keeps its symbol upright.</summary>
    /// <remarks>
    /// <para>Purpose: The piece turns with the camera and never pitches or rolls.</para>
    /// <para>When to use: When the camera turns.</para>
    /// <para>Expected outcome: The camera's own turn, counter-clockwise seen from above, in degrees.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cameraYawDegrees">The camera's turn.</param>
    public static double Yaw(double cameraYawDegrees) => cameraYawDegrees;

    /// <summary>The middle of the count tab in the piece's frame.</summary>
    /// <remarks>
    /// <para>Purpose: The tab sits on the rim at the viewer's upper right, with its middle level with the top of the stack.</para>
    /// <para>When to use: To place or pick the tab.</para>
    /// <para>Expected outcome: A point on the rim.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="layers">The piece's layers.</param>
    public static (double X, double Y, double Z) CountTabCenter(int layers)
    {
        double angle = CountAngle * Math.PI / 180.0;
        return (Radius * Math.Cos(angle), StackHeight(layers), -Radius * Math.Sin(angle));
    }

    /// <summary>The middle of a marker tab in the piece's frame.</summary>
    /// <remarks>
    /// <para>Purpose: The first marker sits on the near rim, and each further one beside it along the rim, alternating left and right.</para>
    /// <para>When to use: To place or pick a marker tab.</para>
    /// <para>Expected outcome: A point on the rim, level with the top of the stack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="layers">The piece's layers.</param>
    /// <param name="index">Which marker, from 0.</param>
    public static (double X, double Y, double Z) MarkerTabCenter(int layers, int index)
    {
        double side = index % 2 == 1 ? -1.0 : 1.0;
        double angle = side * ((index + 1) / 2) * MarkerStep * Math.PI / 180.0;
        return (Radius * Math.Sin(angle), StackHeight(layers), Radius * Math.Cos(angle));
    }
}
