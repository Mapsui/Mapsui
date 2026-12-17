---
title: Releasing
description: Step-by-step release procedure for Mapsui maintainers, covering versioning, NuGet publishing, and post-release tasks.
---

# Releasing

This page describes the release procedure for Mapsui maintainers. One workflow does the whole release: it checks the release notes, builds and tests the packages, waits for approval, and then creates the tag, publishes to NuGet and publishes the GitHub release.

## Step 1: Start the workflow

Go to [Actions → Release](https://github.com/Mapsui/Mapsui/actions/workflows/dotnet-release-nugets.yml) and click **Run workflow**.

- **Use workflow from**: the branch to release, `main` for a regular release or a patch branch for a patch release.
- **Version**: for example `6.2.0` or `6.2.0-beta.1`, without a leading `v`.
- **Publish**: check this to release. Leave it unchecked to only check and build, for example to review the labels in advance. No tag or release is created then.

## Step 2: Review the release notes

Open the run. After a short while its summary shows the previous version, the commit and the release notes, with each pull request in the category it will be published in.

The check fails, and lists what to fix, when:

- a pull request has no `PR type:` label, or more than one. Follow the link, correct the label and choose **Re-run failed jobs**.
- the version is not valid, already exists, or is lower than a version already released from the branch. Start a new run.
- no pull requests were merged since the previous version.

A stable release is compared with the previous stable release, a pre-release with the previous version of any kind.

If a pull request is in the wrong category, reject or cancel the run, correct the label and choose **Re-run all jobs**. The run publishes the notes as the summary shows them. A run always releases the commit it was started on, so start a new run to include a later merge.

## Step 3: Approve

When the packages are built and tested, the run waits. Click **Review deployments**, select **release** and click **Approve and deploy**. The workflow then:

1. creates the tag
2. publishes the packages to [nuget.org](https://www.nuget.org/packages?q=Mapsui)
3. publishes the GitHub release, marked as a pre-release when the version has a suffix such as `-beta.1`

A version on nuget.org can be hidden but not removed or replaced, so this step cannot be undone.

If one of these steps fails, choose **Re-run failed jobs**. Steps that were already done are skipped.

## Patch releases

For a patch release, create a branch off the tag you want to patch (e.g. `release/6.1`), cherry-pick or backport the fix, and start the workflow from that branch.

GitHub runs the workflow as it is on the selected branch. A branch off a tag older than this workflow needs `.github/workflows/dotnet-release-nugets.yml` and `Scripts/CheckRelease.ps1` from `main` first. Changes that reached the patch branch without a pull request do not appear in the release notes.

## Checking from the command line

The check also runs locally. It only reads:

```powershell
git fetch --tags origin
./Scripts/CheckRelease.ps1 -Version 6.2.0-beta.1 -Commit origin/main
```

## Settings this depends on

- The `release` [environment](https://github.com/Mapsui/Mapsui/settings/environments) in the GitHub repository lists who can approve a release.
- The Trusted Publishing policy on nuget.org names the workflow file `dotnet-release-nugets.yml`. Set its environment to `release` as well. Without that, someone with write access could publish from a branch where the approval was taken out of the workflow.
