using System.Collections.Immutable;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Clients;
using AgentWars.Host.Hosting;
using AgentWars.Host.Lobby;
using AgentWars.Host.Protocol;
using AgentWars.Host.Runner;
using AgentWars.Host.Saving;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Tests that the first view of a loaded match carries the births of the casualties of the turn before.</summary>
/// <remarks>
/// <para>Purpose: The turn summary of a loaded match names a lost unit with its flag only when the host sends the unit's birth record, and the host's ledger of the last turn starts empty after a load.</para>
/// <para>When to use: Run it after a change to the load or to the birth records.</para>
/// <para>Expected outcome: Each casualty that the loaded view's report names has a record with an origin code, although the unit is gone from the match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LoadedBirthTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The most turns that the match plays while it waits for a turn that removed a unit.</summary>
    private const int TurnCap = 8;

    /// <summary>Reads updates until a view fits. The limit only stops a test that would hang.</summary>
    private static async Task<ViewArrived> NextViewAsync(SeatClient client, Func<ViewArrived, bool> condition)
    {
        DateTime limit = DateTime.UtcNow.AddMinutes(5);
        while (DateTime.UtcNow < limit)
        {
            while (client.TryRead(out ClientUpdate? update))
            {
                if (update is ViewArrived view && condition(view))
                {
                    return view;
                }
            }

            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("No view matched.");
    }

    /// <summary>Lists the units that a turn report names as lost.</summary>
    /// <param name="report">The report, or null.</param>
    private static UnitId[] LostIn(TurnReport? report) => report is null ? [] : [.. report.Combat.OwnLosses.Concat(report.Combat.EnemyLosses).Select(loss => loss.Unit)];

    /// <summary>A casualty of the turn before the load has its birth record in the first view.</summary>
    /// <remarks>
    /// <para>Purpose: Without the record the client has no flag for a unit that it never saw.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first view after the load names a lost unit that is gone from the view, and the births hold an origin code for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <summary>Plays a match with one human seat until a turn removes a unit, and leaves it saved at that turn.</summary>
    /// <param name="folder">The folder of the match file.</param>
    private async Task SaveAfterALossAsync(string folder)
    {
        var request = new LocalMatchRequest([new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai), new SeatRequest(SeatKind.Ai)], 2, folder);
        LocalMatch played = await LocalMatch.StartAsync(request, maps.Map, TestContext.Current.CancellationToken);
        var client = new SeatClient(played.Client);
        await client.ClaimAsync(new SeatId(1));
        int stoppedAt = 0;
        for (int turn = 1; turn <= TurnCap && stoppedAt == 0; turn++)
        {
            ViewArrived shown = await NextViewAsync(client, view => view.View.TurnNumber == turn);
            if (LostIn(shown.View.Own.LastTurn).Length > 0)
            {
                stoppedAt = turn;
            }
            else
            {
                await client.ReadyAsync(turn, OrderSet.Empty);
            }
        }

        await played.LeaveAsync(client);
        Assert.NotEqual(0, stoppedAt);
    }

    /// <summary>Asserts that each casualty of a loaded view's report has a birth record, although the unit is gone.</summary>
    /// <param name="view">The first view after the load.</param>
    /// <param name="births">The birth records that came with it.</param>
    private static void AssertCasualtiesHaveBirths(MatchView view, ImmutableArray<UnitBirth> births)
    {
        UnitId[] lost = LostIn(view.Own.LastTurn);
        Assert.NotEmpty(lost);
        foreach (UnitId unit in lost)
        {
            Assert.DoesNotContain(view.Own.Units, own => own.Id == unit);
            Assert.DoesNotContain(view.OtherUnits, seen => seen.Id == unit);
            Assert.Contains(births, birth => birth.Unit == unit && birth.OriginCode is not null);
        }
    }

    [Fact]
    public async Task ACasualtyOfTheTurnBeforeALoadHasItsBirthRecord()
    {
        using var folder = new TemporaryFolder();
        await SaveAfterALossAsync(folder.Path);

        OpenedMatch opened = await SavedMatch.OpenAsync(new MatchLoadRequest(Directory.GetFiles(folder.Path, "*.sqlite").Single(), folder.Path, [], [], _ => maps.Map), TestContext.Current.CancellationToken);
        await using LocalMatch loaded = await LocalMatch.LoadAsync(new LocalMatchLoad(opened, _ => null, null, false), TestContext.Current.CancellationToken);
        await using var again = new SeatClient(loaded.Client);
        await again.ClaimAsync(loaded.HumanSeat ?? throw new InvalidOperationException("No human seat."));
        ViewArrived first = await NextViewAsync(again, _ => true);

        AssertCasualtiesHaveBirths(first.View, first.Births);
    }

    /// <summary>A casualty of the turn before has its birth record when a hosted game loads the match from its lobby.</summary>
    /// <remarks>
    /// <para>Purpose: A hosted game builds its match from the opened file apart from the local load, so it must seed the ledger too.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The host player's first view after the start names a lost unit that is gone, and the births hold an origin code for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACasualtyOfTheTurnBeforeAHostedLoadHasItsBirthRecord()
    {
        using var folder = new TemporaryFolder();
        await SaveAfterALossAsync(folder.Path);

        await using var rig = new HostedGameRig(maps.Map);
        OpenedMatch opened = await SavedMatch.OpenAsync(new MatchLoadRequest(Directory.GetFiles(folder.Path, "*.sqlite").Single(), folder.Path, [], [], _ => maps.Map), TestContext.Current.CancellationToken);
        HostedMatchPlan plan = HostedMatchPlan.ForLoaded(opened, null, null) with { TurnLimit = opened.State.TurnNumber };
        rig.Game.BeginLobby(new HostedLobby(LobbyContents.ForLoaded(opened.State, rig.Summary, dedicated: false), plan));
        await rig.OpenAsync();
        TestClient host = await rig.LocalAsync();
        await host.SendAsync(new LobbyTakeSeatRequest(1));
        await HostedGameRig.CanStartAsync(host);
        await host.SendAsync(new LobbyStartRequest(false));
        _ = await rig.Game.StartMatchAsync(rig.Token);
        SeatViewUpdate first = await host.WaitForViewAsync(_ => true);

        AssertCasualtiesHaveBirths(first.View, first.Births);
    }
}
