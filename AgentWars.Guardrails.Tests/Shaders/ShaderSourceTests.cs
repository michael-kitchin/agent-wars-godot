using System.Text.RegularExpressions;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Shaders;

/// <summary>Keeps the hex marks in one shader file that the terrain and the lines over it share.</summary>
/// <remarks>
/// <para>Purpose: The lines that lie over the ground must hide under the hex marks by the same rule that paints the marks, so the marks live in one include file. Two copies would drift apart without any error, because a shader is only compiled when a client draws it.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: The terrain shader includes the shared file and defines none of the shared functions again.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class ShaderSourceTests
{
    /// <summary>The include line that the shaders of the map use.</summary>
    /// <remarks>
    /// <para>Purpose: Names the shared file as Godot reads it.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The include directive.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string IncludeLine = "#include \"res://Terrain/hex_marks.gdshaderinc\"";

    /// <summary>Finds the functions that a shader source defines.</summary>
    /// <remarks>
    /// <para>Purpose: A definition starts a line with a type, a name and an opening parenthesis, and ends its line with a brace.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The names of the functions in the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="source">The shader text.</param>
    private static IReadOnlyList<string> Functions(string source) =>
        [.. FunctionPattern().Matches(source).Select(match => match.Groups["name"].Value)];

    /// <summary>The pattern of a function definition.</summary>
    /// <remarks>
    /// <para>Purpose: Reads a definition at the start of a line.</para>
    /// <para>When to use: By <see cref="Functions"/>.</para>
    /// <para>Expected outcome: A match with the group <c>name</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^(?:void|float|int|bool|vec[234]|ivec2|HexMarks)\s+(?<name>\w+)\([^)]*\)\s*\{\s*$", RegexOptions.Multiline)]
    private static partial Regex FunctionPattern();

    /// <summary>Reads one shader file of the terrain folder.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the text with the line endings as they are.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: The file's text.</para>
    /// <para>Exceptions: The file is missing.</para>
    /// </remarks>
    /// <param name="name">The file's name.</param>
    private static string Read(string name) => File.ReadAllText(Path.Combine(RepositoryFiles.Root(), "AgentWars.Godot", "Terrain", name));

    /// <summary>The terrain shader includes the shared file and does not define its functions again.</summary>
    /// <remarks>
    /// <para>Purpose: The terrain paints the marks with the shared functions, so the lines over it can ask the same ones.</para>
    /// <para>When to use: Run it after changing a shader.</para>
    /// <para>Expected outcome: The include line is present, the shared file defines the mark functions, and the terrain shader defines none of them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTerrainShaderIncludesTheSharedMarksAndDefinesNoneOfThem()
    {
        string terrain = Read("terrain.gdshader");
        string shared = Read("hex_marks.gdshaderinc");
        IReadOnlyList<string> sharedFunctions = Functions(shared);

        Assert.Contains(IncludeLine, terrain, StringComparison.Ordinal);
        Assert.Contains("hex_marks_at", sharedFunctions);
        Assert.Contains("hex_mark_cover", sharedFunctions);
        Assert.Empty(Functions(terrain).Intersect(sharedFunctions, StringComparer.Ordinal));
    }

    /// <summary>The line shader includes the shared marks and lets them cover its alpha.</summary>
    /// <remarks>
    /// <para>Purpose: Roads, borders and railways must lie under the hex marks, which the terrain's shader paints itself. The line shader gets there by asking the shared file how much of its pixel the marks cover, and a change that drops either part would put lines over the marks without any other test noticing.</para>
    /// <para>When to use: Runs with the guardrail tests.</para>
    /// <para>Expected outcome: The include line is there, the shader defines none of the shared functions, and it multiplies <c>ALPHA</c> by one minus <c>hex_mark_cover</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLineShaderIncludesTheSharedMarksAndFadesWhereTheyCover()
    {
        string line = Read("ground_line.gdshaderinc");
        IReadOnlyList<string> sharedFunctions = Functions(Read("hex_marks.gdshaderinc"));

        Assert.Contains(IncludeLine, line, StringComparison.Ordinal);
        Assert.Empty(Functions(line).Intersect(sharedFunctions, StringComparer.Ordinal));
        Assert.Matches(@"ALPHA\s*=\s*[^;]*\*\s*\(\s*1\.0\s*-\s*hex_mark_cover\(", line);
    }

    /// <summary>A line over the territory border still fades under the other marks and paints the hex edge over itself.</summary>
    /// <remarks>
    /// <para>Purpose: National borders lie over the territory border and under the hex edge, the home dashes and the selection ring, and the shared file and the terrain must agree on the hex edge's color.</para>
    /// <para>When to use: Run with the guardrail tests.</para>
    /// <para>Expected outcome: The line shader uses the shared cover without the territory border and the shared hex edge, and the terrain uses the same hex edge.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLineOverTheTerritoryBorderKeepsTheOtherMarksOverIt()
    {
        string line = Read("ground_line.gdshaderinc");
        string terrain = Read("terrain.gdshader");

        Assert.Matches(@"ALPHA\s*=\s*[^;]*\*\s*\(\s*1\.0\s*-\s*hex_mark_cover_above_territory\(", line);
        Assert.Contains("hex_edge_color(marks.neutral), hex_grid_cover(marks)", line, StringComparison.Ordinal);
        Assert.Contains("hex_edge_color(neutral), hex_grid_cover(marks)", terrain, StringComparison.Ordinal);
    }

    /// <summary>Blocks and rubble mark the stencil buffer, and the streets, roads and railways leave their marks out.</summary>
    [Fact]
    public void TheStreetsRoadsAndRailwaysLieUnderTheBlocks()
    {
        Assert.Contains("stencil_mode write, 1;", Read("hint_city.gdshader"), StringComparison.Ordinal);
        Assert.DoesNotContain("stencil_mode", Read("hint_lined.gdshader"), StringComparison.Ordinal);
        Assert.Contains("stencil_mode read, compare_not_equal, 1;", Read("street_grid.gdshader"), StringComparison.Ordinal);
        Assert.Contains("stencil_mode read, compare_not_equal, 1;", Read("ground_line_under_blocks.gdshader"), StringComparison.Ordinal);
        Assert.DoesNotContain("stencil_mode", Read("ground_line.gdshader"), StringComparison.Ordinal);
    }

    /// <summary>A battle's street lines are at full strength, because only the strategic map lowers them.</summary>
    /// <remarks>
    /// <para>Purpose: A scene that never sets the uniform must draw what it drew before.</para>
    /// <para>When to use: Run with the guardrail tests.</para>
    /// <para>Expected outcome: The default is 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStreetLinesShowInFullUnlessTheMapLowersThem() =>
        Assert.Matches(@"uniform float line_strength = 1\.0;", Read("street_grid.gdshader"));

    /// <summary>Only the strategic map's block and rubble shaders can blend merge steps, and they keep the stencil mark.</summary>
    /// <remarks>
    /// <para>Purpose: A battle's blocks must be drawn as before, and a merged block must still hide the streets.</para>
    /// <para>When to use: Run with the guardrail tests.</para>
    /// <para>Expected outcome: The two older shaders do not define the blend, the two world shaders do, and the blend's uniforms are only in the guarded part of the shared file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheStrategicMapBlendsMergeSteps()
    {
        foreach (string name in (string[])["hint_city", "hint_rubble"])
        {
            Assert.DoesNotContain("CITY_MERGE", Read($"{name}.gdshader"), StringComparison.Ordinal);
            Assert.Contains("#define CITY_MERGE", Read($"{name}_world.gdshader"), StringComparison.Ordinal);
            Assert.Contains("stencil_mode write, 1;", Read($"{name}_world.gdshader"), StringComparison.Ordinal);
        }

        string shared = Read("hint_lined.gdshaderinc");
        string outside = Regex.Replace(shared, @"#ifdef CITY_MERGE.*?#endif", string.Empty, RegexOptions.Singleline);
        Assert.DoesNotMatch(@"\b(presence|leaving|cross_fade)\b", outside);
        Assert.Matches(@"instance uniform float presence = 1\.0;", shared);
    }

    /// <summary>A light or a plume shows in full at its own size unless the map says otherwise.</summary>
    /// <remarks>
    /// <para>Purpose: A battle never sets the blend's instance uniforms, and the shared includes of the lights and the weather must stay free of them, because other shaders read them.</para>
    /// <para>When to use: Run with the guardrail tests.</para>
    /// <para>Expected outcome: Presence and growth default to 1, and the two includes declare no instance uniform.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LightsAndSmokeShowInFullByDefault()
    {
        foreach (string name in (string[])["city_light_bead.gdshader", "city_light_halo.gdshader"])
        {
            Assert.Matches(@"instance uniform float presence = 1\.0;", Read(name));
            Assert.Matches(@"instance uniform float growth = 1\.0;", Read(name));
        }

        Assert.Matches(@"instance uniform float presence = 1\.0;", Read("smoke.gdshader"));
        Assert.DoesNotContain("instance uniform", Read("city_light.gdshaderinc"), StringComparison.Ordinal);
        Assert.DoesNotContain("instance uniform", Read("weather_look.gdshaderinc"), StringComparison.Ordinal);
    }

    /// <summary>A clearance light's bead keeps the side's color through its whole pulse.</summary>
    /// <remarks>
    /// <para>Purpose: The bead's color says who holds the city, so mixing it toward white as it brightens turns a side's light into a pale one that no side owns. No other test sees a shader's colors.</para>
    /// <para>When to use: Run with the guardrail tests.</para>
    /// <para>Expected outcome: The bead's <c>ALBEDO</c> is the instance's color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheClearanceLightBeadKeepsTheSidesColor() =>
        Assert.Matches(@"ALBEDO\s*=\s*tone\s*;", Read("city_light_bead.gdshader"));
}
