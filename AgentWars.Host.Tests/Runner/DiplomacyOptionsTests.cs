using AgentWars.Core.Diplomacy;
using AgentWars.Host.Runner;

namespace AgentWars.Host.Tests.Runner;

/// <summary>Tests the console options for messages and agreements.</summary>
/// <remarks>
/// <para>Purpose: Proves every value of the four options, the list of allowances, the defaults and every bad form, in the local and host modes and in the join mode that refuses them.</para>
/// <para>When to use: Run it after a change to these options or to the command line.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class DiplomacyOptionsTests
{
    /// <summary>Reads a command line.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: The settings of the line.</para>
    /// <para>Exceptions: A format exception for a bad line.</para>
    /// </remarks>
    /// <param name="line">The words of the command line, split by spaces.</param>
    private static DiplomacySettings Read(string line) =>
        RunnerOptions.Parse(line.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Diplomacy;

    /// <summary>No option gives the defaults.</summary>
    /// <remarks>
    /// <para>Purpose: A match with no option is unchanged.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: AI messages on, every allowance limited, and both fixed options off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoOptionGivesTheDefaults()
    {
        Assert.Equal(DiplomacySettings.Default, Read("local"));
        Assert.Equal(DiplomacySettings.Default, Read("host --seats human,ai"));
        Assert.Equal(DiplomacySettings.Default, Read("join --seat 2"));
    }

    /// <summary>Each switch reads on and off.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the three switches, in both modes that play a match.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Each switch changes only its own setting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EachSwitchReadsOnAndOff()
    {
        Assert.False(Read("local --ai-messages off").AiMessages);
        Assert.True(Read("local --ai-messages on").AiMessages);
        Assert.True(Read("host --knocked-out-messages on").KnockedOutMayMessage);
        Assert.False(Read("host --knocked-out-messages off").KnockedOutMayMessage);
        Assert.True(Read("local --reveal-direct on").RevealDirectMessages);
        Assert.Equal(DiplomacySettings.Default with { RevealDirectMessages = true }, Read("local --reveal-direct on"));
    }

    /// <summary>One allowance sets every kind, and a list sets only the kinds it names.</summary>
    /// <remarks>
    /// <para>Purpose: Proves both forms of the option for agreements.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Every allowance word gives all five kinds, and a list leaves the kinds it does not name at the default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneAllowanceSetsEveryKindAndAListSetsOnlyTheNamedKinds()
    {
        Assert.Equal(AgreementOptions.All(AgreementAllowance.Off), Read("local --agreements off").Agreements);
        Assert.Equal(AgreementOptions.All(AgreementAllowance.Exclusive), Read("local --agreements exclusive").Agreements);
        Assert.Equal(AgreementOptions.All(AgreementAllowance.Limited), Read("local --agreements limited").Agreements);
        Assert.Equal(AgreementOptions.All(AgreementAllowance.Unlimited), Read("local --agreements unlimited").Agreements);
        Assert.Equal(
            AgreementOptions.Default with { NonAggression = AgreementAllowance.Exclusive, JointAction = AgreementAllowance.Off },
            Read("local --agreements non_aggression=exclusive,joint_action=off").Agreements);
        Assert.Equal(
            AgreementOptions.Default with { InformationSharing = AgreementAllowance.Unlimited },
            Read("local --agreements information_sharing=unlimited").Agreements);
        Assert.Equal(
            new AgreementOptions(AgreementAllowance.Off, AgreementAllowance.Exclusive, AgreementAllowance.Limited, AgreementAllowance.Unlimited, AgreementAllowance.Off),
            Read("host --agreements non_aggression=off,ceasefire_in_place=exclusive,no_entry_zone=limited,joint_action=unlimited,information_sharing=off").Agreements);
    }

    /// <summary>Every bad form is refused.</summary>
    /// <remarks>
    /// <para>Purpose: An unknown value, an unknown kind, a kind named twice, an entry with no allowance, a legacy word, a capital letter, an empty value and a use with the join mode are all bad options.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A format exception, which the program turns into exit code 2 and the usage line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The command line.</param>
    [Theory]
    [InlineData("local --ai-messages maybe")]
    [InlineData("local --ai-messages ON")]
    [InlineData("local --ai-messages")]
    [InlineData("local --ai-messages on --ai-messages off")]
    [InlineData("local --knocked-out-messages yes")]
    [InlineData("local --reveal-direct 1")]
    [InlineData("local --agreements sometimes")]
    [InlineData("local --agreements Off")]
    [InlineData("local --agreements all")]
    [InlineData("local --agreements treaty=off")]
    [InlineData("local --agreements non_aggression=maybe")]
    [InlineData("local --agreements non_aggression=off,non_aggression=limited")]
    [InlineData("local --agreements non_aggression")]
    [InlineData("local --agreements non_aggression=off,joint_action")]
    [InlineData("local --agreements non_aggression=off=on")]
    [InlineData("local --agreements non_aggression=off,")]
    [InlineData("join --seat 2 --ai-messages on")]
    [InlineData("join --seat 2 --agreements off")]
    [InlineData("join --seat 2 --knocked-out-messages on")]
    [InlineData("join --seat 2 --reveal-direct on")]
    public void EveryBadFormIsRefused(string line) => Assert.Throws<FormatException>(() => Read(line));

    /// <summary>The usage line names the four options.</summary>
    /// <remarks>
    /// <para>Purpose: A player who gives a bad option sees how to give a good one.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Each option name is in the usage text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheUsageLineNamesTheOptions()
    {
        Assert.All(DiplomacyOptions.OptionNames, name => Assert.Contains(name, RunnerOptions.UsageText, StringComparison.Ordinal));
    }
}
