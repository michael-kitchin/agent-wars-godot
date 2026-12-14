using System.Buffers.Binary;
using AgentWars.Core.Storage;

namespace AgentWars.Core.Recordings;

/// <summary>Reads and judges the first 100 bytes of a recording.</summary>
/// <remarks>
/// <para>Purpose: Decides from the file header alone whether a file is a recording that this reader may open, before SQLite touches it. SQLite would create side files for a write-ahead log, so such a file is refused here.</para>
/// <para>When to use: By <see cref="RecordingRows.Read"/>, first.</para>
/// <para>Expected outcome: Returns when the header is that of a closed Electron recording of a known version.</para>
/// <para>Exceptions: <see cref="RecordingException"/> with the reason.</para>
/// </remarks>
internal static class RecordingHeader
{
    /// <summary>The size of the database header, in bytes.</summary>
    /// <remarks>
    /// <para>Purpose: The part of the file that holds every value checked here.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: 100.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int HeaderLength = 100;

    /// <summary>The application ID of the Electron game's files, the letters AWSV.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a recording from any other SQLite file.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: A frozen number, the same in every release of the Electron game since 2.20.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ElectronApplicationId = 0x41575356;

    /// <summary>The newest user version that this reader understands.</summary>
    /// <remarks>
    /// <para>Purpose: A newer file may hold a layout that this reader would misread.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: 26, the version of every release that keeps this format.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int NewestUserVersion = 26;

    /// <summary>The text that starts every SQLite file, with its zero byte.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a database from any other file.</para>
    /// <para>When to use: By <see cref="Check"/>.</para>
    /// <para>Expected outcome: "SQLite format 3" and a zero byte, 16 bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static ReadOnlySpan<byte> Magic => "SQLite format 3\0"u8;

    /// <summary>Checks the header of a file.</summary>
    /// <remarks>
    /// <para>Purpose: Opens the file for reading with sharing, reads 100 bytes, closes it, and checks the magic text, the application ID, the user version and the journal mode bytes in that order.</para>
    /// <para>When to use: Before the database is opened.</para>
    /// <para>Expected outcome: Nothing, when the file may be opened.</para>
    /// </remarks>
    /// <exception cref="RecordingException">The file cannot be read, is not a recording, is a match of the port, is newer, or declares a write-ahead log.</exception>
    /// <param name="path">The path of the file.</param>
    public static void Check(string path)
    {
        byte[] header = new byte[HeaderLength];
        int read;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            read = stream.ReadAtLeast(header, HeaderLength, throwOnEndOfStream: false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new RecordingException(IsSharingViolation(exception) ? RecordingProblem.InUse : RecordingProblem.CannotOpen);
        }

        if (read < HeaderLength || !header.AsSpan(0, Magic.Length).SequenceEqual(Magic))
        {
            throw new RecordingException(RecordingProblem.NotARecording);
        }

        int applicationId = BinaryPrimitives.ReadInt32BigEndian(header.AsSpan(68, 4));
        if (applicationId == MatchFileSettings.ApplicationId)
        {
            throw new RecordingException(RecordingProblem.PortMatch);
        }

        if (applicationId != ElectronApplicationId)
        {
            throw new RecordingException(RecordingProblem.NotARecording);
        }

        if (BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(60, 4)) > NewestUserVersion)
        {
            throw new RecordingException(RecordingProblem.NewerVersion);
        }

        if (header[18] == 2 || header[19] == 2)
        {
            throw new RecordingException(RecordingProblem.NotClosed);
        }
    }

    /// <summary>Tells a sharing violation from another file error.</summary>
    /// <remarks>
    /// <para>Purpose: A recording that another program holds exclusively reads as an I/O error with a Windows code of 32 or 33 in its low bits.</para>
    /// <para>When to use: By <see cref="Check"/> when the stream cannot be opened.</para>
    /// <para>Expected outcome: True for a sharing or lock violation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exception">The exception of the stream.</param>
    private static bool IsSharingViolation(Exception exception) =>
        exception is IOException && (exception.HResult & 0xFFFF) is 32 or 33;
}
