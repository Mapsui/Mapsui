---
name: create-release
description: Prepare and start a Mapsui release — propose the version and branch, check the pull request labels and release notes, start the Release workflow, and report the result. Load when the maintainer asks to make, prepare or publish a release.
---

# Create a release

The Release workflow does the release; `docs/general/markdown/releasing.md` describes it. This skill prepares it and starts it. Use the `gh` CLI for GitHub operations.

**Never approve the release.** The approval on the run page is the maintainer's decision, also when the `gh` login in use could give it. Do not create the tag, push packages or create the GitHub release in another way either.

## Steps

1. **Version and branch.** Run `git fetch --tags origin`. Use the version the maintainer gives. Otherwise propose one with the rules under "Work out the next release" in `.agents/skills/status/SKILL.md`. The branch is `main`, unless it is a patch release.
2. **Check.** Run `./Scripts/CheckRelease.ps1 -Version <version> -Commit origin/<branch>` with PowerShell 7. It only reads.
   - For a pull request without a type label, propose one from the table in `.agents/skills/create-pull-request/SKILL.md`. Change labels only after the maintainer agrees.
   - Point out pull requests that change only `Mapsui.Experimental*` projects but lack the `☢️ Experimental` label, and labelled ones that also change a stable package.
   - Point out pull requests whose title prefix does not match their category, and breaking changes (`!`) that do not fit the version.
3. **CI.** Check the newest completed Build run on the branch: `gh run list --branch <branch> --workflow dotnet.yml --limit 5`. Report a failure before going on.
4. **Confirm.** Show the version, the branch, the commit and the pull requests by category, and ask whether to start the release. Skip the question only when the maintainer already named this version and asked to start it.
5. **Start.** `gh workflow run dotnet-release-nugets.yml --ref <branch> -f version=<version> -f publish=true`. Use `publish=false` for only a check and a build.
6. **Hand over.** Give the maintainer the link to the run, and say that it waits for their approval once the build is done.
7. **Report.** After the approval, confirm that the run succeeded, that `gh release view <version>` shows the release, and that the version is listed in `https://api.nuget.org/v3-flatcontainer/mapsui/index.json`. That list can lag a few minutes.
