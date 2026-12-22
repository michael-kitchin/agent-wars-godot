namespace AgentWars.Host.Keys;

/// <summary>Writes a file so that a reader never sees half of it.</summary>
/// <remarks>
/// <para>Purpose: Holds the "write to a temporary file, then move it over the real one" step that the key file and the recent games share.</para>
/// <para>When to use: Whenever a small file that holds secrets or settings is saved. The bytes should already be encrypted when they hold a secret, because the temporary file is on disk for a moment.</para>
/// <para>Expected outcome: The real file holds either its old bytes or the new ones. A failure leaves no temporary file behind where the system allows it.</para>
/// <para>Exceptions: Every call lets <see cref="IOException"/> and <see cref="UnauthorizedAccessException"/> through, and the caller decides what to log.</para>
/// </remarks>
internal static class AtomicFile
{
    /// <summary>The ending of the temporary file's name.</summary>
    /// <remarks>
    /// <para>Purpose: Lets <see cref="Delete"/> and the callers find the leftover of a crash.</para>
    /// <para>When to use: By <see cref="Write"/> and <see cref="Delete"/>.</para>
    /// <para>Expected outcome: ".tmp".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string TemporarySuffix = ".tmp";

    /// <summary>Writes the parts one after the other and moves the result into place.</summary>
    /// <remarks>
    /// <para>Purpose: Replaces the file in one step, creating its folder when needed.</para>
    /// <para>When to use: By <c>KeyFile.Save</c> and <c>RecentGames</c>.</para>
    /// <para>Expected outcome: The file holds the parts joined. The temporary file is gone.</para>
    /// </remarks>
    /// <param name="path">The real file.</param>
    /// <param name="parts">The bytes to write, in order.</param>
    /// <exception cref="IOException">The folder or the file could not be written. The real file is untouched.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder or the file may not be written.</exception>
    public static void Write(string path, params ReadOnlyMemory<byte>[] parts)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        string temporary = path + TemporarySuffix;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            using (FileStream stream = new(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                foreach (ReadOnlyMemory<byte> part in parts)
                {
                    stream.Write(part.Span);
                }
            }

            File.Move(temporary, path, overwrite: true);
        }
        catch
        {
            TryDelete(temporary);
            throw;
        }
    }

    /// <summary>Deletes the file and its temporary leftover.</summary>
    /// <remarks>
    /// <para>Purpose: Forgetting a secret removes both copies.</para>
    /// <para>When to use: When the player clears what the file holds.</para>
    /// <para>Expected outcome: Neither file remains. A missing file is no error.</para>
    /// <para>Exceptions: <see cref="IOException"/> and <see cref="UnauthorizedAccessException"/> from the system.</para>
    /// </remarks>
    /// <param name="path">The real file.</param>
    public static void Delete(string path)
    {
        File.Delete(path);
        File.Delete(path + TemporarySuffix);
    }

    /// <summary>Deletes a file and says nothing when that fails.</summary>
    /// <remarks>
    /// <para>Purpose: Cleaning up after a failed write must not hide the failure that came first.</para>
    /// <para>When to use: By <see cref="Write"/>.</para>
    /// <para>Expected outcome: The file is gone or left for the next write.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="path">The file.</param>
    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The next write replaces the leftover.
        }
    }
}
