# Execution Plan: Model Calls and Storage (Milestone G2.3)

## Goal

Give the port two new abilities, and prove that neither one slows the map:

1. **Model calls.** `AgentWars.Core` can send a chat request to OpenRouter with a seat's own key, and handle time limits, stalls, cancellation, retries, rejected parameters and errors the way the reference does.
2. **Storage.** `AgentWars.Core` can write a whole match to an SQLite file from one background writer, and read it back. The host writes one file for every match.
3. **The check before Step 3.** No frame takes more than 100 ms while the map's camera moves during a model call and a full save.

The source is the G2.3 row and **Check Before Step 3** in [the development plan](../../../doc/devleopment-plan-godot-v2.md). The choices behind this plan are in [the decisions log](2026-12-12-feature-vg2-3-model-calls-and-storage-decisions.md). Read its `User` rows before you start, because they are binding.

## Scope

### In Scope

- The OpenRouter client: transport, retries, limits per key, model list, request building, one-time resends, reply parsing.
- The SQLite file, the tables for state that exists today, the single writer, a save copy, and a reader.
- The host writing every match, and a `--matches <folder>` option.
- A measured run of the map under load.

### Out of Scope

Do not build any of these, even when the reference code you port calls them:

- Prompts, AI tools, the tool loop, the AI commander, retries of malformed or empty replies, and the summary of calls for each consultation. They belong with the AI commander work.
- `stream: true`. The reference never sends it, and response healing doesn't work with it. "Streaming" here means reading the reply body in pieces.
- Loading a match in the host, rejoining, save screens, deleting old files, migrations from older files, match recordings and statistics.
- Storing an API key anywhere, reading one from an environment variable or file, and any screen or option for one.
- Tables that no state fills yet (see **Tables That Wait**).
- The reference's hang simulation, and its `AGENT_WARS_OPENROUTER_MAX_COMPLETION_TOKENS` and `AGENT_WARS_DISABLE_STRUCTURED_OUTPUTS` variables.

## Working Rules

### Safety

- Work only in this worktree, on branch `feature/vG2.3-model-calls-and-storage`. Run `git branch --show-current` first, and stop and report if it differs.
- Never open, build in, or write to `../agent-wars-godot`. Another session uses it. Never use `git stash`.
- `../agent-wars-public` is read-only. Read files at the tag: `git -C ../agent-wars-public show v3.10.3:<path>`.
- Never call the real OpenRouter address in a test or a check. Never use an API key you find on this machine. Tests use the fake key `test-key-not-real`, with a comment that says it is fake and only for tests.
- Tests and checks write only to temporary folders that they create, and delete only those folders.
- Stop only processes that you started.
- Commit only when your run's instructions allow it. No phase label, step number or decision ID may appear in code, comments, commit messages or `doc/`.

### Code Rules That Are Easy to Miss

The rules in `.cursor/rules/` all apply. These cause most build or review failures:

- Every type and every member, private ones and test methods included, has an XML comment: a `<summary>`, then `<remarks>` with `Purpose`, `When to use`, `Expected outcome` and `Exceptions`. Copy the shape of `AgentWars.Core/Terrain/TerrainKindNames.cs`. Interfaces say `Contract`. Records document positional members with `<param>`.
- Log through `GameLog`: `Debug` for public methods, `Trace` for getters and hot paths, `Info` for lifecycle, and `Error(exception, ...)` for a caught exception. Methods that run for every row or every piece of a body don't log.
- At most 600 lines in a file and 6 parameters in a signature. A record with more than 6 members uses `required` properties.
- File-scoped namespaces equal the folder path. One main type in a file, and the file has its name. Async methods end in `Async`. Don't use the suffixes `Utils`, `Impl`, `Manager`, `Service`, `Processor` or `Controller` for a new type.
- Library code uses `ConfigureAwait(false)`, `StringComparison.Ordinal`, `CultureInfo.InvariantCulture` and `\n`.
- The build treats warnings as errors. Fix a warning, and don't suppress it.
- JSON field names and SQL names are frozen. Set them explicitly, for example `[JsonPropertyName("max_tokens")]`.
- Comments never name a milestone. Say "the AI commander" and not "G3.5".

### Tests

Run targeted checks only: `dotnet build`, then the filtered `dotnet test` command in the phase. Don't run whole suites, because a later final review does that. Write tests for the normal path and the failures that matter. Test folders mirror the source folders. A test must pass on Windows and Linux.

When you port a reference test, keep its inputs and expected values. If the reference code disagrees with this plan, follow the reference, and record the difference in the decisions log. The `User` rows of the log and the limits per key are the exceptions.

### Order of Work

Phases 1 to 4 (model calls) and phases 5 to 8 (storage) don't depend on each other. Phase 9 needs phase 8, and phase 10 needs phases 4 and 8. Work in number order. Each phase is one commit.

---

## Part 1: Model Calls

All code goes in `AgentWars.Core/ModelCalls/`, namespace `AgentWars.Core.ModelCalls`, and all tests in `AgentWars.Core.Tests/ModelCalls/`. Paths like `openRouterCreditLimits.ts` below are in `src/main/openRouter/` of the reference, unless another folder is given.

### Phase 1: Keys, Limits and Error Text

**Outcome:** The vocabulary that the later phases share, with no network code.

#### Files for Keys, Limits and Error Text

| File | Content |
|---|---|
| `ApiKey.cs` | `sealed class ApiKey : IEquatable<ApiKey>`. The constructor trims the text, and throws `ArgumentException` for blank text or a character outside printable ASCII, without quoting the text. `internal string Value`. `ToString()` returns `[API key]`. `Redact(string text)` replaces the key with `[API key]`. Equality is ordinal, and `GetHashCode` hashes the text without ever exposing it, because the client keys a dictionary by `ApiKey`. Use a class and not a record, because a record prints its members |
| `KeyLimits.cs` | What one key has taught the host: the affordable reply size, and the out-of-credits state. Takes a `TimeProvider`. Safe to call from several threads (one `Lock`) |
| `OpenRouterErrorText.cs` | Parses an error body, and turns a status and body into the text a player sees |
| `ModelCallLines.cs` | The sentences about failed attempts and resends |
| `ModelCallOutcome.cs` | Enum: `Ok`, `Http`, `Timeout`, `Network`, `StreamStall`, `Cancelled` |
| `ModelCallFallback.cs` | Enum: `NetworkRetry`, `HttpStatusRetry`, `CreditClamp`, `ToolChoiceAuto`, `StructuredOutputDropped`, `CacheBreakpointDropped`, `SituationMessagesJoined` |
| `ModelCallAttempt.cs` | Record with `required` members: `Label`, `Attempt`, `Outcome`, `HttpStatus?`, `Duration`, `Provider?`, `IsRetried` |
| `IModelCallObserver.cs` | `AttemptFinished(ModelCallAttempt attempt)`, `FallbackUsed(ModelCallFallback fallback)`, `LineWritten(string line, bool isError)`. Take `isError` from the reference's `onLog` calls: failed attempts are errors, and resends are not. The AI commander will show the lines and count the calls |

#### Limits for Each Key

The reference keeps these values for the whole program. Here they belong to one key. Port the numbers and functions of `openRouterCreditLimits.ts`:

| Member of `KeyLimits` | Behavior |
|---|---|
| `NoteAffordableTokens(int)` | Remembers the size a 402 reply named. The smallest one wins, so a later, larger size changes nothing. Zero and negative sizes are ignored |
| `EffectiveMaxTokens(int? preferred)` | `configured` is `preferred`, or 2048 when it is missing, zero or negative. Without a remembered size the result is `configured`. With one it is `min(configured, max(512, min(configured, size)))` |
| `NoteOutOfCredits()`, `IsOutOfCredits` | True for 60 seconds after the note, then false |
| `Clear()` | Forgets both. The caller uses it when a player enters the key again |

Put the numbers in named constants with a comment on their source.

#### Error Text

| Case | Text |
|---|---|
| 401 | `Invalid API key` |
| 402 with "insufficient credits" in its message. This is the only case that calls `NoteOutOfCredits` | `OpenRouter account has insufficient credits. Add credits at https://openrouter.ai/settings/credits and try again.` |
| 402 with "prompt tokens limit exceeded" | `OpenRouter prompt limit exceeded: {message}` |
| 402 with any other message, "can only afford N" included | `OpenRouter credit limit: {message}` |
| 402 without a message | `OpenRouter credit limit reached. Add credits at https://openrouter.ai or reduce max completion tokens.` |
| Another status, with a message | `API error: {message}`, then `: {provider detail}` when `error.metadata.raw` holds one that differs from the message, cut to 300 characters and `…` |
| Another status, without a message | `API error: {status}` |

Test the cases in this order, which is the order of `formatOpenRouterChatApiError`, and match the phrases ignoring case. The message is `error.message`, trimmed. Read the provider detail as `extractOpenRouterProviderDetail` does, because `raw` is often JSON inside text. Parse defensively with `JsonDocument`: a body that isn't JSON, or has other types than expected, never throws.

#### Lines About Attempts

Port `modelCallAttemptMessages.ts` exactly:

- `Model call timed out after {s}s (attempt {a} of {b}). Not retried.`
- `Model call failed with HTTP {status} (attempt {a} of {b}).` followed by ` Retrying...`, ` No retries left.` or ` Not retried.`
- `Model call network error (attempt {a} of {b}).` followed by ` Retrying...` or ` No retries left.`
- `Model response stream stalled (attempt {a} of {b}). Not retried.`
- `OpenRouter credit headroom: retrying with max_tokens={N}.`

#### Checks for Keys, Limits and Error Text

- Port all tests of `openRouterCreditLimits.test.ts` and `modelCallAttemptMessages.test.ts`. Use a small settable `TimeProvider` in `AgentWars.Core.Tests/Support/` for the 60 seconds.
- `ApiKeyTests`: `ToString`, string interpolation and `JsonSerializer.Serialize` don't show the key. `Redact` hides it. A bad key's exception doesn't contain its text.
- One key's limits don't change another key's.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ModelCalls"
dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Naming"
```

**Done when** these pass and no type in the folder uses the network.

### Phase 2: The Chat Transport

**Outcome:** One method that posts a JSON body to the chat address, and either returns the answer or describes the failure.

#### Transport Types

```csharp
public sealed record ModelCallTimings
{
    public TimeSpan Request { get; init; } = TimeSpan.FromSeconds(180);
    public TimeSpan ReplyIdle { get; init; } = TimeSpan.FromSeconds(15);
    public TimeSpan ReplyTotal { get; init; } = TimeSpan.FromSeconds(180);
    public Func<TimeSpan> RetryDelay { get; init; } = DefaultRetryDelay; // 300 ms plus 0 to 699 ms.
}

public sealed record ChatCall(ApiKey Key, KeyLimits Limits, JsonObject Body, string Label, IModelCallObserver? Observer);

// Error is null on success. Status is null when no reply arrived.
public sealed record ChatReply(int? Status, string Body, string? Error);

public sealed class ChatTransport(HttpClient http, Uri chatAddress, ModelCallTimings timings)
{
    public Task<ChatReply> SendAsync(ChatCall call, CancellationToken cancellationToken);
}
```

The delay's random part may use `Random.Shared`, because it doesn't decide a game outcome. Say so in a comment. Put one attempt in its own file, `ChatAttempt.cs`, and the retry rules in `ChatTransport.cs`.

`OpenRouterHttp.CreateClient()` makes the `HttpClient`. It uses a `SocketsHttpHandler` with `AllowAutoRedirect = false`, `UseCookies = false`, `AutomaticDecompression = DecompressionMethods.None`, and a `PooledConnectionLifetime` of 5 minutes. Without cookies, one seat's session can't reach another seat's request. `HttpClient.Timeout` is infinite, because the attempt applies its own limits.

#### Headers

`OpenRouterHeaders.cs` ports `openRouterAttributionHeaders.ts`. Chat requests send `Content-Type: application/json`, `Authorization: Bearer <key>`, `Accept-Encoding: gzip, deflate, br, identity`, `HTTP-Referer: https://github.com/michael-kitchin/agent-wars`, `X-OpenRouter-Title: Agent Wars` and `X-OpenRouter-Categories: game`. Model list requests send only the authorization and the last three. These are the reference's public app names. Send the body as `ByteArrayContent`, because `StringContent` adds a character set to the content type.

#### One Attempt

1. Send with `HttpCompletionOption.ResponseHeadersRead`. The `Request` limit starts here and covers the whole attempt, the body included, as the reference's abort timer does. A missed `Request` limit is always `Timeout`.
2. Read the raw body in pieces of up to 16 KB. The `ReplyIdle` limit starts with the headers and again after each piece. The `ReplyTotal` limit starts with the headers. Missing either is `StreamStall`. With the default values `Request` always ends first, so test `ReplyTotal` with a shorter value.
3. Use linked `CancellationTokenSource` objects for the limits. When a read or send is cancelled, check the caller's token first, then `Request`, then the other two.
4. After the last piece, decompress by `Content-Encoding` as `openRouterHttpsChatPost.ts` does: gzip, deflate (`ZLibStream`) or Brotli. The handler doesn't decompress, because it can hold back pieces that did arrive, and the idle limit would then report a stall that didn't happen.
5. Then decode as UTF-8, so a character split between two pieces stays whole.
6. `HttpRequestException`, `IOException` and `InvalidDataException` are `Network`. A damaged compressed body throws the last one, and it isn't an `IOException`.
7. Read the provider from the body: `provider` on success, and `error.metadata.provider_name` on failure.

#### Retry Rules

| Result | What happens next |
|---|---|
| 2xx | Return it |
| Network error, or HTTP 408, 429, 502, 503 or 504 | One more attempt after `RetryDelay` |
| Timeout, stall, 500, 401 or another status | No retry |
| 402 that names N, with N at least 512 and below the request's `max_tokens` | `NoteAffordableTokens(N)`, write the headroom line, and send once more at once with `max_tokens` = N. This doesn't use up the retry above. It happens once for each call |
| The caller cancels during an attempt | Record the attempt as `Cancelled`, then throw `OperationCanceledException` at once |
| The caller cancels during the retry delay | Record the failed attempt with its own outcome and `IsRetried` false, then throw at once |
| The token was cancelled before the call | Throw, and record no attempt |

Before every send, lower `max_tokens` to `KeyLimits.EffectiveMaxTokens(max_tokens)`. Another call with the same key may have learned a smaller size since the body was made.

Report each attempt to the observer once, when it is known whether it is retried. Report `FallbackUsed` only when the resend really follows.

There are two counts, as in the reference. The send count goes up with every request, and `ModelCallAttempt.Attempt` and the timeout line use it. The retry count ignores the 402 resend, and the lines for HTTP failures, network errors and stalls use it. The `{b}` in every line is 2. A 402 that is sent again writes only the headroom line, and no failure line.

HTTP and network failures are returned and never thrown. Return `Model call timed out after {s}s.` after a timeout, `Model call network error after 2 attempts.` after network errors, and the whole stall line after a stall.

Change a deep copy of the body, and leave the caller's `JsonObject` as it was. A server may repeat the key in an error. Pass the message and the provider detail through `ApiKey.Redact` before the cut to 300 characters, because a cut key no longer matches, and pass every error text and logged exception message through it too. `GameLog.Error` writes the whole exception, so log an exception that could hold the key as its redacted text. Never log a header or a body.

#### Checks for the Chat Transport

Add `AgentWars.Core.Tests/Support/ScriptedModelServer.cs`: an `IAsyncDisposable` HTTP server on `TcpListener(IPAddress.Loopback, 0)` with a list of scripted replies. A reply has a status, headers, body pieces, a pause between pieces, and an option to drop the connection or never answer. It records each request's headers and body. Use `TcpListener`, because `HttpListener` needs special rights on some Windows machines.

Port the cases of `openRouterChatTransport.test.ts` that don't use the hang simulation, and `openRouterAttributionHeaders.test.ts`. Cover at least:

- 408, then 200: two attempts and success. 500: one attempt. A dropped connection, then 200: success.
- A missed `Request` limit is a timeout with one attempt, both before the headers and while the body still arrives. A body that stops is a stall. A slow body whose pieces keep arriving before the idle limit succeeds.
- The 402 resend sends N, and `EffectiveMaxTokens` of that key is N afterwards. A 402 resend that times out is attempt 2.
- Cancel during the body and cancel during the retry delay both end quickly. A cancelled token sends nothing.
- A gzip reply is decoded, a damaged gzip reply is a network error, and a character split between pieces is whole.
- With the server repeating the key in an error, no captured log line, observer line or `ChatReply.Error` contains it. Capture logs with an `ILogSink`. `GameLog` is shared by the process, so put this test in the existing `SharedLogger` collection, and reset the log on disposal as `GameLogTests` does.

Use limits of 100 to 500 ms in tests, with a margin of at least three times between a limit and the pauses that must not reach it. Wait for events and not for fixed times.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ModelCalls"
```

**Done when** these pass three times in a row, because timing tests can be unstable.

### Phase 3: Models and Request Choices

**Outcome:** The list of models, what each can do, and the choices that shape a request.

#### Files for Models and Request Choices

| File | Port of | Content |
|---|---|---|
| `OpenRouterModel.cs` | `src/shared/ipc/openRouterTypes.ts` | Record with `required` members for the fields below |
| `OpenRouterModelList.cs` | `mapOpenRouterModelRow.ts`, `buildOpenRouterModelList.ts`, `openRouterBatchModelId.ts` | Pure parsing, filtering and sorting |
| `ModelCapabilities.cs` | `openRouterModelCapabilities.ts` | An instance that remembers models and rejected parameters. Thread-safe |
| `ReasoningEfforts.cs` | `src/shared/openRouterReasoningEffort.ts` | The known effort names, and which efforts a model offers |
| `ProviderSort.cs`, `ProviderRouting.cs` | `src/shared/openRouterProviderSort.ts`, `openRouterProviderRouting.ts` | Throughput (default), price, latency and nitro |
| `SeatModel.cs` | None | `sealed record SeatModel(ApiKey Key, string ModelId, string? Effort, ProviderSort Sort)`: what one seat plays with |
| `RequestProfile.cs` | `ordersRequestProfile.ts` | The resolved choices for one request |

#### Rules for Models and Request Choices

- **A model row** has `id`, `name`, `description`, `pricing.prompt` and `pricing.completion` (both kept as text), `reasoning` (`default_effort`, `default_enabled`, `mandatory`, `supported_efforts`), `supported_parameters` and `top_provider.max_completion_tokens`. A missing or wrongly typed field becomes null. A row without an ID is dropped. Take the trimming, and the numbers that count as valid, from the reference.
- A null `supported_efforts` means that every known effort is offered, and a missing one means that none is. Keep the two apart in `OpenRouterModel`, for example with an `OffersEveryEffort` flag beside the list.
- Models ending in `:batch` are dropped. The order is by name, or by ID without one. Compare the lowercase text with `StringComparer.InvariantCulture` in a stable sort, because the reference uses `localeCompare`. It is the one exception to ordinal comparison here.
- The known efforts are `max`, `xhigh`, `high`, `medium`, `low`, `minimal` and `none`. An effort is text and not an enum, because the reference also sends an effort that only the model's own list names. `none` isn't offered when reasoning is mandatory.
- Structured output needs both `response_format` and `structured_outputs` among the supported parameters. Tools and `tool_choice` are assumed to work on an unknown model, and on one that lists no parameters. An unknown model gets the reference's baseline profile.
- The preferred reply size is the model's `max_completion_tokens`, or 8192 without one.
- Nitro appends `:nitro` to the model ID and sends no `provider`. If the ID is empty or already has a `:`, keep the ID and sort by throughput.

The reference holds rejected parameters in module variables. Here `ModelCapabilities` is an object that the client owns, so tests and hosts don't share it.

#### Checks for Models and Request Choices

Port the tests of `mapOpenRouterModelRow`, `buildOpenRouterModelList`, `openRouterModelCapabilities`, `openRouterBatchModelId`, `openRouterProviderRouting`, `ordersRequestProfile`, and the two `src/shared` files. Several of these files use plain functions and not `test(...)`, so read the whole file. Leave out cases about stored seat records, labels on screen and environment variables.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ModelCalls"
```

**Done when** these pass, and the decisions log names any other reference case you left out and why.

### Phase 4: The OpenRouter Client

**Outcome:** `OpenRouterClient`, the only type the AI commander will need.

#### Client Types

```csharp
public sealed record ChatRequest
{
    public required ImmutableArray<JsonObject> Messages { get; init; }
    public required string Label { get; init; }
    public JsonArray? Tools { get; init; }
    public ToolChoice? ToolChoice { get; init; } // Auto, None or Required, in its own file.
    public JsonObject? ResponseFormat { get; init; } // The whole response_format value.
    public IModelCallObserver? Observer { get; init; }
}

public sealed class OpenRouterClient : IDisposable
{
    public OpenRouterClient(Uri? baseAddress = null, ModelCallTimings? timings = null, TimeProvider? time = null);
    public Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken);
    public Task<ModelListResult> ListModelsAsync(ApiKey key, CancellationToken cancellationToken);
    public void ForgetLimits(ApiKey key);
}
```

- `JsonObject` can be changed, so the caller must not touch a request until its call ends. `SendAsync` clones the messages, tools and response format before its first `await`, so that the request isn't read later. A `JsonNode` can also have only one parent.
- `ChatResult` holds a `ChatCompletion` or an error text, never both. `ModelListResult` is built the same way. Both describe HTTP failures and never throw for them. Cancellation throws.
- The default base address is `https://openrouter.ai/api/v1/`. Chat goes to `chat/completions` and the list to `models`.
- The client holds one `KeyLimits` for each `ApiKey` in a `ConcurrentDictionary`, and one `ModelCapabilities`. `ListModelsAsync` fills the capabilities.
- While a key is out of credits, `SendAsync` returns the credits error without a request.
- `ListModelsAsync` uses the same time limits as a chat attempt and doesn't retry. Its errors are `Invalid API key` for 401, `API error: {status}` for another status, and a short text of its own for a timeout, a network error or a body that isn't JSON. A body without a `data` array is an empty list, as in the reference. A failed call leaves the remembered models as they were.

#### Request Body

`ChatRequestBody.cs` ports `ordersChatRequestHelpers.ts`:

| Field | When it is sent |
|---|---|
| `model`, `messages`, `max_tokens` | Always. `max_tokens` is the profile's preferred size through `KeyLimits.EffectiveMaxTokens` |
| `reasoning: {"effort": ...}` | When the seat chose an effort that the model offers |
| `provider: {"sort": ...}` | Except with the nitro suffix |
| `tools` | When the request has tools and the model takes them |
| `tool_choice` | When the request sets `ToolChoice`, and the model takes both tools and `tool_choice`. It doesn't need `tools`, because the reference's repair call sends `none` without them. `required` becomes `auto` when the model rejected it earlier |
| `response_format` and `plugins: [{"id": "response-healing"}]` | When the request has a format, the model supports it, and the model didn't reject it earlier |
| `cache_control: {"type": "ephemeral"}` | On the system message, rewritten as one text block, for model IDs that start with `anthropic/` or `google/`, unless the model rejected it earlier |

Tools and a response format may be sent together. When the model rejected two user messages in a row earlier, join them before the first send.

#### One-Time Resends

`RequestFallbacks.cs` decides, and the client sends. Each resend writes the reference's line to the observer and reports its `ModelCallFallback`. All checks read the status and the error text of `ChatReply`.

| Rejection | Resend | When the model is marked |
|---|---|---|
| 400, 404 or 422, the error names `tool_choice` (ignoring case), and the body sent `required` | With `auto` | When the resend succeeds |
| The error names `cache_control`, with any status | Without the cache mark | Before the resend |
| The error is about roles or two user messages in a row (`roles must alternate`, `consecutive user`, `two user messages`, `user messages in a row`, ignoring case) | With the messages at indexes 1 and 2 joined by `\n`, when both are user messages with text | Before the resend |
| 400, 404 or 422 on a request with a response format, unless it is one of the two above | Without the format and the plugin | When the resend succeeds |

The order is that of `postOrdersChatRequest`. Write it in the remarks of `RequestFallbacks`:

1. **Innermost, around every send:** the `tool_choice` rule. It may apply again after a later rule sends a new body.
2. **Around that:** the cache rule, the joined messages rule, and the cache rule once more. Each is skipped when the model already has its mark. Each builds the body again from the request without the cache mark.
3. **Outermost:** the response format rule, which runs steps 1 and 2 again without the format.

#### Reply

`ChatCompletion.cs` ports `ordersChatCompletion.ts`: content, tool calls (`Id`, `Name`, `ArgumentsJson`), finish reason, native finish reason, provider, and usage (cost, prompt tokens, completion tokens, cached tokens, cache write tokens). Every field may be missing or have the wrong type, and parsing never throws. A 2xx reply that isn't JSON is the error `AI response was not valid JSON. Please try again.` A JSON reply without a message is still a `ChatCompletion`, with `HasMessage` false, because the reference counts its cost before it gives up. Retry neither.

#### Checks for the Client

- Port `ordersChatRequestHelpers.test.ts` and `promptCacheBreakpoint.test.ts`.
- With `ScriptedModelServer`: one full call with tools and usage, each row of the resend table, a cache rejection that follows a joined resend, the marked model on the next call, the out-of-credits shortcut for one key while another key still sends, a seat with its own key sending that key, and the model list with a 200 and a 401.
- The key stays hidden through the client: repeat the key test of phase 2 for `SendAsync` and `ListModelsAsync`.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ModelCalls"
dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Naming"
```

**Done when** these pass and no file of the folder is over 600 lines.

---

## Part 2: Storage

### Storage Design

Code goes in `AgentWars.Core/Storage/` and `AgentWars.Core/Storage/Tables/`, with tests in `AgentWars.Core.Tests/Storage/`.

- **Whole state, one transaction.** After each turn the writer replaces the rows of every table with the new state. A failed write rolls back, so the file always holds one complete turn.
- **One file for each table.** A table class holds its SQL, its write and its read, and is registered by one line in `MatchTables.All`. Later work adds a file and a line, so two branches rarely edit the same text.
- **`game_config` is split the same way.** Each group of keys is one class, registered by one line in `ConfigGroups.All`.
- **SQLite types stay internal.** Only `IMatchStore`, `MatchDatabase`, `MatchStateReader` and `MatchStorageException` are public.

```csharp
internal interface IMatchTable
{
    string Name { get; }
    string CreateSql { get; }
    void Write(RowWriter writer, GameMap map, MatchState state);
    MatchState Read(RowReader reader, GameMap map, MatchState state);
}

internal interface IConfigGroup
{
    IEnumerable<KeyValuePair<string, string>> Write(GameMap map, MatchState state);
    MatchState Read(IReadOnlyDictionary<string, string> values, GameMap map, MatchState state);
}
```

`Read` takes the state built so far and returns it with this table's part added. A part that belongs to a seat needs the seats first, so the list order is the read order: `seats`, then `game_config`, `units` and the rest. Writing deletes rows in reverse list order and inserts in list order.

### Phase 5: The Package and the Match File

**Outcome:** A uniquely named, locked SQLite file with the right settings and no tables for state yet.

#### Package and Notices

- Add `<PackageReference Include="Microsoft.Data.Sqlite" Version="10.0.16" />` to `AgentWars.Core.csproj`. A trial showed it builds without warnings and runs inside Godot 4.7.2 with SQLite 3.54.0.
- Add a section to `THIRD-PARTY-NOTICES.md` for each package in `project.assets.json`, with the package name as the heading, the version and the copyright line: `Microsoft.Data.Sqlite` and `Microsoft.Data.Sqlite.Core` 10.0.16 (MIT), and `SQLitePCLRaw.bundle_e_sqlite3`, `SQLitePCLRaw.core`, `SQLitePCLRaw.lib.e_sqlite3` and `SQLitePCLRaw.provider.e_sqlite3` 2.1.14 (Apache-2.0). Copy license texts and copyright lines from the packages in the NuGet cache, and not from memory. If the Apache text is already in the file, point to it. Credit SQLite, which is in the public domain.
- Read `doc/licensing-and-data-v1.md`. It already names the package, so change it only where it is wrong.

#### Files for the Match File

| File | Content |
|---|---|
| `MatchFile.cs` | Creates and opens the file, and runs a transaction. Its creation takes the `TimeProvider`, and `MatchDatabase` passes the system's |
| `MatchFileSettings.cs` | The constants: application ID, format version, file name pattern |
| `MatchStorageException.cs` | `sealed`, with a message for the player that names the file or folder, and the cause inside |
| `RowWriter.cs`, `RowReader.cs` | Small wrappers over a connection and transaction. `RowWriter` prepares one insert for each table and reuses its parameters. A null becomes `DBNull` |
| `StoredText.cs` | The database text of each enum and ID, and its parse |

#### File Rules

- The name is `match-{yyyyMMdd'T'HHmmss'Z'}-{match ID, 32 hex digits}.sqlite`, in UTC from a `TimeProvider`. The match ID is a new GUID.
- Create the folder if it is missing. Create the file with `FileMode.CreateNew`, so an existing file is never opened or replaced, and close that handle before SQLite opens the file. Then open it with `Mode=ReadWrite` and `Pooling=False`. With pooling, the file would stay locked after the connection closes.
- Set, in this order: `locking_mode=EXCLUSIVE`, `journal_mode=DELETE`, `synchronous=NORMAL`, `foreign_keys=ON`, then `application_id` and `user_version`. The lock starts with that first write. A journal file stays beside the database while it is open and goes away on close.
- The reference uses `journal_mode=MEMORY` and `synchronous=OFF`, which can damage the file in a crash. The writer here is in the background, so it can afford the safer values. Keep that reason in a comment.
- `application_id` is `0x41574744` (`AWGD`). It differs from the reference's `0x41575356`, because neither program can read the other's file. `user_version` starts at 1, and any later change to a table or a stored value raises it by one. Nothing loads old files yet, so there is no migration.
- If creation fails after the file exists, close it and delete that file only.
- Every failure becomes a `MatchStorageException`.

#### Stored Text

Use the reference's values, and never `enum.ToString()`:

| Type | Values |
|---|---|
| Owner, seat | `seat1` to `seat6`, `neutral` |
| Unit type and queue item | `infantry`, `armor`, `naval`, `air`, `missile`, `fortification`, `credits` |
| Standing order type | `defend`, `march`, `pursue`, `patrol`, `hold_fire` |
| Seat out reason | `home_control`, `no_city_hexes`, `home_cities_destroyed` |
| Game end reason | `last_side_standing`, `turn_limit`, `mutual_elimination`, `ended_by_human` |
| Win rule | `last_side_standing`, `most_city_hexes_at_turn_limit` |
| Game size | `small`, `medium`, `large` |
| Standing order status | `en_route`, `holding`, `patrolling`, `closing`, `blocked`, `contact`, `target_out_of_range` |
| Seat kind | `human`, `ai` |
| Doctrine choice and doctrine | `aggressive`, `balanced`, `cautious`, and `random` for the choice only |
| Hire kind | `raise`, `rehire` |
| Queue pause reason | `occupation`, `allCellsFortified`, `unitCap` |
| Map role | `member_land`, `sea`, `neutral_border`, and null for `None` |

Reuse `TerrainKindNames`, `BuildRules.ItemName` and `StandingOrderMessages.Name` where they fit. An unknown text throws `MatchStorageException` with the value.

#### Checks for the Match File

- Creating makes a file with the right application ID, version and name. Two creations in the same second make two files.
- A second connection to an open match file fails as locked, and works after the first is closed. Give it `Default Timeout=1`, because SQLite otherwise retries for 30 seconds. `MatchStateReader` uses the same setting. Closing leaves no journal file.
- A folder path that is a file gives a `MatchStorageException` that names it.
- Every enum value round-trips through `StoredText`. Loop over `Enum.GetValues`, so a new value without text fails the test.

Add a `TemporaryFolder` helper in `AgentWars.Core.Tests/Support/` that deletes its own folder on disposal.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Storage"
dotnet test AgentWars.Guardrails.Tests
```

**Done when** these pass, the notices check included.

### Phase 6: Tables for the Map, Seats, Units and Economy

**Outcome:** These parts of `MatchState` can be written and read back. Orders, fog, hires and the turn report follow in phase 7.

#### Tables

Copy the SQL of each table from `src/main/gameDb/schema.ts` in the reference, with the same names, columns, defaults and checks. The one change is `seat_order BETWEEN 1 AND 6`, because the port has up to six seats.

| Class | Table | Notes |
|---|---|---|
| `HexesTable` | `hexes` | A static class, not an `IMatchTable`. It is written once, when the file is created, from `GameMap.Hexes`. Take the `terrain` and `map_role` values from `src/main/gameDb/seeding/infrastructureSeeding.ts` |
| `SeatsTable` | `seats` | `home_region` is `HomeRegion.Id`, looked up in `GameMap.Homes` on read. `Code` comes from `SideCode.ForSeats`. `out_by` is null when nobody is credited. The model columns, counts and cost keep their defaults |
| `GameConfigTable` | `game_config` | Writes every group. Its delete spares the fixed keys `match_id`, `scenario_id` (`region_vs_region`) and `save_app_version` (the version of the `AgentWars.Core` assembly), which are written once at creation |
| `TurnStateTable` | `turn_state` | The phases are `planning` and `resolution`. An ended match is stored as `planning` with `game_over` in `game_config`, and read as `Ended` |
| `UnitsTable` | `units` | Insert in the order of `MatchState.Units` and read with `ORDER BY rowid`, because that order matters |
| `TreasuryTable` | `res_s_treasury` | One row for each seat |
| `ControlTable` | `res_s_control` | A hex that isn't in `Control` has no row. `Owner.Neutral` is a row with `neutral`. Keep the two apart |
| `BuildQueueTable` | `res_s_build_queue` | Queue order by `queue_index` |
| `BuildProgressTable` | `res_s_build_progress` | Written when there are stored points or a kept item. `HexProduction` is rebuilt from both tables, and either may lack a row |

#### Configuration Groups

| Config group | Keys |
|---|---|
| `MatchSettingsConfig` | `game_map_id`, `game_seed` (the full `uint`), `game_size`, `fog_of_war_enabled` (`1` or `0`), `victory_rule`, `turn_limit` (only when there is one) |
| `ResultConfig` | `game_over` (`1`), `winner` (empty for none) and `game_end_reason`, only for an ended match |
| `UnitSequenceConfig` | `unit_id_sequence_{seat}_{unit type}` and `unit_display_sequence_{seat}_{unit type}` |
| `QueuePauseConfig` | `queue_paused_hexes`: JSON of seat to sorted hexes |
| `OriginDetailConfig` | `unit_origin_details`, new: JSON of unit ID to its `BirthCountry` and `OriginArea`, for units that have either. The `birth_*` columns merge the two and have no subdivision, so they can't be undone. `UnitsTable` must run before this one reads, so let `UnitsTable` read this key itself, and let the group only write it |

For JSON, make one `JsonSerializerOptions` in `StoredJson.cs` with `ViewJson.AddTextConverters`, and a converter that writes each stored enum with its `StoredText`. Without it, enums are written as numbers, and their order in the code would become part of the file. The ID converters handle values and not dictionary keys, so write dictionaries with text keys, in sorted order. `ProductionReport.Built` has enum keys, so the enum converter must also write and read property names.

`MatchTables` has `All`, `CreateAll`, `WriteAll` and `ReadAll`. `MatchStateReader.Read(string path, GameMap map)` is public. It opens the file read-only, checks the application ID, the version and that `game_map_id` is the given map, and returns the state. Make these checks before any table is read. A file without the opening state is also a `MatchStorageException`. A mismatch is a `MatchStorageException`.

#### Checks for the First Tables

`StoredStates.cs` in the tests' `Support` folder builds states. This phase uses the opening state of a six-seat match from `MatchSetup.Create` on a small real map (see `MercenaryFixture.StartOn`), and one with a knocked-out seat, an ended match, paused queues and a kept item.

`StateWalker.cs` in the same folder turns a state into a list of `path = value` lines by reflection, because `ImmutableArray` members make record equality useless here. It walks public properties that have a setter or are constructor parameters, goes into records and collections, and writes a leaf for primitives, enums, text and the ID types. A collection also writes its count. Null writes `null`. Its comparison returns the first path that differs. Phase 7 uses it again.

- Write and read each sample, and compare the parts this phase stores.
- Writing a second, smaller state leaves no rows of the first.
- Opening a file with another application ID or version fails clearly.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Storage"
```

**Done when** these pass.

### Phase 7: Remaining Tables and the Missing-State Test

**Outcome:** A state read from a file equals the one written, and a test names any member that isn't stored.

#### Remaining Tables

| Class | Table or keys | Notes |
|---|---|---|
| `StandingOrdersTable` | `standing_orders` | `player_id` is the owner. `params` is JSON with the reference's keys where the meaning matches: `defendHex` for the `Target` of a defend order and `destination` for that of any other type, `targetUnitId`, `maxDistance`, `avoidEnemies`, `waypoints`, and new `waypointIndex`. `computed_route` has `turnsRemaining`, `nextMoveHex`, and new `turnEnds`. Hexes are H3 text here, and not the reference's number pairs |
| `HexIntelTable` | `player_hex_intel` | `visible` or `stale`. A hex without an entry has no row |
| `UnitIntelTable` | `player_unit_intel` | `current` or `stale` |
| `HireOrdersTable` | `res_s_hire_orders` | Inserted by seat, then in list order. `created_turn` is the state's turn |
| `HireNumberConfig` | `hire_next_numbers`, `hire_order_numbers`, new | JSON by seat. The table's own ID isn't the seat's number. `HireOrdersTable` reads the second key, as `UnitsTable` does with its details |
| `InfrastructureTable` | `res_s_infrastructure` | City, airport and seaport counts come from `MatchState.Infrastructure`. `fortified_count` comes from `FortifiedCells`, and `fortifiable_count` from `Fortifications.FortifiableCells` with no rubble, because nothing can be destroyed yet. Those two are never read back |
| `FeatureOverridesTable` | `res_t_feature_overrides` | One row for each tactical cell with a city, airport or seaport, as the reference seeds it, with `is_fortified` from the state. A map has up to about 8,000 such cells, and finding them takes a few milliseconds. Cells are read back only for `FortifiedCells` |
| `TurnReportConfig` | `last_turn_reports`, new | JSON of seat to `TurnReport` |

Before writing `FeatureOverridesTable`, check that the rows satisfy its check: a fortified cell must be urban. If a real state breaks it, stop and report.

#### The Missing-State Test

`StoredStateCoverageTests` has two tests that work together:

1. **Every member varies.** Group the walker's leaves from all sample states by declaring type and member, such as `MatchUnit.IsMercenary`. Each must have at least two different values. A member that doesn't vary fails with its name and this advice: "Give it a value in StoredStates, and store it in a table or a config group."
2. **Every sample survives.** Write and read each sample, and compare all leaves. A member that isn't stored fails with its path.

A new member of `MatchState`, or of any type it holds, fails the first test until a sample sets it, and then fails the second until it is stored. Both tests run over every member, so neither needs a list that someone could forget to update.

Fill the samples with hand-made values through `with` where a played match doesn't reach them: each order type and status, a stale unit, a hire of each kind, a report with every list filled, neutral and absent control, and two maps and seeds. The hand-made values must satisfy the table checks. If a member truly can't vary, add it to a short exception list with a reason. Aim for an empty list.

Also round-trip one state from a match that plays several turns with `StrategicTurn.Resolve`, and check that resolving the next turn gives the same state from the original and from the copy.

#### Checks for the Remaining Tables

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Storage"
```

To see the first test work, add a temporary member to `MatchUnit`, run it, read the failure, and remove the member. Report what it said.

**Done when** these pass and the temporary member is gone.

### Phase 8: The Background Writer

**Outcome:** `MatchDatabase`, which the host uses without ever waiting for the disk during play. `IMatchStore` is the one method that a session needs, in its own public file.

```csharp
public interface IMatchStore
{
    void Store(MatchState state);
}

public sealed class MatchDatabase : IMatchStore, IAsyncDisposable
{
    public static Task<MatchDatabase> CreateAsync(string folder, GameMap map, CancellationToken cancellationToken);
    public string FilePath { get; }
    public void Store(MatchState state);
    public Task FlushAsync(CancellationToken cancellationToken);
    public Task SaveCopyAsync(string targetPath, CancellationToken cancellationToken);
    public ValueTask DisposeAsync();
}
```

#### Writer Rules

- One unbounded `Channel` with a single reader holds the requests. One loop, started with `Task.Run`, owns the connection, and no other code touches it. `CreateAsync` does its work on the thread pool too.
- `CreateAsync` makes the file, every table, the `hexes` rows and the fixed keys. It throws `MatchStorageException`.
- `Store` puts the state in one waiting slot, wakes the loop and returns at once. The state is immutable, so it needs no copy. It never throws for a storage problem.
- Only the newest state waits. A state that is still waiting when a newer one arrives is skipped, because the file holds only the last turn anyway. This limits the memory and the work left at the end when turns are faster than writes.
- A failed store rolls back, logs an error with the file's path and the turn, and puts the state back in the slot unless a newer one is there. It isn't tried again by itself. The next `Store`, flush or copy writes whatever the slot holds, which repairs the file.
- `FlushAsync` finishes when all earlier requests have run. It writes the waiting state if there is one, and throws `MatchStorageException` if that fails.
- `SaveCopyAsync` flushes in the same way, then, on the writer loop, copies from the writer's own connection with `SqliteConnection.BackupDatabase` (a second connection to the locked file could not read it) into a new destination connection, at `{target}.{new GUID}.partial` (the destination has no pooling), closes it, and moves it over the target with `File.Move(..., overwrite: true)`. A failed copy deletes only its own partial file and leaves an older target as it was. Refuse the match's own path.
- Cancelling `FlushAsync` or `SaveCopyAsync` stops the wait, and a running write is completed. Complete waiting callers through a `TaskCompletionSource` with `RunContinuationsAsynchronously`.
- `DisposeAsync` closes the queue, runs what is left, writes the waiting state if there is one, and closes the file. It doesn't throw for a failed write, because the error is logged. A second call does nothing. `Store` after disposal logs and drops.
- If the loop itself fails, every waiting caller gets the error, and later callers too. Nobody may wait forever.

#### Checks for the Background Writer

- Store three turns without waiting, dispose, read: the last turn is there.
- Make a write fail with a state that breaks a table check, such as negative credits. `FlushAsync` throws, and a good state stored next is read back.
- A copy made while the file is open and locked can be read, and equals the state. Saving twice replaces the target. A copy to a missing folder fails and leaves no partial file.
- Two databases in the same folder work side by side.

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Storage"
```

**Done when** these pass three times in a row.

---

## Part 3: Use and Proof

### Phase 9: The Host Writes Every Match

**Outcome:** Each match that `local` or `host` plays has its file.

#### Host Changes

| File | Change |
|---|---|
| `AgentWars.Host/Runner/MatchesFolder.cs`, new | `Default()`: `AgentWars/matches` under `Environment.SpecialFolder.LocalApplicationData`. Use `SpecialFolderOption.DoNotVerify`, because on Linux the plain call returns an empty text when the folder doesn't exist. An empty result throws `MatchStorageException` with the advice to use `--matches` |
| `AgentWars.Host/Runner/RunnerOptions.cs` | `--matches <folder>` for `local` and `host`, not `join`. Property `MatchesFolder` (`string?`), and the usage text |
| `AgentWars.Host/Runner/MatchRunner.cs`, `HostMatch.cs` | Create the database with `await using`, log `Match database: {path}` at info, and give it to the session as its `IMatchStore`. The runner owns it and closes it after `PlayAsync` returns or throws |
| `AgentWars.Host/Sessions/HostSession.cs` | Store the opening state before the first consultation, and the state after each resolved turn, which includes the last one |

- `HostSession.cs` is 574 lines here and 580 on the combat branch, and the limit is 600. Add only the field, the `IMatchStore` constructor parameter, two `Store` calls and their comments. The parameter is required, so no match can be played without a store. Put the parameter on the internal constructor, which then has five. Remove the public constructor, which would have seven, and let `MatchRunner.CreateSession` make the `HostedMatch`.
- Store after `EndByHost` and before the early return for an ended match, so the end is in the file.
- Player edits during a turn are stored with the next resolved turn. A crash loses at most the current turn.
- In `HostMatch`, open the listener before you create the database and the session, so a busy port leaves no empty file.
- A `MatchStorageException` at the start ends the program with exit code 1 and its message. Check that `Program.cs` already does this.
- Closing must also work after Ctrl+C and after a failed session.

#### Host Tests

`SessionTestHarness` gives its session a `RecordingMatchStore`, a small `IMatchStore` in `Support/` that keeps the stored states in a list. The session tests then need no files, and the harness keeps its constructor, which the combat branch also edits.

Every test that plays through the runner writes a real file, and must use a temporary folder: `Runner/MatchRunnerTests.cs`, `Transports/ExitCodeTests.cs` and `Transports/TwoProcessMatchTests.cs`. Search for `MatchRunner.RunAsync`, `CreateSession` and `ChildProcess.Start` for others. Helper processes that run `local` or `host` need `--matches`. Copy the small `TemporaryFolder` helper to this test project, because test projects don't reference each other.

- A session stores the opening state first, then one state for each resolved turn, and the last one has the phase `Ended`.

- A finished local match leaves one file, and reading it gives a state with the phase `Ended` and the right turn.
- A folder that can't be made ends `local` with exit code 1, and no turn is played.
- `--matches` is read for `local` and `host`, and refused for `join`.
- `Default()` ends with `AgentWars` and `matches`. Don't create it in the test.

#### Documents for the Host Change

Keep these short, because the combat branch edits the same files:

- `AGENTS.md`: `--matches` and the default folder in **Playing a Stub Match**.
- `doc/architecture-v1.md`: short additions on the model calls and the storage in the as-built sections, and the rule that a new piece of state needs a table or a config group. Correct any statement that the code makes wrong.

#### Checks for the Host

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Runner|FullyQualifiedName~Sessions"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~ExitCodeTests|FullyQualifiedName~TwoProcessMatchTests"
```

**Done when** these pass, and the default folder has no new file after the tests. List the folder before and after if it exists, and delete nothing in it.

### Phase 10: The Map Under Load

**Outcome:** Numbers that show whether a model call and a full save slow a frame, and the closing document changes.

#### How It Works

`tools/measure_busy_map.py` starts a small model server from the Python standard library on a free loopback port, and runs the client with `measure=<file> busy=<server address>`. The client runs the load while `MapMeasurement` moves the camera. The script then reads the JSON and passes or fails. The server is outside the client's process, so its own work can't pause the client, and no server ships with the game.

| File | Change |
|---|---|
| `AgentWars.Presentation/Map/MapLaunchOptions.cs` | `busy=<address>`. It needs `measure`, and is a problem without it. Accept only an absolute `http` address whose host is a loopback address, so this option can never send anything to another machine. Anything else is a problem, as for other bad options |
| `AgentWars.Godot/MapBusyLoad.cs`, new | A plain class, `IAsyncDisposable`, that runs the load on the thread pool and counts its work |
| `AgentWars.Godot/MapMeasurement.cs` | Waits until the load is ready, and writes its counts |
| `AgentWars.Godot/MapLaunchActions.cs` | Connects the two |
| `tools/measure_busy_map.py`, `tools/tests/test_measure_busy_map.py`, new | The server, the run and the verdict |

#### The Load

1. Get ready before the first view is measured: load a second `GameMap` with `PackFolderLocator.Find` and `GameMapLoader.Load`, as `MapView.StartLoad` does (`MapView.cs` is at 600 lines, so don't add to it), make a match of six AI seats with `MatchSetup.Create`, and create a `MatchDatabase` in a new temporary folder.
2. Loop A: `OpenRouterClient.SendAsync` with the fake key and a request of realistic size (about 60 KB of text), again and again. The server sends a reply of about 64 KB in pieces, one every 50 ms, over about 2 seconds, so calls finish within each 5-second view. The client parses the reply.
3. Loop B: `Store` the state with the next turn number, then `SaveCopyAsync`, then a pause of 500 ms.
4. Count finished calls, finished saves and failures for each measured view. Check after each `SendAsync` that the result isn't an error, because it doesn't throw for one.

Start both loops with `Task.Run`, so nothing continues on Godot's main thread. `_Process` reads only counters and whether a task is done, and never waits. At the end and after a refusal, cancel the load, let `_Process` see it finish (5 seconds at most), and then quit. `_ExitTree` cancels it too. The load deletes its own temporary folder.

#### The Verdict

The script fails in any of these cases:

- A view's `worst_ms` is over 100.
- The JSON has a `refusal`.
- A view had no finished call or no finished save, or any call or save failed.
- The client doesn't end within 5 minutes for a map.
- The output has an error line, or no JSON was written. Reuse `find_problems` of `tools/check_scene.py`, because Godot exits with 0 after errors.

It prints one line for each view. Test the verdict function with small hand-made JSON objects. `--program <path>` runs an exported client, and `--maps` chooses the maps, with `global,western_europe` as the default. The script stops only the processes it started.

#### If a Frame Is Too Slow

1. Run the plain `measure=` on the same map. If it is also too slow, the load isn't the cause.
2. Remove one loop at a time to find which one matters.
3. Look for work on the main thread first, then for garbage collection pauses. `GC.GetTotalPauseDuration()` before and after a view shows the second.
4. Move or reduce the work in the client or the writer. Never raise the limit, shorten the load or drop the view.
5. If it still fails, record the numbers and report the check as failed. Don't mark it as passed.

#### Checks for the Map Under Load

These are this phase's targeted checks. The measuring lines need a window and Godot. If they can't run, report that and leave the check open in the documents.

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapLaunchOptionsTests"
python -m unittest tools.tests.test_measure_busy_map
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python -m tools.measure_busy_map
python -m tools.export_client --clean
python -m tools.measure_busy_map --program dist/windows/AgentWars.console.exe
```

The last two lines prove that SQLite's native library is in the exported client. No one has tried that yet. If it is missing, the load fails in the exported program, and the fix belongs in the export settings.

Godot writes a `.uid` file for a new script. Keep it with the script, as the others are.

#### Closing Documents

- `doc/devleopment-plan-godot-v2.md`: a short outcome of the model calls and storage work, and the result of **Check Before Step 3** with the graphics card, maps and worst frames. Correct the line that says the check stays open.
- `doc/devleopment-plan-godot-v2.md`: the G2.3 row also says "streaming" and must say that the body is read in pieces and `stream: true` is never sent.
- `AGENTS.md`: the `busy` option, the new commands, and the project status sentence.
- `doc/README.md` and `README.md`: only the status sentences that are now wrong.

**Done when** every view is at or under 100 ms with at least one finished call and one finished save, or the failure is reported with its numbers.

---

## Tables That Wait

Each of these arrives with the rules that fill it, as one new file and one line:

- Pending moves, ranged, air, missile, ferry and air drop orders, and `unit_transport_assignments`.
- `ai_memory`, `ai_callback_subscriptions`, `ai_pending_orders`, `ai_combat_since_consultation`, `ai_loss_events_since_consultation` and `turn_notes_history`.
- `match_records`, the side message, stance and agreement tables, and `commander_propaganda`.

## When the Combat Branch Lands

The branch `feature/vG3.3-combat-and-air` adds state that this work doesn't know. Whichever branch merges second does this. Read the other branch with `git show feature/vG3.3-combat-and-air:<path>`, and never through its folder.

1. Merge, and solve conflicts. Expect small ones in `HostSession.cs` (the constructors and `ResolveTurn`), one line of `SessionTestHarness.cs`, and the status text of `README.md`, `AGENTS.md` and `doc/`. Keep both changes.
2. Run the storage tests. The missing-state test names each new member.
3. Store each one, as the table below says.
4. Raise `user_version` by one.

| New state | Where it goes |
|---|---|
| `MatchState.Rubble` | `is_rubble`, `is_urban`, `is_airport` and `is_seaport` in `res_t_feature_overrides`, and the rubble cells in `fortifiable_count`. Read the branch's `CellFeatures` first, and check in the reference what a destroyed cell keeps in its other columns |
| `MatchUnit.Carrier` | A new `UnitTransportTable` for `unit_transport_assignments` |
| `MatchSettings.Bonuses` | A new `BonusConfig` group with the reference's keys in `src/main/gameDb/originBonusConfig.ts`: `origin_bonus_enabled`, `origin_bonus_level`, the same pairs for `terrain`, `weather` and `tech`, and `start_month` |
| New members of `TurnReport` | Already stored by the JSON of `last_turn_reports`. Add sample values, and converters for new ID types |
| A new enum value | `StoredText`, whose test names it |

## Risks

| Risk | What the plan does |
|---|---|
| A key leaks through a log, an error or the database | `ApiKey` hides its text, error texts are redacted, no storage code receives a key, and tests look for the key |
| Timing tests fail on slow machines | Wide margins between limits, waits on events, and three runs in a row |
| A state member is added and forgotten | The two tests of phase 7 |
| A large map makes a slow write | The writer is in the background. A trial wrote 100,000 rows in about 1.2 seconds, and the largest state has about 15,000 rows today. Phase 10 measures the effect |
| Turns finish faster than they are written, as with scripted players | Only the newest state waits, so nothing piles up |
| The combat branch conflicts with this one | New folders, one file for each table, and few lines in shared files |
