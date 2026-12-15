# Release Checklist

These are the steps that only the owner can take: they involve a GitHub setting, an account, a payment or a published file. The code, the checks and the workflow are built, and they stop short of each of these on purpose. Nothing in this repository changes a setting, signs in anywhere or publishes a file.

The first release is the preview, version `0.1.0-preview.1`, for Windows, unsigned. Linux and macOS wait for a test on a real machine.

## Before the Repository Goes Public

The repository is published as it is, with its whole history. The commits' author and committer names and email addresses become public, as decided, and so does everything in `.spec`, the plans and decision logs included.

1. **Write the personal patterns file.** Create `.history-scan-personal.txt` at the repository root, or name another file in the environment variable `AGENT_WARS_PERSONAL_PATTERNS_FILE`. It holds what must stay private, one pattern a line: plain text matches without regard to case, and a line that starts with `re:` is a regular expression. Examples are private email addresses, the Windows user name, a home address or a phone number. Leave out what is public by design. Your public name is in `LICENSE`, and your GitHub user name is in every repository link and merge message, so either one would match hundreds of places and hide the real findings. The file is ignored by git. Never commit it, and the tool refuses a tracked one.
2. **Fetch the pull request refs.** Run `git fetch origin "+refs/pull/*/head:refs/remotes/origin/pr/*"`. GitHub keeps every pull request's commits public under those refs, even after the branch is deleted, and a normal clone doesn't have them.
3. **Scan on a checkout that holds the merged branch,** so that the plans and decision logs in `.spec` are in the history the scan reads. Run `python -m tools.history_scan`. It prints each finding as a commit, a path and a kind, never the matched text. A path that is itself the finding is withheld and shown as a blob id.
4. **Decide each finding.** It is either made up, and then `tools/history_scan/allowed.tsv` gets an entry with a reason, or it is real. A real problem in a past commit can only be removed by rewriting history, which is your decision alone, and nothing here does it.
5. **Check the files that must be there:** `LICENSE`, `THIRD-PARTY-NOTICES.md`, and the README's note on the non-commercial data term.

## Making It Public

All of these are on GitHub and are yours to do.

1. Change the repository's visibility to public.
2. Under Actions settings, require approval for workflows from outside contributors' pull requests.
3. Protect the `main` branch.
4. Create the environment `release`, with you as the required reviewer, and limit its deployments to tags that match `v*`. It is ready for signing and holds nothing yet.
5. Add no secrets yet.
6. Confirm that the default permission of the workflows' token is read-only.

## Publishing the Preview

1. Check the items under Before It Is Published in [The Preview Release](devleopment-plan-godot-v2.md#the-preview-release) of the development plan.
2. Confirm that `config/version` in `AgentWars.Godot/project.godot` is `0.1.0-preview.1`.
3. Run `release.yml` only after the repository is public. A private repository on the free plan has too little Actions storage for the download, which is about 620 MiB.
4. Create and push the tag `v0.1.0-preview.1`. The workflow refuses a tag that is not `v` and the project's version.
5. Wait for `release.yml`, then download its artifact `AgentWars-windows`. It holds the zip and `SHA256SUMS.txt`, and is kept for 14 days.
   - On the first run, a "missing export template" error means that Godot looks for its templates somewhere other than `editor_data/export_templates` beside the editor, and `tools/godot_download.py` must change.
   - A failure of the runtime version check means that the runner's SDK ships another .NET runtime patch than `licenses/` holds. Take the version from the log, copy `THIRD-PARTY-NOTICES.TXT` and `LICENSE.TXT` from the NuGet package `microsoft.netcore.app.runtime.win-x64` of that version into `licenses/dotnet-runtime-<version>`, remove the old folder, update `licenses/README.md`, and run again.
6. Check the sum: run `Get-FileHash -Algorithm SHA256 <zip>` and compare it with `SHA256SUMS.txt`.
7. Test on a clean Windows machine, with a person who has not built the project. They unzip the download, start `AgentWars.exe`, type a key and finish a match. The workflow skips the picture check because its runner has no GPU, so this test is the only one that draws the map from the download.
8. Create a GitHub pre-release from the tag, with the zip and `SHA256SUMS.txt` attached, and paste the release notes below.

### Release Notes to Paste

> **Agent Wars (Godot port), preview 0.1.0-preview.1, Windows**
>
> This is an early preview of the Godot port of Agent Wars. You can start a match on any of the 24 maps, give every kind of order, watch the AI commanders play and talk, and open recordings of the Electron game. Battles, saving and loading, charts and multiplayer over a network are not built yet.
>
> **The download is not signed yet.** Windows shows "Unknown publisher", and SmartScreen may say it protected your PC. Choose More info, then Run anyway.
>
> **Check the download.** In PowerShell, run `Get-FileHash -Algorithm SHA256 <the zip>` and compare the result with `SHA256SUMS.txt`.
>
> **Your key.** A model key that you type is saved encrypted for your Windows account.
>
> **The log** is at `%APPDATA%\Godot\app_userdata\Agent Wars\logs\godot.log`.
>
> **A match can't be reopened.** One that you leave, or that is open when the client closes, can't be opened again yet.
>
> **Data.** The terrain is derived from data that allows non-commercial use only. See the README.
>
> Read the README at the repository's front page for what works, what is coming and the known issues.

## Adding Windows Signing Later

The preview ships unsigned, and the release workflow has no signing step. Add signing in its own change, after the account exists.

1. Open an Azure Artifact Signing account. It is open to individuals in the United States and Canada and costs about $9.99 a month. There is no free or trial subscription, and the identity check can take days.
2. Create the signing account and a certificate profile. Create federated (OIDC) credentials for this repository's `release` environment, so that no long-lived password exists.
3. Store these names as secrets of the `release` environment, which the later signing change will read: `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_SUBSCRIPTION_ID`, `ARTIFACT_SIGNING_ENDPOINT`, `ARTIFACT_SIGNING_ACCOUNT` and `ARTIFACT_SIGNING_PROFILE`.
4. The signing job must run under `environment: release`. A guardrail test fails when a workflow that reads secrets does so anywhere else, or has a pull request trigger.
5. Sign `AgentWars.exe`, `AgentWars.Host.exe` and the `AgentWars.*.dll` files in the data folder, and put a trusted time stamp on every signature.
6. Expect that SmartScreen can still warn at first, because a new signed file earns trust as people download it. The Microsoft Store is the one route without the warning.

## Linux and macOS

Both wait for a real test machine.

- **Linux** needs an export preset (milestone G8.3), and SHA-256 sums published with the download. No system-wide signing exists.
- **macOS** needs the Apple Developer Program at $99 a year, a Developer ID certificate, notarization with `rcodesign`, and a Mac to test on.

## Signing the Electron Build

This happens in the Electron game's own repository, as a new release made there, with the same publisher. Its tag `v3.10.3` stays the reference for this port, and nothing in this repository changes it.
