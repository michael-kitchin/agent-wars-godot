# Known Test Failures

Tests that fail on `main` as well, so a failure here is not caused by the branch under test.

| Test | How It Fails | Confirmed on Main |
|---|---|---|
| `AgentWars.Core.Tests` `SampleRecordingTests`, only when `AGENT_WARS_SAMPLE_RECORDINGS` is set | A second run into a folder that already holds the sample recordings fails with `SQLite Error 1: 'table match_records already exists'`, because the test writes into the existing files instead of replacing them. A run into a new, empty folder passes. Without the variable the test does nothing and passes. | December 15, 2026 |
| `AgentWars.Host.Tests` `HiddenStateBattleDifferenceTests.ABattleIsTheSameWhateverSeatThreeHides(scene: OutsideBattle, overSockets: True)`, only now and then under heavy load | Failed once while the Core, Host and Presentation suites and the Godot client ran together, with `Message 1 differs` in the visible cells of the turn 1 view. It passed alone six times and in a full Host run alone. The branch that met it changed no file of `AgentWars.Core`, `AgentWars.Host` or their tests, so the code under test was the same as on `main`. | December 25, 2026 |
| `AgentWars.Host.Tests` `BattleClockTests.APartyThatDoesNotAnswerCommitsNoOrdersAfterFiveSeconds`, only now and then under heavy load | Failed once in a full run of the solution, with `Assert.InRange() Failure` and an actual of 3 seconds where 4 to 8 were expected. It passed in three runs of `BattleClockTests` alone straight after. The branch that met it changed no file of `AgentWars.Host` or its tests, and only a comment in `AgentWars.Core`, so the code under test was the same as on `main`. | December 26, 2026 |
