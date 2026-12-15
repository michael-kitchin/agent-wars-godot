using System.Collections.Immutable;
using System.Reflection;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;

namespace AgentWars.Presentation.Tests.Commanders;

/// <summary>Checks the text of the last game and the rule that the presentation holds no key.</summary>
/// <remarks>
/// <para>Purpose: The commanders of the last game and the model picked last round trip through text, and no type here can hold a key.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: The round trip, bad lines, no key in the text, and a walk over every type of the project.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LastGameCommandersTests
{
    /// <summary>Tells whether a type is or contains a key.</summary>
    /// <remarks>
    /// <para>Purpose: The walk over the project looks through generic arguments and arrays too.</para>
    /// <para>When to use: By <see cref="NoTypeOfThePresentationHoldsAKey"/>.</para>
    /// <para>Expected outcome: True for the key and for any type built on it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="type">The type.</param>
    private static bool IsKey(Type type) =>
        type == typeof(ApiKey) || (type.HasElementType && IsKey(type.GetElementType()!)) || (type.IsGenericType && type.GetGenericArguments().Any(IsKey));

    /// <summary>Rows and the last model come back equal.</summary>
    /// <remarks>
    /// <para>Purpose: The settings file holds one text.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An equal value after ToText and Parse.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLastGameRoundTripsThroughText()
    {
        var rows = ImmutableArray.Create(
            new RememberedCommander(new CommanderChoice("a/b", "high", ProviderSort.Price, DoctrineChoice.Cautious, "Halyard"), true),
            new RememberedCommander(CommanderChoice.None, false));
        var value = new LastGameCommanders(rows, "c/d");
        LastGameCommanders back = LastGameCommanders.Parse(value.ToText());
        Assert.Equal("c/d", back.LastModelId);
        Assert.Equal(rows, back.Rows);
        Assert.True(back.HasPreviousGame);
        Assert.DoesNotContain('\r', value.ToText());
    }

    /// <summary>No text, a blank text and a text of nothing readable give the empty value.</summary>
    /// <remarks>
    /// <para>Purpose: A new client has played nothing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No rows and no model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingPlayedIsEmpty()
    {
        Assert.False(LastGameCommanders.Empty.HasPreviousGame);
        Assert.Equal(string.Empty, LastGameCommanders.Empty.ToText());
        Assert.Empty(LastGameCommanders.Parse(null).Rows);
        Assert.Empty(LastGameCommanders.Parse("   ").Rows);
        LastGameCommanders junk = LastGameCommanders.Parse("what\nrow\tonly\tthree\tfields");
        Assert.Empty(junk.Rows);
        Assert.Null(junk.LastModelId);
    }

    /// <summary>An unknown sort or doctrine does not stop the file from loading.</summary>
    /// <remarks>
    /// <para>Purpose: A newer or damaged file must not break the screen.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Highest Throughput and Balanced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABadSortOrDoctrineBecomesTheDefault()
    {
        LastGameCommanders value = LastGameCommanders.Parse("row\ta/b\t\tfastest\tsneaky\tNick\t1\nrow\t\t\tprice\t99\t\t0");
        Assert.Equal(new CommanderChoice("a/b", null, ProviderSort.Throughput, DoctrineChoice.Balanced, "Nick"), value.Rows[0].Choice);
        Assert.True(value.Rows[0].UsedRememberedKey);
        Assert.Equal(new CommanderChoice(null, null, ProviderSort.Price, DoctrineChoice.Balanced, string.Empty), value.Rows[1].Choice);
    }

    /// <summary>Fields are cleaned of tabs and line ends.</summary>
    /// <remarks>
    /// <para>Purpose: A nickname with a tab must not make a fake row.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One row comes back.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATabOrLineEndInAFieldCannotSplitTheLine()
    {
        var rows = ImmutableArray.Create(new RememberedCommander(CommanderChoice.None with { Nickname = "a\tb\nc" }, false));
        LastGameCommanders back = LastGameCommanders.Parse(new LastGameCommanders(rows, "m\tn").ToText());
        Assert.Single(back.Rows);
        Assert.Equal("a b c", back.Rows[0].Choice.Nickname);
        Assert.Equal("m n", back.LastModelId);
    }

    /// <summary>No member of any type of AgentWars.Presentation can hold a key.</summary>
    /// <remarks>
    /// <para>Purpose: The key lives in the client and the host, and a view model that could hold it could also show it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No field, property, method, parameter, constructor or event of a type in the project mentions the key type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoTypeOfThePresentationHoldsAKey()
    {
        BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        List<string> offenders = [];
        foreach (Type type in typeof(CommanderChoice).Assembly.GetTypes())
        {
            offenders.AddRange(type.GetFields(all).Where(member => IsKey(member.FieldType)).Select(member => $"{type.Name}.{member.Name}"));
            offenders.AddRange(type.GetProperties(all).Where(member => IsKey(member.PropertyType)).Select(member => $"{type.Name}.{member.Name}"));
            offenders.AddRange(type.GetEvents(all).Where(member => IsKey(member.EventHandlerType!)).Select(member => $"{type.Name}.{member.Name}"));
            offenders.AddRange(type.GetMethods(all).Where(member => IsKey(member.ReturnType) || member.GetParameters().Any(parameter => IsKey(parameter.ParameterType))).Select(member => $"{type.Name}.{member.Name}"));
            offenders.AddRange(type.GetConstructors(all).Where(member => member.GetParameters().Any(parameter => IsKey(parameter.ParameterType))).Select(member => $"{type.Name}.ctor"));
        }

        Assert.Empty(offenders);
    }
}
