using System.Text.RegularExpressions;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Godot;

/// <summary>Checks that the client holds every resource it makes in code until Godot has taken it.</summary>
/// <remarks>
/// <para>Purpose: A binding passes only a resource's native pointer to the engine, so a resource made inside the call that hands it over can be collected before Godot holds it, which logs "Handle is not initialized" (godotengine/godot#112067). The engine calls that take a resource go through <c>HeldCalls</c>, and a property is set from a local that <c>GC.KeepAlive</c> holds after it.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: No line of <c>AgentWars.Godot</c> calls one of those engine methods directly, sets a resource property to a resource made in place, or hands a resource made in place to another engine call that takes one. The check reads patterns, so it does not see a resource that a method returns, such as <c>Mesh = MeshOf(part)</c>, nor a local without <c>GC.KeepAlive</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class GodotResourceLifetimeTests
{
    [GeneratedRegex(@"\b(?:AddThemeStyleboxOverride|AddThemeIconOverride|DrawStyleBox|AddImage)\s*\(|\.(?:SetStylebox|SetIcon)\s*\(|\bImageTexture\.CreateFromImage\s*\(")]
    private static partial Regex RawCallPattern();

    [GeneratedRegex(@"(?:^\s*|[{,(]\s*|\.)(?:Mesh|Multimesh|Material|MaterialOverride|MaterialOverlay|Texture|Environment|Gradient|ColorRamp|Atlas|Font|BaseFont|Theme|Shader|ButtonGroup)\s*=\s*(?:new\b|HeldCalls\.TextureOf\()")]
    private static partial Regex PropertyInPlacePattern();

    [GeneratedRegex(@"\b(?:SetShaderParameter|AddThemeFontOverride|SetTextureImage|PushInput|ParseInputEvent)\s*\(.*(?:\bnew\s+(?:\w*Texture(?:2D)?|Font\w+|Image|InputEvent\w+)\b|TextureOf\()")]
    private static partial Regex ArgumentInPlacePattern();

    /// <summary>Lists each line that can lose a resource to the garbage collector.</summary>
    [Fact]
    public void EveryResourceTheClientMakesIsHeldUntilGodotHasIt()
    {
        var offenders = new List<string>();
        foreach ((string relative, string absolute) in RepositoryFiles.SourceFiles().Where(file => file.Relative.StartsWith("AgentWars.Godot/", StringComparison.Ordinal) && !file.Relative.EndsWith("/HeldCalls.cs", StringComparison.Ordinal)))
        {
            string[] lines = File.ReadAllText(absolute).Split('\n');
            for (int index = 0; index < lines.Length; index++)
            {
                if (IsOffence(lines[index]))
                {
                    offenders.Add($"{relative}:{index + 1} {lines[index].Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "Hand each resource to Godot through HeldCalls, or keep it in a local and call GC.KeepAlive after setting it:\n" + string.Join('\n', offenders));
    }

    /// <summary>Shows that each pattern is found, also inside an initializer.</summary>
    /// <param name="line">A line that loses a resource.</param>
    [Theory]
    [InlineData("        frame.AddThemeStyleboxOverride(\"panel\", box);")]
    [InlineData("        _slider.AddThemeIconOverride(\"grabber\", icon);")]
    [InlineData("            DrawStyleBox(box, rect);")]
    [InlineData("            label.AddImage(picture, 15, 10);")]
    [InlineData("        theme.SetStylebox(\"panel\", \"PanelContainer\", box);")]
    [InlineData("        theme.SetIcon(\"checked\", \"CheckBox\", icon);")]
    [InlineData("        var texture = ImageTexture.CreateFromImage(image);")]
    [InlineData("        Mesh = new QuadMesh { Size = Vector2.One };")]
    [InlineData("        Mesh = new()")]
    [InlineData("        var node = new MeshInstance3D { Name = name, Mesh = new QuadMesh() };")]
    [InlineData("        quad.Material = new StandardMaterial3D();")]
    [InlineData("        new() { Texture = HeldCalls.TextureOf(image) };")]
    [InlineData("        material.SetShaderParameter(\"noise\", HeldCalls.TextureOf(image));")]
    [InlineData("        label.AddThemeFontOverride(\"font\", new FontVariation { SpacingGlyph = 4 });")]
    [InlineData("        viewport.PushInput(new InputEventMouseMotion { Position = at });")]
    public void TheCheckFindsAResourceThatNothingHolds(string line) => Assert.True(IsOffence(line));

    /// <summary>Shows that the safe forms are not found.</summary>
    /// <param name="line">A line that is safe.</param>
    [Theory]
    [InlineData("        frame.OverrideStylebox(\"panel\", new StyleBoxFlat());")]
    [InlineData("        theme.PutIcon(\"checked\", \"CheckBox\", icon);")]
    [InlineData("        Mesh = quad;")]
    [InlineData("    private static readonly CylinderMesh DiskMesh = new() { Height = 0.05f };")]
    [InlineData("        // Mesh = new QuadMesh();")]
    [InlineData("        SetIcon(node, texture);")]
    [InlineData("        material.SetShaderParameter(\"tint\", new Color(1f, 0f, 0f));")]
    [InlineData("        material.SetShaderParameter(\"size\", new Vector2(2f, 2f));")]
    public void TheCheckLeavesSafeLinesAlone(string line) => Assert.False(IsOffence(line));

    private static bool IsOffence(string line) =>
        !line.TrimStart().StartsWith("//", StringComparison.Ordinal)
        && (RawCallPattern().IsMatch(line) || PropertyInPlacePattern().IsMatch(line) || ArgumentInPlacePattern().IsMatch(line));
}
