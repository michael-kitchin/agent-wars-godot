using AgentWars.Presentation.Lobby;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Tests the suggested and the cleaned file names of a saved match.</summary>
/// <remarks>
/// <para>Purpose: Proves the suggestion, the extension, and that forbidden characters never survive on any system.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SaveFileNameTests
{
    /// <summary>The suggestion names the map and the turn, and the beat inside a battle.</summary>
    [Fact]
    public void TheSuggestionNamesTheMapTheTurnAndTheBeat()
    {
        Assert.Equal("Western Europe turn 12.agentwars", SaveFileName.Suggest("Western Europe", 12, null));
        Assert.Equal("Western Europe turn 12 battle turn 3.agentwars", SaveFileName.Suggest("Western Europe", 12, 3));
    }

    /// <summary>A chosen name gets the extension once, whatever its case.</summary>
    [Fact]
    public void TheExtensionIsAddedOnce()
    {
        Assert.Equal("mine.agentwars", SaveFileName.WithExtension("mine"));
        Assert.Equal("mine.agentwars", SaveFileName.WithExtension("mine.agentwars"));
        Assert.Equal("mine.agentwars", SaveFileName.WithExtension("mine.AGENTWARS"));
        Assert.Equal("mine.sqlite.agentwars", SaveFileName.WithExtension("mine.sqlite"));
    }

    /// <summary>Characters that one system refuses become hyphens, and an empty name gets a default.</summary>
    [Fact]
    public void ForbiddenCharactersAreReplacedOnEverySystem()
    {
        Assert.Equal("a-b-c-d-e-f-g-h-i.agentwars", SaveFileName.WithExtension("a<b>c:d\"e/f\\g|h?i"));
        Assert.Equal("star-.agentwars", SaveFileName.WithExtension("star*"));
        Assert.Equal("ends.agentwars", SaveFileName.WithExtension("ends. . "));
        Assert.Equal("match.agentwars", SaveFileName.WithExtension(string.Empty));
        Assert.Equal("match.agentwars", SaveFileName.WithExtension("..."));
        Assert.Equal("tab-.agentwars", SaveFileName.WithExtension("tab\t"));
    }

    /// <summary>The toasts name only the file.</summary>
    [Fact]
    public void TheToastsNameOnlyTheFile()
    {
        Assert.Equal("Saved mine.agentwars.", SaveLoadMessages.Saved("mine.agentwars"));
        Assert.Equal("Loaded mine.agentwars.", SaveLoadMessages.Loaded("mine.agentwars"));
        Assert.Equal("The game could not be saved.", SaveLoadMessages.SaveFailed);
    }
}
