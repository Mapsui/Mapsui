---
name: triage
description: Triage Mapsui's GitHub issues — find new issues, replies from reporters and issues waiting too long, check each against the code, and propose labels, milestones and replies that are applied only after the maintainer approves them. Load when the maintainer asks to triage, to go through new issues, or what users reported.
---

# Issue triage

Users report on GitHub; the maintainer's own work lives in the repository. See `docs/decisions/0005-issues-for-user-reports.md` for why. This skill goes through what users reported since the last triage, checks each issue against the code, and proposes what to do. The maintainer decides.

Nothing is written to GitHub until the maintainer approves it in chat: no label, milestone, comment or close. Approval of a table, a row or "all above 80%" is permission for exactly those rows. The labels and comments on GitHub are the record of a triage: store nothing in the repository.

Run `git fetch --prune origin` first, so the code you check against matches `main`.

## Gather

"Outside user" means an author association other than `OWNER`, `MEMBER` or `COLLABORATOR`. `gh issue list` cannot return it, so start from the REST list, which holds open issues and pull requests together:

```
gh api "repos/Mapsui/Mapsui/issues?state=open&per_page=100" --paginate --jq '.[] | {number, title, pr: (.pull_request != null), author: .user.login, association: .author_association, labels: [.labels[].name], milestone: .milestone.title, comments, created_at, updated_at}'
```

Sort the result into these groups:

1. **New.** Issues with the label `needs-triage`, and issues without an `Issue type:` label (blank issues and issues opened through the API get no label from the forms, and older issues may predate the type labels).
2. **Replies waiting for the maintainer.** Open issues whose last comment was written in the last 90 days by someone other than a maintainer. Go by the date of the comment, not by the issue's `updated_at`: a label or milestone change also updates an issue, so a milestone cleanup would make old issues look new. Get the recent comments of the whole repository in one call and keep the newest per issue:
   ```
   gh api "repos/Mapsui/Mapsui/issues/comments?since=<date 90 days ago>&per_page=100" --paginate --jq '.[] | {issue: (.issue_url | split("/") | last | tonumber), author: .user.login, association: .author_association, created_at}'
   ```
   `since` filters on the comment's last edit, so drop comments whose `created_at` is older than the 90 days. The list includes comments on pull requests and closed issues; keep only the open issues from the first list. An issue with `awaiting reply ⌛` and a reply from the reporter belongs here.
3. **Waiting too long.** Issues with `awaiting reply ⌛` whose last comment is a maintainer's and was written more than 30 days ago. These are few; check each one:
   `gh issue view <n> --json comments --jq '.comments[-1] | {author: .author.login, association: .authorAssociation, createdAt}'`
4. **Pull requests by outside users** whose last comment is not a maintainer's. List them; do not review them here.

When there is nothing in any group, say so in one line and stop.

## Investigate

For each issue in the first two groups, read the issue and its comments (`gh issue view <n> --comments`) and check it against the current code, docs, open and merged PRs and release notes, as the December 2026 review did (`plans/done/issue-review-2026-12.md`). Look for:

- whether the reported behaviour follows from the code on `main`, and where;
- whether it is fixed already, in a release or only on `main`;
- duplicates among open and closed issues (`gh issue list --state all --search "<terms>"`);
- whether the report has what is needed: Mapsui version, platform, device, and steps or code to reproduce it.

Do not build or run anything for a triage unless the maintainer asks; say when only running it would settle the question.

## Propose

### Labels

Labels come in three groups; `docs/decisions/0007-issue-labels.md` says why. Use only the labels below. When changing a label itself, read its current colour and description first and change only what was asked.

- **`Issue type:`, exactly one per issue.** `Issue type: 🐛 Bug` (something behaves wrongly and the cause is confirmed), `Issue type: ❓ Possible bug` (reported as a bug, not confirmed, also when a dependency is suspected), `Issue type: 📦 Bug in dependency` (confirmed, and the cause is in a library Mapsui uses, such as SkiaSharp), `Issue type: 🧪 Bug in sample` (confirmed, and the cause is in a sample, so apps using Mapsui are not affected; a sample that shows a library bug is a `Bug`), `Issue type: 🚀 Feature` (something is missing), `Issue type: 🏗️ Architecture` (a change to Mapsui's structure or public API that is neither a bug fix nor a new capability, such as who owns the `Map`), `Issue type: 💬 Question`. Something that behaves wrongly is a bug, something that is missing is a feature. When a possible bug is confirmed, or a question turns out to be a bug, replace the type; never add a second one.
- **`Platform:` and `OS:`, only when the problem happens there alone.** `Platform:` is the Mapsui package: `MAUI`, `Avalonia`, `WPF`, `WinUI`, `Uno`, `Blazor`, `Eto`, `WinForms`, `.NET for Android`, `.NET for iOS`. `OS:` is where the app runs: `Windows`, `Android`, `iOS`, `macOS`, `Linux`, `Browser`. A problem on every platform gets neither; a MAUI problem seen only on iOS gets both. The device (iPad, Mac touchpad) stays in the issue text.
- **Plain labels, as needed.** State: `needs-triage`, `awaiting reply ⌛`, `can-not-reproduce`, `help-wanted`. Stage: `design discussion`, for a feature that needs a design before work can start.

### Outcomes

One outcome per issue:

| Outcome | Labels | Milestone | Reply |
|---|---|---|---|
| Bug, cause found in the code | `Issue type: 🐛 Bug` | `6.0` if the fix is breaking, else `Later` unless it is fixed right away | Confirm, name the cause briefly |
| Possibly a bug, not confirmed | `Issue type: ❓ Possible bug` | none | Say what was checked |
| Bug in a sample | `Issue type: 🧪 Bug in sample` | none | Confirm, name the cause briefly |
| Bug in a dependency | `Issue type: 📦 Bug in dependency` | none | Name the dependency and its issue if there is one |
| Needs information | the type it seems to be, and `awaiting reply ⌛` | none | Ask for exactly what is missing |
| Cannot reproduce | `Issue type: ❓ Possible bug` and `can-not-reproduce` | none | Say what was tried; close only if the maintainer says so |
| Feature request | `Issue type: 🚀 Feature`, and `help-wanted` when an outside contributor could do it | `6.0` if it needs a breaking change, `Later` if it is wanted, none if undecided | Optional |
| Architecture change | `Issue type: 🏗️ Architecture`, and `design discussion` while the design is open | `6.0` if it is breaking, else `Later` | Optional |
| Question | `Issue type: 💬 Question` | none | Answer, with a link to the docs or a sample; close |
| Already fixed | the type it was | none | Name the PR and the release; close as completed |
| Duplicate | none | none | Link the other issue; close with the reason `duplicate` |

Add `Platform:` and `OS:` labels to any of these when they apply.

Remove `needs-triage` from every triaged issue. Leave other existing labels alone unless they are wrong.

For an issue in the "waiting too long" group, propose closing it as not planned with a short note that it will be reopened when the information comes.

Write each reply as the maintainer would: short, friendly, in plain English, no AI disclaimer. Do not promise a date or a release.

## Report

1. One line with the counts per group.
2. A table per group: issue (linked), title, what it is about, what the code shows, proposed outcome (labels, milestone, close or not), and confidence (95–100% verified in the code, 80–94% strong evidence, 65–79% mixed, below 65% close to a coin flip).
3. Below the table, the draft reply for each issue that gets one, under the issue number.
4. The open pull requests from the fourth group, one line each.
5. For a confirmed bug that looks small, offer to start a fix on a local branch. Do not open a pull request or merge unless asked.

## Apply

After approval, apply exactly the approved rows with `gh issue edit <n> --add-label ... --remove-label needs-triage --milestone ...`, `gh issue comment <n> --body-file <file>` and `gh issue close <n> --reason completed|"not planned"|duplicate`. Write comment bodies to the scratchpad and pass them with `--body-file`, so quoting does not break them. Report what was done per issue, and anything that failed.
