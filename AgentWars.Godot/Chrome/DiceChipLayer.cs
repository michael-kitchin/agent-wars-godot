using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Style;
using AgentWars.Godot.Terrain;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Draws the dice chips of a playback over the map.</summary>
/// <remarks>
/// <para>Purpose: A chip lists the dice of one combat phase in one hex. It follows its hex on the screen, is pulled back inside the map near the edges, fades in and out, and takes no input.</para>
/// <para>When to use: The match chrome adds one layer, and calls <see cref="Show"/> each frame of a playback and <see cref="Clear"/> when it ends.</para>
/// <para>Expected outcome: One small panel for each chip that is showing. Panels are made when more chips show at once than ever before, and are reused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class DiceChipLayer : Control
{
    /// <summary>The gap between the screen's edge and a chip.</summary>
    private const float Margin = 8f;

    /// <summary>The space kept clear at the top for the top bar.</summary>
    private const float TopBarHeight = 76f;

    /// <summary>How far below its hex's center a chip hangs, which is just below the coin, as the reference's chip sits under its marker.</summary>
    private const float Below = 24f;

    /// <summary>The chip panels, made on demand.</summary>
    private readonly List<ChipPanel> _pool = [];

    /// <summary>Makes the layer fill the screen and ignore the mouse.</summary>
    /// <remarks>
    /// <para>Purpose: A chip never covers a click.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A full-screen control that passes every click on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>Shows the chips of one moment.</summary>
    /// <remarks>
    /// <para>Purpose: Places each chip over its hex and sets its opacity.</para>
    /// <para>When to use: Every frame while a playback runs.</para>
    /// <para>Expected outcome: The chips of the moment are visible and the others hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chips">The chips that are showing.</param>
    /// <param name="screenOf">Gives where a hex is on the screen, or null when it is behind the camera.</param>
    /// <param name="mirrored">Tells whether an owner's symbols are drawn mirrored.</param>
    public void Show(ImmutableArray<DiceChipMoment> chips, Func<HexCell, Vector2?> screenOf, Func<Owner, bool> mirrored)
    {
        Vector2 size = Size;
        int used = 0;
        foreach (DiceChipMoment moment in chips)
        {
            if (screenOf(moment.Chip.Cell) is not { } at)
            {
                continue;
            }

            if (used == _pool.Count)
            {
                var made = new ChipPanel(mirrored);
                AddChild(made);
                _pool.Add(made);
            }

            ChipPanel panel = _pool[used++];
            panel.Set(moment.Chip);
            Vector2 chipSize = panel.BoxSize();
            panel.Size = chipSize;
            float x = Math.Clamp(at.X - (chipSize.X / 2f), Margin, Math.Max(Margin, size.X - chipSize.X - Margin));
            float y = Math.Clamp(at.Y + Below, TopBarHeight, Math.Max(TopBarHeight, size.Y - chipSize.Y - Margin));
            panel.Position = new Vector2(x, y);
            panel.Modulate = new Color(1f, 1f, 1f, (float)moment.Opacity);
            panel.Visible = true;
        }

        for (int index = used; index < _pool.Count; index++)
        {
            _pool[index].Visible = false;
        }
    }

    /// <summary>Hides every chip.</summary>
    /// <remarks>
    /// <para>Purpose: Ends a playback.</para>
    /// <para>When to use: When a playback ends.</para>
    /// <para>Expected outcome: No chip shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        foreach (ChipPanel panel in _pool)
        {
            panel.Visible = false;
        }
    }

    /// <summary>Gives the short name of a unit type's picture.</summary>
    /// <remarks>
    /// <para>Purpose: The mini token shows the type's symbol from the same pictures as the coins.</para>
    /// <para>When to use: When a token is drawn.</para>
    /// <para>Expected outcome: A picture name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    private static string PictureOf(UnitType type) => UnitCoinKit.NameOf(type);

    /// <summary>One piece of a chip line: colored text or a mini token.</summary>
    /// <param name="Text">The text, or null for a token.</param>
    /// <param name="Color">The text color.</param>
    /// <param name="Owner">The token's owner.</param>
    /// <param name="Unit">The token's type.</param>
    /// <param name="IsToken">Whether the piece is a token.</param>
    private readonly record struct Piece(string? Text, Color Color, Owner? Owner, UnitType? Unit, bool IsToken);

    /// <summary>One chip's panel, drawn the way the reference draws it.</summary>
    /// <remarks>
    /// <para>Purpose: A `#1b2838` box at 92% with a 1 px `#5a7090` border and 3 px corners. Each row is 14 px high: the tag, a 6 px token or a name for infrastructure, the faces or a tally, and the hit number, in bold 10 px with 3 px between pieces and 1 px between rows.</para>
    /// <para>When to use: Only by <see cref="DiceChipLayer"/>.</para>
    /// <para>Expected outcome: A panel that shows the chip it was last given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed partial class ChipPanel : Control
    {
        private const float RowHeight = 14f;
        private const float PadX = 4f;
        private const float PadY = 3f;
        private const float Gap = 3f;
        private const float RowGap = 1f;
        private const float TokenRadius = 6f;
        private const float GlyphSize = 10f;
        private const int FontSize = 10;

        private static readonly Color Background = new(27f / 255f, 40f / 255f, 56f / 255f, 0.92f);
        private static readonly Color Border = new(0x5a / 255f, 0x70 / 255f, 0x90 / 255f);
        private static readonly Color Text = new(0xf4 / 255f, 0xf6 / 255f, 0xf8 / 255f);
        private static readonly Color Tag = new(0xb7 / 255f, 0xc4 / 255f, 0xd4 / 255f);
        private static readonly Color Hit = new(0x86 / 255f, 0xef / 255f, 0xac / 255f);
        private static readonly Color Miss = new(0x8a / 255f, 0xa0 / 255f, 0xb8 / 255f);

        private static readonly SystemFont Bold = new() { FontNames = new[] { "system-ui", "Segoe UI", "Segoe UI Symbol", "sans-serif" }, FontWeight = 700 };

        private readonly Func<Owner, bool> _mirrored;

        private List<List<Piece>> _lines = [];

        private DiceChip? _chip;

        /// <summary>Makes the panel.</summary>
        /// <remarks>
        /// <para>Purpose: Lets every click through.</para>
        /// <para>When to use: When the layer needs a panel.</para>
        /// <para>Expected outcome: A hidden panel.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="mirrored">Tells whether an owner's symbols are drawn mirrored.</param>
        public ChipPanel(Func<Owner, bool> mirrored)
        {
            _mirrored = mirrored;
            MouseFilter = MouseFilterEnum.Ignore;
            Visible = false;
        }

        /// <summary>Gives the size of the chip's box.</summary>
        /// <remarks>
        /// <para>Purpose: The layer places the box by its size.</para>
        /// <para>When to use: After <see cref="Set"/>.</para>
        /// <para>Expected outcome: The widest line plus the padding, by the rows plus the padding.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public Vector2 BoxSize()
        {
            float width = 0f;
            foreach (List<Piece> line in _lines)
            {
                width = Math.Max(width, line.Sum(PieceWidth) + (Gap * Math.Max(0, line.Count - 1)));
            }

            return new Vector2(width + (2f * PadX), (_lines.Count * RowHeight) + (Math.Max(0, _lines.Count - 1) * RowGap) + (2f * PadY));
        }

        /// <summary>Shows a chip.</summary>
        /// <remarks>
        /// <para>Purpose: Lays the lines out only when the chip changed.</para>
        /// <para>When to use: Every frame that the chip shows.</para>
        /// <para>Expected outcome: The panel holds the chip's lines.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="chip">The chip.</param>
        public void Set(DiceChip chip)
        {
            if (ReferenceEquals(_chip, chip))
            {
                return;
            }

            _chip = chip;
            _lines = [];
            foreach (DiceChipRow row in chip.Rows)
            {
                var line = new List<Piece> { new(row.Tag.ToString().ToUpperInvariant(), Tag, null, null, false) };
                line.Add(SubjectOf(row));
                if (row.Faces.IsDefaultOrEmpty)
                {
                    line.Add(new Piece(row.HitCount.ToString(CultureInfo.InvariantCulture), Hit, null, null, false));
                    line.Add(new Piece("/" + row.RollCount.ToString(CultureInfo.InvariantCulture), Text, null, null, false));
                }
                else
                {
                    foreach (double face in row.Faces)
                    {
                        line.Add(new Piece(face.ToString("0.##", CultureInfo.InvariantCulture), face <= row.Threshold ? Hit : Miss, null, null, false));
                    }
                }

                line.Add(new Piece("\u2264" + row.Threshold.ToString(CultureInfo.InvariantCulture), Text, null, null, false));
                _lines.Add(line);
            }

            if (chip.HiddenRowCount > 0)
            {
                _lines.Add([new Piece("+" + chip.HiddenRowCount.ToString(CultureInfo.InvariantCulture) + " more", Tag, null, null, false)]);
            }

            QueueRedraw();
        }

        private static Piece SubjectOf(DiceChipRow row)
        {
            if (row.Owner is null)
            {
                string label = row.Defense switch
                {
                    StrikeTarget.Urban => "City",
                    StrikeTarget.Airport => "Airport",
                    StrikeTarget.Seaport => "Port",
                    _ => "gun",
                };
                return new Piece(label, Text, null, null, false);
            }

            return new Piece(null, Text, row.Owner, row.Unit ?? UnitType.Infantry, true);
        }

        private static float PieceWidth(Piece piece) =>
            piece.IsToken ? TokenRadius * 2f : Bold.GetStringSize(piece.Text ?? string.Empty, HorizontalAlignment.Left, -1, FontSize).X;

        /// <summary>Draws the box and its lines.</summary>
        /// <remarks>
        /// <para>Purpose: The reference's chip painting.</para>
        /// <para>When to use: Called by the engine.</para>
        /// <para>Expected outcome: The chip.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public override void _Draw()
        {
            Vector2 size = BoxSize();
            var box = new StyleBoxFlat { BgColor = Background, BorderColor = Border };
            box.SetBorderWidthAll(1);
            box.SetCornerRadiusAll(3);
            DrawStyleBox(box, new Rect2(Vector2.Zero, size));
            for (int index = 0; index < _lines.Count; index++)
            {
                float centerY = PadY + (index * (RowHeight + RowGap)) + (RowHeight / 2f);
                float x = PadX;
                foreach (Piece piece in _lines[index])
                {
                    if (piece.IsToken)
                    {
                        DrawToken(new Vector2(x + TokenRadius, centerY), piece);
                    }
                    else
                    {
                        DrawString(Bold, new Vector2(x, centerY + (FontSize * 0.36f)), piece.Text!, HorizontalAlignment.Left, -1f, FontSize, piece.Color);
                    }

                    x += PieceWidth(piece) + Gap;
                }
            }
        }

        private void DrawToken(Vector2 center, Piece piece)
        {
            Owner owner = piece.Owner!.Value;
            SeatColors colors = SeatPalettes.Of(owner);
            DrawCircle(center, TokenRadius, TokenLayer.ToColor(colors.Map));
            DrawArc(center, TokenRadius, 0f, Mathf.Tau, 24, TokenLayer.ToColor(colors.Text), 1f, true);
            var picture = GD.Load<Texture2D>($"res://Assets/Units/{PictureOf(piece.Unit!.Value)}.svg");
            float half = GlyphSize / 2f;
            bool flip = _mirrored(owner);
            // A negative width mirrors the picture but keeps the rectangle's left edge, so the edge stays at the token's left.
            DrawTextureRect(picture, new Rect2(center.X - half, center.Y - half, flip ? -GlyphSize : GlyphSize, GlyphSize), false, Colors.White);
        }
    }
}
