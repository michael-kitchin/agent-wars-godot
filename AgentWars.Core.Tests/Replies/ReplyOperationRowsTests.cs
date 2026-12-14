using AgentWars.Core.Operations;
using AgentWars.Core.Replies;

namespace AgentWars.Core.Tests.Replies;

/// <summary>Reads the operations and held fire fields of a reply.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's operation command and held automatic fire parsing tests.</para>
/// <para>When to use: Run with the Core tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ReplyOperationRowsTests
{
    /// <summary>Reads a reply that has a strategy, an empty orders list and the given extra fields.</summary>
    /// <remarks>
    /// <para>Purpose: Lets each test state only the field it is about.</para>
    /// <para>When to use: At the start of each test.</para>
    /// <para>Expected outcome: The parsed reply. The envelope is always found, so the result is not null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="extra">JSON text that follows the orders field, such as a comma and a field.</param>
    /// <param name="tactical">True to read the reply as a battle reply.</param>
    private static ParsedReply Read(string extra, bool tactical = false) => ReplyFixture.Create().Read($"{{\"strategy\":\"x\",\"orders\":[]{extra}}}", tactical)!;

    /// <summary>A reply with no operations field or an empty list adds no reason.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the optional field costs nothing when it is not used.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: In both cases no reason is reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAbsentOrEmptyOperationsValueAddsNothing()
    {
        Assert.Empty(Read(string.Empty).OtherDrops);
        Assert.Empty(Read(",\"operations\":[]").OtherDrops);
    }

    /// <summary>A launch option letter is trimmed and upper-cased, and a cancel keeps its trimmed ID.</summary>
    /// <remarks>
    /// <para>Purpose: Guards how the reader normalizes the two simplest operation commands.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A launch of " b " and a cancel of " op-1 " read as a launch of option B and a cancel of op-1, in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALaunchLetterIsTrimmedAndACancelIdKept()
    {
        ParsedReply reply = Read(",\"operations\":[{\"action\":\"launch\",\"option\":\" b \"},{\"action\":\"cancel\",\"id\":\" op-1 \"}]");

        Assert.Equal([new OperationCommand.LaunchOption("B"), new OperationCommand.Cancel("op-1")], reply.Operations);
    }

    /// <summary>A second launch, an unknown action, an unknown option, a non-object and a blank cancel are dropped with a reason.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that only one launch is accepted for each turn and that the other bad entries are named instead of ignored.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: One command remains, the first reason says one launch per turn, and four other reasons begin with the expected shape.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMalformedEntryAndASecondLaunchAreDropped()
    {
        ParsedReply reply = Read(",\"operations\":[{\"action\":\"launch\",\"option\":\"A\"},{\"action\":\"launch\",\"option\":\"B\"},{\"action\":\"dance\"},{\"action\":\"launch\",\"option\":\"Z\"},5,{\"action\":\"cancel\",\"id\":\"  \"}]");

        Assert.Single(reply.Operations);
        Assert.Equal("operations entry dropped: one launch per turn.", reply.OtherDrops[0]);
        Assert.Equal(4, reply.OtherDrops.Count(reason => reason.StartsWith("operations entry dropped: expected {", StringComparison.Ordinal)));
    }

    /// <summary>A launch by objective keeps the hex code in upper case and the method it named.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the commander may write the code in lower case and that a method the reader does not know is refused.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: A lower-case code with the method land reads as a launch of the upper-case code by land, and a launch with the method road gives no command.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANamedLaunchStoresTheUpperCasedCode()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string code = fixture.CodeA.ToLowerInvariant();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"operations\":[{{\"action\":\"launch\",\"objective\":\"{code}\",\"method\":\"land\"}}]}}")!;

        Assert.Equal(new OperationCommand.LaunchObjective(fixture.CodeA.ToUpperInvariant(), OperationChoiceMethod.Land), Assert.Single(reply.Operations));
        Assert.Empty(Read(",\"operations\":[{\"action\":\"launch\",\"objective\":\"K5\",\"method\":\"road\"}]").Operations);
    }

    /// <summary>A list of side codes reads as a replace choice in an ordinary consultation and in a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that the hold-fire field is read the same way in both theaters and that codes are tidied.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: One code reads as a replace of that code in both theaters. A list with spaces, a different case and a repeat reads as the trimmed lower-case codes without the repeat, in order of first use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SideCodesAskToReplaceTheListInBothTheaters()
    {
        foreach (bool tactical in new[] { false, true })
        {
            Assert.Equal(["a2"], Assert.IsType<HoldChoice.Replace>(Read(",\"holdAutomaticFireAgainst\":[\"a2\"]", tactical).HoldChoice).SideCodes);
        }

        Assert.Equal(["a2", "b3"], Assert.IsType<HoldChoice.Replace>(Read(",\"holdAutomaticFireAgainst\":[\" A2 \",\"b3\",\"a2\"]").HoldChoice).SideCodes);
    }

    /// <summary>The single word none reads as a request to clear the list of spared sides.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the only way a reply can empty the list.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The hold choice of the reply is a clear choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoneAsksToClearTheList()
    {
        Assert.IsType<HoldChoice.Clear>(Read(",\"holdAutomaticFireAgainst\":[\"none\"]").HoldChoice);
    }

    /// <summary>A missing hold-fire field and an empty list give no choice and no reason.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that a reply that spares nobody leaves the stored list alone.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: In both cases the hold choice is null and no other reason is reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMissingFieldAndAnEmptyListAskForNothingAndReportNothing()
    {
        foreach (string extra in new[] { string.Empty, ",\"holdAutomaticFireAgainst\":[]" })
        {
            ParsedReply reply = Read(extra);
            Assert.Null(reply.HoldChoice);
            Assert.Empty(reply.OtherDrops);
        }
    }

    /// <summary>A hold-fire field that is not a list, mixes none with codes, or holds a non-string is dropped with a reason and the rest of the reply is kept.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that one bad field cannot cost the commander the rest of its reply.</para>
    /// <para>When to use: Run with the Core tests.</para>
    /// <para>Expected outcome: The strategy is still read, and each of the three bad values gives its own reason, with the cases of a non-list and of a list with a number giving the same expected-list reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABadValueIsDroppedWithAReasonAndTheOrdersAreKept()
    {
        ParsedReply notList = Read(",\"holdAutomaticFireAgainst\":\"a2\",\"callbacks\":[]");
        ParsedReply mixed = Read(",\"holdAutomaticFireAgainst\":[\"none\",\"a2\"]");
        ParsedReply blank = Read(",\"holdAutomaticFireAgainst\":[\"a2\",5]");

        Assert.Equal("x", notList.Strategy);
        Assert.Contains("holdAutomaticFireAgainst dropped: expected a list of side codes.", notList.OtherDrops);
        Assert.Contains("holdAutomaticFireAgainst dropped: \"none\" cannot be combined with side codes.", mixed.OtherDrops);
        Assert.Contains("holdAutomaticFireAgainst dropped: expected a list of side codes.", blank.OtherDrops);
    }
}
