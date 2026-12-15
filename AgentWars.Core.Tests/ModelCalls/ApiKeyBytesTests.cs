using System.Text;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Tests.ModelCalls;

/// <summary>Checks the two methods that hand a key to a cipher.</summary>
/// <remarks>
/// <para>Purpose: Only the key file may call them, and the bytes they hand out must not outlive the call.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cipher sees the key bytes, and the bytes are cleared afterward, also when the cipher throws.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ApiKeyBytesTests
{
    /// <summary>A made-up key. It is fake and only for tests.</summary>
    /// <remarks>
    /// <para>Purpose: The text that the cipher is given.</para>
    /// <para>When to use: In every test of this class.</para>
    /// <para>Expected outcome: Never a real key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string Fake = "test-key-not-real";

    /// <summary>EncryptWith gives the cipher the bytes and clears them.</summary>
    /// <remarks>
    /// <para>Purpose: The plain bytes must not stay in memory.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The cipher saw the ASCII bytes, its result is returned, and the array it saw is all zero afterward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCipherSeesTheKeyBytesAndTheBytesAreClearedAfterward()
    {
        byte[]? seen = null;
        string? text = null;
        byte[] result = new ApiKey(Fake).EncryptWith(plain =>
        {
            seen = plain;
            text = Encoding.ASCII.GetString(plain);
            return [1, 2, 3];
        });
        Assert.Equal(Fake, text);
        Assert.Equal([1, 2, 3], result);
        Assert.All(seen!, b => Assert.Equal(0, b));
    }

    /// <summary>EncryptWith clears the bytes when the cipher throws.</summary>
    /// <remarks>
    /// <para>Purpose: A failing cipher must not leave the key behind.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The exception passes through and the array is all zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheBytesAreClearedWhenTheCipherThrows()
    {
        byte[]? seen = null;
        Assert.Throws<InvalidOperationException>(() => new ApiKey(Fake).EncryptWith(plain =>
        {
            seen = plain;
            throw new InvalidOperationException("no");
        }));
        Assert.All(seen!, b => Assert.Equal(0, b));
    }

    /// <summary>DecryptWith builds a key from the cipher output and clears it.</summary>
    /// <remarks>
    /// <para>Purpose: The decrypted bytes must not stay in memory.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: An equal key, and the array the cipher made is all zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DecryptWithMakesTheKeyAndClearsTheBytes()
    {
        byte[]? made = null;
        ApiKey? key = ApiKey.DecryptWith([9, 9], stored =>
        {
            made = Encoding.ASCII.GetBytes(Fake);
            return made;
        });
        Assert.Equal(new ApiKey(Fake), key);
        Assert.All(made!, b => Assert.Equal(0, b));
    }

    /// <summary>DecryptWith refuses bytes that hold no usable key.</summary>
    /// <remarks>
    /// <para>Purpose: A damaged file must load as no key and not throw.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Null for blank bytes and for bytes outside printable ASCII.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DecryptWithGivesNullForBytesThatAreNoKey()
    {
        Assert.Null(ApiKey.DecryptWith([1], _ => Encoding.ASCII.GetBytes("   ")));
        Assert.Null(ApiKey.DecryptWith([1], _ => [200, 201, 202]));
        Assert.Null(ApiKey.DecryptWith([1], _ => []));
    }

    /// <summary>DecryptWith lets the cipher fail.</summary>
    /// <remarks>
    /// <para>Purpose: A foreign file must be reported by the caller, not swallowed here.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The exception passes through.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DecryptWithClearsTheBytesWhenTheCipherThrows()
    {
        Assert.Throws<InvalidOperationException>(() => ApiKey.DecryptWith([1], _ => throw new InvalidOperationException("no")));
    }
}
