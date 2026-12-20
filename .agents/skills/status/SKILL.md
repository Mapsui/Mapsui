---
name: status
description: Report where the Mapsui work stands — what the maintainer has been working on lately, what is in progress or waiting, how many issues wait for triage, what is merged but unreleased and what release that calls for, and CI health on main. Load when the maintainer asks for the status, an overview, where things stand, what to pick up again, or what to release next.
---

# Project status

The maintainer works on Mapsui when time allows, sometimes not for months. This skill helps them pick up again: what they were working on, what is in progress or waiting, and what is ready to release. It describes what has happened. It does not report against a plan: the roadmap is a list of directions, not commitments, and the two milestones only sort issues: `6.0` for those that need the breaking release, `Later` for those that are wanted but not planned.

Build the overview from live sources every time. Store nothing: no status file, no saved report.

This skill only reads. Do not create, edit or merge anything, and do not re-run workflows, unless the maintainer asks for that specific action.

Run `git fetch --tags --prune origin` first so local refs match GitHub. Run the gathering steps in parallel where possible.

## Gather

### Recent work
1. **Recently merged.** PRs merged into `main` in the last 30 days, or since the newest version tag if that is older:
   `git log --first-parent --since=<date> --format='%h %cs %s%n%b' origin/main`
   Merge commits carry the PR title on their body line. Use `gh pr list --state merged --base main --search "merged:>=<date>"` only when git is not enough, for example for labels.
2. **In progress.** Work that is not on `main` yet:
   - uncommitted changes: `git status --short`;
   - local and remote branches with commits not on `main`, newest first, ignoring those untouched for more than 90 days:
     `git for-each-ref --sort=-committerdate --format='%(committerdate:short) %(refname:short)' refs/heads refs/remotes/origin`, then `git rev-list --count origin/main..<branch>` for each recent one. A branch can show commits not on `main` even though its PR was merged (for example when the PR was rebased or squashed). Look up its PR with `gh pr list --state all --head <branch> --json number,state`: a branch whose PR is merged or closed is not in progress; list it under "can be deleted" instead;
   - open PRs: `gh pr list --state open --json number,title,isDraft,headRefName,updatedAt,mergeable`.
3. **Working documents.** Plans live in `plans/todo/` and `plans/done/`; ideas, vaguer than plans and without an implementation direction, live in `ideas/`.
   - Totals: the number of plans in `plans/todo/` (split by their `status:` front matter), in `plans/done/`, and the number of ideas in `ideas/` (not counting `README.md`).
   These `git log` calls pass `-M` and no path filter, then filter the output. Git detects a move only when both ends are inside the paths given, so with `-- plans ideas` a document moved in from another folder would count as new.
   - Recently added: plans and ideas added in the last 60 days, `git log origin/main --since=<date> -M --diff-filter=A --name-only --format= | grep -E '^(plans|ideas)/' | sort -u`. Name each with its title or first heading and one line on what it is.
   - Recently finished: plans moved from `plans/todo/` to `plans/done/` in the last 60 days, `git log origin/main --since=<date> -M --diff-filter=R --name-status --format= | awk '$2 ~ /^plans\/todo\// && $3 ~ /^plans\/done\//'`.
   - Recently changed: other plans and ideas edited in the last 60 days, `git log origin/main --since=<date> -M --diff-filter=M --name-only --format= | grep -E '^(plans|ideas)/' | sort -u`. These show what was being thought about.
   - Plans in `plans/todo/` with `status: active`.
   - Follow-ups: in the plans and PR descriptions found above, look for sections or lines about follow-up work, loose ends or "after merge" checks, and list them briefly.

### Issues
4. **What users reported.** Count the first three groups of *Gather* in `.agents/skills/triage/SKILL.md`: new issues, replies waiting for the maintainer, and issues waiting too long for the reporter. Count only; do not investigate them here.

### Release state
5. **Releases.** `gh release list --limit 15`. Ignore tags that are not versions (such as `pages-v4-frozen-*`). Note the latest stable release and the latest pre-release, with dates.
6. **Unreleased on main.** PRs merged since the newest version tag, grouped by title prefix (`fix:`, `feat:`, `update:`, `perf:`, `refactor:`, `sample:`, `docs:`, `test:`, `chore:`, `ci:`), as the release notes do.
7. **Breaking changes.** A PR is breaking when its title prefix carries `!` (for example `update!:`), or its title or body says "breaking" or that it removes a package or a supported platform. Check the unreleased PRs and the open PRs.
8. **CI on main.** `gh run list --branch main --limit 20 --json databaseId,workflowName,conclusion,status,event,headSha,createdAt`. Take the newest completed run per workflow. For each failure, read `gh run view <id> --log-failed` and classify it:
   - **Transient:** NuGet or other HTTP 5xx during `dotnet workload install` or restore, "runner unavailable", download timeouts. A re-run should fix it.
   - **Real:** compiler errors, test failures, analyzer errors. Name the failing project or test.
   A job named like "macOS runner unavailable" that is *skipped* is normal: it only runs when no Mac runner was found.

## Work out the next release

Derive it from what has been merged, not from a plan:

- **A beta is out, and only non-breaking changes were merged since:** the beta can be released as stable.
- **No beta is out, and non-breaking changes are waiting:** a new minor version, starting with a beta if the changes are larger than a few fixes.
- **A breaking change is merged:** it goes into a beta of the next version. If the previous beta has not shipped as stable yet, say so: that stable release now has to come from a patch branch, or wait.
- **A breaking change is ready but not merged while a beta awaits release:** keep it unmerged until the stable release is tagged.

Quote any announcement made in the latest release notes (for example a "Heads-up" line) when it bears on the next release.

## Report

Use this layout, kept short. Each section names its subject so it reads on its own. Leave out a section that has nothing in it.

1. **Recently worked on.** The themes of the last weeks, from the merged PRs, branches and touched plans and ideas, as a few bullets, not a PR list.
2. **In progress.** Uncommitted changes, unmerged branches and open PRs, each with its age and what it is. Then, separately, the branches that can be deleted because their PR is merged or closed.
3. **Plans and ideas.** One line with the totals (for example "5 plans in progress or proposed, 7 done, 1 idea"), then the recently added, finished and changed ones, and the active plans.
4. **Loose ends.** Follow-ups from plans and PRs worth picking up.
5. **Issues.** One line with the counts of new issues, replies waiting and issues waiting too long, with the newest few linked. When any count is not zero, suggest triage (`.agents/skills/triage/SKILL.md`).
6. **Release.** Latest stable and beta, what is unreleased on main (grouped, breaking ones marked), and the next release as worked out above.
7. **CI on main.** Green, or per failing workflow: transient or real, with the cause.
8. **Suggested next step.** One or two concrete actions, for example "re-run Build Website, then release 5.3.0" or "merge #3443 and release 5.4.0-beta.1".

To make the release, load `.agents/skills/create-release/SKILL.md`. The procedure is described in `docs/general/markdown/releasing.md`.
