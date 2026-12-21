---
title: "0007: Issue labels: one type, optional UI framework and OS"
status: accepted
---

# 0007: Issue labels: one type, optional UI framework and OS

Status: accepted, December 2026. It builds on `0005-issues-for-user-reports.md`, which made triage local and approved.

## Context

With a triage step for every issue, the labels need to say clearly what kind of issue it is. The old set had grown to about twenty labels without a structure: `bug 🐛`, `possible-bug`, `possible-bug-in-dependency`, `glitch 🤷` and others overlapped, an issue could carry several kinds at once, and nothing said which UI framework or operating system a problem was tied to. Pull requests already had a clear scheme: exactly one `PR type:` label.

## Decision

- **Exactly one `Issue type:` label per issue**, mirroring `PR type:`: `🐛 Bug`, `📦 Bug in dependency`, `🧪 Bug in sample`, `❓ Possible bug`, `🚀 Feature`, `🏗️ Architecture`, `💬 Question`. When the type changes, it is replaced, never added to.
- **Where a bug lives is part of its type.** A bug in a dependency is fixed upstream, and a bug in a sample does not affect apps that use Mapsui. Users and the maintainer read both differently from a bug in Mapsui itself, so they are types rather than extra labels next to `Bug`. A suspected dependency bug stays `Possible bug` until it is confirmed.
- **Architecture is a type of its own.** Changes to the structure or public API, such as who owns the `Map`, are neither bug fixes nor new capabilities. `Refactor` was not used, because for pull requests it means no change in behaviour.
- **`UI framework:` and `OS:` are two optional groups.** `UI framework:` is the Mapsui package (MAUI, WPF, .NET for Android, …), `OS:` is where the app runs (Windows, Android, iOS, …). One group would mix up the native Android package with a MAUI app on Android. Either is set only when the problem happens there alone; most issues get neither. The device stays in the issue text. The first group started as `Platform:` and was renamed, because "platform" was also used for the operating system and is part of the name Uno Platform; the documentation already said "UI framework".
- **A few plain labels** say the state: `needs-triage`, `awaiting reply ⌛`, `can-not-reproduce`.
- **Labels, not GitHub's built-in issue types.** Those are set per organization, and labels match the pull request scheme.
- **No area labels** (rendering, tiling, widgets) for now. With about fifty open issues the list is easy to read whole, and the triage reads the code anyway. Add them when the number of issues makes the list hard to scan.

## Consequences

- The old labels were renamed, so issues kept them; labels without open issues were deleted, which also removed them from closed issues. Every open issue has exactly one type. About 430 closed issues have none and are left as they are.
- `duplicate` and `wontfix` are replaced by GitHub's close reasons.
- `help-wanted` was dropped later in December 2026: it had been tried and never brought in pull requests.
- `design discussion` was dropped at the same time. It was meant for discussing designs with users, was hardly used for that any more, and on the roadmap it served as a list of candidates for version 6. The `6.0` milestone is that list; a design that needs input from users gets a GitHub discussion.
- The `triage` skill proposes the type and, where it applies, a UI framework or OS, and keeps one type per issue.
