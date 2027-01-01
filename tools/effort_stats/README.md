# Effort Numbers

This tool counts the time and the tokens of the port, by milestone, for the README's **Time and Tokens** section. It writes four small CSV files into `doc/data/`.

## What It Reads

- `--prs`: a JSON list of `gh pr view <number> --json number,title,headRefName,mergedAt,commits` results, one for each merged pull request. The tool never calls `gh` or the network. The bulk `gh pr list --json commits` query hits GraphQL's node limit, so read each pull request by itself. A branch that is not merged yet can be added by hand with `"number": null`: its `mergedAt` is then the moment where the count stops, its row has an empty `pr`, and `last_pr` stays the last merged pull request's number.
- `--transcripts`: a folder of Claude Code transcripts (`.jsonl`) of this repository, searched through every subfolder. Repeat it for a second folder, such as a worktree's.
- `--reference-transcripts`: the same for the reference clone, and repeatable too. Only entries from the repository's first commit on count, all as one row.
- `--categories`: `doc/data/effort-categories.csv`, which maps each branch to a chart label, a stage and a domain. Milestone labels live only there and in the outputs, never in this code.
- `--first-commit`: the repository's first commit, when it came before every pull request. Without it the calendar starts at the earliest pull request commit.
- `--leave-out`, repeatable: a branch with no merged pull request yet, and not named in the category file, such as the branch that holds the documentation work itself. Its calls count in no row and no total, and the summary says how many were left out.

## How the Numbers Are Counted

- **Moments.** The moments of a row are its branch's transcript entries of any kind, the authored times of its commits and its merge time.
- **Idle gaps.** Time between two neighboring moments counts only when the gap is at most `IDLE_GAP_HOURS` (2). A longer gap is idle time and counts as nothing.
- **Build time.** The counted time from the pull request's first commit to its merge.
- **Planning allowance.** The counted time from the row's first transcript entry to the first commit.
- **Active hours.** The summary's `active_hours` is the wall-clock time in which at least one row was active: the union of every row's counted stretches. Milestones that ran in parallel sessions count once there, while `summed_hours` adds them up.
- **Raw spans.** The plain spans with no gap rule stay beside the counted hours in the CSV.
- **Tokens.** Every model call is counted once (deduplicated on message id and request id) and summed by branch. The total is input, output, cache writes and cache reads. Only the four top-level counts are added, because the nested `cache_creation` and `iterations` objects repeat them.
- **Unattributed.** Calls on `main`, `master`, `HEAD` or no branch go to one row that counts in the totals but is not a milestone.
- **Cut-off.** No call or moment after the last merge counts. For a branch that is not merged yet, the count stops at its `mergedAt`.

A branch that no category row, leave-out or unattributed name accounts for is an error, so no work drops out silently.

## What It Writes

- `effort-by-milestone.csv`: hours and tokens for each row.
- `effort-by-model.csv`: tokens for each row and model, with the `<synthetic>` calls left out.
- `effort-activity.csv`: the counted stretches of each row, for the timeline chart.
- `effort-summary.csv`: the totals, the calendar span, and what was left out.

Times are UTC. Numbers use `.` decimals and `\n` line endings.

## What It Never Prints

The tool reads each line, keeps only numbers, branch names and times, and drops the rest. It never prints or writes a path, a prompt, a reply or a message. An error names a branch, a pull request or a row, never a file.

## Running It

```powershell
$numbers = gh pr list --state merged --limit 500 --json number --jq '.[].number'
$prs = foreach ($n in $numbers) { gh pr view $n --json number,title,headRefName,mergedAt,commits | ConvertFrom-Json }
ConvertTo-Json -InputObject @($prs) -Depth 6 | Out-File -Encoding utf8 $env:TEMP/prs.json
python -m tools.effort_stats --prs $env:TEMP/prs.json --transcripts <folder> --transcripts <worktree folder> --reference-transcripts <reference folder> --categories doc/data/effort-categories.csv --first-commit <first commit time in UTC> --leave-out <branch> --output doc/data
python -m unittest tools.tests.test_effort_stats
```
