using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Units;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the coins that were lost in a playback while they flash, shrink and sink, with a burst of sparks.</summary>
/// <remarks>
/// <para>Purpose: A lost unit leaves its pile when its stage's casualty time ends, which the reference shows as a coin that is gone. Here its coin plays on as a wreck for 0.7 s. The coins and the sparks are pooled, so a frame makes nothing once the pools have grown. With <see cref="LookEffect.LostCoins"/> off nothing is drawn.</para>
/// <para>When to use: One for the match map. It calls <see cref="Show"/> each frame of a playback and <see cref="Clear"/> when it ends or the viewer changes.</para>
/// <para>Expected outcome: Each wreck is a plain coin without stem, a little nearer the camera than its hex so a pile that remains does not hide it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class WreckLayer
{
    /// <summary>The sparks that the pool holds.</summary>
    private const int BurstPool = 12;

    /// <summary>How far toward the camera the coin is moved, in world units.</summary>
    private const float TowardCamera = 0.5f;

    /// <summary>The shared meshes and materials.</summary>
    private readonly UnitCoinKit _kit;

    /// <summary>The terrain that the coins stand on.</summary>
    private readonly TerrainView _terrain;

    /// <summary>Tells whether the unit layer's symbols stand raised.</summary>
    private readonly Func<bool> _raised;

    /// <summary>The coins, made when first needed.</summary>
    private readonly List<CoinStack> _coins = [];

    /// <summary>The bursts of sparks, made when first needed.</summary>
    private readonly List<CpuParticles3D> _bursts = [];

    /// <summary>The progress of each wreck in the last frame.</summary>
    private Dictionary<UnitId, double> _before = [];

    /// <summary>The progress of each wreck in this frame.</summary>
    private Dictionary<UnitId, double> _now = [];

    /// <summary>The burst to use next.</summary>
    private int _nextBurst;

    /// <summary>Whether the lost coins are drawn.</summary>
    private static bool Enabled => LookSwitches.IsOn(LookEffect.LostCoins);

    /// <summary>Follows the MAP EFFECTS rows of the lost coins and the coin rims.</summary>
    /// <remarks>
    /// <para>Purpose: Switching the row off hides the coins that show now, and a rims change reaches the pooled coins.</para>
    /// <para>When to use: By the owner, after a row changed.</para>
    /// <para>Expected outcome: No lost coin shows with the row off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ApplySwitches()
    {
        foreach (CoinStack coin in _coins)
        {
            coin.ApplyRims(_kit);
            if (!Enabled)
            {
                coin.Root.Visible = false;
            }
        }
    }

    /// <summary>Joins the layer to a terrain and the coins' kit.</summary>
    /// <remarks>
    /// <para>Purpose: The wrecks share the unit layer's meshes and materials, and show its symbols raised or flat as its coins do, so a lost coin's symbol does not change when it becomes a wreck.</para>
    /// <para>When to use: Once, by the match map.</para>
    /// <para>Expected outcome: An empty layer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="terrain">The terrain.</param>
    /// <param name="kit">The shared meshes and materials.</param>
    /// <param name="raised">Tells whether the unit layer's symbols stand raised.</param>
    public WreckLayer(TerrainView terrain, UnitCoinKit kit, Func<bool> raised)
    {
        _terrain = terrain;
        _kit = kit;
        _raised = raised;
    }

    /// <summary>Draws the wrecks of a moment.</summary>
    /// <remarks>
    /// <para>Purpose: Puts a coin on each wreck's hex with the flash, size, sink and fade of its progress, starts the burst of one that is new, and hides what is not needed.</para>
    /// <para>When to use: Every frame while a playback runs.</para>
    /// <para>Expected outcome: The coins of the wrecks are visible and the others hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="board">The board that the playback started from, which says whose symbols are mirrored.</param>
    /// <param name="wrecks">The wrecks of the moment.</param>
    /// <param name="yawDegrees">The camera's turn.</param>
    public void Show(IUnitBoard board, ImmutableArray<PlaybackWreck> wrecks, double yawDegrees)
    {
        if (!Enabled || _terrain.Ground is not { } ground)
        {
            return;
        }

        _now.Clear();
        for (int index = 0; index < wrecks.Length; index++)
        {
            PlaybackWreck wreck = wrecks[index];
            CoinStack coin = CoinAt(index);
            Place(coin, ground, board, wreck, yawDegrees);
            _now[wreck.Unit.Id] = wreck.Progress;
            double? previous = _before.TryGetValue(wreck.Unit.Id, out double known) ? known : null;
            if (WreckMotion.BurstStarts(previous, wreck.Progress))
            {
                Burst(coin.Root.Position, coin.Root.GetParent<Node3D>());
            }
        }

        for (int index = wrecks.Length; index < _coins.Count; index++)
        {
            _coins[index].Root.Visible = false;
        }

        (_before, _now) = (_now, _before);
    }

    /// <summary>Makes the pools of coins and bursts before the first playback.</summary>
    /// <remarks>
    /// <para>Purpose: A playback's first wreck must not make nodes and a material in its frame.</para>
    /// <para>When to use: Once, while the loading screen covers the map.</para>
    /// <para>Expected outcome: Four hidden coins under the first column and the full pool of idle bursts. Nothing is made when the effect or the warm-up is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void WarmUp()
    {
        if (!Enabled || !LookSwitches.IsOn(LookEffect.Warmup))
        {
            return;
        }

        Node3D column = _terrain.ColumnAt(0);
        while (_coins.Count < 4)
        {
            CoinStack coin = new(_kit, stem: false);
            coin.Root.Visible = false;
            column.AddChild(coin.Root);
            _coins.Add(coin);
        }

        while (_bursts.Count < BurstPool)
        {
            CpuParticles3D burst = MakeBurst();
            column.AddChild(burst);
            _bursts.Add(burst);
        }
    }

    /// <summary>Hides every wreck and forgets what was shown.</summary>
    /// <remarks>
    /// <para>Purpose: A playback that ends or a changed viewer must not leave a coin or a spark behind.</para>
    /// <para>When to use: When a playback ends, and when the viewer changes.</para>
    /// <para>Expected outcome: Nothing shows and the next wreck starts a burst again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        foreach (CoinStack coin in _coins)
        {
            coin.Root.Visible = false;
        }

        foreach (CpuParticles3D burst in _bursts)
        {
            burst.Emitting = false;
        }

        _before.Clear();
        _now.Clear();
    }

    /// <summary>Gives the coin for a wreck's place in the list.</summary>
    /// <remarks>
    /// <para>Purpose: Grows the pool by one coin when needed.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: A coin without a stem.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="index">The place in the list.</param>
    private CoinStack CoinAt(int index)
    {
        while (_coins.Count <= index)
        {
            _coins.Add(new CoinStack(_kit, stem: false));
        }

        return _coins[index];
    }

    /// <summary>Sets one coin to a wreck.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the look of the unit's pile, the flash and the fade, and the size, sink and place.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: The coin is visible at the wreck's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="coin">The coin.</param>
    /// <param name="ground">The drawn ground.</param>
    /// <param name="board">The board.</param>
    /// <param name="wreck">The wreck.</param>
    /// <param name="yawDegrees">The camera's turn.</param>
    private void Place(CoinStack coin, DrawnGround ground, IUnitBoard board, PlaybackWreck wreck, double yawDegrees)
    {
        SurfaceFrame frame = ground.Surface.Frame;
        WorldPoint at = frame.WorldAt(HexGrid.Center(wreck.Cell));
        float mix = Quantize((float)WreckMotion.FlashMix(wreck.Progress));
        float alpha = Quantize((float)WreckMotion.Alpha(wreck.Progress));
        CoinLook look = CoinLooks.OfOwner(board, wreck.Unit.Owner, UnitCoinKit.NameOf(wreck.Unit.Type), alpha, 1, 1, false);
        coin.Set(_kit, look with { Body = Whiten(look.Body, mix) }, false);
        coin.SetRaised(_kit, _raised());
        coin.Face(CoinStack.FacingFor(yawDegrees));
        coin.SetSize((float)WreckMotion.Scale(wreck.Progress));
        float yaw = Mathf.DegToRad((float)yawDegrees);
        coin.Root.Position = new Vector3(
            (float)at.X + (Mathf.Sin(yaw) * TowardCamera),
            (float)TokenPlacement.UndersideHeight(ground, at.X, at.Z) - (float)WreckMotion.Sink(wreck.Progress),
            (float)at.Z + (Mathf.Cos(yaw) * TowardCamera));
        Node3D column = _terrain.ColumnAt(TerrainColumns.IndexOf(frame, at.X));
        if (coin.Root.GetParent() != column)
        {
            coin.Root.GetParent()?.RemoveChild(coin.Root);
            column.AddChild(coin.Root);
        }

        coin.Root.Visible = true;
    }

    /// <summary>Starts one burst of sparks at a point.</summary>
    /// <remarks>
    /// <para>Purpose: 18 sparks fly up and out for 0.55 s, from yellow through orange to dark gray and clear.</para>
    /// <para>When to use: When a wreck first shows.</para>
    /// <para>Expected outcome: The next burst of the pool restarts at the point.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="at">Where, in the coordinates of the column.</param>
    /// <param name="column">The terrain column that carries the burst.</param>
    private void Burst(Vector3 at, Node3D column)
    {
        if (_bursts.Count < BurstPool)
        {
            _bursts.Add(MakeBurst());
        }

        CpuParticles3D burst = _bursts[_nextBurst];
        _nextBurst = (_nextBurst + 1) % BurstPool;
        if (burst.GetParent() != column)
        {
            burst.GetParent()?.RemoveChild(burst);
            column.AddChild(burst);
        }

        burst.Position = at + new Vector3(0f, 1.5f, 0f);
        burst.Restart();
        burst.Emitting = true;
    }

    /// <summary>Makes one burst of sparks.</summary>
    /// <remarks>
    /// <para>Purpose: A one-shot particle system with billboard quads that fade out.</para>
    /// <para>When to use: When the pool needs another.</para>
    /// <para>Expected outcome: A burst that is not emitting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static CpuParticles3D MakeBurst()
    {
        var ramp = new Gradient
        {
            Offsets = [0f, 0.45f, 1f],
            Colors = [new Color("FFE08A"), new Color("E0702A"), new Color(0x3A / 255f, 0x3A / 255f, 0x3A / 255f, 0f)],
        };
        return new CpuParticles3D
        {
            Emitting = false,
            OneShot = true,
            Amount = BurstAmount,
            Lifetime = 0.55,
            Explosiveness = 1f,
            Direction = Vector3.Up,
            Spread = 70f,
            InitialVelocityMin = 3f,
            InitialVelocityMax = 6f,
            Gravity = new Vector3(0f, -6f, 0f),
            ScaleAmountMin = 0.35f,
            ScaleAmountMax = 0.6f,
            ColorRamp = ramp,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Mesh = new QuadMesh { Size = Vector2.One, Material = SparkMaterial.Value },
        };
    }

    /// <summary>The number of sparks in a burst.</summary>
    private const int BurstAmount = 18;

    /// <summary>The material of the sparks: unshaded, drawn over the coins, colored by the particle.</summary>
    private static readonly Lazy<StandardMaterial3D> SparkMaterial = new(() => new StandardMaterial3D
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        VertexColorUseAsAlbedo = true,
        BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles,
        BillboardKeepScale = true,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        NoDepthTest = true,
        RenderPriority = MapDrawOrder.Playback,
    });

    /// <summary>Rounds a share to a tenth.</summary>
    /// <remarks>
    /// <para>Purpose: The materials are cached by color and opacity, so a smooth curve must land on a few values.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: A number from 0 to 1 in steps of 0.1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="value">The share.</param>
    private static float Quantize(float value) => Mathf.Round(value * 10f) / 10f;

    /// <summary>Mixes a color toward white.</summary>
    /// <remarks>
    /// <para>Purpose: The flash of a lost coin.</para>
    /// <para>When to use: By <see cref="Place"/>.</para>
    /// <para>Expected outcome: The color itself at 0 and white at 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    /// <param name="mix">The share of white.</param>
    private static RgbColor Whiten(RgbColor color, float mix) => new(
        (byte)Math.Round(color.R + ((255 - color.R) * mix)),
        (byte)Math.Round(color.G + ((255 - color.G) * mix)),
        (byte)Math.Round(color.B + ((255 - color.B) * mix)));
}
