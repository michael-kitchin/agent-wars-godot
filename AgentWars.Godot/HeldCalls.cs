using Godot;

namespace AgentWars.Godot;

/// <summary>Engine calls that take a resource, each holding its C# object until the call returns.</summary>
/// <remarks>
/// <para>Purpose: A binding passes only a resource's native pointer to the engine, so a resource made inside the call, such as <c>new StyleBoxFlat()</c>, has nothing in C# that holds it once the pointer has been read. A garbage collection before Godot takes its own reference then collects the C# object, which leaves its handle empty, and Godot logs "Handle is not initialized" when it next swaps or clears the handle (godotengine/godot#112067). Godot 4.8 keeps only the object a method is called on alive (godotengine/godot#124714), and the change that would keep the arguments alive (godotengine/godot#124820) is still open. <see cref="GC.KeepAlive"/> after the call does no work at run time and closes the gap.</para>
/// <para>When to use: Every time a resource made in code goes to one of these engine calls. For a property, such as <c>Mesh</c> or <c>Texture</c>, keep the resource in a local and call <see cref="GC.KeepAlive"/> after setting it.</para>
/// <para>Expected outcome: The same engine call with the same values, and no resource collected during it.</para>
/// <para>Exceptions: What the engine call raises.</para>
/// </remarks>
internal static class HeldCalls
{
    /// <summary>Overrides a theme style box of a control.</summary>
    /// <param name="control">The control.</param>
    /// <param name="name">The style box's theme name.</param>
    /// <param name="box">The box, which may be new.</param>
    public static void OverrideStylebox(this Control control, StringName name, StyleBox box)
    {
        control.AddThemeStyleboxOverride(name, box);
        GC.KeepAlive(box);
    }

    /// <summary>Overrides a theme icon of a control.</summary>
    /// <param name="control">The control.</param>
    /// <param name="name">The icon's theme name.</param>
    /// <param name="icon">The icon, which may be new.</param>
    public static void OverrideIcon(this Control control, StringName name, Texture2D icon)
    {
        control.AddThemeIconOverride(name, icon);
        GC.KeepAlive(icon);
    }

    /// <summary>Overrides a theme font of a control.</summary>
    /// <param name="control">The control.</param>
    /// <param name="name">The font's theme name.</param>
    /// <param name="font">The font, which may be new.</param>
    public static void OverrideFont(this Control control, StringName name, Font font)
    {
        control.AddThemeFontOverride(name, font);
        GC.KeepAlive(font);
    }

    /// <summary>Sets a theme's style box.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="name">The style box's name.</param>
    /// <param name="themeType">The control type it belongs to.</param>
    /// <param name="box">The box, which may be new.</param>
    public static void PutStylebox(this Theme theme, StringName name, StringName themeType, StyleBox box)
    {
        theme.SetStylebox(name, themeType, box);
        GC.KeepAlive(box);
    }

    /// <summary>Sets a theme's icon.</summary>
    /// <param name="theme">The theme.</param>
    /// <param name="name">The icon's name.</param>
    /// <param name="themeType">The control type it belongs to.</param>
    /// <param name="icon">The icon, which may be new.</param>
    public static void PutIcon(this Theme theme, StringName name, StringName themeType, Texture2D icon)
    {
        theme.SetIcon(name, themeType, icon);
        GC.KeepAlive(icon);
    }

    /// <summary>Adds an inline picture to rich text, with the engine's default tint and alignment.</summary>
    /// <param name="label">The text.</param>
    /// <param name="image">The picture, which may be new.</param>
    /// <param name="width">The drawn width.</param>
    /// <param name="height">The drawn height.</param>
    public static void PutImage(this RichTextLabel label, Texture2D image, int width, int height)
    {
        label.AddImage(image, width, height);
        GC.KeepAlive(image);
    }

    /// <summary>Draws a style box on a canvas item.</summary>
    /// <param name="item">The canvas item, inside its draw callback.</param>
    /// <param name="box">The box, which may be new.</param>
    /// <param name="rect">Where to draw it.</param>
    public static void DrawBox(this CanvasItem item, StyleBox box, Rect2 rect)
    {
        item.DrawStyleBox(box, rect);
        GC.KeepAlive(box);
    }

    /// <summary>Gives a shader a texture.</summary>
    /// <param name="material">The material.</param>
    /// <param name="name">The shader parameter.</param>
    /// <param name="texture">The texture, which may be new.</param>
    public static void PutTexture(this ShaderMaterial material, StringName name, Texture2D texture)
    {
        material.SetShaderParameter(name, texture);
        GC.KeepAlive(texture);
    }

    /// <summary>Makes a texture of an image.</summary>
    /// <param name="image">The image, which may be new.</param>
    public static ImageTexture TextureOf(Image image)
    {
        ImageTexture texture = ImageTexture.CreateFromImage(image);
        GC.KeepAlive(image);
        return texture;
    }
}
