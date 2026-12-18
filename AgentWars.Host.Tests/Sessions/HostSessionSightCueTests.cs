using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Recordings;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Plays turns with sight cues on and checks who gets the lines.</summary>
/// <remarks>
/// <para>Purpose: Proves an observer gets the lines of the seat it views as, or all of them, a seated player gets none, and the option and its memory behave as the reference's do.</para>
/// <para>When to use: Run it after a change to the sight cues or to the broadcast.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The shared map.</param>
public sealed class HostSessionSightCueTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>Puts one infantry of each seat on neighboring hexes, with fog and the option on, so that each sees the others.</summary>
    private MatchState Staged(MatchState state)
    {
        HexCell middle = maps.Map.Hexes.Values.First(hex => hex.Terrain != TerrainKind.Water && HexGrid.Disk(hex.Cell, 1).Where(maps.Map.Hexes.ContainsKey).Count(cell => maps.Map.Hexes[cell].Terrain != TerrainKind.Water) >= 3).Cell;
        HexCell[] cells = [middle, .. HexGrid.Disk(middle, 1).Where(cell => cell != middle && maps.Map.Hexes.TryGetValue(cell, out StrategicHex? info) && info.Terrain != TerrainKind.Water).Take(2)];
        MatchUnit[] units = [.. state.Seats.Take(3).Select((seat, index) => new MatchUnit(new UnitId(seat.Code, UnitType.Infantry, 1), Owner.Of(seat.Id), cells[index], new UnitOrigin(cells[index], null, TerrainKind.Plains, false), 1))];
        return state with { Units = [.. units], Settings = state.Settings with { FogOfWar = true, SightCues = true } };
    }

    /// <summary>An observer who views as a seat gets that seat's lines, and one who views all gets every seat's.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the filter of the broadcast.</para>
    /// <para>When to use: Run it after a change to the broadcast.</para>
    /// <para>Expected outcome: Seat 2's lines only for the first, lines of more than one seat for the second.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserverGetsTheLinesOfTheSeatItViewsAsOrAllOfThem()
    {
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, waitsForObserver: true, prepare: Staged);
        TestClient seat = await harness.ConnectClientAsync();
        TestClient all = await harness.ConnectClientAsync();
        await seat.SendAsync(new ObserveRequest(new SeatId(2)));
        await seat.WaitForAsync<ObserverViewUpdate>(_ => true);
        await all.SendAsync(new ObserveRequest(null));
        await all.WaitForAsync<ObserverViewUpdate>(_ => true);

        await seat.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await all.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        TurnPlayed own = await seat.WaitForAsync<TurnPlayed>(_ => true);
        TurnPlayed everything = await all.WaitForAsync<TurnPlayed>(_ => true);

        Assert.NotEmpty(own.Sights);
        Assert.All(own.Sights, beam => Assert.Equal(new SeatId(2), beam.Seat));
        Assert.True(everything.Sights.Select(beam => beam.Seat).Distinct().Count() > 1);
    }

    /// <summary>The recorder keeps the lines of each seat, whoever watches.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a <c>sight_cues</c> event for each seat with lines, bound to that seat.</para>
    /// <para>When to use: Run it after a change to the recorder.</para>
    /// <para>Expected outcome: At least two events, each with lines of its own seat only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheRecorderKeepsTheLinesOfEachSeat()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 3, prepare: Staged);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        await client.WaitForViewAsync(update => update.View.TurnNumber == 2);

        AgentWars.Core.Storage.Records.MatchRecord[] events = [.. harness.Store.Steps.SelectMany(step => step.Records).Where(record => record.Type == AgentWars.Host.Recording.RecordTypes.SightCues)];
        Assert.True(events.Length >= 2);
        Assert.All(events, record => Assert.All(((AgentWars.Host.Recording.SightCuesFacts)record.Payload).Beams, beam => Assert.Equal(record.Seat, beam.Seat)));
    }

    /// <summary>A seated player gets no lines.</summary>
    /// <remarks>
    /// <para>Purpose: Proves lines go only to an observer, and only while no active seat is human.</para>
    /// <para>When to use: Run it after a change to the broadcast.</para>
    /// <para>Expected outcome: An empty list for a seat's client.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatedPlayerGetsNoLines()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAA", turnLimit: 3, prepare: Staged);
        TestClient client = await harness.ConnectSeatedClientAsync(1);
        await client.WaitForViewAsync(_ => true);

        await client.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        TurnPlayed played = await client.WaitForAsync<TurnPlayed>(_ => true);

        Assert.Empty(played.Sights);
        Assert.NotEmpty(harness.Match.LastSights);
    }

    /// <summary>Turning the option on during a match clears the memory, and the option goes through the protocol.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the host seat's change, the clearing and that a null keeps the value.</para>
    /// <para>When to use: Run it after a change to the option request.</para>
    /// <para>Expected outcome: The memory is empty after off then on, and a null changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TurningTheOptionOnAgainClearsTheMemory()
    {
        MatchState staged = Staged(new HostedMatch(maps.Map, SessionTestHarness.SeatsFor("AAA"), 1, new AgentWars.Core.Randomness.SeededRandomSources()).State);
        MatchState remembering = staged with { SightCueMemory = staged.SightCueMemory.Add(new SeatId(1), [staged.Units[1].Id]) };

        MatchState off = SightCueOptionChange.Apply(remembering, false);
        MatchState kept = SightCueOptionChange.Apply(off, null);
        MatchState on = SightCueOptionChange.Apply(kept, true);
        MatchState stillOn = SightCueOptionChange.Apply(remembering, true);

        Assert.False(off.Settings.SightCues);
        Assert.NotEmpty(off.SightCueMemory);
        Assert.False(kept.Settings.SightCues);
        Assert.True(on.Settings.SightCues);
        Assert.Empty(on.SightCueMemory);
        Assert.NotEmpty(stillOn.SightCueMemory);
    }

    /// <summary>A turn played message and an option request carry the new members through the codec.</summary>
    /// <remarks>
    /// <para>Purpose: Proves <c>Sights</c> and <c>SightCues</c> round trip.</para>
    /// <para>When to use: Run it after a change to the protocol.</para>
    /// <para>Expected outcome: The same lines and the same option after decoding.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SightLinesAndTheOptionRoundTrip()
    {
        HexCell from = HexCell.TryParse("83391afffffffff")!.Value;
        HexCell to = HexCell.TryParse("831e2dfffffffff")!.Value;
        var played = new TurnPlayed(new AgentWars.Core.Turns.TurnPlayback(2)) { Sights = [new SightBeam(new SeatId(3), from, to, true)] };
        var request = new ChangeOptionsRequest(true, new AgentWars.Core.Diplomacy.AgreementOptions(AgentWars.Core.Diplomacy.AgreementAllowance.Limited, AgentWars.Core.Diplomacy.AgreementAllowance.Limited, AgentWars.Core.Diplomacy.AgreementAllowance.Limited, AgentWars.Core.Diplomacy.AgreementAllowance.Limited, AgentWars.Core.Diplomacy.AgreementAllowance.Limited), SightCues: false);

        var decodedPlayed = Assert.IsType<TurnPlayed>(MessageCodec.Decode<HostMessage>(MessageCodec.Encode<HostMessage>(played)));
        var decodedRequest = Assert.IsType<ChangeOptionsRequest>(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(request)));

        Assert.Equal(played.Sights, decodedPlayed.Sights);
        Assert.False(decodedRequest.SightCues);
        Assert.Null(MessageCodec.Decode<ClientMessage>(MessageCodec.Encode<ClientMessage>(request with { SightCues = null })) is ChangeOptionsRequest { SightCues: { } kept } ? kept : null);
    }

    /// <summary>The lines of a turn that is held for battle offers reach the observer.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a turn that stops to offer an AI-only battle still sends its lines, and that they are not lost to the battle that follows.</para>
    /// <para>When to use: Run it after a change to the broadcast or to the turn's hold for battles.</para>
    /// <para>Expected outcome: The observer's turn report holds lines, and the offer for the contested hex comes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheLinesOfATurnHeldForBattleOffersReachTheObserver()
    {
        var battles = new AgentWars.Core.Battles.BattleSettings(AgentWars.Core.Battles.AiOnlyBattles.Balanced, 30, AgentWars.Core.Battles.HumanBattles.Off);
        await using var harness = new SessionTestHarness(maps.Map, "AAA", turnLimit: 3, waitsForObserver: true, prepare: opening =>
        {
            MatchState staged = Staged(opening) with { Settings = Staged(opening).Settings with { Battles = battles } };
            // The contested hex must hold only the two sides, and have room for a battle.
            HexCell hex = maps.Map.Hexes.Values.Where(info => info.Terrain == TerrainKind.Plains && staged.Units.All(unit => unit.Cell != info.Cell)).Select(info => info.Cell).Order()
                .First(cell => AgentWars.Core.Battles.Start.BattleStart.Place(maps.Map, AgentWars.Host.Tests.Sessions.Battles.BattleScenes.ContestedOn(staged, cell, 1, 2), cell, new AgentWars.Core.Battles.BattleId("probe"), new AgentWars.Core.Randomness.SeededRandomSources(), true).Battle is not null);
            return AgentWars.Host.Tests.Sessions.Battles.BattleScenes.ContestedOn(staged, hex, 1, 2);
        });
        TestClient observer = await harness.ConnectLocalClientAsync();
        await observer.SendAsync(new ObserveRequest(null));
        await observer.SendAsync(new ReadyRequest(1, OrderSet.Empty));
        BattleOfferUpdate offer = await observer.WaitForAsync<BattleOfferUpdate>(_ => true);
        await observer.SendAsync(new BattleChoiceRequest(1, offer.Offered[0].Hex));
        await observer.WaitForAsync<BattleUpdate>(update => update.View?.Beat == 1);
        await observer.SendAsync(new ExitBattleRequest());
        TurnPlayed played = await observer.WaitForAsync<TurnPlayed>(_ => true);

        Assert.NotEmpty(played.Sights);
        Assert.Equal(1, played.Playback.TurnNumber);
    }
}
