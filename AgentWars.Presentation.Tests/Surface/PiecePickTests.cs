using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Tests.Surface;

/// <summary>Tests where a ray meets a piece.</summary>
/// <remarks>
/// <para>Purpose: A press lands on the stack or a tab, and on nothing else.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PiecePickTests
{
    /// <summary>A plain piece of four layers with both tabs, not turned.</summary>
    private static readonly PieceShape Piece = new() { X = 0.0, Y = 3.2, Z = 0.0, Layers = 4, YawDegrees = 0.0, CountTab = true, MarkerTabs = 1 };

    /// <summary>A level ray from the near side.</summary>
    private static GroundRayStart Level(double x, double y) => new(x, y, 100.0, 0.0, 0.0, -1.0);

    /// <summary>A ray through the stack hits its near side, and one past it misses.</summary>
    [Fact]
    public void ARayHitsTheStackAndMissesBesideIt()
    {
        PieceShape bare = Piece with { CountTab = false, MarkerTabs = 0 };
        Assert.Equal(98.0, PiecePick.Hit(Level(0.0, 3.5), bare)!.Value, 9);
        Assert.Null(PiecePick.Hit(Level(2.1, 3.5), bare));
        Assert.Null(PiecePick.Hit(Level(0.0, 3.0), bare));
        Assert.Null(PiecePick.Hit(new GroundRayStart(0.0, 3.5, 100.0, 0.0, 0.0, 1.0), bare));
    }

    /// <summary>A grown piece is hit on its grown solid.</summary>
    [Fact]
    public void AGrownPieceIsHitOnItsGrownSolid()
    {
        PieceShape bare = Piece with { CountTab = false, MarkerTabs = 0 };
        PieceShape grown = bare with { Scale = PieceGeometry.FarScale };
        Assert.Null(PiecePick.Hit(Level(3.0, 3.5), bare));
        Assert.Equal(100.0 - Math.Sqrt((3.5 * 3.5) - 9.0), PiecePick.Hit(Level(3.0, 3.5), grown)!.Value, 9);
        var down = new GroundRayStart(0.5, 50.0, 0.0, 0.0, -1.0, 0.0);
        Assert.Equal(50.0 - (3.2 + (PieceGeometry.StackHeight(4) * PieceGeometry.FarScale)), PiecePick.Hit(down, grown)!.Value, 9);
    }

    /// <summary>A ray from above lands on the top face.</summary>
    [Fact]
    public void ARayFromAboveLandsOnTheTop()
    {
        var down = new GroundRayStart(0.5, 50.0, 0.0, 0.0, -2.0, 0.0);
        Assert.Equal(50.0 - (3.2 + PieceGeometry.StackHeight(4)), PiecePick.Hit(down, Piece)!.Value, 9);
    }

    /// <summary>A tab is hit where the stack is not, and follows the piece's turn.</summary>
    [Fact]
    public void ATabIsHitOutsideTheStack()
    {
        double top = 3.2 + PieceGeometry.StackHeight(4);
        (double x, _, double z) = PieceGeometry.CountTabCenter(4);
        GroundRayStart ray = Level(x + 0.8, top);
        Assert.NotNull(PiecePick.Hit(ray, Piece));
        Assert.Null(PiecePick.Hit(ray, Piece with { CountTab = false }));
        (double turnedX, double turnedZ) = CameraPose.Rotate(x, z, 90.0);
        var down = new GroundRayStart(turnedX, 50.0, turnedZ - 0.5, 0.0, -1.0, 0.0);
        Assert.NotNull(PiecePick.Hit(down, Piece with { YawDegrees = 90.0 }));
        Assert.Null(PiecePick.Hit(down, Piece));
    }

    /// <summary>Of two pieces on one ray, the nearer one gives the smaller distance.</summary>
    [Fact]
    public void TheNearerPieceWins()
    {
        double near = PiecePick.Hit(Level(0.0, 3.5), Piece with { Z = 10.0 })!.Value;
        double far = PiecePick.Hit(Level(0.0, 3.5), Piece)!.Value;
        Assert.True(near < far);
    }
}
