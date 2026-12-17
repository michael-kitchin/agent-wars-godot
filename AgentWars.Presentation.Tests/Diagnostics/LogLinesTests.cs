using AgentWars.Presentation.Diagnostics;

namespace AgentWars.Presentation.Tests.Diagnostics;

/// <summary>Checks the time stamp and the home folder redaction of the client's log lines.</summary>
/// <remarks>
/// <para>Purpose: A log that a player sends shows no user name, and every line shows its time.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Both separator forms are replaced at path boundaries only. Every name here is made up.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LogLinesTests
{
    /// <summary>The made-up home folder of the Windows cases.</summary>
    private const string WindowsHome = @"C:\Users\Alex Doe";

    /// <summary>A path with backslashes shows the mark.</summary>
    /// <remarks>
    /// <para>Purpose: The match database line holds the home folder.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The home folder becomes the mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABackslashPathShowsTheMark()
    {
        string line = LogLines.Redact(@"Match database: C:\Users\Alex Doe\AppData\Local\AgentWars\matches\x.db", WindowsHome, true);
        Assert.Equal(@"Match database: ~\AppData\Local\AgentWars\matches\x.db", line);
    }

    /// <summary>A path with forward slashes shows the mark.</summary>
    /// <remarks>
    /// <para>Purpose: The engine writes paths with forward slashes.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The home folder becomes the mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AForwardSlashPathShowsTheMark()
    {
        Assert.Equal("~/AppData/Roaming/Godot", LogLines.Redact("C:/Users/Alex Doe/AppData/Roaming/Godot", WindowsHome, true));
    }

    /// <summary>Case matters only where the system ignores it.</summary>
    /// <remarks>
    /// <para>Purpose: Windows folder names ignore case, others do not.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A different case is replaced with the flag and left alone without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void CaseIsIgnoredOnlyWhenAsked()
    {
        Assert.Equal(@"~\x", LogLines.Redact(@"c:\users\alex doe\x", WindowsHome, true));
        Assert.Equal("/home/Alex/x", LogLines.Redact("/home/Alex/x", "/home/alex", false));
        Assert.Equal("~/x", LogLines.Redact("/home/alex/x", "/home/alex", false));
    }

    /// <summary>A longer folder name that starts the same is left alone.</summary>
    /// <remarks>
    /// <para>Purpose: Only a path boundary ends the home folder.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The end of the line and quotes count as boundaries, a longer name does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAPathBoundaryEndsTheHome()
    {
        Assert.Equal(@"C:\Users\Alex Doe2\x", LogLines.Redact(@"C:\Users\Alex Doe2\x", WindowsHome, true));
        Assert.Equal("at ~", LogLines.Redact(@"at C:\Users\Alex Doe", WindowsHome, true));
        Assert.Equal("path '~'", LogLines.Redact(@"path 'C:\Users\Alex Doe'", WindowsHome, true));
    }

    /// <summary>Every occurrence in a line is replaced.</summary>
    /// <remarks>
    /// <para>Purpose: A line can name the home folder twice.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Both occurrences show the mark.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryOccurrenceIsReplaced()
    {
        Assert.Equal(@"~\a and ~/b", LogLines.Redact(@"C:\Users\Alex Doe\a and C:/Users/Alex Doe/b", WindowsHome, true));
    }

    /// <summary>A home that is missing or too short replaces nothing.</summary>
    /// <remarks>
    /// <para>Purpose: A root folder would hide most of every path.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The line is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="home">A home folder that must not be used.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("/")]
    [InlineData(@"C:\")]
    public void ATooShortHomeChangesNothing(string? home)
    {
        const string line = @"C:\Users\x and /usr/y";
        Assert.Equal(line, LogLines.Redact(line, home, true));
    }

    /// <summary>A trailing separator on the home makes no difference.</summary>
    /// <remarks>
    /// <para>Purpose: Some systems give the home folder with a final separator.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Same result as without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATrailingSeparatorIsIgnored()
    {
        const string line = @"C:\Users\Alex Doe\x";
        Assert.Equal(LogLines.Redact(line, WindowsHome, true), LogLines.Redact(line, WindowsHome + @"\", true));
    }

    /// <summary>The time comes first, to the millisecond.</summary>
    /// <remarks>
    /// <para>Purpose: Each line shows the local time of day.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The time, a space and the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheTimeComesFirst()
    {
        var time = new DateTimeOffset(2026, 12, 16, 9, 5, 3, 7, TimeSpan.FromHours(1));
        Assert.Equal("09:05:03.007 x", LogLines.Stamp(time, "x"));
    }
}
