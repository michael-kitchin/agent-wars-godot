using System.Globalization;
using System.Text.RegularExpressions;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Storage;

/// <summary>The folder of automatic saves, and the names and pruning that go with it.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's autosave folder. The name holds the time in UTC, not local time as in the reference, because pruning sorts by name and a clock change in local time would break that order. Inside a battle the name ends with <c>-battle-turn-T</c> before the extension.</para>
/// <para>When to use: Made from the matches folder by the client's match and given to <see cref="MatchDatabase"/>. The console never makes one.</para>
/// <para>Expected outcome: <see cref="Prune"/> keeps the newest five files whose whole name has the autosave form, and the file just written, and deletes nothing else.</para>
/// <para>Exceptions: None from the names. File system errors are logged by <see cref="Prune"/> and never thrown.</para>
/// </remarks>
public sealed partial class AutosaveFolder
{
    /// <summary>The name of the folder inside the matches folder.</summary>
    public const string FolderName = "autosaves";

    /// <summary>How many automatic saves stay.</summary>
    public const int Kept = 5;

    /// <summary>How the name of every automatic save starts.</summary>
    private const string Prefix = "autosave-";

    /// <summary>The clock that the names are taken from.</summary>
    private readonly TimeProvider _clock;

    /// <summary>Makes the folder object for a matches folder.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes where automatic saves go.</para>
    /// <para>When to use: When a match is made or loaded by a client.</para>
    /// <para>Expected outcome: A folder object. Nothing is created on disk yet.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the folder is null.</para>
    /// </remarks>
    /// <param name="matchesFolder">The matches folder.</param>
    /// <param name="clock">The clock, or null for the system's.</param>
    public AutosaveFolder(string matchesFolder, TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(matchesFolder);
        Path = System.IO.Path.Combine(matchesFolder, FolderName);
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>The folder's path.</summary>
    public string Path { get; }

    /// <summary>Tells whether a file name has the form of an automatic save.</summary>
    /// <remarks>
    /// <para>Purpose: Pruning must never touch another file.</para>
    /// <para>When to use: By <see cref="Prune"/>.</para>
    /// <para>Expected outcome: True only when the whole name matches.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fileName">The name, without a folder.</param>
    public static bool IsAutosaveName(string fileName) => fileName is not null && NamePattern().IsMatch(fileName);

    /// <summary>Makes the path of the next automatic save.</summary>
    /// <remarks>
    /// <para>Purpose: A name that sorts by time, with the turn, and the battle's turn inside a battle.</para>
    /// <para>When to use: Before each automatic save.</para>
    /// <para>Expected outcome: <c>autosave-YYYYMMDD-HHMMSS-mmm-turn-N.sqlite</c> in UTC, with <c>-battle-turn-T</c> before the extension in a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The match's turn.</param>
    /// <param name="battleTurn">The battle's beat, or null outside a battle.</param>
    public string NextPath(int turn, int? battleTurn)
    {
        DateTime now = _clock.GetUtcNow().UtcDateTime;
        string battle = battleTurn is { } beat ? string.Create(CultureInfo.InvariantCulture, $"-battle-turn-{beat}") : string.Empty;
        string name = string.Create(CultureInfo.InvariantCulture, $"{Prefix}{now:yyyyMMdd-HHmmss-fff}-turn-{turn}{battle}{MatchFileSettings.Extension}");
        return System.IO.Path.Combine(Path, name);
    }

    /// <summary>Deletes the old automatic saves.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps five files: the one just written and the newest others by name in ordinal order, so the disk does not fill.</para>
    /// <para>When to use: After each automatic save.</para>
    /// <para>Expected outcome: Older files with the autosave form are deleted. The file just written stays, also when the computer's clock went back and its name sorts low. A failure is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="justWritten">The path of the file just written.</param>
    public void Prune(string justWritten)
    {
        ArgumentNullException.ThrowIfNull(justWritten);
        try
        {
            string keep = System.IO.Path.GetFileName(justWritten);
            string[] names = [.. Directory.EnumerateFiles(Path).Select(System.IO.Path.GetFileName).OfType<string>().Where(IsAutosaveName).Order(StringComparer.Ordinal)];
            string[] others = [.. names.Where(name => !string.Equals(name, keep, StringComparison.Ordinal))];
            int room = Kept - (others.Length < names.Length ? 1 : 0);
            foreach (string name in others.Take(Math.Max(others.Length - room, 0)))
            {
                File.Delete(System.IO.Path.Combine(Path, name));
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.Error(exception, "Could not prune the automatic saves");
        }
    }

    /// <summary>Matches the exact name of an automatic save.</summary>
    /// <remarks>
    /// <para>Purpose: Only a file of this form may be deleted, so that a player's own file stays.</para>
    /// <para>When to use: By <see cref="IsAutosaveName"/>.</para>
    /// <para>Expected outcome: A compiled expression.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"^autosave-\d{8}-\d{6}-\d{3}-turn-\d+(-battle-turn-\d+)?\.sqlite$", RegexOptions.CultureInvariant)]
    private static partial Regex NamePattern();
}
