namespace AgentWars.Core.Recordings;

/// <summary>The sentences that tell a player why a recording was refused.</summary>
/// <remarks>
/// <para>Purpose: Holds every sentence in one place, so no refusal can quote the file or its path.</para>
/// <para>When to use: By <see cref="RecordingException"/> and by the client's loading screen.</para>
/// <para>Expected outcome: Plain sentences with no text of the file.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RecordingMessages
{
    /// <summary>Gets the sentence of a problem that needs no name.</summary>
    /// <remarks>
    /// <para>Purpose: Maps each problem to its fixed sentence.</para>
    /// <para>When to use: When a refusal is made or shown.</para>
    /// <para>Expected outcome: A sentence. The two map problems get the sentences for a map that is unknown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="problem">The reason.</param>
    public static string For(RecordingProblem problem) => problem switch
    {
        RecordingProblem.CannotOpen => "The file could not be opened.",
        RecordingProblem.NotARecording => "This file is not an Agent Wars recording.",
        RecordingProblem.PortMatch => "This file is a match of the new Agent Wars. Only recordings of the Electron version can be watched.",
        RecordingProblem.NewerVersion => "This recording comes from a newer version of Agent Wars and cannot be read.",
        RecordingProblem.NoTurns => "This match has no recorded turns to replay yet.",
        RecordingProblem.InUse => "This recording is open in another program. Close it there and try again.",
        RecordingProblem.NotClosed => "This recording was not saved completely. Open it once in the Electron game, then try again.",
        RecordingProblem.TooLarge => "This recording is too large to watch.",
        RecordingProblem.MapNotInstalled => "This recording needs a map that is not installed.",
        RecordingProblem.MapDiffers => "This recording does not fit the installed map.",
        _ => "This recording is damaged and cannot be watched.",
    };
}
