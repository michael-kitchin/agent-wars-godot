using System.Text.RegularExpressions;
using AgentWars.Guardrails.Tests.Support;

namespace AgentWars.Guardrails.Tests.Godot;

/// <summary>Checks that the client frees every Godot collection it makes once its native call is done.</summary>
/// <remarks>
/// <para>Purpose: A binding such as <c>ArrayMesh.AddSurfaceFromArrays</c> reads only the native handle of a <c>Godot.Collections.Array</c>, so nothing keeps the C# object alive during the call. A garbage collection on another thread, such as a map loading, can then run its finalizer and free the native array while Godot copies it, which logs <c>Condition "!success" is true</c> from <c>array.cpp</c> and can crash the client. A <c>using</c> declaration keeps the object alive to the end of its scope and frees it at once.</para>
/// <para>When to use: Runs with the guardrail tests.</para>
/// <para>Expected outcome: Every <c>new</c> of a Godot array or dictionary in <c>AgentWars.Godot</c>, under its own name or an alias, is a <c>using var</c> declaration.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed partial class GodotCollectionLifetimeTests
{
    [GeneratedRegex(@"^\s*using\s+(?<alias>\w+)\s*=\s*(?:global::)?Godot\.Collections\.(?:Array|Dictionary)\s*;", RegexOptions.Multiline)]
    private static partial Regex AliasPattern();

    [GeneratedRegex(@"^\s*using\s+var\s+\w+\s*=\s*new\b")]
    private static partial Regex UsingDeclarationPattern();

    /// <summary>Lists each line that makes a Godot collection without a using declaration.</summary>
    [Fact]
    public void EveryGodotCollectionTheClientMakesIsDeclaredWithUsing()
    {
        var offenders = new List<string>();
        foreach ((string relative, string absolute) in RepositoryFiles.SourceFiles().Where(file => file.Relative.StartsWith("AgentWars.Godot/", StringComparison.Ordinal)))
        {
            string source = File.ReadAllText(absolute);
            IEnumerable<string> names = AliasPattern().Matches(source).Select(match => Regex.Escape(match.Groups["alias"].Value))
                .Append(@"(?:global::)?Godot\.Collections\.(?:Array|Dictionary)(?:<[^>]*>)?");
            var construction = new Regex($@"\bnew\s+(?:{string.Join('|', names)})\s*\(");
            string[] lines = source.Split('\n');
            for (int index = 0; index < lines.Length; index++)
            {
                if (construction.IsMatch(lines[index]) && !UsingDeclarationPattern().IsMatch(lines[index]))
                {
                    offenders.Add($"{relative}:{index + 1} {lines[index].Trim()}");
                }
            }
        }

        Assert.True(offenders.Count == 0, "Declare each Godot collection with `using var`, so a collection cannot free it during a native call:\n" + string.Join('\n', offenders));
    }

    /// <summary>Shows that the check finds a collection made without using, under an alias too.</summary>
    [Fact]
    public void TheCheckFindsACollectionMadeWithoutUsing()
    {
        var plain = new Regex($@"\bnew\s+(?:GodotArray|(?:global::)?Godot\.Collections\.(?:Array|Dictionary)(?:<[^>]*>)?)\s*\(");

        Assert.Matches(plain, "        var arrays = new GodotArray();");
        Assert.Matches(plain, "        var arrays = new global::Godot.Collections.Array();");
        Assert.DoesNotMatch(UsingDeclarationPattern(), "        var arrays = new GodotArray();");
        Assert.Matches(UsingDeclarationPattern(), "        using var arrays = new GodotArray();");
        Assert.Equal("GodotArray", AliasPattern().Match("using GodotArray = Godot.Collections.Array;").Groups["alias"].Value);
    }
}
