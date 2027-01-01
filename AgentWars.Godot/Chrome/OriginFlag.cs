using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The flag of the place where a unit was born.</summary>
/// <remarks>
/// <para>Purpose: Shows one cell of the flag picture. A unit with no known code, or a code with no flag of its own or its country's, shows the placeholder cell.</para>
/// <para>When to use: In each row of the stack callout and the selection panel.</para>
/// <para>Expected outcome: A flag of 15 by 10 pixels (1.125 by 0.75 of a 13 px em) with a thin outline.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class OriginFlag : TextureRect
{
    /// <summary>The picture that holds every flag.</summary>
    /// <remarks>
    /// <para>Purpose: Loaded once and shared by every flag control.</para>
    /// <para>When to use: By <see cref="Show"/>.</para>
    /// <para>Expected outcome: Null until the first flag is shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Texture2D? _picture;

    /// <summary>Builds the control at its fixed size.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps rows aligned whatever flag they show.</para>
    /// <para>When to use: When a row is built.</para>
    /// <para>Expected outcome: An empty flag of 15 by 10 pixels.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public OriginFlag()
    {
        CustomMinimumSize = new Vector2(15f, 10f);
        MouseFilter = MouseFilterEnum.Pass;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        StretchMode = StretchModeEnum.Scale;
        TextureFilter = TextureFilterEnum.Linear;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    /// <summary>Shows the flag of a code.</summary>
    /// <remarks>
    /// <para>Purpose: Looks the code up in the atlas and shows its cell of the picture.</para>
    /// <para>When to use: When a row is filled.</para>
    /// <para>Expected outcome: The flag, or the placeholder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="atlas">The index of the flags for the match's map.</param>
    /// <param name="originCode">The unit's origin code, or null.</param>
    public void Show(FlagAtlas atlas, string? originCode)
    {
        _picture ??= KeptResources.Load<Texture2D>("res://Assets/Flags/flags.png");
        FlagBox box = atlas.BoxOf(originCode);
        var cut = new AtlasTexture { Atlas = _picture, Region = new Rect2(box.X, box.Y, box.Width, box.Height) };
        Texture = cut;
        GC.KeepAlive(cut);
    }
}
