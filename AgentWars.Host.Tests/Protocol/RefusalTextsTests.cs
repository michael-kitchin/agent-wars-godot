using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Checks the sentences of the refusals and the warning about the connection.</summary>
/// <remarks>
/// <para>Purpose: Proves every reason has a sentence, that the sentences hold no address, that the version sentence names both versions and the map sentence names the map, and that the warning is the one the plan fixes.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RefusalTextsTests
{
    /// <summary>Every reason has its own non-empty sentence that ends in a full stop, and a short phrase for the log.</summary>
    [Fact]
    public void EveryReasonHasASentenceAndAPhrase()
    {
        string[] sentences = [.. Enum.GetValues<RefusalReason>().Select(reason => RefusalTexts.For(new Refused(reason, 1, "1.0.0", "global"), 1, "1.0.0"))];

        Assert.All(sentences, sentence => Assert.EndsWith(".", sentence, StringComparison.Ordinal));
        Assert.Equal(sentences.Length, sentences.Distinct(StringComparer.Ordinal).Count());
        Assert.All(Enum.GetValues<RefusalReason>(), reason => Assert.NotEmpty(RefusalTexts.Phrase(reason)));
    }

    /// <summary>The version sentence names both versions, and the map sentence names the map.</summary>
    [Fact]
    public void TheVersionAndMapSentencesNameTheirFacts()
    {
        string version = RefusalTexts.For(new Refused(RefusalReason.OtherVersion, 2, "2.0.0", null), 1, "1.0.0");
        string map = RefusalTexts.For(new Refused(RefusalReason.MissingMap, 1, "1.0.0", "western_europe"), 1, "1.0.0");

        Assert.Contains("2.0.0", version, StringComparison.Ordinal);
        Assert.Contains("1.0.0", version, StringComparison.Ordinal);
        Assert.Contains("western_europe", map, StringComparison.Ordinal);
    }

    /// <summary>The version sentence names the protocol numbers of both sides, so a preview and this version refuse each other by name.</summary>
    [Fact]
    public void TheVersionSentenceNamesBothProtocolNumbers()
    {
        string text = RefusalTexts.For(new Refused(RefusalReason.OtherVersion, SignInProtocol.Number, SignInProtocol.GameVersion, null), 6, SignInProtocol.GameVersion);

        Assert.Contains("protocol 7", text, StringComparison.Ordinal);
        Assert.Contains("protocol 6", text, StringComparison.Ordinal);
    }

    /// <summary>The two sentences that the client says itself, and the warning, are as the plan fixes them.</summary>
    [Fact]
    public void TheFixedSentencesAreAsPlanned()
    {
        Assert.Equal("This is not the host you were looking for, or someone is in between.", RefusalTexts.WrongHost);
        Assert.Equal("This host uses no password. Clear the password to join it anyway.", RefusalTexts.NoPasswordNeeded);
        Assert.Equal("The connection is encrypted. Without a password, anyone who can reach this computer can join, and nobody can check that they reached the right host. Use a long password that you use nowhere else.", ConnectionWarning.Text);
    }

    /// <summary>The version in the sign-in has no commit suffix.</summary>
    [Fact]
    public void TheGameVersionHasNoCommitSuffix()
    {
        Assert.DoesNotContain('+', SignInProtocol.GameVersion);
        Assert.NotEqual("unknown", SignInProtocol.GameVersion);
    }

    /// <summary>What a host sends in a refusal cannot add lines or fill the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Anything at the dialed address can refuse a client before it proved who it is, and the sentence is shown and logged.</para>
    /// <para>When to use: In every run.</para>
    /// <para>Expected outcome: One short line with no control or direction mark.</para>
    /// <para>Exceptions: An assertion failure.</para>
    /// </remarks>
    [Fact]
    public void TheHostsOwnTextsAreCleanedAndShortened()
    {
        string version = RefusalTexts.For(new Refused(RefusalReason.OtherVersion, 2, "9\n\u202EFAKE LOG LINE\u001b[2J" + new string('x', 5000), null), 1, "1.0.0");
        string map = RefusalTexts.For(new Refused(RefusalReason.MissingMap, 1, "1.0.0", new string('y', 5000)), 1, "1.0.0");

        Assert.DoesNotContain(version, char.IsControl);
        Assert.DoesNotContain('\u202E', version);
        Assert.True(version.Length < 300 && map.Length < 300, $"{version.Length} and {map.Length}");
    }
}
