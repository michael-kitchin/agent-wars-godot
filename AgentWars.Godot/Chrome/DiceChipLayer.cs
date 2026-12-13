using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Style;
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

    /// <summary>How far above its hex a chip hangs.</summary>
    private const float Lift = 34f;

    /// <summary>The color of a hit.</summary>
    private const string HitColor = "86EFAC";

    /// <summary>The color of a miss.</summary>
    private const string MissColor = "8AA0B8";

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
    public void Show(ImmutableArray<DiceChipMoment> chips, Func<HexCell, Vector2?> screenOf)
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
                var made = new ChipPanel();
                AddChild(made);
                _pool.Add(made);
            }

            ChipPanel panel = _pool[used++];
            panel.Set(moment.Chip);
            Vector2 chipSize = panel.GetCombinedMinimumSize();
            panel.Size = chipSize;
            float x = Math.Clamp(at.X - (chipSize.X / 2f), Margin, Math.Max(Margin, size.X - chipSize.X - Margin));
            float y = Math.Clamp(at.Y - chipSize.Y - Lift, TopBarHeight, Math.Max(TopBarHeight, size.Y - chipSize.Y - Margin));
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

    /// <summary>Writes the text of a chip.</summary>
    /// <remarks>
    /// <para>Purpose: One line for each row: the tag, the roller, the faces and the hit number, or a tally of hits for a row of more than three dice. Hits are green and misses gray-blue.</para>
    /// <para>When to use: When a panel takes a chip.</para>
    /// <para>Expected outcome: Text with color codes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chip">The chip.</param>
    private static string TextOf(DiceChip chip)
    {
        var text = new StringBuilder();
        foreach (DiceChipRow row in chip.Rows)
        {
            if (text.Length > 0)
            {
                text.Append('\n');
            }

            string roller = row.Owner is { } owner ? $"[color=#{HexOf(SeatPalettes.Of(owner).Map)}]{UnitName(row.Unit)}[/color]" : "[color=#B7C4D4]gun[/color]";
            text.Append(CultureInfo.InvariantCulture, $"[b]{row.Tag.ToString().ToUpperInvariant()}[/b] {roller} ");
            if (row.Faces.IsDefaultOrEmpty)
            {
                text.Append(CultureInfo.InvariantCulture, $"[color=#{HitColor}]{row.HitCount}[/color]/{row.RollCount}");
            }
            else
            {
                foreach (double face in row.Faces)
                {
                    string color = face <= row.Threshold ? HitColor : MissColor;
                    text.Append(CultureInfo.InvariantCulture, $"[color=#{color}]{face:0.##}[/color] ");
                }
            }

            text.Append(CultureInfo.InvariantCulture, $" ≤{row.Threshold}");
        }

        if (chip.HiddenRowCount > 0)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n[color=#B7C4D4]+{chip.HiddenRowCount} more[/color]");
        }

        return text.ToString();
    }

    /// <summary>Writes a color as six hexadecimal digits.</summary>
    /// <remarks>
    /// <para>Purpose: Rich text takes colors as hex codes.</para>
    /// <para>When to use: By <see cref="TextOf"/>.</para>
    /// <para>Expected outcome: Text such as <c>3A7BD5</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="color">The color.</param>
    private static string HexOf(RgbColor color) => string.Create(CultureInfo.InvariantCulture, $"{color.R:X2}{color.G:X2}{color.B:X2}");

    /// <summary>Gives the short name of a unit type.</summary>
    /// <remarks>
    /// <para>Purpose: A row names its roller's type.</para>
    /// <para>When to use: By <see cref="TextOf"/>.</para>
    /// <para>Expected outcome: A short word.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type, or null.</param>
    private static string UnitName(UnitType? type) => type switch
    {
        UnitType.Infantry => "inf",
        UnitType.Armor => "arm",
        UnitType.Naval => "nav",
        UnitType.Air => "air",
        UnitType.Missile => "msl",
        _ => "unit",
    };

    /// <summary>One chip's panel.</summary>
    /// <remarks>
    /// <para>Purpose: A dark box with a rich text label, reused for any chip.</para>
    /// <para>When to use: Only by <see cref="DiceChipLayer"/>.</para>
    /// <para>Expected outcome: A panel that shows the chip it was last given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private sealed partial class ChipPanel : PanelContainer
    {
        /// <summary>The text.</summary>
        private readonly RichTextLabel _label = new()
        {
            BbcodeEnabled = true,
            FitContent = true,
            AutowrapMode = TextServer.AutowrapMode.Off,
            ScrollActive = false,
            MouseFilter = MouseFilterEnum.Ignore,
        };

        /// <summary>The chip last written.</summary>
        private DiceChip? _chip;

        /// <summary>Makes the panel.</summary>
        /// <remarks>
        /// <para>Purpose: Styles the box and lets every click through.</para>
        /// <para>When to use: When the layer needs a panel.</para>
        /// <para>Expected outcome: A hidden panel.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        public ChipPanel()
        {
            MouseFilter = MouseFilterEnum.Ignore;
            Visible = false;
            var style = new StyleBoxFlat
            {
                BgColor = new Color(0.07f, 0.11f, 0.16f, 0.92f),
                BorderColor = new Color(0.96f, 0.77f, 0f, 0.9f),
                ContentMarginLeft = 8f,
                ContentMarginRight = 8f,
                ContentMarginTop = 5f,
                ContentMarginBottom = 5f,
                CornerRadiusBottomLeft = 4,
                CornerRadiusBottomRight = 4,
                CornerRadiusTopLeft = 4,
                CornerRadiusTopRight = 4,
            };
            style.SetBorderWidthAll(1);
            AddThemeStyleboxOverride("panel", style);
            _label.AddThemeFontSizeOverride("normal_font_size", 10);
            _label.AddThemeFontSizeOverride("bold_font_size", 10);
            _label.AddThemeColorOverride("default_color", new Color(0.96f, 0.97f, 0.97f));
            AddChild(_label);
        }

        /// <summary>Shows a chip.</summary>
        /// <remarks>
        /// <para>Purpose: Writes the text only when the chip changed.</para>
        /// <para>When to use: Every frame that the chip shows.</para>
        /// <para>Expected outcome: The label holds the chip's text.</para>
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
            _label.Text = TextOf(chip);
        }
    }
}
