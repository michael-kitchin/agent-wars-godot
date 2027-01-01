# Release Checklist

These are the steps that only the owner can take: they involve a GitHub setting, an account, a payment, a person's test on a clean machine or the approval to publish. The code, the checks and the workflow are built, and they stop short of each of these on purpose. Nothing in this repository changes a setting or signs in anywhere. The release workflow can create a draft release, which only people with write access see, and a release becomes public only when the owner approves publishing it. [releasing.md](releasing.md) is the procedure that an agent runs, from setting the version to publishing.

The first release is the preview, version `0.1.0-preview.1`, unsigned. The workflow builds the Windows, Linux and macOS downloads. It was published on January 1, 2027 for Windows and Linux, and macOS waits for a test on a Mac.

## Before the Repository Goes Public

The repository is published as it is, with its whole history. The commits' author and committer names and email addresses become public, as decided, and so does everything in `.spec`, the plans and decision logs included. So do the Windows home-folder paths in a few old commits, which name your Windows user name. You accepted them as public with the history, today's files no longer hold them, and `tools/history_scan/allowed.tsv` allows exactly those commits.

1. **Write the personal patterns file.** Create `.history-scan-personal.txt` at the repository root, or name another file in the environment variable `AGENT_WARS_PERSONAL_PATTERNS_FILE`. It holds what must stay private, as UTF-8 text with one pattern a line (the tool refuses another encoding, such as the UTF-16 that Windows PowerShell's `>` can write): plain text matches without regard to case, and a line that starts with `re:` is a regular expression. Examples are private email addresses, a home address or a phone number. Leave out what is public by design. Your Windows user name becomes public through the old home-folder paths above, so a pattern for it reports those commits again as `personal`. Add it only if you want to see every other place it appears, and then allow those findings too. Your public name is in `LICENSE`, and your GitHub user name is in every repository link and merge message, so either one would match hundreds of places and hide the real findings. The file is ignored by git. Never commit it, and the tool refuses a tracked one.
2. **Fetch the pull request refs.** Run `git fetch origin "+refs/pull/*/head:refs/remotes/origin/pr/*"`. GitHub keeps every pull request's commits public under those refs, even after the branch is deleted, and a normal clone doesn't have them.
3. **Scan on a checkout that holds the merged branch,** so that the plans and decision logs in `.spec` are in the history the scan reads. Run `python -m tools.history_scan`. It reads the files of every commit that a ref other than the stash reaches, apart from packs, pictures and fonts, which it counts as not read. It also reads every commit message and every annotated tag's message, and never the author, committer or tagger fields. It prints each finding as a commit, a path and a kind, never the matched text. A finding in a commit message has the path `(commit message)`, and one in a tag message has the path `(tag message)` under the tag object's id. A path that is itself the finding is withheld and shown as a blob id.
4. **Decide each finding.** It is either made up or accepted, and then `tools/history_scan/allowed.tsv` gets an entry with a reason, or it is a real problem. A real problem in a past commit can only be removed by rewriting history, which is your decision alone, and nothing here does it.

   An entry is one line of tab-separated fields: the kind, a path glob, the reason, and optionally the commits it is limited to, separated by commas. The glob follows Python's `fnmatch` rules and is matched against the finding's real path, or against `(commit message)` or `(tag message)`. A commit is a full id or a prefix of at least seven characters, as the scan prints it. When today's file no longer holds the finding, give the commits, so that the entry cannot hide a new finding in the same file. An entry without a reason is refused, and the scan reports an entry that matches nothing as stale, so remove it.
5. **Check the files that must be there:** `LICENSE`, `THIRD-PARTY-NOTICES.md`, `SECURITY.md`, the issue form in `.github/ISSUE_TEMPLATE`, and the README's note on the non-commercial data term.

## Making It Public

All of these are on GitHub and are yours to do. Some of the settings below exist only for a public repository, so do them right after the first step, before you announce anything. Steps 8 to 10 also work while the repository is private, so you can do them first.

1. Change the repository's visibility to public.
2. Under Actions settings, require approval for workflows from outside contributors' pull requests.
3. Protect the `main` branch.
4. Create the environment `release`, with you as the required reviewer, and limit its deployments to tags that match `v*`. It is ready for signing and holds nothing yet.
5. Add no secrets yet.
6. Confirm that the default permission of the workflows' token is read-only.
7. Turn on private vulnerability reporting and Dependabot alerts under the security settings. `SECURITY.md` sends reporters there, and the button is missing until private reporting is on.
8. Set the description, the website and the topics in the About box, and upload a social preview picture in the settings.
9. Turn off Wiki and Projects, which the Electron repository doesn't use either.
10. Create the issue form's `needs-triage` label and the triage labels (`area:`, `sev:`, `backlog` and `cannot-reproduce`) by copying them from the Electron repository: `gh label clone michael-kitchin/agent-wars --repo michael-kitchin/agent-wars-godot`. Labels that already exist are left as they are.

## Publishing the Preview

[releasing.md](releasing.md) has the steps: the version, the notes in [release-notes/v0.1.0-preview.1.md](release-notes/v0.1.0-preview.1.md), the pull request, the draft, the smoke test, publishing and the removal of superseded releases. An agent runs them. These parts stay yours:

1. Check the items under Before It Is Published in [The Preview Release](devleopment-plan-godot-v2.md#the-preview-release) of the development plan.
2. Let the release workflow run only after the repository is public. A private repository on the free plan has too little Actions storage for the downloads: the run keeps three, about 1.9 GiB together. On December 22, 2026 the Windows zip was 621 MiB, the Linux `.tar.gz` 611 MiB and the macOS zip 678 MiB.
3. Decide which downloads the draft attaches. The README's Play It says that Windows and Linux are on Releases, and macOS once it has been tested on a Mac (Linux and macOS, below). The preview's notes describe the Linux download, so either attach it after its test on a desktop or have its row and paragraph dropped from the notes before the draft is built.
4. Have the draft's Windows download tested on a clean Windows machine, by a person who has not built the project. They unzip the download, start `AgentWars.exe`, type a key and finish a match. The workflow skips the picture check because its runner has no GPU, so this test is the only one that draws the map from the download. Make the checks by hand below on the same download.
5. Approve publishing the draft, each time, once the tests have passed. Nothing is public before that.

### Fixing a First Run of the Release Workflow

- A "missing export template" error means that Godot looks for its templates somewhere other than `editor_data/export_templates` beside the editor, and `tools/godot_download.py` must change.
- A failure of the runtime version check means that the runner's SDK ships another .NET runtime patch than `licenses/` holds. Take the version from the log, copy `THIRD-PARTY-NOTICES.TXT` and `LICENSE.TXT` from the NuGet package `microsoft.netcore.app.runtime.win-x64` of that version into `licenses/dotnet-runtime-<version>`, remove the old folder, update `licenses/README.md`, and run again.

### Checks by Hand Before a Release

Automated tests cannot make these checks, so a person makes them on the exported program.

1. **A fresh profile.** Start the exported program as a Windows user who has never run it, or with `APPDATA` set to a new empty folder for that one process. Godot takes its user folder from `APPDATA`, but .NET finds the local data folder, where the default matches folder is, through Windows and not through the variable. So this check covers the start only, and a match started in it writes to the real matches folder. The title screen shows, the new `godot.log` has the header line, it has no line that starts with `ERROR:` or `WARNING:`, and no line shows the user's name.
2. **Switching Windows users.**
   - Type a key and start a match, so that `commander-key.bin` is written.
   - Copy that file into the same folder of another Windows user, or reset the first user's password as an administrator.
   - Start the program as that user. The key field is empty, the log has one line, "The key file could not be read (CryptographicException)", and nothing else fails.
3. **Linux and macOS.** Type a key and start a match. The key popover says "Kept in memory only.", no `commander-key.bin` appears in the program's user folder, and after a restart no key is filled in. The Linux download can be checked on a Linux desktop, and the macOS one waits for a Mac.
4. **The Linux download on a real desktop.** The clean check in the workflow has no display, so it never draws the map. On a Linux desktop with a Vulkan driver, follow the README's Linux steps, start `./AgentWars.x86_64`, and finish a match. This is the only test that draws the map from the Linux download.

## Updating an Action in the Release Workflow

`release.yml` uses five actions: `actions/checkout`, `actions/setup-dotnet`, `actions/setup-python`, `actions/upload-artifact` and `actions/download-artifact`. Each is pinned to a full commit id, with its major version in a comment after it, because a version tag can be moved to other code and this workflow builds what players download. `checks.yml` builds nothing that ships, so it keeps the version tags. No check compares a pin with its comment, so keep the two in step by hand.

1. Find the commit of the new version, for example `git ls-remote https://github.com/actions/checkout "refs/tags/v8*"`. When a tag has a second line ending in `^{}`, that line's id is the commit. Otherwise the tag's own line is.
2. Read the action's release notes for that version, and replace the id and the comment in `release.yml` together. `actions/download-artifact` has its own major version, which does not move with `actions/upload-artifact`: take the newest major whose release notes say that it reads what the pinned `upload-artifact` writes. On December 22, 2026 that is `download-artifact` v8 with `upload-artifact` v7.
3. Run `release.yml` by hand from the Actions tab with no draft, and check that it still keeps the downloads ([releasing.md](releasing.md), Builds Without a Release).

## Adding Windows Signing Later

The preview ships unsigned, and the release workflow has no signing step. Add signing in its own change, after the account exists.

1. Open an Azure Artifact Signing account. It is open to individuals in the United States and Canada and costs about $9.99 a month. There is no free or trial subscription, and the identity check can take days.
2. Create the signing account and a certificate profile. Create federated (OIDC) credentials for this repository's `release` environment, so that no long-lived password exists.
3. Store these names as secrets of the `release` environment, which the later signing change will read: `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_SUBSCRIPTION_ID`, `ARTIFACT_SIGNING_ENDPOINT`, `ARTIFACT_SIGNING_ACCOUNT` and `ARTIFACT_SIGNING_PROFILE`.
4. The signing job must run under `environment: release`. A guardrail test fails when a workflow that reads secrets does so anywhere else, or has a pull request trigger.
5. Sign `AgentWars.exe`, `AgentWars.Host.exe` and the `AgentWars.*.dll` files in the data folder, and put a trusted time stamp on every signature.
6. Expect that SmartScreen can still warn at first, because a new signed file earns trust as people download it. The Microsoft Store is the one route without the warning.

**The icon** comes from `project.godot` (`config/icon` and `config/windows_native_icon`) and from each preset's `application/icon` in `export_presets.cfg`. Godot 4.8 edits the Windows program's icon itself, so no `rcedit` step is needed.

## Linux and macOS

`release.yml` builds both downloads. The owner chose to publish the Linux one with the preview before a test on a real desktop, and the macOS one waits for a test on a Mac. The workflow's `release_platforms` input leaves both out of a draft by default ([releasing.md](releasing.md)).

- **Linux** is a `.tar.gz` whose modes are set by the packaging, so the program and the host start without `chmod`. The `linux-clean-check` job proves that a plain Ubuntu 24.04 container with only the README's packages starts the client headless and plays a two-turn match against the dedicated host. It runs headless, so it does not prove that the client draws: that needs a test on a real Linux desktop with a Vulkan driver. SHA-256 sums go with the download. No system-wide signing exists.
- **macOS** is a universal app in a zip, with the ad-hoc signature that Godot makes itself. It has been exported and never run, because no Mac was available. It needs a test on a Mac, the Apple Developer Program at $99 a year, a Developer ID certificate and notarization with `rcodesign` before it is published.

## Signing the Electron Build

This happens in the Electron game's own repository, as a new release made there, with the same publisher. Its tag `v3.10.3` stays the reference for this port, and nothing in this repository changes it.
