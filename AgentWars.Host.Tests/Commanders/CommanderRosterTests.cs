using AgentWars.Core.Consultations;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Host.Commanders;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Commanders;

/// <summary>Checks which changes of a seat's setup restart it, and which seats count as having a model.</summary>
/// <remarks>
/// <para>Purpose: The reference ends a consultation for a new model, effort or provider, never for a new key alone, and an observer's turns wait only for a side still in the match.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: The roster's answers follow those rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CommanderRosterTests
{
    /// <summary>A setup that can plan, with a made-up key.</summary>
    private static CommanderSetup Setup(string key = "test-key-one", string model = "test/alpha") => new(new ApiKey(key), model, null, ProviderSort.Throughput);

    /// <summary>A roster with one seat led by a model.</summary>
    private static CommanderRoster Led(SeatId seat)
    {
        var roster = new CommanderRoster(null, null, new FakeModelCalls((_, _, _) => Task.FromException<ChatResult>(new InvalidOperationException("No call is expected."))), ConsultMode.Events, true);
        roster.Want(seat, Setup());
        roster.Apply(seat);
        return roster;
    }

    /// <summary>A new key alone restarts nothing.</summary>
    /// <remarks>
    /// <para>Purpose: The reference only writes a supplied key, and its next consultation uses it.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: False for the new key, true for a new model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyANewModelRestartsALedSeat()
    {
        var seat = new SeatId(2);
        CommanderRoster roster = Led(seat);

        Assert.False(roster.Want(seat, Setup(key: "test-key-two")));
        Assert.True(roster.Want(seat, Setup(key: "test-key-two", model: "test/beta")));
    }

    /// <summary>A key that gives a seat its model is a change.</summary>
    /// <remarks>
    /// <para>Purpose: The built-in commander hands the seat to the model at once.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: True when the key arrives, and true when it is taken away.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AKeyThatGivesOrTakesTheModelIsAChange()
    {
        var seat = new SeatId(3);
        var roster = new CommanderRoster(null, null, null, ConsultMode.Events, true);
        Assert.False(roster.Want(seat, new CommanderSetup(null, "test/alpha", null, ProviderSort.Throughput)));

        Assert.True(roster.Want(seat, Setup()));
        Assert.True(roster.Want(seat, new CommanderSetup(null, "test/alpha", null, ProviderSort.Throughput)));
    }

    /// <summary>Only a seat whose setup names a model that is not running reads as having no model.</summary>
    /// <remarks>
    /// <para>Purpose: The user's rule: a seat left to the built-in commander shows nothing, and a seat that names a model with no key shows "No commander model is set."</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: True for a model with no key, false for no setup, a setup with no model and a seat that a model leads.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyAModelThatIsNamedButNotRunningIsReportedAsMissing()
    {
        var named = new SeatId(2);
        var builtIn = new SeatId(3);
        var roster = new CommanderRoster(null, null, null, ConsultMode.Events, true);
        roster.Want(named, new CommanderSetup(null, "test/alpha", null, ProviderSort.Throughput));
        roster.Want(builtIn, new CommanderSetup(null, null, null, ProviderSort.Throughput));
        CommanderRoster led = Led(new SeatId(4));

        Assert.True(roster.NamesModelWithoutLeading(named));
        Assert.False(roster.NamesModelWithoutLeading(builtIn));
        Assert.False(roster.NamesModelWithoutLeading(new SeatId(5)));
        Assert.False(led.NamesModelWithoutLeading(new SeatId(4)));
    }

    /// <summary>A side that is out no longer counts as having a model.</summary>
    /// <remarks>
    /// <para>Purpose: An observer's automatic turns would wait for good once every side with a model is out.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: True while the seat is active, false once the roster follows a state where it is out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASideThatIsOutHasNoModel()
    {
        var seat = new SeatId(2);
        CommanderRoster roster = Led(seat);
        Assert.True(roster.AnyModel);

        roster.FollowActive(_ => false);

        Assert.False(roster.AnyModel);
    }
}
