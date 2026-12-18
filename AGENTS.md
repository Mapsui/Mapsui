# Mapsui agent guide

`AGENTS.md` is the repository's vendor-neutral agent entrypoint. Treat the material under `.agents/` as the canonical source for agent guidance. Do not create or maintain a second, vendor-specific set of project rules.

## Start here

1. Read `.agents/instructions/repository.md` before analysing or changing the project.
2. Before making code changes, assess validation using the policy below. Load the `checklist` skill only when the assessment selects a partial or full checklist.
3. For changes in either Skia renderer, also read `.agents/instructions/richtextkit.instructions.md`.
4. Building Mapsui is unusually hard because of its many platforms, workloads and platform SDKs. When a build or restore fails on SDKs, workloads or platform tools, read `docs/general/markdown/building-mapsui.md` before trying fixes.
5. Before opening a pull request, read `.agents/skills/create-pull-request/SKILL.md`. It owns the title prefix, the matching `PR type:` label, and the tool to use.

## Validation assessment

For every code change, choose one validation level before editing and reassess it after editing:

- **Relevant tests only:** use when the change is small and isolated and one obvious test project, class, or method covers it. Do not load the checklist skill.
- **Partial checklist:** use when several targeted builds, tests, or reviews are needed. Load `.agents/skills/checklist/SKILL.md` and select the relevant checks.
- **Full checklist:** use for broad, high-risk, cross-platform, dependency, build, release, or pre-PR changes, or when the user asks for exhaustive validation. Load `.agents/skills/checklist/SKILL.md` and run every required full check, including Android builds.

Documentation-only and agent-tooling-only changes normally need relevant structural checks rather than the checklist skill. State the chosen level, why it is sufficient, and the checks actually run.

## Process improvements

After every finished change, at any validation level and also for documentation-only and agent-tooling-only changes, look back at what slowed the work down and end your report with a `## Process improvements` section. Follow the *Process improvements* section of `.agents/skills/checklist/SKILL.md`; when the checklist skill is not otherwise selected, read only that section.

## Mockups

Design mockups — landing pages, UI concepts, visual explorations — belong in the `mockups/` folder in the repository root. Do not build them in a cloud workspace, a scratch directory, or an embedded preview: they are reviewed by opening the file locally in a browser.

- One standalone HTML file per mockup, at the root of `mockups/`, opening directly from disk with no build step and no local server.
- Images and other assets go in `mockups/assets/`, referenced by relative paths.
- Add each new mockup to `mockups/index.html`.
- Mockups are not published; `docs/` is what gets deployed to mapsui.com.

See `mockups/README.md` for the current set and the conventions in full.

## Working agreement

- Do not edit files unless the user asks for a change. A question or a discussion gets analysis, not edits.
- Git and GitHub actions need the user's explicit permission; see *Git and GitHub actions* below.
- Keep changes focused, respect `.editorconfig`, and run the validation that is appropriate to the change.
- Treat `docs/` as the source of truth for product and architecture details; agent material should link to it rather than duplicate it.
- Plans and other working documents go in `plans/` (`todo/`, `done/`); decisions go in `docs/decisions/`. See `plans/README.md`.

## Git and GitHub actions

These actions need the user's explicit permission, given in chat:

- creating or switching branches;
- committing;
- pushing;
- opening a pull request;
- merging a pull request;
- rewriting pushed history: force push, rebase, or amending a pushed commit;
- deleting branches, local or remote;
- creating tags or releases;
- posting to GitHub as the user: comments, reviews, and closing or reopening issues and pull requests.

Read requests sensibly, not rigidly:

- One request can grant several actions: "commit and open a PR" allows both.
- A request also covers the steps it cannot be done without. Opening a pull request includes creating the branch it needs and pushing it.
- It covers nothing beyond that. "Commit" does not include pushing, and "open a PR" does not include committing uncommitted work: ask, or say what was left out.
- Permission holds for the request it was given in, not for later work in the session.
- Diagnosing a problem, CI failures included, means reporting findings and proposing a fix, not applying, committing, or pushing it.

## Compatibility entrypoints

`CLAUDE.md`, `GEMINI.md`, and `.github/copilot-instructions.md` are small compatibility entrypoints. They deliberately point here so each tool follows the same guidance. Codex discovers this file directly.

See `.agents/README.md` for the layout and ownership rules.
