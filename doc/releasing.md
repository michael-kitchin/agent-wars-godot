# Releasing

How a version of the Godot port becomes a GitHub release. A coding agent can run every step but the last one, publishing, which needs the owner's explicit approval each time. The downloads are unsigned side-load builds for Windows (x64), Linux (x64) and macOS (universal), made by the Release workflow in [`.github/workflows/release.yml`](../.github/workflows/release.yml).

The steps that only the owner can take, such as GitHub settings, accounts, signing and a person's test on a clean machine, are in [release-checklist.md](release-checklist.md). Do them before the first release.

Run the commands from the repository root. `gh` must be signed in to an account with write access to the repository. Put downloads in a new scratch folder outside the repository.

## Before the Build

1. **Set the version.** Run `python -m tools.set_version <x.y.z>`, such as `python -m tools.set_version 0.1.0-preview.2`. It writes the version into every file that holds it and keeps each file's line endings:
   - `config/version` in `AgentWars.Godot/project.godot`, which names the downloads and the tag.
   - `<Version>` in `AgentWars.Godot/AgentWars.Godot.csproj` and `AgentWars.Host/AgentWars.Host.csproj`, which a sign-in compares. A guardrail test keeps both equal to `config/version`.
   - The Windows and macOS version numbers in `AgentWars.Godot/export_presets.cfg`, which take only the numbers (`0.1.0.0` and `0.1.0`).
   - The example version in the issue form, `.github/ISSUE_TEMPLATE/bug_report.yml`.

   It refuses a version with a leading `v`, with build metadata (`+…`), or that is not semantic versioning, and changes no file when one of them lacks its line. `python -m tools.set_version --show` prints the version that the files hold. A version with a `-`, such as `0.1.0-preview.2`, makes a prerelease.

2. **Write the release notes** at `doc/release-notes/v<x.y.z>.md`. The draft job fails without them. They become the release's body as they are, so they hold no blockquote and no "paste this" wording. Start from the previous release's notes: the `#` title, the downloads table, Before You Play, What's in, Reporting a Problem and Known Limits. List only the downloads that the draft will attach (step 1 of Build and Draft the Release), and drop the Linux paragraph when Linux is not attached.

   When an earlier release of the same major version exists, add the **Earlier N.x releases** section, where N is this release's major version, between What's in and Known Limits. A preview or other prerelease counts as a release of its major version, so `0.1.0-preview.2` and `0.1.0` both carry the 0.x releases before them. The first release of a major version has no Earlier section, as [v0.1.0-preview.1](release-notes/v0.1.0-preview.1.md) has none.

   - **Opening sentence.** The section opens with "The changes in each earlier N.x release, newest first, so this page lists ", then either "everything since P, the last (N-1).x release" or, when no earlier major has a release, "every change in N.x". P is that release's version. The sentence ends with ". Those releases are no longer published."
   - **One block per release.** Each earlier release is collapsed in its own `<details>` block: `<details>`, then `<summary><strong><x.y.z></strong></summary>`, a blank line, that release's What's in text with its subheadings one level deeper than in the original notes, a blank line, and `</details>`, with a blank line before the next block. The blank lines are required, or the markdown inside the block does not render. Leave every block closed (no `open` attribute).
   - **Three blocks, then More.** Only the three newest earlier releases are blocks at the top level of the section. When there are more than three, the older blocks go inside one more `<details>` block whose summary is `<strong>More releases (<newest> to <oldest>)</strong>`, with the same blank lines, closed after the last inner block.
   - **Building it from the previous notes.** Copy the section from the previous N.x release's notes, which already carry every older release. Add that release's own What's in section as a new block on top. Then move the fourth top-level block to the top of the More block and update the More summary's first version, or wrap every block after the third in a new More block when there is none yet.
   - **Size.** Keep the body under GitHub's limit of 125,000 characters.

3. **Update the version where the documents state it.** In [README.md](../README.md), the Version bullet under Status, and Play It's sentence on which downloads are on Releases when this release attaches others. In [doc/README.md](README.md), the sentence under the status that names the version and its notes. Leave the README's "Why I'm Sharing This" and "Where We Go From Here" sections alone: they are the owner's. The files in `doc/release-notes/` are the permanent record, so they stay when a release is deleted.

4. **Check the third-party notices.** A new or upgraded package, dataset or vendored file needs its entry in [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md), and the notices check in `AgentWars.Guardrails.Tests` fails without it. A new .NET runtime patch also needs its folder in `licenses/` ([release-checklist.md](release-checklist.md), the runtime version check).

5. **Run every check** that [AGENTS.md](../AGENTS.md) lists under Building and Testing: `dotnet build` with no warnings, `dotnet test AgentWars.slnx`, `python -m unittest discover -s tools/tests -t . -p "test_*.py"`, the pipelines' tests, `python -m tools.generated_packs verify`, `python -m tools.history_scan`, and the Godot load check (`python tools/check_scene.py`) after `dotnet build`. Compare a failure with [known-test-failures.md](known-test-failures.md) before you look for its cause.

## Getting the Change to Main

The workflow drafts a release only from `main`, so the version, the notes and the document changes must be merged there first. In this repository that is always a pull request, never a direct push to `main`:

1. Make a release branch from an up-to-date `main`, such as `git switch -c release/v<x.y.z> origin/main`, and commit the changes above to it.
2. Push it and open a pull request: `gh pr create --base main --title "Release <x.y.z>" --body-file <file>`.
3. Wait for the pull request checks (`gh pr checks <number> --watch`). The pull request merges when they pass, by the owner or by an agent that the owner has allowed to merge.
4. Note the merge commit: `git fetch origin` and `git rev-parse origin/main`. That is the commit the draft is built from, and the commit that the tag names after publishing.

## Build and Draft the Release

1. **Start the Release workflow on `main` with a draft:**

   ```powershell
   gh workflow run release.yml --ref main -f draft_release=true -f release_platforms=windows
   ```

   `release_platforms` names the downloads that the draft attaches: `windows` (the default), `windows,linux`, or `windows,linux,macos`. The workflow builds all three every time. Attach only the downloads that have passed the owner's checks on a real machine ([release-checklist.md](release-checklist.md), Linux and macOS), as the README's Play It says: Linux after its test on a real desktop, and macOS after its test on a Mac, which it has never had. The notes must list the same downloads, so ask the owner which ones to attach when the notes and the checks disagree.

2. **Watch the run.** `gh run list --workflow release.yml --limit 1` gives its id, and `gh run watch <id> --exit-status` waits for it. The build takes about an hour.
   - The job `package` builds and checks the three downloads, named for the release (`AgentWars-<x.y.z>-windows-x86_64.zip`, `AgentWars-<x.y.z>-linux-x86_64.tar.gz` and `AgentWars-<x.y.z>-macos-universal.zip`), and keeps each as a workflow artifact for 14 days.
   - The job `linux-clean-check` unpacks the Linux download in a clean Ubuntu container and plays a short match.
   - The job `draft-release` runs only when both pass. It refuses a run that is not on `main`, a missing notes file, a release or draft that already has the tag, and a tag that names another commit. It takes the sums of the chosen downloads from the package job's `SHA256SUMS.txt`, checks them against the downloaded bytes, and creates a draft release `v<x.y.z>` on the built commit with the notes file as its body and those downloads and `SHA256SUMS.txt` attached. A version with a `-` is marked as a prerelease. It uses only the run's own token, with `contents: write` on that one job.

3. **When a job fails, nothing is drafted.** Read the log (`gh run view <id> --log-failed`), fix the problem in a new pull request, and run the workflow again. [release-checklist.md](release-checklist.md) explains the two failures of a first run on a new runner: a missing export template and the runtime version check. To draft the same version again, delete the old draft first: `gh release delete v<x.y.z> --yes`. A draft has no tag, so there is no tag to clean up.

## Smoke Test the Draft

A draft is visible only to people with write access to the repository.

1. **Download it** into a new scratch folder: `gh release download v<x.y.z> --dir <scratch folder>`.
2. **Check the sums.** In Git Bash, `cd <scratch folder> && sha256sum -c SHA256SUMS.txt`. In PowerShell, compare `Get-FileHash -Algorithm SHA256 <file>` with its line. Every line must say OK, and `SHA256SUMS.txt` must list exactly the attached downloads.
3. **Check the Windows download** on this machine with a scratch profile: `python -m tools.clean_machine windows --download <scratch folder>/AgentWars-<x.y.z>-windows-x86_64.zip`. It is not a clean machine, but it starts the program from the zip with no .NET on the path.
4. **Check the Linux download**, when it is attached, in a plain Ubuntu container: `python -m tools.clean_machine linux --download <scratch folder>/AgentWars-<x.y.z>-linux-x86_64.tar.gz`. It needs Docker. Add `--picture` to also draw a picture with a software Vulkan driver.
5. **Read the draft** as a player will: `gh release view v<x.y.z>`. Check the title, that it is a draft and, for a version with a `-`, a prerelease, the asset list, and that the body renders (open the draft's page from `gh release view v<x.y.z> --web` or the Releases page).
6. **Ask the owner for the checks by hand** in [release-checklist.md](release-checklist.md), Checks by Hand Before a Release, and the test on a clean Windows machine by a person who has not built the project. An agent cannot make them, and they are the only tests that draw the map from the downloads.

Report the results to the owner with the draft's address. Do not go on to publishing until the owner says so.

## Publish

Publishing is public and cannot be taken back: anyone can download the files, and the tag is made. Publish only when the owner has approved this draft, in this conversation, for this version. Approval for an earlier release, or for building and drafting, is not approval to publish.

1. Run `gh release edit v<x.y.z> --draft=false`. Publishing creates the tag `v<x.y.z>` on the built commit. A prerelease stays marked as one and is never shown as Latest.
2. Check it: `gh release view v<x.y.z>` shows it published, with the tag, and `git fetch --tags origin` and `git rev-parse v<x.y.z>^{commit}` give the merge commit that the draft was built from.
3. After the first published release only, update the README in a new pull request: Play It says that the Windows build "will be" on Releases, and a comment at the top marks the place of the release badge.

## Remove Superseded Releases

Keep only the newest release of each major version, counting previews and other prereleases. After publishing `v<x.y.z>`, delete every other published release with the same major version, and leave the newest release of every other major version alone. Publishing `0.1.0-preview.2`, for example, removes `0.1.0-preview.1`.

1. List the releases: `gh release list --limit 200`.
2. For each older release with the same major version as the one you just published, run `gh release delete v<x.y.z> --yes`. Never pass `--cleanup-tag`: the tag stays, so the history still points at the commit.
3. Check that `gh release list` shows exactly one release for each major version.

Do this only after the new release is published, never for a draft, and only with the owner's approval of the publish above. The new release's notes already carry the deleted releases' changes (Before the Build, step 2). A deleted release's notes file in `doc/release-notes/` stays as it is.

## Builds Without a Release

Run the Release workflow with no draft: `gh workflow run release.yml --ref <branch>`, or from the Actions tab with the box unchecked. It builds and checks the three downloads, named `AgentWars-<x.y.z>-untagged-<first 7 of the commit>-<platform>` so that none can pass for a release, keeps each as a workflow artifact for 14 days, and plays the Linux one in a clean container. It drafts nothing.

A push of a tag `v*` also builds the downloads named for the release, after checking that the tag is `v` and the project's version, and drafts nothing either: drafts come only from a run started by hand on `main`, so that every release is built from a merged commit and published by publishing its draft.

Fetch the artifacts with `gh run download <id> --dir <scratch folder>`, which unpacks each into its own folder: `AgentWars-windows` holds the zip, `AgentWars-linux` the `.tar.gz` and `AgentWars-macos` the zip with the app, and each holds `SHA256SUMS.txt`, which lists all three. Hand out the archives as they are. Never pack the Linux or macOS archive again on Windows, which drops the Unix modes that the Linux program needs and the macOS app's links.

Run `release.yml` only while the repository is public. A private repository on the free plan has too little Actions storage for the downloads: a run keeps three, about 1.9 GiB together.
