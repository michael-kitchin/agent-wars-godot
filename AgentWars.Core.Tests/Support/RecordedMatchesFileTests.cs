using System.Text;

namespace AgentWars.Core.Tests.Support;

/// <summary>Checks that the recorded match extracts read and hold no text that may not be committed.</summary>
/// <remarks>
/// <para>Purpose: Catches a damaged extract, and keeps prompts, replies, messages, nicknames and paths out of the repository.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: 14 and 13 turns, intel and views only with fog, and none of the forbidden text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedMatchesFileTests
{
    /// <summary>Both extracts read with their turn counts.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the case counts the recorded tests rely on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 14 turns without fog and 13 with fog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheExtractsHoldTheirTurns()
    {
        Assert.Equal(14, RecordedMatches.FogOff().Count);
        Assert.Equal(13, RecordedMatches.FogOn().Count);
    }

    /// <summary>Only the match with fog has intel and views.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the fog fields are written when fog is on and left out when it is off.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Intel and views on every turn with fog, and on none without.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheMatchWithFogHasIntelAndViews()
    {
        Assert.All(RecordedMatches.FogOff(), turn =>
        {
            Assert.False(turn.HasFog);
            Assert.False(turn.Result.TryGetProperty("views", out _));
            Assert.False(turn.Result.TryGetProperty("hexIntelAfter", out _));
        });
        Assert.All(RecordedMatches.FogOn(), turn =>
        {
            Assert.True(turn.HasFog);
            Assert.True(turn.Result.TryGetProperty("views", out _));
            Assert.True(turn.Result.TryGetProperty("hexIntelAfter", out _));
        });
    }

    /// <summary>The extracts hold no text that names a person, a path or a model exchange.</summary>
    /// <remarks>
    /// <para>Purpose: The source matches hold prompts and replies, and none may reach the repository.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No backslash, at sign, link, or one of the forbidden words.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheExtractsHoldNoForbiddenText()
    {
        string[] folders = [Path.Combine(AppContext.BaseDirectory, "RecordedMatches"), Path.Combine(AppContext.BaseDirectory, "RecordedCombat")];
        string[] forbidden = ["\\", "@", "http", "prompt", "message", "nickname", "apiKey", "Users"];
        foreach (string file in folders.SelectMany(folder => Directory.GetFiles(folder, "*.gz")))
        {
            using var gzip = new System.IO.Compression.GZipStream(File.OpenRead(file), System.IO.Compression.CompressionMode.Decompress);
            using var buffer = new MemoryStream();
            gzip.CopyTo(buffer);
            string text = Encoding.UTF8.GetString(buffer.ToArray());
            foreach (string word in forbidden)
            {
                Assert.DoesNotContain(word, text, StringComparison.Ordinal);
            }
        }
    }
}
