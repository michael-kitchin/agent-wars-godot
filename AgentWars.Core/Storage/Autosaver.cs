using AgentWars.Core.Logging;
using AgentWars.Core.State;
using AgentWars.Core.Storage.Records;

namespace AgentWars.Core.Storage;

/// <summary>Decides when the writer of a match file makes an automatic save.</summary>
/// <remarks>
/// <para>Purpose: Keeps <see cref="MatchDatabase"/> small. After the writer has written the waiting steps it copies the file once, for the newest step, and prunes. A step that was saved already, or that was loaded, is not saved again.</para>
/// <para>When to use: Made by <see cref="MatchDatabase"/> when it is given a folder, and used only by its writer's thread.</para>
/// <para>Expected outcome: A failed save is logged and changes nothing else.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class Autosaver(AutosaveFolder folder, MatchState? loaded)
{
    /// <summary>The step of the newest save. After a load it is the loaded step, so that a load alone writes no save.</summary>
    private StepKey? _saved = loaded is null ? null : StepKey.Of(loaded);

    /// <summary>The newest step that was written since the last save, or null.</summary>
    private StepKey? _newest;

    /// <summary>Notes that a step reached the file.</summary>
    /// <remarks>
    /// <para>Purpose: The newest written step is the one to save.</para>
    /// <para>When to use: After each step is written.</para>
    /// <para>Expected outcome: The key of the step is remembered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="step">The step.</param>
    public void Written(MatchStep step) => _newest = StepKey.Of(step.State);

    /// <summary>Copies the file for the newest written step, once.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the automatic save and prunes.</para>
    /// <para>When to use: After the waiting steps were written without a failure.</para>
    /// <para>Expected outcome: Nothing when no step was written since the last save or the step was saved already. Otherwise a copy in the folder and the old copies pruned. A failure is logged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="copy">Copies the file to a path and returns the failure, or null.</param>
    public void Save(Func<string, MatchStorageException?> copy)
    {
        if (_newest is not { } key || key == _saved)
        {
            _newest = null;
            return;
        }

        _newest = null;
        string path = folder.NextPath(key.Turn, key.Battle is null ? null : key.Beat);
        try
        {
            Directory.CreateDirectory(folder.Path);
            if (copy(path) is { } failure)
            {
                GameLog.Error(failure, "The automatic save of turn {0} failed", key.Turn);
                return;
            }

            _saved = key;
            folder.Prune(path);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            GameLog.Error(exception, "The automatic save of turn {0} failed", key.Turn);
        }
    }
}
