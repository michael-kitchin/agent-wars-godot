namespace AgentWars.Host.Keys;

/// <summary>Encrypts a model key for this user, or says that it cannot.</summary>
/// <remarks>
/// <para>Purpose: The key file needs a cipher that ties the bytes to the person who saved them. Windows has one, and the other systems have none.</para>
/// <para>When to use: Given to <see cref="KeyFile"/>. Tests give one of their own.</para>
/// <para>Expected outcome: <see cref="Decrypt"/> reverses <see cref="Encrypt"/> for the same user.</para>
/// <para>Exceptions: The methods throw when the system cannot do the work.</para>
/// </remarks>
public interface IKeyCipher
{
    /// <summary>Whether this cipher can keep a key between runs.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the client say whether a key is saved or only held in memory.</para>
    /// <para>When to use: Before saving, and when the popover tells where the key is kept.</para>
    /// <para>Expected outcome: False for the memory-only choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    bool CanStore { get; }

    /// <summary>Encrypts bytes.</summary>
    /// <remarks>
    /// <para>Purpose: Makes what the key file holds.</para>
    /// <para>When to use: When saving.</para>
    /// <para>Expected outcome: Bytes that do not contain the plain bytes.</para>
    /// <para>Exceptions: When the system cannot encrypt.</para>
    /// </remarks>
    /// <param name="plain">The bytes to protect.</param>
    /// <returns>The encrypted bytes.</returns>
    byte[] Encrypt(byte[] plain);

    /// <summary>Decrypts bytes.</summary>
    /// <remarks>
    /// <para>Purpose: Reads back what <see cref="Encrypt"/> made.</para>
    /// <para>When to use: When loading.</para>
    /// <para>Expected outcome: The plain bytes.</para>
    /// <para>Exceptions: When the bytes are damaged or belong to another user.</para>
    /// </remarks>
    /// <param name="stored">The encrypted bytes.</param>
    /// <returns>The plain bytes.</returns>
    byte[] Decrypt(byte[] stored);
}
