using AgentWars.Host.Connections;

namespace AgentWars.Host.Tests.Connections;

/// <summary>Checks the proofs and the stretched key of the sign-in.</summary>
/// <remarks>
/// <para>Purpose: Proves a proof depends on every field that the protocol puts into it, that the four kinds never give the same bytes, and that a certificate fingerprint that is missing or of the wrong size is refused.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ProofTests
{
    /// <summary>A key that the tests use.</summary>
    /// <remarks>
    /// <para>Purpose: A made-up 32-byte secret.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: Thirty-two bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly byte[] Key = [.. Enumerable.Range(1, 32).Select(number => (byte)number)];

    /// <summary>Makes a context in which every part is filled with one value.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test change one part.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A context of the given protocol number.</para>
    /// </remarks>
    /// <param name="fill">The byte that fills every part.</param>
    /// <param name="protocol">The protocol number.</param>
    private static ProofContext Context(byte fill = 1, int protocol = 1) =>
        new(protocol, Filled(32, fill), Filled(32, fill), Filled(32, fill), Filled(16, fill), Filled(16, fill));

    /// <summary>Makes bytes of one value.</summary>
    /// <remarks>
    /// <para>Purpose: A short way to build a part.</para>
    /// <para>When to use: By <see cref="Context"/>.</para>
    /// <para>Expected outcome: The bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="length">The number of bytes.</param>
    /// <param name="fill">The value.</param>
    private static byte[] Filled(int length, byte fill) => [.. Enumerable.Repeat(fill, length)];

    /// <summary>The same inputs give the same proof, and a proof matches itself and nothing short or missing.</summary>
    [Fact]
    public void TheSameInputsGiveTheSameProofAndItMatchesOnlyItself()
    {
        byte[] first = SignInProof.Create(ProofKind.ClientPassword, Key, Context(), null);
        byte[] second = SignInProof.Create(ProofKind.ClientPassword, Key, Context(), null);

        Assert.Equal(first, second);
        Assert.True(SignInProof.Matches(first, second));
        Assert.False(SignInProof.Matches(first, null));
        Assert.False(SignInProof.Matches(first, first[..31]));
        Assert.False(SignInProof.Matches(first, [.. first, (byte)0]));
    }

    /// <summary>The four kinds give four different proofs, so a proof cannot be sent back or taken for another kind.</summary>
    [Fact]
    public void TheFourKindsNeverGiveTheSameProof()
    {
        byte[][] proofs = [.. Enum.GetValues<ProofKind>().Select(kind => SignInProof.Create(kind, Key, Context(), "player"))];

        Assert.Equal(4, proofs.Select(Convert.ToHexString).Distinct(StringComparer.Ordinal).Count());
    }

    /// <summary>Changing any one field changes the proof.</summary>
    [Fact]
    public void EveryFieldChangesTheProof()
    {
        byte[] baseline = SignInProof.Create(ProofKind.ClientToken, Key, Context(), "player");
        ProofContext original = Context();
        ProofContext[] changed =
        [
            Context(protocol: 2),
            new(1, Filled(32, 9), original.HostNonce, original.ClientNonce, original.Salt, original.RunId),
            new(1, original.Fingerprint, Filled(32, 9), original.ClientNonce, original.Salt, original.RunId),
            new(1, original.Fingerprint, original.HostNonce, Filled(32, 9), original.Salt, original.RunId),
            new(1, original.Fingerprint, original.HostNonce, original.ClientNonce, Filled(16, 9), original.RunId),
            new(1, original.Fingerprint, original.HostNonce, original.ClientNonce, original.Salt, Filled(16, 9)),
        ];

        Assert.All(changed, context => Assert.False(SignInProof.Matches(baseline, SignInProof.Create(ProofKind.ClientToken, Key, context, "player"))));
        Assert.False(SignInProof.Matches(baseline, SignInProof.Create(ProofKind.ClientToken, Key, original, "other")));
        Assert.False(SignInProof.Matches(baseline, SignInProof.Create(ProofKind.ClientToken, Key, original, null)));
        Assert.False(SignInProof.Matches(baseline, SignInProof.Create(ProofKind.ClientToken, [.. Key.Reverse()], original, "player")));
    }

    /// <summary>A fingerprint that is empty, short or long is refused, and so is any other part of the wrong size.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    [InlineData(33)]
    public void AFingerprintOfTheWrongSizeIsRefused(int size)
    {
        Assert.Throws<ArgumentException>(() => new ProofContext(1, new byte[size], new byte[32], new byte[32], new byte[16], new byte[16]));
        Assert.Throws<ArgumentException>(() => new ProofContext(1, new byte[32], new byte[31], new byte[32], new byte[16], new byte[16]));
        Assert.Throws<ArgumentException>(() => new ProofContext(1, new byte[32], new byte[32], new byte[32], new byte[16], new byte[15]));
    }

    /// <summary>A key of the wrong size is refused.</summary>
    [Fact]
    public void AKeyOfTheWrongSizeIsRefused() =>
        Assert.Throws<ArgumentException>(() => SignInProof.Create(ProofKind.ClientToken, new byte[31], Context(), null));

    /// <summary>The same password and salt give the same key, and another salt or password gives another one.</summary>
    [Fact]
    public void ThePasswordKeyDependsOnThePasswordAndTheSalt()
    {
        byte[] salt = Filled(16, 3);

        PasswordKey first = PasswordKey.Create("a long password", salt);

        Assert.Equal(first.Bytes, PasswordKey.Create("a long password", salt).Bytes);
        Assert.NotEqual(first.Bytes, PasswordKey.Create("a long passwore", salt).Bytes);
        Assert.NotEqual(first.Bytes, PasswordKey.Create("a long password", Filled(16, 4)).Bytes);
        Assert.Equal(32, first.Bytes.Length);
        Assert.NotEqual(PasswordKey.CreateWithRandomSalt("x").Salt, PasswordKey.CreateWithRandomSalt("x").Salt);
    }

    /// <summary>A password is 1 to 64 characters.</summary>
    [Theory]
    [InlineData("", false)]
    [InlineData("a", true)]
    [InlineData("0123456789012345678901234567890123456789012345678901234567890123", true)]
    [InlineData("01234567890123456789012345678901234567890123456789012345678901234", false)]
    public void APasswordHasOneToSixtyFourCharacters(string password, bool usable)
    {
        Assert.Equal(usable, PasswordKey.IsUsable(password));
        if (!usable)
        {
            Assert.Throws<ArgumentException>(() => PasswordKey.Create(password, new byte[16]));
        }
    }

    /// <summary>A new password makes a new key with a new salt, and the old salt is no longer greeted.</summary>
    [Fact]
    public void ANewPasswordMakesANewKeyAndSalt()
    {
        var secrets = new SignInSecrets("first password");
        PasswordState before = secrets.Current;

        secrets.SetPassword("second password");

        Assert.NotEqual(before.Salt, secrets.Current.Salt);
        Assert.NotEqual(before.Key!.Bytes, secrets.Current.Key!.Bytes);
        secrets.SetPassword(null);
        Assert.False(secrets.Current.Required);
        Assert.Equal(16, secrets.Current.Salt.Length);
    }
}
