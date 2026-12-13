# Decisions: Milestone G2.3 in doc/devleopment-plan-godot-v2.md

| Stage | Source | Decision | Reason |
|-------|--------|----------|--------|
| Write the plan | User | Model requests stay the same as the reference's, without token streaming: the reply body is read as it arrives, with the same time limits, stall detection and immediate cancel. | User choice |
| Write the plan | User | The database ports the reference's tables and column names instead of storing each turn's state as one JSON document. | User choice |
| Write the plan | User | The host always writes a database for every match, while loading, rejoining and the save screens stay in later work. | User choice |
| Write the plan | User | This work includes the check that no frame takes more than 100 ms while the map pans during a model call and a full save, with a local scripted server standing in for the model. | User choice |
| Write the plan | User | No real model calls are made, and tests use a fake key and a local scripted server. | User choice |
| Write the plan | User | API keys stay in memory and are never written to disk, a log, an error message, the database or a save. | User choice |
| Write the plan | User | No AI player is built yet, and prompts, tools and the AI commander wait for later work. | User choice |
| Write the plan | User | Limits learned from an API key, such as being out of credits and the affordable reply size, are remembered for that key and not for the whole program. | User choice |
| Write the plan | User | The database package is Microsoft.Data.Sqlite in its 10.0 version line, with its notices added. | User choice |
| Write the plan | User | The branch starts from the main branch and does not merge the combat branch, and the plan says how to keep the storage code working when that branch lands. | User choice |
| Write the plan | User | No match database is deleted automatically, the host logs each file's path, and cleanup is decided when loading saved matches is built. | User choice |
| Write the plan | User | Match databases go in the per-user local data folder by default, `%LOCALAPPDATA%\AgentWars\matches` on Windows and `~/.local/share/AgentWars/matches` on Linux, and a `--matches <folder>` option on the console host overrides it. | User choice |
| Write the plan | User | Only the reference tables that hold state the port already has are created now, and the others arrive with the rules that fill them. | User choice |
| Write the plan | User | State that the reference has no column for is stored in its `game_config` table. | User choice |
| Write the plan | User | A match whose database cannot be created does not start and says why, and after a later failed write the host logs an error, plays on and stores the whole state again on the next turn. | User choice |
| Write the plan | User | Each match gets its own uniquely named database file, which stays locked while the match is played. | User choice |
| Write the plan | User | Tests write match databases only to temporary folders. | User choice |
| Write the plan | User | A test fails and names the field when someone adds match state without storing it. | User choice |
| Write the plan | Agent (opus) | Retries of malformed replies, the summary of calls for each consultation and the reference's hang simulation are left to the AI commander work. | They belong to the reference's tool loop or its manual testing, and nothing here would call them. |
| Write the plan | Agent (opus) | A cancelled model call throws `OperationCanceledException` instead of returning the reference's `Cancelled` text, while HTTP and network failures are returned. | This is the .NET convention and matches how the commander pool already handles cancellation. |
| Write the plan | Agent (opus) | Parameters that a model has rejected are remembered in the client object and not in static state. | Tests and several hosts in one process must not affect each other. |
| Write the plan | Agent (opus) | The database package is pinned at 10.0.16. | It is the newest of the 10.0 line, and a trial built without warnings and ran inside Godot 4.7.2. |
| Write the plan | Agent (opus) | The database uses a journal on disk and normal synchronization instead of the reference's memory journal with synchronization off. | The reference's settings can damage the file in a crash, and the background writer can afford the safer ones. |
| Write the plan | Agent (opus) | The file has its own application ID and starts at format version 1 instead of using the reference's numbers. | The two programs cannot read each other's files. |
| Write the plan | Agent (opus) | The `seats` table allows seat orders 1 to 6 where the reference allows 1 to 4. | The port supports six seats. |
| Write the plan | Agent (opus) | Stored hexes in order details are H3 cell text and not the reference's number pairs. | The port identifies hexes by H3 cell everywhere. |
| Write the plan | Agent (opus) | Each table and each group of `game_config` keys is its own class, registered by one line in a list. | Later rules can then add state with few merge conflicts. |
| Write the plan | Agent (opus) | Every turn rewrites the whole state in one transaction, except for the map's hexes, which are written once. | It is simple, keeps the file at one complete turn, and lets the next write repair a failed one. |
| Write the plan | Agent (opus) | A reader that rebuilds the match state is built now, but the host does not use it. | Without it, no test can prove that the stored state is complete. |
| Write the plan | Agent (opus) | The program that starts a match creates and closes its database, and the session's public constructor is removed. | The session file is close to its size limit, and that constructor would exceed six parameters. |
| Write the plan | Agent (opus) | The server for the frame time check is a Python script, and the client's new option accepts only addresses on the same machine. | No test server ships with the game, its work cannot pause the client, and the option cannot send data elsewhere. |
| Write the plan | Agent (opus) | The frame time check also runs on an exported client. | The trial did not cover whether an export includes SQLite's native library. |
| Review the plan | Agent (opus) | One time limit of 180 seconds covers a whole attempt, body included, and missing it is a timeout, while the idle limit and the body's own total limit count as stalls. | The reference's abort timer works this way, and the plan had limited only the wait for headers. |
| Review the plan | Agent (opus) | The client decompresses reply bodies itself after the last piece instead of letting `HttpClient` do it, and treats a damaged one as a network error. | The idle limit must see the raw pieces as the reference does, and a trial showed that the built-in decompression throws an exception type that the plan did not catch. |
| Review the plan | Agent (opus) | The HTTP handler keeps no cookies. | The reference sends none, and a shared cookie could link requests made with different seats' keys. |
| Review the plan | Agent (opus) | A chat request names its tool choice (automatic, none or required) itself. | The reference sends automatic in tool rounds and none in its final and repair calls, so the model's profile cannot supply the value. |
| Review the plan | Agent (opus) | Reasoning efforts are text and not an enum. | The reference also sends an effort that only the model's own list names, and an enum would drop it. |
| Review the plan | Agent (opus) | A JSON reply without a message is returned as a completion that says so, and not as an error. | The reference counts the cost of such a reply, and an error result would lose it. |
| Review the plan | Agent (opus) | The model list request gets the same time limits as a chat attempt and is not retried. | The reference sets no limit of its own, and here the call could otherwise wait forever. |
| Review the plan | Agent (opus) | The reference's `AGENT_WARS_DISABLE_STRUCTURED_OUTPUTS` variable is not ported. | It is a manual testing switch like the two variables already left out, and the caller can leave out the response format. |
| Review the plan | Agent (opus) | Lines for the model call observer also say whether they report an error. | The reference passes this flag with every line, and the AI commander's log needs it. |
| Review the plan | Agent (opus) | A session receives a small store interface, the runner always gives it the real database, and session tests record the stored states in memory. | The session tests stay fast and free of files, can check exactly what is stored, and the shared test harness stays close to the combat branch's version. |
| Review the plan | Agent (opus) | Only the newest unwritten state waits for the background writer, and an older one still waiting is skipped. | The file holds only the last turn anyway, and scripted matches can finish turns faster than they are written. |
| Review the plan | Agent (opus) | No test checks that storing returns before a write finishes. | Such a test depends on disk speed, and the frame time check measures the effect that matters. |
| Review the plan | Agent (opus) | Enums inside stored JSON are written as their frozen names. | The default writes numbers, so reordering an enum would change the meaning of older files. |
| Review the plan | Agent (sonnet) | The save copy is made from the writer's own connection on the writer loop into a new destination connection. | A second connection cannot read a file the writer holds with an exclusive lock, so the plan's wording would have failed its own test. |
| Implement the plan | Agent (sonnet) | The body of a failed reply that the transport returns has the key redacted, as the error text does. | A server may repeat the key in its body, and the caller could otherwise log or show it. |
| Implement the plan | Agent (sonnet) | Model rejections are remembered through one `ModelQuirk` enum with `Mark` and `Has` on the capabilities object. | One pair of methods replaces five, and a new quirk is one enum value. |
| Implement the plan | Agent (sonnet) | The once-for-each-model notice that a model cannot call tools is ported with the capabilities. | The reference tests it, and the AI commander will need it. |
| Implement the plan | Agent (sonnet) | The reference cases for effort labels on screen, stored seat records and the structured outputs environment variable are not ported. | They belong to screens, to the seat roster and to a manual testing switch that is already out of scope. |
| Implement the plan | Agent (sonnet) | A price that arrives as a JSON number with an exponent is written in plain digits. | JavaScript writes such a number without an exponent, and the reference test expects that text. |
| Implement the plan | Agent (sonnet) | The model list call has its own short error texts for a timeout, a stall, an unreachable server and a body that is not JSON. | The plan asked for texts of its own and gave only the 401 and other status texts. |
| Implement the plan | Agent (sonnet) | The one-time resends are sent by an internal exchange class, and `RequestFallbacks` only decides. | It follows the plan's split and keeps the client file small. |
| Implement the plan | Agent (sonnet) | `ChatResult` also carries the HTTP status of a failed reply. | The AI commander will need the status to tell a credit failure from another failure. |
| Implement the plan | Agent (sonnet) | The client exposes `FindModel` so the caller can read a listed model without owning the capabilities. | The profile of a seat needs the model's reasoning and parameters. |
