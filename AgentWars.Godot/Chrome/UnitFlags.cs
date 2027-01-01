using AgentWars.Core.Units;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Makes the origin flags of unit rows, each with its Bonuses tip.</summary>
/// <remarks>
/// <para>Purpose: Every row that shows a unit's origin flag asks here, so a flag on the callout and one on the selection panel show the same tip.</para>
/// <para>When to use: One for each view, held by the chrome and handed to the callout and the panel.</para>
/// <para>Expected outcome: A flag that shows the Bonuses tip of its unit when the pointer rests on it, and no tip for a unit that has none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class UnitFlags
{
    /// <summary>The flag index.</summary>
    private readonly FlagAtlas _atlas;

    /// <summary>The tips of the view's own units.</summary>
    private readonly UnitBonusTips _tips;

    /// <summary>Takes the index and the tips.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the flag pictures to the tips.</para>
    /// <para>When to use: When a view is shown.</para>
    /// <para>Expected outcome: A maker.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="atlas">The flag index of the match's map.</param>
    /// <param name="tips">The tips of the view's units.</param>
    public UnitFlags(FlagAtlas atlas, UnitBonusTips tips)
    {
        _atlas = atlas;
        _tips = tips;
    }

    /// <summary>The flag index.</summary>
    /// <remarks>
    /// <para>Purpose: Rows that make their own pictures read it.</para>
    /// <para>When to use: By lists that do not show tips.</para>
    /// <para>Expected outcome: The index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public FlagAtlas Atlas => _atlas;

    /// <summary>Makes the flag of a unit.</summary>
    /// <remarks>
    /// <para>Purpose: A flag with its picture and its tip.</para>
    /// <para>When to use: When a row is built.</para>
    /// <para>Expected outcome: A flag. The tip is read when it shows, so it follows the view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="code">The code of the unit's origin flag, or null.</param>
    public OriginFlag Make(UnitId unit, string? code)
    {
        var flag = new OriginFlag();
        flag.Show(_atlas, code);
        flag.SetTip(() => _tips.For(unit));
        return flag;
    }

    /// <summary>The Bonuses tip of a unit, as its flag shows it.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a whole row that names a unit show the same tip as the unit's flag.</para>
    /// <para>When to use: By a row of the stack callout.</para>
    /// <para>Expected outcome: The tip, or null for a unit that the host sent no birth record for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <returns>The tip or null.</returns>
    public TipText? TipFor(UnitId unit) => _tips.For(unit);

    /// <summary>The icons of a unit's bonuses, each showing the unit's Bonuses tip as its flag does.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a row show a unit's bonuses beside its name.</para>
    /// <para>When to use: By the stack callout.</para>
    /// <para>Expected outcome: One picture for each icon of <see cref="UnitBonusTips.IconsFor"/>, at the size that tips use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    public IEnumerable<Control> Icons(UnitId unit)
    {
        foreach (TipIcon icon in _tips.IconsFor(unit))
        {
            bool swatch = TipIcons.IsSwatch(icon);
            var picture = new TextureRect
            {
                Texture = TipPictures.Of(icon),
                CustomMinimumSize = swatch ? new Vector2(TipPictures.ChipWidth, TipPictures.ChipHeight) : new Vector2(TipPictures.IconSize, TipPictures.IconSize),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                MouseFilter = Control.MouseFilterEnum.Pass,
            };
            picture.SetTip(() => _tips.For(unit));
            yield return picture;
        }
    }
}
