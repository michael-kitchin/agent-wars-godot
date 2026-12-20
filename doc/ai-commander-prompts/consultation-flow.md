# The Consultation Flow

What happens between a consultation's opening and its plan. The diplomacy call that may come before it is in [talk-prompt.md](talk-prompt.md). This is the order of the requests, and not the text of the prompts, which are in the other documents of this folder. The code is `Consultation` and `ConsultRun` in `AgentWars.Core/Consultations`. Where the code and this file disagree, the code wins, and the file is fixed.

## The Messages

1. A system message, which is the stable prefix, and one or two user messages. A model that joins its situation messages gets a single one (`ModelFacts.JoinSituation`).
2. Each later round adds the model's answer and, for a tool call, one tool message for each call.
3. A model's tool call that names a tool that is not enabled gets `Tool X is disabled.`

## The Rounds

1. **Tool rounds.** At most 20. Each round sends the reply schema, and the tools when the consultation offers any. `tool_choice` is `auto` when the profile of the model supports it, and is left out when it does not. A consultation with no tools sends neither `tools` nor `tool_choice`.
2. **The wall clock.** 600,000 ms, checked only before each round and before the final round. A round in flight, the final round and the repair can run past it, and the final round is not started once the mark has passed. The pool's deadline is 675,000 ms in all.
3. **The final round.** When the rounds run out, one more request goes out with the tools withheld: `tool_choice` is `none` when the model accepts it, and the tool list is not sent when it does not. Its text is parsed like any final reply, and a reply that still asks for a tool is not run. The next situation message carries the tool-budget warning whether or not the final round produced orders. A skipped final round still sets the warning, and a cancellation does not.
4. **A malformed completion** (no tool call and no text) is asked again up to 2 times, after 250 ms plus a random 0 to 499 ms. The second retry adds a corrective message.
5. **The repair.** Text that does not parse gets one more request with no tools, the unparseable text and the repair request added. A reply that parses but whose actor rows were all dropped, with no production applied, gets the same repair once. A repair that parses replaces the first reply, even when its rows were also all dropped. A repair that does not parse leaves the first reply in place. When the repaired reply says nothing about holding fire, the first reply's choice is kept.

## The Reply

Each reply is read by `ReplyReader` and its rows applied by `ReplyApplication` in the order of the reference. Only the last reply's choices apply (strategy, propaganda, memory, callbacks, posture, agreement decisions, campaign target, operations, spared sides), and then the orders are built (`ReplyOrders`) and stored as the seat's plan. A reply counts in full or not at all: a fault in the middle takes all of it back ([hybrid-ai.md](../hybrid-ai.md), When Something Goes Wrong).

## The Outcome

| Kind | Meaning | Orders |
|---|---|---|
| Finished | A final reply was read | Its orders |
| Budget exceeded | The rounds or the clock ran out | An empty set |
| Failed | A model call failed for good, the reply could not be read, or applying it failed | None |
| Cancelled | The caller stopped it | None |
| Wall clock | The clock passed before a round | None |

A consultation that finishes, or that runs out of rounds, marks the seat as consulted on the turn (`LastConsultationTurn`), clears its losses and combat since the last consultation, and marks the messages it showed as seen. A finished one also stores its strategy and its broadcast. A failure marks nothing, and the seat keeps the callbacks it had.

A consultation inside a battle leaves the marks of units that fought since the last consultation, as in the reference. The host clears them only when a consultation that followed a beat has finished (`BattleConsultations`).

## Telemetry

Each consultation ends with a `ConsultResult` that holds its outcome and counts, and no prompt, no reply text and no key:

- **The calls:** the rounds, the tool calls of each group, and every attempt with its status, its duration and whether it was retried (`ConsultTelemetry`).
- **The fallbacks:** what the client left out or sent again (`ModelCallFallback`), and the malformed retries, the repair and the final round (`ConsultFallback`).
- **The usage:** the tokens and the cost (`ConsultUsage`).

The console logs some of them ([hybrid-ai.md](../hybrid-ai.md), What the Console Logs). Nothing stores them yet.

## Retries of a Single Call

A call stops after 180,000 ms and is not sent again. A socket error and HTTP 408, 429, 502, 503 and 504 are sent once more. HTTP 500 is not. A body that starts and then goes quiet for 15,000 ms is dropped and not retried. A 402 that names an affordable token count of at least 512 retries at that count. A model that refuses the structured reply schema is asked again without it, once.

## Related

- [The hybrid AI](../hybrid-ai.md)
- [README](README.md)
