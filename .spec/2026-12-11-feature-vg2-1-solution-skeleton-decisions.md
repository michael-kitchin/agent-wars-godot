# Decisions: Milestone G2.1

| Stage | Source | Decision | Reason |
|-------|--------|----------|--------|
| Write the plan | User | The work is Milestone G2.1 (the solution skeleton, seats and the host loop), not Milestone G1.1 as first typed. | The user confirmed the correction when the branch name and the milestone number disagreed. |
| Write the plan | User | Every port project targets `net10.0`, while HexToy stays on `net8.0`. | User choice |
| Write the plan | User | The host session, seat claims, protocol and both transports go in `AgentWars.Host`, as `doc/architecture-v1.md` says, and the milestone text is corrected to match. | User choice |
| Write the plan | User | All the planned projects are created now, with `AgentWars.Presentation` and `AgentWars.Godot` as minimal shells and a headless load check for the Godot one. | User choice |
| Write the plan | User | The stub host loop includes the default waiting rules (scripted AI stand-ins with deadlines and cancellation, Ready that can be taken back, and a dropped client's seat that goes vacant and can be reclaimed) and leaves out the turn timer, the pause-and-ask option and handing a seat to an AI. | User choice |
| Write the plan | User | The stub game has a few units per seat on a line of cells, one die roll each turn through the host's random number interface, and sight of enemies within one cell, and it ports no reference rules. | User choice |
| Write the plan | User | Seat IDs are neutral (`seat1` to `seat4`), and the same loop is tested with two, three and four seats by changing only the seat list. | User choice |
| Write the plan | User | `AgentWars.Host` is itself the console program, with local, host and join modes. | User choice |
| Write the plan | User | The socket transport sends one JSON message per line with a length limit, listens on this machine only and has no sign-in. | User choice |
| Write the plan | User | The test that starts two real processes is written with the socket work but runs only in the final review. | User choice |
| Write the plan | User | The port's one logger is created in `AgentWars.Core` and named in rule 2. | User choice |
| Write the plan | User | Strict analyzers and warnings as errors apply from the first project, while the naming check and the check that keeps Godot out of the core wait for the shared-slice milestone. | User choice |
| Write the plan | User | The work's counts go into `doc/agent-effectiveness.md`, with the hours left blank for the user. | User choice |
| Write the plan | Agent (opus) | The first turn waits until every human seat has been claimed once. | Vacant seats don't hold up a turn, so a match would otherwise run out its turns before anyone joined. |
| Write the plan | Agent (opus) | Orders a player committed before disconnecting still count for that turn. | The player had already marked Ready, and losing a connection is not taking it back. |
| Write the plan | Agent (opus) | Marking Ready sends the seat's orders in the same message, and there is no separate message for draft orders. | The host has no use for drafts until the turn timer exists. |
| Write the plan | Agent (opus) | A consultation that returns illegal orders counts as no orders, like one that times out or fails. | A faulty commander must not stop the match. |
| Write the plan | Agent (opus) | The seeded random source uses the reference's mulberry32 algorithm, checked against values computed in Node. | The real engine needs the same generator for parity, and it is not a game rule. |
| Write the plan | Agent (opus) | Seats carry an ID, a kind and a nickname, and the map side and commander settings are left out for now. | Nothing in the stub game uses them. |
| Write the plan | Agent (opus) | The host drops a client that falls 256 messages behind or sends a line that is not a valid message. | One slow or faulty client must not stall or crash the match for the others. |
| Write the plan | Agent (opus) | The Godot load check runs when the client shell is built and again in the final review. | Only a load proves that the shell works in the engine, which a build can't show. |
| Write the plan | Agent (opus) | `THIRD-PARTY-NOTICES.md` is created with the Godot client shell. | The GodotSharp package is the first dependency that ships, and the agent instructions require the file from then on. |
| Review the plan | Agent (opus) | A scripted client ignores a rejection for a turn that has already resolved. | A client that reclaims a seat whose old orders still count can always lose that race, and the newer view has already arrived. |
| Review the plan | Agent (opus) | A client that resets its connection before it is accepted is skipped, and only a failure of the listener itself ends the match. | One faulty client must not end the match for the others. |
| Review the plan | Agent (opus) | A scripted client closes its connection when it finishes or fails. | The host waits up to two seconds for each client to close, so leaving it open would delay the end of every match. |
| Review the plan | Agent (opus) | The host resolves committed orders in seat order instead of arrival order. | Arrival order changes from run to run, and the same seed must give the same result. |
| Review the plan | Agent (opus) | The tests also cover a client that stops reading, a reclaimed seat that had already committed, and a client that resets before it is accepted. | Each is a way one client could stall or end a match for the others, and no planned test covered it. |
| Review the plan | Agent (sonnet) | The by-hand runs of the `local` mode move from the console runner phase to the final review, and a `MatchRunner` test covers the same two seat lists. | The testing policy bars smoke runs before the final review, and a test of the public runner gives the same evidence. |
| Review the plan | Agent (sonnet) | Types another assembly or a test project uses, such as `ConsoleLogSink`, `RunnerOptions` and `MatchRunner`, are public, and host session test files are named after the type they cover. | The Godot shell names a host type, and rule 3 names test files after the type under test. |
| Implement the plan | Agent (sonnet) | Test methods are named in plain PascalCase without underscores. | The strict analyzers fail CA1707 on underscores, and the plan forbids silencing warnings. |
| Implement the plan | Agent (sonnet) | `RunnerOptions.Port` is an optional property that defaults to 47800 instead of a required one. | Local mode never uses a port, so requiring it would force every caller and test to set an unused value. |
