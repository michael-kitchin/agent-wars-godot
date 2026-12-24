using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the sample coins above the ground, as the match draws its coins.</summary>
/// <remarks>
/// <para>Purpose: Each sample coin is a <see cref="CoinStack"/> of the match's own coin kit: the lit rim, the shaded edge, the symbol of its type (raised at the nearer views) and the count badge. A stack of more than one is two coins. A sample coin has no stem and its symbol is not mirrored. Each coin is a child of the terrain column it stands on, and its height follows <see cref="TokenPlacement"/> and so changes with the relief.</para>
/// <para>When to use: Make one after the terrain is built, call <see cref="Build"/> once, <see cref="Refresh"/> after the relief changes, and <see cref="Update"/> each frame with the camera.</para>
/// <para>Expected outcome: Each coin hovers above the highest ground within its radius and faces the camera.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class TokenLayer
{
    /// <summary>The shared meshes and materials.</summary>
    private readonly UnitCoinKit _kit = new();

    /// <summary>The coin stacks and their home world positions.</summary>
    private readonly List<(CoinStack Stack, double X, double Z)> _coins = [];

    /// <summary>Keeps the count badges between 13 and 20 pixels.</summary>
    private readonly BadgeSizer _badge = new();

    /// <summary>Decides whether the symbols are raised.</summary>
    private readonly SymbolBand _band = new();

    /// <summary>The camera's turn that the coins face.</summary>
    private double _yaw;

    /// <summary>The seat color of a coin's rim and symbol.</summary>
    private static readonly RgbColor White = new(255, 255, 255);

    /// <summary>Makes the coins of a proof or a battle.</summary>
    /// <remarks>
    /// <para>Purpose: One stack for each sample coin, with its type's symbol and its count.</para>
    /// <para>When to use: Once, after the terrain is built.</para>
    /// <para>Expected outcome: The stacks are children of the terrain columns, set to the relief.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The built terrain.</param>
    /// <param name="coins">The sample coins.</param>
    /// <param name="colors">The color of each side.</param>
    public void Build(TerrainView terrain, ImmutableArray<SampleCoin> coins, ImmutableArray<RgbColor> colors)
    {
        SurfaceFrame frame = terrain.Ground!.Surface.Frame;
        foreach (SampleCoin coin in coins)
        {
            WorldPoint at = frame.WorldAt(HexGrid.Center(coin.Cell));
            RgbColor body = colors[Math.Min(coin.Side, colors.Length - 1)];
            var stack = new CoinStack(_kit, stem: false);
            stack.Set(_kit, new CoinLook { Body = body, Rim = White, Symbol = UnitCoinKit.NameOf(coin.Type), Glyph = White, Mirror = false, Alpha = 1f, Coins = Math.Min(coin.Count, CoinStack.MaxCoins), Count = coin.Count, Hired = false }, false);
            stack.SetLabelPixelSize(_badge.PixelSize);
            stack.SetRaised(_kit, _band.Raised);
            stack.Face(CoinStack.FacingFor(_yaw));
            stack.Root.Visible = true;
            terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X)).AddChild(stack.Root);
            _coins.Add((stack, at.X, at.Z));
        }

        Refresh(terrain.Ground!);
    }

    /// <summary>Sets every coin's height again.</summary>
    /// <remarks>
    /// <para>Purpose: A change of relief moves the ground under the coins.</para>
    /// <para>When to use: When the relief changes.</para>
    /// <para>Expected outcome: Each coin hovers by <see cref="TokenPlacement.SampleHover"/> over its ground.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ground">The new ground.</param>
    public void Refresh(DrawnGround ground)
    {
        foreach ((CoinStack stack, double x, double z) in _coins)
        {
            stack.Root.Position = new Vector3((float)x, (float)TokenPlacement.UndersideHeight(ground, x, z, TokenPlacement.SampleHover), (float)z);
        }
    }

    /// <summary>Turns the coins to the camera and sizes their badges and symbols for it.</summary>
    /// <remarks>
    /// <para>Purpose: The same rules as the match's unit layer, so a proof shows what a match would.</para>
    /// <para>When to use: Each frame, with the camera's pose.</para>
    /// <para>Expected outcome: Nothing is written when nothing changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="yawDegrees">The camera's turn.</param>
    /// <param name="distance">The camera's distance from its target.</param>
    /// <param name="viewportHeight">The viewport's height in pixels.</param>
    public void Update(double yawDegrees, double distance, double viewportHeight)
    {
        bool raised = _band.Update(_kit, CoinBadgeSize.CoinPixels(distance, viewportHeight));
        bool sized = _badge.Update(distance, viewportHeight);
        if (yawDegrees == _yaw && !raised && !sized)
        {
            return;
        }

        _yaw = yawDegrees;
        Vector3 facing = CoinStack.FacingFor(yawDegrees);
        foreach ((CoinStack stack, _, _) in _coins)
        {
            stack.Face(facing);
            if (raised)
            {
                stack.SetRaised(_kit, _band.Raised);
            }

            if (sized)
            {
                stack.SetLabelPixelSize(_badge.PixelSize);
            }
        }
    }

    /// <summary>Converts a color of the presentation project to the engine's.</summary>
    /// <remarks>
    /// <para>Purpose: The presentation project has no engine types.</para>
    /// <para>When to use: By the layers.</para>
    /// <para>Expected outcome: The same color with full alpha.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    public static Color ToColor(RgbColor color) => new(color.R / 255f, color.G / 255f, color.B / 255f);
}
