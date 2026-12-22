namespace AgentWars.Core.Storage;

/// <summary>Gives the sentence that a player reads for each reason a match file cannot be opened.</summary>
/// <remarks>
/// <para>Purpose: Keeps one wording for the console, the client and the logs, and keeps every path out of it.</para>
/// <para>When to use: Wherever a <see cref="MatchFileProblem"/> is shown.</para>
/// <para>Expected outcome: One sentence for each problem.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MatchFileMessages
{
    /// <summary>Gives the sentence for a problem.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a problem into text for a person.</para>
    /// <para>When to use: When a load was refused.</para>
    /// <para>Expected outcome: A sentence with no path, no file name and no exception text.</para>
    /// <para>Exceptions: <see cref="ArgumentOutOfRangeException"/> for a value that is not a problem.</para>
    /// </remarks>
    /// <param name="problem">The problem.</param>
    public static string For(MatchFileProblem problem) => problem switch
    {
        MatchFileProblem.Missing => "The match file was not found.",
        MatchFileProblem.NotAMatchFile => "This file is not an Agent Wars match.",
        MatchFileProblem.OtherVersion => "This match was saved by a different version of Agent Wars. This version cannot load it.",
        MatchFileProblem.NoMatch => "This file has no match in it.",
        MatchFileProblem.UnknownMap => "This match uses a map that is not installed.",
        MatchFileProblem.InUse => "This match is already open in another window or program.",
        MatchFileProblem.ElectronRecording => "This file is a recording of the Electron version of Agent Wars. Open it with Watch a recording.",
        MatchFileProblem.Damaged => "This match file is damaged and cannot be loaded.",
        _ => throw new ArgumentOutOfRangeException(nameof(problem), problem, "Not a match file problem."),
    };
}
