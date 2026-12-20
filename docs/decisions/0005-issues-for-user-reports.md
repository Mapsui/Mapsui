---
title: "0005: Issues for user reports, triaged locally"
status: accepted
---

# 0005: Issues for user reports, triaged locally

Status: accepted, December 2026.

## Context

The maintainer works on Mapsui when time allows and wants to see, when picking it up again, what users reported and what waits for them. In December 2026 all 159 open issues were reviewed by hand with AI assistance (`plans/done/issue-review-2026-12.md`). There was no way to tell a new issue from one that had been looked at, the milestones 4.1 and 5.0 were still open long after those releases, and about a third of the open issues were the maintainer's own ideas, mixed in with what users reported.

The maintainer wants to stay in control: no bot or GitHub Action that labels, comments, opens pull requests or merges. They also prefer working documents in the repository, where an agent reads them without GitHub, over planning on GitHub.

## Decision

- **GitHub Issues are where users report.** Bugs, requests and questions from users are issues.
- **The maintainer's own work lives in the repository.** Ideas go in `ideas/`, decided work in `plans/todo/`, breaking items in the version 6 plan. The maintainer posts one as a public issue too only when discussion is expected or others should know about it. The maintainer's existing issues stay open.
- **Triage is local and approved.** Issue forms add the label `needs-triage`; nothing runs on the server. The `triage` skill, started by the maintainer, proposes a label, milestone and reply for each new or changed issue, and writes to GitHub only what the maintainer approves. The labels and comments on GitHub are the record; nothing is stored locally.
- **Waiting on the reporter has a limit.** An issue labelled `awaiting reply ⌛` without an answer for 30 days is proposed for closing.
- **Two milestones, no version plans.** `6.0` holds issues that need the breaking release. `Later` holds issues that are wanted but not planned for a version. An open issue without a milestone has not been decided on yet. The milestones 4.1 and 5.0 were closed and their open issues moved to `6.0` or `Later`.

## Consequences

- The `status` skill counts the issues that need the maintainer and points to `triage`.
- Issues opened without a form, as a blank issue or through the API, carry no `needs-triage`; the `triage` skill also picks up open issues from outside users that have no label at all.
