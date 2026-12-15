using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Host.Keys;

/// <summary>The file that keeps the commander's model key between runs.</summary>
/// <remarks>
/// <para>Purpose: Saves the key encrypted for this user and reads it back, so a player enters it once. The file is apart from the settings file and from every match file.</para>
/// <para>When to use: One per client, with the folder that the client gives it.</para>
/// <para>Expected outcome: The key never reaches the disk unencrypted, not for a moment and not in a temporary file. A missing, damaged or foreign file loads as no key. Nothing logs a key, a path or an exception's message.</para>
/// <para>Exceptions: None from <see cref="Load"/>, <see cref="Save"/> and <see cref="Forget"/>; they log one line and carry on.</para>
/// </remarks>
public sealed class KeyFile
{
    /// <summary>The name of the file in the folder.</summary>
    public const string FileName = "commander-key.bin";

    /// <summary>The newest layout this program writes and reads.</summary>
    private const byte Version = 1;

    /// <summary>The four bytes that begin the file.</summary>
    private static readonly byte[] Mark = [(byte)'A', (byte)'W', (byte)'K', (byte)'Y'];

    /// <summary>The full path of the key file, which is never logged.</summary>
    private readonly string _path;

    /// <summary>Encrypts the key for this user before it is written and decrypts it when read.</summary>
    private readonly IKeyCipher _cipher;

    /// <summary>Says whether this system keeps a saved key.</summary>
    /// <remarks>
    /// <para>Purpose: The popover says "Saved encrypted for your Windows account." or "Kept in memory only."</para>
    /// <para>When to use: When the popover is drawn.</para>
    /// <para>Expected outcome: False for the memory-only choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanStore => _cipher.CanStore;

    /// <summary>Makes the file object.</summary>
    /// <remarks>
    /// <para>Purpose: Names the folder and the cipher. Nothing is read or written yet.</para>
    /// <para>When to use: Once, at the start of the client. Tests give a cipher and a temporary folder.</para>
    /// <para>Expected outcome: An object whose file is <see cref="FileName"/> in the folder.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="folder">The folder that holds the file.</param>
    /// <param name="cipher">The cipher, or null for the system's own.</param>
    public KeyFile(string folder, IKeyCipher? cipher = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        _path = Path.Combine(folder, FileName);
        _cipher = cipher ?? ChooseCipher();
    }

    /// <summary>Picks the cipher of this system.</summary>
    /// <remarks>
    /// <para>Purpose: Windows data protection on Windows, and memory only elsewhere.</para>
    /// <para>When to use: By the constructor when it gets no cipher.</para>
    /// <para>Expected outcome: A cipher.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The cipher.</returns>
    public static IKeyCipher ChooseCipher() => OperatingSystem.IsWindows() ? new WindowsKeyCipher() : new MemoryOnlyCipher();

    /// <summary>Reads the saved key.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the client the key from the last run.</para>
    /// <para>When to use: When the client starts.</para>
    /// <para>Expected outcome: The key, or null when the file is missing, damaged, newer than this program or another Windows user's. A bad file logs one line without content or path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The key, or null.</returns>
    public ApiKey? Load()
    {
        if (!_cipher.CanStore || !File.Exists(_path))
        {
            return null;
        }

        try
        {
            byte[] file = File.ReadAllBytes(_path);
            if (file.Length <= Mark.Length + 1 || !file.AsSpan(0, Mark.Length).SequenceEqual(Mark) || file[Mark.Length] != Version)
            {
                GameLog.Info("The key file is not one this program can read");
                return null;
            }

            ApiKey? key = ApiKey.DecryptWith(file[(Mark.Length + 1)..], _cipher.Decrypt);
            if (key is null)
            {
                GameLog.Info("The key file holds no usable key");
            }

            return key;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or PlatformNotSupportedException)
        {
            GameLog.Info("The key file could not be read ({0})", exception.GetType().Name);
            return null;
        }
    }

    /// <summary>Saves a key.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the key for the next run, encrypted. The encrypted bytes go to a temporary file beside the real one, which then replaces it.</para>
    /// <para>When to use: When the player enters a key, on a system that can store one.</para>
    /// <para>Expected outcome: True when the file was written. False when this system keeps no key or encrypting failed, with one log line that says only that the key was not saved.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="key">The key.</param>
    /// <returns>Whether the key was saved.</returns>
    public bool Save(ApiKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!_cipher.CanStore)
        {
            return false;
        }

        string temporary = _path + ".tmp";
        try
        {
            byte[] encrypted = key.EncryptWith(_cipher.Encrypt);
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            using (FileStream stream = new(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(Mark);
                stream.WriteByte(Version);
                stream.Write(encrypted);
            }

            File.Move(temporary, _path, overwrite: true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException or PlatformNotSupportedException)
        {
            GameLog.Info("The key was not saved ({0})", exception.GetType().Name);
            return false;
        }
    }

    /// <summary>Deletes the saved key.</summary>
    /// <remarks>
    /// <para>Purpose: A player who clears the key removes it from the disk too.</para>
    /// <para>When to use: When the player forgets the key.</para>
    /// <para>Expected outcome: No file remains. A failure logs one line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Forget()
    {
        try
        {
            File.Delete(_path);
            File.Delete(_path + ".tmp");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.Info("The key file could not be removed ({0})", exception.GetType().Name);
        }
    }
}
