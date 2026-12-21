---
title: Shrink the repository by removing old binary history
status: active
date: 2026-12-18
---

# Shrink the repository by removing old binary history

## Progress

- 2026-12-18: `gh-pages` deleted on GitHub. mapsui.com and mapsui.com/v4 still load. A backup is kept on the maintainer's machine as `.temp/gh-pages-2026-12-18.bundle` in the main checkout (9.1 GB, tip `697b9a4b`), and a scheduled reminder on 2027-01-29 asks whether to delete it.
- Reference-image rules and the failed-only update script: merged in pull request #3465.
- The `git clone --filter=blob:none` tip is in `docs/general/markdown/building-mapsui.md`.

## Summary

- A fresh `git clone` of Mapsui downloads about **4.3 GB**. About **93% of that is the old `gh-pages` branch**, not the test images or the sqlite caches.
- `gh-pages` is no longer used: the website has been deployed as a workflow artifact since the end of June 2026, and the v4 site is frozen in a release asset. Deleting that one branch brings a fresh clone down to about **650 MB** and **changes no commit hash on `main`**.
- The whole history of `main` is about 640 MB. Rewriting it to drop old reference images, old sqlite caches and long-deleted binaries would save at most about **470 MB** more (650 MB to roughly 180 MB), at the price of new hashes for nearly every commit and all 198 release tags.
- Recommendation: delete `gh-pages` now; do not rewrite `main`; keep growth low with the plain-file cache plan and the existing rule to commit only reference images that really changed.

## What was measured

Measured on 2026-12-18 against `github.com/Mapsui/Mapsui`. Sizes are what Git stores compressed (the pack), in MiB, written as MB.

### Clone sizes

| How you clone | Size on disk (bare) |
|---|---|
| `git clone` (all branches, the default) | 4,407 MB (4.3 GB), 26 minutes on this connection |
| `git clone --single-branch --branch main` | 650 MB |
| `git clone --depth 1` (latest commit only) | 179 MB |
| `git clone --filter=blob:none` (history without file contents) | 13 MB, plus about 160 MB for the files of the commit you check out |

GitHub itself reports the same 4.3 GB. The maintainer's own clone holds the same objects in 9.0 GB, because a local pack is compressed less well than the one GitHub sends.

### Where the history sits

Figures from the local pack, so read them as proportions.

| Part | Stored size | Share |
|---|---|---|
| `gh-pages` branch (173 commits, November 2025 to June 2026) | 8,643 MB | 93% |
| `main`, all 14,269 commits since 2010 | 627 MB | 7% |
| Every other branch and all 199 tags together | about 3 MB | 0% |

### What is in `gh-pages`

- It holds the published website: the Blazor WebAssembly samples (`v5/samples/_framework`) with `.wasm`, `.gz` and `.br` files.
- Each of the 86 deployments committed a complete new build, about 325 MB of files that are already compressed and so cannot be stored as differences.
- `v5/samples/_framework` alone is 8,474 MB of the 8,643 MB.
- The branch was already reset once ("Reset gh-pages history - keep current state only", 2025-11-10) and grew back to this size in under eight months.
- Nothing reads it any more. GitHub Pages is set to build from a workflow (`dotnet-docs.yml` uploads an artifact), and the v4 site comes from the release asset `pages-v4-frozen-2026-07-26`. The last commit on the branch is from 2026-06-29.

### What is in the history of `main`

| Path | Stored, all versions | Of which no longer in the current tree | Versions |
|---|---|---|---|
| `Tests/Mapsui.Rendering.Skia.Tests/Resources/Images/OriginalRegression/` (reference images) | 330 MB | 253 MB | 529 versions of 168 images, 3.1 each on average |
| `.../Resources/Images/Regression/` and `.../Images/Original/` (folders deleted long ago) | 90 MB | 90 MB | 207 files |
| `.../Resources/Cache/*.sqlite` | 36 MB | 33 MB | 85 versions of 12 files |
| `dotnetcli/`, `.nuget/`, `Tools/NuGet/`, `libs/` (a committed .NET SDK and tools, deleted) | about 47 MB | about 47 MB | |
| `Samples/Mapsui.Samples.Common/GeoData/` (mbtiles, shapefiles) | 54 MB | under 1 MB | hardly ever rewritten |
| All source code (`.cs`, 28,121 versions) | 11 MB | | |
| **Total `main`** | **639 MB** | **468 MB** | |

Top offenders on `main`:

- Reference images most costly in history: `LineStringSample` (5 versions, 16 MB), `WfsSample` (7, 14 MB), `PerformanceWidgetSample` (8, 12 MB), `SingleCalloutSample` (9, 11 MB). Most rewritten: `ShapefileTileSample` (13 versions).
- The reference-image folder was changed in 162 commits: 72 in 2023, 36 in 2024, 19 in 2025, 12 in 2026. The trend is already down.
- Sqlite caches: `OpenStreetMap.sqlite` has 14 versions, 104 MB uncompressed but only 22 MB stored, because Git stores later versions as differences. The caches cost far less history than their 21 MB working size suggests.

Growth of `main`: 523 MB at the end of 2024, 605 MB at the end of 2025, 637 MB now. That is 82 MB in 2025 and 32 MB in 2026.

## What Git allows

### Deleting a whole branch: allowed, no hashes change

`gh-pages` shares no commit with `main` (it is an orphan branch). Deleting it removes its commits from what a clone downloads and touches nothing else. This is the case that matters here.

### Removing old versions of files inside `main`: only by rewriting history

- A commit's hash is computed from its files and from its parent's hash. Remove a file from an old commit and that commit gets a new hash, and so does every commit after it.
- It is **not possible** to keep the existing commit hashes and drop only the file contents on the server. The closest thing is on the client side: a partial clone (`--filter=blob:none`) keeps every hash and simply does not download old contents until they are needed.
- The tool is `git filter-repo`. The reference images go back to October 2016, so a rewrite gives new hashes to roughly the last 10,800 commits and to 198 of the 199 tags.

### What an old checkout looks like after such a rewrite

- The source code of every old commit is intact and builds as before.
- The removed files are simply absent. In an old checkout the rendering regression tests report "Inconclusive" (no reference image) instead of pass or fail, and tests that need a sqlite cache go to the live server or fail.
- So `git bisect` on a rendering bug loses its reference images for the dropped versions.

### Consequences of rewriting `main` for this project

- **Open pull requests** (4 now, all from branches in this repository): each must be rebased onto the new history, or closed and reopened.
- **Forks** (355): they keep the old history. A pull request from a fork that was not re-synced shows thousands of unrelated commits, and merging one brings the whole old history back.
- **Tags and releases** (199 tags): must be rewritten and force-pushed. GitHub releases follow their tag name, but anyone who already fetched the tags keeps the old ones until they force-fetch.
- **NuGet packages already published**: they embed the commit hash for source stepping (`PublishRepositoryUrl` is on). Those hashes would no longer be in the repository; stepping into Mapsui source from an old package breaks once GitHub cleans up.
- **Release branches** (`develop/4.1`, `develop/4.1-9sdk`): rewritten along with `main`.
- **Links to commits** in issues, pull requests and release notes: keep working for an unknown time with a banner that the commit belongs to no branch, then may die.
- **Contributors' clones**: everyone must clone again or hard-reset. One push of an old branch puts the old objects back.
- **GitHub keeps the old objects.** It has 1,733 `refs/pull/*` references that only GitHub can change, and it runs its cleanup on its own schedule. Fresh clones get smaller at once, but the old commits stay reachable by hash until GitHub Support runs a cleanup on request.

## Alternatives compared

| Option | Effect on a fresh clone | Cost |
|---|---|---|
| **Delete the `gh-pages` branch** | 4.3 GB to about 650 MB | One command. No hash changes. Existing clones shrink after `git fetch --prune` and `git gc --prune=now`. |
| Do nothing, advise smaller clones | `--single-branch`: 650 MB. `--filter=blob:none`: about 175 MB. `--depth 1`: 179 MB | Only helps people who read the advice. CI needs nothing: every workflow already checks out with `filter: tree:0`. |
| Stop growth going forward | None now; `main` grows by 30 to 80 MB a year today | Plain files instead of sqlite (see [generic HTTP caching](../done/generic-http-caching-for-samples-and-tests.md)) stops whole-file rewrites, worth a few MB a year. Reference images are the larger part: keep committing only images that changed. Lossless PNG recompression could help but was not measured. |
| Move reference images to a separate repository or submodule | None for existing history; `main` stops growing by about 60 MB a year | Every rendering change becomes two pull requests and a submodule bump. High friction for contributors, small gain. |
| One-time rewrite of `main` | 650 MB to about 180 to 230 MB | Everything under *Consequences of rewriting `main` for this project* above. |
| Git LFS | Similar to the rewrite, and needs the same rewrite to move old files | Rejected earlier on cost; listed for completeness. |

Savings of a `main` rewrite per candidate (upper bounds, estimated from the stored size of each file version):

- Old versions of reference images: about 253 MB.
- The two deleted image folders: about 90 MB.
- Deleted SDK and tool binaries: about 47 MB.
- Old sqlite cache versions: about 33 MB.
- Everything no longer in the current tree, source included: 468 MB.

## Recommendation

1. **Delete the `gh-pages` branch.** It gives 93% of the possible gain for no disruption.
   - Before deleting: keep a backup outside GitHub (`git bundle create gh-pages.bundle origin/gh-pages`, about the size of the branch), so it can be pushed back if something unexpected depended on it.
   - `.github/pages-v4-snapshot.md` names commit `697b9a4b` on `gh-pages` as the source of the frozen v4 site. That is a record of origin only; the workflow verifies the release asset by its SHA-256 and never reads the branch. Add a line to that file saying the branch was deleted.
   - GitHub Pages still lists `gh-pages` as its source branch, but the build type is "workflow", so the setting is unused. Check the Pages settings page once after deleting.
   - Ask people with existing clones to run `git fetch --prune` followed by `git gc --prune=now`.
   - No request to GitHub Support is needed. New clones are small the moment the branch is gone. GitHub collects the unreachable objects itself, on no published schedule, so the 4.3 GB size it reports drops some time later. Forks that still have their own `gh-pages` keep those objects alive in GitHub's shared storage regardless, so a Support request would not achieve more. Such a request is only worth it for sensitive data that must disappear for certain.
2. **Do not rewrite `main`.** It would save about 470 MB once, against broken hashes for every release, 355 forks and published packages. At the current growth of 30 to 80 MB a year the question can be asked again in a few years.
3. **Keep growth low**: carry out the plain-file cache plan, and follow the reference-image rules (a passing test never gets a new reference image; the update script copies only failed and new images). Those rules are in the regression-tests skill and in `docs/general/markdown/rendering-tests.md`.
4. **Add one sentence to the build documentation**: contributors who want a small clone can use `git clone --filter=blob:none`.

## Questions for the maintainer

- **Is roughly 650 MB for a full clone acceptable?** That is the size after `gh-pages` is gone. Only if it is not does a rewrite of `main` come into view, with new hashes for all tags and breakage for forks and published packages.
