using AgentWars.Presentation.Board;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Terrain;

/// <summary>Draws the cracks of a damaged piece.</summary>
/// <remarks>
/// <para>Purpose: A thin mesh over each cracked disk, and a body of separate disks when one sits askew.</para>
/// <para>When to use: By <see cref="UnitPiece"/> when its look changes.</para>
/// <para>Expected outcome: Nothing drawn for a whole piece.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class PieceCracks
{
    /// <summary>The node the meshes hang from.</summary>
    /// <remarks>
    /// <para>Purpose: The cracks move and scale with the piece.</para>
    /// <para>When to use: When a mesh is made.</para>
    /// <para>Expected outcome: The piece's head.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Node3D _head;

    /// <summary>The meshes made so far.</summary>
    /// <remarks>
    /// <para>Purpose: A piece reuses them as its look changes.</para>
    /// <para>When to use: By <see cref="Add"/>.</para>
    /// <para>Expected outcome: Those past the used ones are hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<MeshInstance3D> _meshes = [];

    /// <summary>The damage drawn now.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each layer its slip.</para>
    /// <para>When to use: By <see cref="SlipOf"/>.</para>
    /// <para>Expected outcome: Null for a whole piece.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private PileDamage? _damage;

    /// <summary>How many meshes the look shows.</summary>
    /// <remarks>
    /// <para>Purpose: Counts through the pool.</para>
    /// <para>When to use: While <see cref="Set"/> runs.</para>
    /// <para>Expected outcome: At most the meshes made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private int _used;

    /// <summary>Takes the node the piece scales.</summary>
    /// <remarks>
    /// <para>Purpose: The cracks move and scale with the piece.</para>
    /// <para>When to use: Once for each piece.</para>
    /// <para>Expected outcome: Ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="head">The piece's head.</param>
    public PieceCracks(Node3D head) => _head = head;

    /// <summary>Draws the damage of a look.</summary>
    /// <remarks>
    /// <para>Purpose: Rebuilds from pooled meshes.</para>
    /// <para>When to use: When the look changes.</para>
    /// <para>Expected outcome: Returns whether the body was built from separate disks, so the piece hides its own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kit">The shared meshes.</param>
    /// <param name="look">The look.</param>
    /// <param name="layers">The drawn layers.</param>
    public bool Set(UnitPieceKit kit, PieceLook look, int layers)
    {
        _damage = look.Damage;
        _used = 0;
        bool askew = _damage is { IsAskew: true };
        if (askew)
        {
            ShaderMaterial paint = kit.Paint(look.Body, look.Alpha, PieceRim.Disc);
            for (int layer = 0; layer < layers; layer++)
            {
                Add(kit.Layers(1), paint, SlipOf(layer) + new Vector3(0f, (float)(layer * PieceGeometry.LayerThickness), 0f), 0f);
            }
        }

        if (_damage is not null)
        {
            ShaderMaterial dark = kit.Paint(CrackColors.Dark, look.Alpha, PieceRim.None);
            ShaderMaterial pale = kit.Paint(CrackColors.Pale, look.Alpha, PieceRim.None);
            foreach (LayerDamage damage in _damage.Layers)
            {
                bool top = damage.Layer == layers - 1;
                Vector3 at = SlipOf(damage.Layer) + new Vector3(0f, (float)(damage.Layer * PieceGeometry.LayerThickness), 0f);
                float turn = (float)damage.TurnDegrees;
                Add(kit.Crack(damage.Level, damage.Pattern, top, true), pale, at, turn);
                Add(kit.Crack(damage.Level, damage.Pattern, top, false), dark, at, turn);
            }
        }

        for (int index = _used; index < _meshes.Count; index++)
        {
            _meshes[index].Visible = false;
        }

        return askew;
    }

    /// <summary>How far a layer sits to the side.</summary>
    /// <remarks>
    /// <para>Purpose: A selection band follows its disk.</para>
    /// <para>When to use: By the piece.</para>
    /// <para>Expected outcome: Zero for a layer in place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="layer">The layer.</param>
    public Vector3 SlipOf(int layer)
    {
        if (_damage is not null)
        {
            foreach (LayerDamage damage in _damage.Layers)
            {
                if (damage.Layer == layer)
                {
                    return new Vector3((float)damage.SlipX, 0f, (float)damage.SlipZ);
                }
            }
        }

        return Vector3.Zero;
    }

    /// <summary>Shows one pooled mesh.</summary>
    /// <remarks>
    /// <para>Purpose: Reuses what the piece already made.</para>
    /// <para>When to use: By <see cref="Set"/>.</para>
    /// <para>Expected outcome: A visible mesh.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="mesh">The mesh.</param>
    /// <param name="paint">Its paint.</param>
    /// <param name="at">Where it goes.</param>
    /// <param name="turnDegrees">Its turn about the axis.</param>
    private void Add(ArrayMesh mesh, ShaderMaterial paint, Vector3 at, float turnDegrees)
    {
        if (_used == _meshes.Count)
        {
            var made = new MeshInstance3D { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            _meshes.Add(made);
            _head.AddChild(made);
        }

        MeshInstance3D shown = _meshes[_used++];
        shown.Mesh = mesh;
        shown.MaterialOverride = paint;
        shown.Position = at;
        shown.RotationDegrees = new Vector3(0f, turnDegrees, 0f);
        shown.Visible = true;
    }
}
