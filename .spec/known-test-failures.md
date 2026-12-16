# Known Test Failures

Tests that fail on `main` as well, so a failure here is not caused by the branch under test.

| Test | How It Fails | Confirmed on Main |
|---|---|---|
| `AgentWars.Core.Tests` `SampleRecordingTests`, only when `AGENT_WARS_SAMPLE_RECORDINGS` is set | A second run into a folder that already holds the sample recordings fails with `SQLite Error 1: 'table match_records already exists'`, because the test writes into the existing files instead of replacing them. A run into a new, empty folder passes. Without the variable the test does nothing and passes. | December 15, 2026 |
