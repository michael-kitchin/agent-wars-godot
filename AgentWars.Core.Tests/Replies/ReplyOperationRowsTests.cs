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
    private static ParsedReply Read(string extra, bool tactical = false) => ReplyFixture.Create().Read($"{{\"strategy\":\"x\",\"orders\":[]{extra}}}", tactical)!;

    [Fact]
    public void AnAbsentOrEmptyOperationsValueAddsNothing()
    {
        Assert.Empty(Read(string.Empty).OtherDrops);
        Assert.Empty(Read(",\"operations\":[]").OtherDrops);
    }

    [Fact]
    public void ALaunchLetterIsTrimmedAndACancelIdKept()
    {
        ParsedReply reply = Read(",\"operations\":[{\"action\":\"launch\",\"option\":\" b \"},{\"action\":\"cancel\",\"id\":\" op-1 \"}]");

        Assert.Equal([new OperationCommand.LaunchOption("B"), new OperationCommand.Cancel("op-1")], reply.Operations);
    }

    [Fact]
    public void AMalformedEntryAndASecondLaunchAreDropped()
    {
        ParsedReply reply = Read(",\"operations\":[{\"action\":\"launch\",\"option\":\"A\"},{\"action\":\"launch\",\"option\":\"B\"},{\"action\":\"dance\"},{\"action\":\"launch\",\"option\":\"Z\"},5,{\"action\":\"cancel\",\"id\":\"  \"}]");

        Assert.Single(reply.Operations);
        Assert.Equal("operations entry dropped: one launch per turn.", reply.OtherDrops[0]);
        Assert.Equal(4, reply.OtherDrops.Count(reason => reason.StartsWith("operations entry dropped: expected {", StringComparison.Ordinal)));
    }

    [Fact]
    public void ANamedLaunchStoresTheUpperCasedCode()
    {
        ReplyFixture fixture = ReplyFixture.Create();
        string code = fixture.CodeA.ToLowerInvariant();

        ParsedReply reply = fixture.Read($"{{\"strategy\":\"x\",\"orders\":[],\"operations\":[{{\"action\":\"launch\",\"objective\":\"{code}\",\"method\":\"land\"}}]}}")!;

        Assert.Equal(new OperationCommand.LaunchObjective(fixture.CodeA.ToUpperInvariant(), OperationChoiceMethod.Land), Assert.Single(reply.Operations));
        Assert.Empty(Read(",\"operations\":[{\"action\":\"launch\",\"objective\":\"K5\",\"method\":\"road\"}]").Operations);
    }

    [Fact]
    public void SideCodesAskToReplaceTheListInBothTheaters()
    {
        foreach (bool tactical in new[] { false, true })
        {
            Assert.Equal(["a2"], Assert.IsType<HoldChoice.Replace>(Read(",\"holdAutomaticFireAgainst\":[\"a2\"]", tactical).HoldChoice).SideCodes);
        }

        Assert.Equal(["a2", "b3"], Assert.IsType<HoldChoice.Replace>(Read(",\"holdAutomaticFireAgainst\":[\" A2 \",\"b3\",\"a2\"]").HoldChoice).SideCodes);
    }

    [Fact]
    public void NoneAsksToClearTheList()
    {
        Assert.IsType<HoldChoice.Clear>(Read(",\"holdAutomaticFireAgainst\":[\"none\"]").HoldChoice);
    }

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
