using System.Text;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.State;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Tests.Protocol;

/// <summary>Tests the wire form of the options of several humans in a change of options.</summary>
/// <remarks>
/// <para>Purpose: Proves that the four new fields travel as plain text and names, round trip, and may be missing.</para>
/// <para>When to use: Run it after a change to <see cref="ChangeOptionsRequest"/> or to the codec.</para>
/// <para>Expected outcome: Each test passes. Each asserts one outcome.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HumanOptionsCodecTests
{
    /// <summary>A request that carries every new field.</summary>
    private static readonly ChangeOptionsRequest Full = new(true, AgreementOptions.Default)
    {
        TurnTimer = "10",
        PlayerDrops = PlayerDrops.AskHost,
        PauseOnDisconnect = PauseOnDisconnect.AllHumanOnly,
        HumanBeatLimit = "unlimited",
    };

    /// <summary>Encodes a request to text.</summary>
    private static string Encode(ChangeOptionsRequest request) => Encoding.UTF8.GetString(MessageCodec.Encode<ClientMessage>(request));

    /// <summary>A request with every new field decodes to an equal request.</summary>
    [Fact]
    public void ARequestWithTheNewFieldsRoundTrips() =>
        Assert.Equal(Full, MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(Encode(Full))));

    /// <summary>The timer travels as text.</summary>
    [Fact]
    public void TheTimerTravelsAsText() => Assert.Contains("\"turnTimer\":\"10\"", Encode(Full), StringComparison.Ordinal);

    /// <summary>The drop option travels by name.</summary>
    [Fact]
    public void TheDropOptionTravelsByName() => Assert.Contains("\"playerDrops\":\"askHost\"", Encode(Full), StringComparison.OrdinalIgnoreCase);

    /// <summary>A line from a client that predates the new fields decodes with them null.</summary>
    [Fact]
    public void ALineWithoutTheNewFieldsDecodesWithThemNull()
    {
        string old = System.Text.RegularExpressions.Regex.Replace(Encode(Full), ",\"(turnTimer|playerDrops|pauseOnDisconnect|humanBeatLimit)\":(null|\"[^\"]*\")", string.Empty);

        var decoded = (ChangeOptionsRequest)MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(old));

        Assert.Equal(new ChangeOptionsRequest(true, AgreementOptions.Default), decoded);
    }

    /// <summary>A drop option that is not a name of the enum makes the line unreadable.</summary>
    [Fact]
    public void ADropOptionThatIsNotKnownMakesTheLineUnreadable()
    {
        string bad = Encode(Full).Replace("\"askHost\"", "\"sometimes\"", StringComparison.OrdinalIgnoreCase);

        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes(bad)));
    }
}
