---
title: Building Mapsui
description: What you need to build Mapsui from source, where the required SDKs and workloads are defined, and how to fix the known build environment errors.
---

# Building Mapsui

Building Mapsui from source is harder than building most .NET projects. Mapsui supports many UI frameworks and platforms: MAUI, Uno Platform (including WebAssembly), Avalonia, Blazor, WPF, WinUI, Windows Forms, Eto, .NET for Android and .NET for iOS. Each of them brings its own target frameworks, .NET workloads and platform SDKs.

You do not need all of them. Build the part you work on, and let CI build the rest.

!!! warning "SDKs and workloads are machine-wide"

    .NET SDKs, workloads, the Android SDK, Java and Xcode are installed for the whole machine. Installing or updating something for one platform can change or break the build of another platform, and of your other projects. Before you install or update, check what is already installed with `dotnet --info` and `dotnet workload list`.

## Cloning

A full clone downloads the whole history, including every past version of the rendering reference images, and is about 650 MB. For a smaller and faster clone, leave out the contents of old file versions; Git downloads them only when a command needs them:

```powershell
git clone --filter=blob:none https://github.com/Mapsui/Mapsui.git
```

## Start small

Most work needs only the core libraries and the tests. They need the .NET SDK and no workloads.

- Build or test one project directly, for example `dotnet test Tests/Mapsui.Tests`. This also builds the projects it references.
- `Mapsui.Tests.slnf` contains the core libraries and all test projects. One of them, `Mapsui.UI.Maui.Tests`, targets Windows and needs the MAUI workload.
- The other solution filters (`Mapsui.*.slnf` in the repository root) each cover one UI framework, for example `Mapsui.Wpf.slnf` or `Mapsui.Avalonia.slnf`.
- `Mapsui.slnx` contains everything. It builds only on a Windows machine with all workloads installed.

## Keeping the solution filters complete

A solution filter must list every project that its projects reference, directly or through another project. That includes a shared project (`.shproj`) when one of its projects imports the `.projitems` file of that shared project. A missing shared project breaks no build, but its files are then missing from Solution Explorer. Visual Studio loads only the listed projects. When a referenced project is not listed, the restore in Visual Studio fails with "Unable to find project information for ..." (NU1105). `dotnet build` and `dotnet restore` follow the references anyway, so the CI builds of the filters do not notice it.

When you add a project, or add a `ProjectReference` to an existing project:

- Add a new project to `Mapsui.slnx`, and to every solution filter that should show it.
- Add the referenced project to every solution filter that lists a project that now needs it. A reference from a widely used project, such as `Mapsui.Samples.Common`, affects almost all filters.
- Run the test that checks this. It names the filter, the missing project and the line to add:

```powershell
dotnet test Tests/Mapsui.Tests --filter "FullyQualifiedName~SolutionFilterTests"
```

The test (`Tests/Mapsui.Tests/Solution/SolutionFilterTests.cs`) runs in CI with the other tests of `Mapsui.Tests`. It reads the project files as XML and does not run MSBuild, so it needs no workloads. This is what it does not see:

- A `ProjectReference` with a property or a wildcard in its path. The test fails on one and asks for a plain relative path.
- A reference that an SDK or a NuGet package adds.
- Whether a condition holds. Every `ProjectReference` counts, also one that applies to a single target framework.
- A filter that leaves out a project you wanted in it, when nothing in the filter references that project.

## Where the required setup is defined

This page does not list version numbers, because they change. These files are the source of truth:

| File | What it defines |
|---|---|
| `global.json` | The .NET SDK feature band, and the version of `Uno.Sdk`. `rollForward` is `latestPatch`: a newer patch of the same feature band is accepted, an SDK from another feature band is not. |
| `.github/workflows/dotnet.yml` | The setup that builds and tests every pull request on Linux, macOS and Windows: the SDK versions, the `dotnet workload install` line, and the Java, Android SDK and Xcode versions. |
| `.github/workflows/dotnet-docs.yml` | The setup that builds this website, including the Blazor and Uno WebAssembly samples. |
| The `TargetFrameworks` in each project file | Which .NET version and platform a project targets. |

CI runs these workflows on every pull request, so they describe a setup that works. When your local setup fails, compare it with the workflow job for your operating system.

Besides the SDK from `global.json`, the workflows install older .NET SDKs. They provide the runtimes for projects that target an older .NET version, such as the test projects.

## What each platform needs

| Platform | Projects | What it needs |
|---|---|---|
| Core libraries and tests | `Mapsui`, `Mapsui.Nts`, `Mapsui.Tiling`, `Mapsui.Rendering.Skia`, `Tests/` | The .NET SDK. The runtime for the target framework of the test projects. |
| Avalonia (desktop), Eto | `Mapsui.UI.Avalonia12`, `Mapsui.UI.Eto` | The .NET SDK. The Avalonia Android, iOS and browser samples need the workloads of those platforms. |
| Blazor | `Mapsui.UI.Blazor`, `Samples/Mapsui.Samples.Blazor` | The .NET SDK. CI builds the WebAssembly sample with the `wasm-tools` workloads installed. |
| WPF, Windows Forms, WinUI | `Mapsui.UI.Wpf`, `Mapsui.UI.WindowsForms`, `Mapsui.UI.WinUI` | Windows. |
| Android | `Mapsui.UI.Android`, `Samples/Mapsui.Samples.Droid` | The `android` workload, the Android SDK and a Java SDK. |
| iOS | `Mapsui.UI.iOS`, `Samples/Mapsui.Samples.iOS` | The `ios` workload. A Mac with the Xcode version that the workload expects to build the app. |
| MAUI | `Mapsui.UI.Maui`, `Samples/Mapsui.Samples.Maui` | The MAUI workloads, plus everything Android needs. The sample also targets iOS and Mac Catalyst (not on Linux) and Windows (only on Windows). |
| Uno Platform | `Mapsui.UI.Uno.WinUI`, `Samples/Mapsui.Samples.UnoPlatform` | `Uno.Sdk`, which NuGet restores in the version from `global.json`. The sample targets Android, iOS, WebAssembly and desktop, so it needs the `android`, `ios` and `wasm-tools` workloads. |

Setting the MSBuild property or environment variable `MapsuiSkipAndroid=true` removes the Android target from projects that target several platforms. The macOS CI job uses it. See `Directory.Build.targets`.

## Known build errors

### The SDK version from global.json is not installed

`dotnet` reports that a compatible .NET SDK was not found.

- Install the SDK feature band that `global.json` asks for. Do not change `global.json`.
- Without admin rights, install it for your user only with Microsoft's [dotnet-install script](https://learn.microsoft.com/dotnet/core/tools/dotnet-install-script), for example into `~/.dotnet`. This also leaves the machine-wide installation untouched.

### A workload is missing (NETSDK1147, NETSDK1139)

Without the .NET workloads, the Uno and MAUI projects fail right away, during restore or at the start of the build:

- `NETSDK1147`: "To build this project, the following workloads must be installed: ...".
- `NETSDK1139`: "The target platform identifier browserwasm was not recognized".

The fix:

- Run `dotnet workload restore` on the project or solution filter you build, or run the `dotnet workload install` line from the workflow job for your operating system.
- A machine-wide SDK needs an elevated (administrator or `sudo`) terminal for this.
- Workloads belong to one SDK feature band. After you install a new SDK, install the workloads again.

Building one target framework does not avoid this. `dotnet build -f net10.0-browserwasm` on the Uno sample still restores all its target frameworks, so it still asks for the `android` and `ios` workloads. Do not pass `-p:TargetFrameworks=net10.0-browserwasm` to get around it: a global property also reaches the referenced Mapsui projects, which then fail with `NETSDK1139`.

To build one target of the Uno sample without the other workloads, change `<TargetFrameworks>` in `Samples/Mapsui.Samples.UnoPlatform/Mapsui.Samples.UnoPlatform.csproj` to only that target, for example `net10.0-browserwasm` or `net10.0-desktop`. Unlike the command-line property, this does not reach the referenced projects. Put the line back before you commit.

If you cannot or do not want to install the workloads, build the projects that do not need them and let CI build the others. Say so in your pull request.

### The test host cannot find a runtime

A test run fails because the framework that the tests target is not found. This happens with an SDK installed for your user only (for example in `~/.dotnet`): it brings its own runtime, but not the older runtime that the test projects target.

- Install that runtime next to the user-level SDK, or
- run the user-level `dotnet` with the environment variable `DOTNET_ROOT` set to the machine-wide installation (on Windows `C:\Program Files\dotnet`), so that the test host finds the runtimes there.

### dotnet format reports ENDOFLINE

`.editorconfig` and `.gitattributes` require LF line endings. `dotnet format whitespace` reports a file with CRLF line endings as `ENDOFLINE`.

- Save new files with LF. Editors and scripts on Windows often write CRLF.
- An `ENDOFLINE` report on a file you did not change comes from your local checkout, not from your change. Only the files you changed matter.

### The Uno WebAssembly AOT build

The Uno sample is compiled ahead of time for WebAssembly only when you pass `-p:MapsuiUnoAot=true`. This needs the `wasm-tools` workload and takes much longer than a normal build. Only the nightly and manual runs of the Build Website workflow (`dotnet-docs.yml`) do it, so a problem in the AOT build does not show up in a pull request.

## Running the Uno WebAssembly sample locally

Publish the sample and serve its `wwwroot` folder with any static web server:

```powershell
dotnet publish -c Release -f net10.0-browserwasm Samples/Mapsui.Samples.UnoPlatform/Mapsui.Samples.UnoPlatform.csproj -o $env:TEMP/mapsui-uno -p:MapsuiUnoAot=false
```

The output folder is outside the repository, so it does not show up as untracked files.

Like any build of the Uno sample, this needs the `android` and `ios` workloads besides `wasm-tools`, or a `<TargetFrameworks>` reduced to `net10.0-browserwasm`; see *A workload is missing* above. With the reduced line, a Debug build is enough: serve `bin/Debug/net10.0-browserwasm/wwwroot` in the project folder directly. A desktop build runs as `bin/Debug/net10.0-desktop/Mapsui.Samples.UnoPlatform.exe` in the same folder.

The URL selects the sample, for example `#category=VecTiles&sample=VecTiles`. The sample reads it only at startup: changing the part after `#` in a running page does nothing until you reload.

## Running the WinUI sample without MSIX packaging

The WinUI sample's only launch profile deploys it as an MSIX package, so `dotnet run` does not start it. Build it unpackaged instead:

```powershell
dotnet build Samples/Mapsui.Samples.WinUI/Mapsui.Samples.WinUI/Mapsui.Samples.WinUI.csproj -p:Platform=x64 -p:WindowsPackageType=None
```

Then start `Mapsui.Samples.WinUI.exe` from `bin/x64/Debug/<target framework>/win10-x64/` in the project folder. The target framework is the one in the project file, for example `net9.0-windows10.0.19041.0`.

## Add what you find

This page starts from the problems we have run into. If you hit a build environment problem that is not listed, add it here with its fix.
