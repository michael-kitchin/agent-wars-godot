using System.Text.Json.Serialization;

namespace AgentWars.Host.Protocol;

/// <summary>A message from the host to one client.</summary>
/// <remarks>
/// <para>Purpose: The base of every message a client may receive. The JSON <c>kind</c> field says which one it is.</para>
/// <para>When to use: Always encode and decode as this base type, because the <c>kind</c> field is written only for the base type.</para>
/// <para>Expected outcome: One of the derived messages.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(SeatViewUpdate), "seatView")]
[JsonDerivedType(typeof(RequestRejected), "rejected")]
[JsonDerivedType(typeof(MatchEnded), "matchEnded")]
[JsonDerivedType(typeof(TurnPlayed), "turnPlayed")]
[JsonDerivedType(typeof(ObserverViewUpdate), "observerView")]
[JsonDerivedType(typeof(MessagesUpdate), "messages")]
[JsonDerivedType(typeof(CommanderWordsUpdate), "commanderWords")]
[JsonDerivedType(typeof(RelationsUpdate), "relations")]
[JsonDerivedType(typeof(BattleOfferUpdate), "battleOffer")]
[JsonDerivedType(typeof(BattleUpdate), "battle")]
[JsonDerivedType(typeof(StatisticsUpdate), "statistics")]
[JsonDerivedType(typeof(SeatToken), "seatToken")]
[JsonDerivedType(typeof(Goodbye), "goodbye")]
[JsonDerivedType(typeof(ClockUpdate), "clock")]
[JsonDerivedType(typeof(SendNow), "sendNow")]
[JsonDerivedType(typeof(OrdersDropped), "ordersDropped")]
[JsonDerivedType(typeof(PauseUpdate), "matchPause")]
[JsonDerivedType(typeof(CommanderStatusUpdate), "commanderStatus")]
[JsonDerivedType(typeof(PlayersUpdate), "players")]
[JsonDerivedType(typeof(LobbyStateUpdate), "lobbyState")]
[JsonDerivedType(typeof(LobbyChatUpdate), "lobbyChat")]
[JsonDerivedType(typeof(MatchStarting), "matchStarting")]
[JsonDerivedType(typeof(ReplayTimelineUpdate), "replayTimeline")]
[JsonDerivedType(typeof(ReplayTurnsUpdate), "replayTurns")]
[JsonDerivedType(typeof(ReplayStepUpdate), "replayStep")]
[JsonDerivedType(typeof(ReplayBeatsUpdate), "replayBeats")]
[JsonDerivedType(typeof(ReplayBeatUpdate), "replayBeat")]
[JsonDerivedType(typeof(HostPing), "ping")]
[JsonDerivedType(typeof(HostPong), "pong")]
public abstract record HostMessage;
