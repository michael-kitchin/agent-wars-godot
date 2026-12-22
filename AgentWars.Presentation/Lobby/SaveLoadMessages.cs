namespace AgentWars.Presentation.Lobby;

/// <summary>Words the toasts that follow a save and a load.</summary>
/// <remarks>
/// <para>Purpose: Keeps the sentences out of the Godot project, so tests can read them.</para>
/// <para>When to use: After a file was saved, a save failed, or a saved match was loaded.</para>
/// <para>Expected outcome: Short sentences. None holds a folder, only the file's own name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SaveLoadMessages
{
    /// <summary>The sentence after a save failed.</summary>
    public const string SaveFailed = "The game could not be saved.";

    /// <summary>Words a finished save.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player which file was written.</para>
    /// <para>When to use: After the copy finished.</para>
    /// <para>Expected outcome: "Saved {file name}."</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null name.</para>
    /// </remarks>
    /// <param name="fileName">The name of the file, without its folder.</param>
    public static string Saved(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return $"Saved {fileName}.";
    }

    /// <summary>Words a finished load.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player which file the match came from.</para>
    /// <para>When to use: Once the first view of a loaded match is drawn.</para>
    /// <para>Expected outcome: "Loaded {file name}."</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null name.</para>
    /// </remarks>
    /// <param name="fileName">The name of the file, without its folder.</param>
    public static string Loaded(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        return $"Loaded {fileName}.";
    }
}
