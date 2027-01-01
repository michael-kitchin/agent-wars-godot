using System.Text.Json.Serialization;

namespace AgentWars.Host.Protocol;

/// <summary>A request from a client to the host.</summary>
/// <remarks>
/// <para>Purpose: The base of every message a client may send. The JSON <c>kind</c> field says which one it is.</para>
/// <para>When to use: Always encode and decode as this base type, because the <c>kind</c> field is written only for the base type.</para>
/// <para>Expected outcome: One of the three derived requests.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(ClaimSeatRequest), "claimSeat")]
[JsonDerivedType(typeof(EditRequest), "edit")]
[JsonDerivedType(typeof(EditBatchRequest), "editBatch")]
[JsonDerivedType(typeof(ReadyRequest), "ready")]
[JsonDerivedType(typeof(UnreadyRequest), "unready")]
[JsonDerivedType(typeof(ObserveRequest), "observe")]
[JsonDerivedType(typeof(StageMessageRequest), "stageMessage")]
[JsonDerivedType(typeof(CancelMessageRequest), "cancelMessage")]
[JsonDerivedType(typeof(ChangeOptionsRequest), "changeOptions")]
[JsonDerivedType(typeof(ChangeRulesRequest), "changeRules")]
[JsonDerivedType(typeof(BattleChoiceRequest), "battleChoice")]
[JsonDerivedType(typeof(OfferBattlesRequest), "offerBattles")]
[JsonDerivedType(typeof(BeatReadyRequest), "beatReady")]
[JsonDerivedType(typeof(BeatUnreadyRequest), "beatUnready")]
[JsonDerivedType(typeof(BattleCargoSlotRequest), "battleCargoSlot")]
[JsonDerivedType(typeof(ExitBattleRequest), "exitBattle")]
[JsonDerivedType(typeof(StartBattleRequest), "startBattle")]
[JsonDerivedType(typeof(HandSeatToAiRequest), "handSeatToAi")]
[JsonDerivedType(typeof(ReleaseSeatRequest), "releaseSeat")]
[JsonDerivedType(typeof(RemovePlayerRequest), "removePlayer")]
[JsonDerivedType(typeof(LeaveRequest), "leave")]
[JsonDerivedType(typeof(PlaybackFinishedRequest), "playbackFinished")]
[JsonDerivedType(typeof(TimedReadyRequest), "timedReady")]
[JsonDerivedType(typeof(TimedBeatReadyRequest), "timedBeatReady")]
[JsonDerivedType(typeof(AnswerDropRequest), "answerDrop")]
[JsonDerivedType(typeof(WaitForPlayerRequest), "waitForPlayer")]
[JsonDerivedType(typeof(LobbyTakeSeatRequest), "lobbyTakeSeat")]
[JsonDerivedType(typeof(LobbyLeaveSeatRequest), "lobbyLeaveSeat")]
[JsonDerivedType(typeof(LobbyHomeRequest), "lobbyHome")]
[JsonDerivedType(typeof(LobbyNameRequest), "lobbyName")]
[JsonDerivedType(typeof(LobbyChatRequest), "lobbyChat")]
[JsonDerivedType(typeof(LobbyStartRequest), "lobbyStart")]
[JsonDerivedType(typeof(LobbyMapRequest), "lobbyMap")]
[JsonDerivedType(typeof(LobbySeatKindRequest), "lobbySeatKind")]
[JsonDerivedType(typeof(LobbyCommanderRequest), "lobbyCommander")]
[JsonDerivedType(typeof(LobbyOptionsRequest), "lobbyOptions")]
[JsonDerivedType(typeof(LobbyOpenRequest), "lobbyOpen")]
[JsonDerivedType(typeof(ReplayTimelineRequest), "replayTimeline")]
[JsonDerivedType(typeof(ReplayTurnsRequest), "replayTurns")]
[JsonDerivedType(typeof(ReplayStepRequest), "replayStep")]
[JsonDerivedType(typeof(ReplayBeatsRequest), "replayBeats")]
[JsonDerivedType(typeof(ReplayBeatRequest), "replayBeat")]
[JsonDerivedType(typeof(ClientPing), "ping")]
[JsonDerivedType(typeof(ClientPong), "pong")]
public abstract record ClientMessage;
