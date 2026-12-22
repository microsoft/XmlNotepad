# .NET 10 Migration Plan

## Goal

Move XML Notepad's Windows desktop application to .NET 10 while preserving supported functionality, architecture coverage, and the existing installer/update experience where practical.

## Sequencing decision

The migration proceeds in two distinct stages:

1. Keep the current application on .NET Framework 4.8 while replacing the legacy WinForms `WebBrowser`/MSHTML implementation with WebView2-only and packaging WebView2 Runtime recovery.
2. After that work is tested and released, migrate the application to .NET 10. This plan does not include moving to .NET 11.

## Current-state findings

### Projects and build

- The main application entry point is the legacy WinForms project [`src/Application/Application.csproj`](../src/Application/Application.csproj), targeting .NET Framework 4.8.
- Its UI/control library [`src/XmlNotepad/XmlNotepad.csproj`](../src/XmlNotepad/XmlNotepad.csproj) and [`src/FontBuilder/FontBuilder.csproj`](../src/FontBuilder/FontBuilder.csproj) also target .NET Framework 4.8 and use older, non-SDK project formats.
- [`src/Model/Model.csproj`](../src/Model/Model.csproj) is SDK-style and targets `netstandard2.0`; it can remain on that target initially and be referenced from a .NET 10 Windows application.
- [`src/Model.Tests/Model.Tests.csproj`](../src/Model.Tests/Model.Tests.csproj) is SDK-style and targets `net8.0;net48`. It is not in the primary solution, although the desktop CI workflow invokes it.
- Other .NET Framework 4.8 projects include [`src/XmlStats/XmlStats.csproj`](../src/XmlStats/XmlStats.csproj), [`src/UnitTests/UnitTests.csproj`](../src/UnitTests/UnitTests.csproj), [`src/UpdateVersions/UpdateVersions.csproj`](../src/UpdateVersions/UpdateVersions.csproj), and [`src/WindowsInput/WindowsInput.csproj`](../src/WindowsInput/WindowsInput.csproj).
- The main solutions are [`src/xmlnotepad.sln`](../src/xmlnotepad.sln) and [`src/xmlnotepadsetup.sln`](../src/xmlnotepadsetup.sln); both include legacy project types and installer projects.
- The application has custom build coupling: `Application.csproj` copies `FontBuilder.dll` before build and copies `XmlStats.exe` from its Framework build output. [`src/PublishDrop.cmd`](../src/PublishDrop.cmd) stages the app output and samples.
- At assessment time (2026-12-18), the machine had .NET 10 runtimes but `dotnet --list-sdks` showed SDKs 8, 9, and 11, not 10. The repository has no `global.json`. Confirm SDK availability before implementation; this is a local observation, not a repository requirement.

### Runtime and dependencies

- The user interface is Windows Forms. A likely target for the app projects is `net10.0-windows` with WinForms enabled, subject to project conversion and package compatibility.
- [`src/XmlNotepad/XsltControl.cs`](../src/XmlNotepad/XsltControl.cs) now uses WebView2 only. The legacy WinForms `WebBrowser` fallback, browser-choice setting, and checked-in `Microsoft.mshtml.dll` COM interop assembly have been removed while the app remains on .NET Framework 4.8. The remaining WebView2 risk is runtime deployment and clean-machine recovery, tracked in Phase 0.
- Legacy projects use `packages.config`, explicit assembly references, and checked-in assembly paths. Key dependencies include Microsoft WebView2, LovettSoftware.XmlDiff, Microsoft.Xml.SgmlReader, SimpleGoogleAnalytics, Newtonsoft.Json, and Windows security/registry packages. Establish compatible package versions and migrate package references as part of SDK-style conversion.
- [`src/Application/app.config`](../src/Application/app.config) declares a .NET Framework runtime, a binding redirect, and WinForms DPI configuration. [`src/Application/Program.cs`](../src/Application/Program.cs) reads and changes the DPI configuration when `XML_NOTEPAD_DISABLE_HIGH_DPI=1`. Preserve and test that behavior rather than removing configuration mechanically.
- [`src/Model/Model.csproj`](../src/Model/Model.csproj) generates `ApiKey.cs` during build from an environment variable. CI also writes a stub API key file. Ensure the migrated build retains this behavior without committing generated secrets or API keys.
- The model and app use Windows-specific behavior, including registry-based file association and native WebView2 loader files. Test these behaviors across supported architectures.

### Distribution and CI

- Distribution currently includes ClickOnce, MSI/WiX, MSIX, and WinGet. The available installer definitions are [`src/XmlNotepadSetup/Product.wxs`](../src/XmlNotepadSetup/Product.wxs), [`src/XmlNotepadBundle/Bundle.wxs`](../src/XmlNotepadBundle/Bundle.wxs), and [`src/XmlNotepadPackage/XmlNotepadPackage.wapproj`](../src/XmlNotepadPackage/XmlNotepadPackage.wapproj).
- The WiX bundle chains the .NET Framework 4.8 installer. MSI authoring enumerates individual Framework-era binaries and config files. Both need an explicit .NET 10 deployment strategy and updated payloads.
- The MSIX project uses Desktop Bridge and references the legacy application project. Validate the project type/tooling and package manifest against the converted app.
- The app currently stages WebView2 native loader files for x86, x64, and ARM64. Preserve those assets and verify packaging for every supported architecture.
- [`.github/workflows/dotnet-desktop.yml`](../.github/workflows/dotnet-desktop.yml) restores and builds the legacy solution with NuGet/MSBuild, then invokes `dotnet test --no-build` on `Model.Tests`. Update CI to install/use the selected .NET 10 SDK, restore and build the test project before `--no-build` (or remove that flag), and keep the legacy toolchain only where still needed.
- [`.github/workflows/codeql-analysis.yml`](../.github/workflows/codeql-analysis.yml) also restores and builds the legacy solution. Update and verify its build path after project conversion.
- [`README.md`](../README.md) documents all four delivery methods; update it if the migration changes runtime prerequisites, supported platforms, or installation options.

## Decisions to make before implementation

- **Runtime deployment:** require users to install the .NET 10 Windows Desktop Runtime, or publish self-contained builds. Decide whether the same policy applies to `XmlStats.exe`.
- **Supported Windows versions and architectures:** confirm the minimum OS and whether x86, x64, and ARM64 remain supported by every distribution channel.
- **ClickOnce:** retain it, replace it, or discontinue it. Its current configuration is part of the legacy application project.
- **Project scope:** migrate only the shipped application dependency chain first, or also migrate maintenance tools and the legacy UI automation suite. Keep unrelated/release-only tools on .NET Framework unless there is a concrete need to migrate them.
- **Legacy browser:** resolved for the pre-migration stage: remove the `WebBrowser`/MSHTML path and use WebView2 only on .NET Framework 4.8. Complete the missing-runtime and preview smoke tests before starting the .NET 10 retarget.

## Recommended phased checklist

### Phase 0 — Make the legacy app WebView2-only

- [x] Keep `Application`, `XmlNotepad`, and `FontBuilder` on .NET Framework 4.8; do not retarget to .NET 10 or .NET 11 in this stage.
- [x] Remove the WinForms `WebBrowser`/MSHTML fallback, browser-choice UI/settings, and obsolete interop assembly.
- [x] Include the Evergreen Bootstrapper in application output and the MSI/MSIX packages; add conditional runtime installation to the WiX Burn bundle.
- [x] Declare the optional WebView2 external dependency for App Installer MSIX deployment while retaining app-local bootstrapper recovery for other installation paths.
- [x] Build the legacy app, MSI, Burn bundle, and MSIX; inspect the MSI/MSIX payloads for the bootstrapper.
- [ ] On clean Windows systems, verify the preview with the Runtime present and test on-demand installation when it is absent for Burn, direct MSI, App Installer MSIX, and sideloaded MSIX.
- [ ] Smoke-test first-launch recovery, installer failure/cancel paths, restart guidance, and XSLT preview initialization after Runtime installation.

### Phase 1 — Resolve scope and prerequisites

- [ ] Confirm runtime deployment model, Windows minimum, architectures, and ClickOnce decision.
- [ ] Confirm a .NET 10 SDK and the required Windows desktop build workloads/tooling are available on developer machines and CI.
- [ ] Record a baseline: current Debug/Release builds, model tests, UI tests that can run, and installer outputs.
- [ ] Inventory the app's package and assembly references and verify .NET 10-compatible assets for each dependency.
- [ ] Verify WebView2-only XSLT preview behavior and WinForms DPI behavior on .NET 10; the browser replacement itself is completed in Phase 0.

### Phase 2 — Modernize the application dependency chain

- [ ] Convert `Application`, `XmlNotepad`, and `FontBuilder` to SDK-style Windows Desktop projects targeting `net10.0-windows`.
- [ ] Replace `packages.config`, explicit NuGet `HintPath` references, and package build imports with SDK-style `PackageReference` entries.
- [ ] Replace the `FontBuilder.dll` pre-build copy with a normal project reference and preserve the `XmlStats` app payload through a supported build/publish dependency.
- [ ] Review explicit compile/resource items, generated assembly metadata, version properties, manifests, and designer resources during conversion.
- [ ] Preserve settings storage, DPI override behavior, registry/file associations, WebView2 initialization, native loader assets, command-line options, and application update behavior.
- [ ] Keep `Model` on `netstandard2.0` initially unless implementation evidence requires retargeting; verify its generated API-key build behavior.

### Phase 3 — Migrate auxiliary executable and tests

- [ ] Decide whether to migrate `XmlStats` to .NET 10 or keep it on .NET Framework and retain its runtime prerequisite.
- [ ] Extend `Model.Tests` to `net10.0` (or `net10.0-windows` only if Windows-specific APIs require it); retain `net48` only if it still provides value.
- [ ] Decide whether `UnitTests` and `WindowsInput` need to be migrated for the supported test strategy; defer the old UI automation project if it is not required for the initial app migration.
- [ ] Migrate `UpdateVersions` only if release automation requires it to run on .NET 10.

### Phase 4 — Rework publishing and installers

- [ ] Update `PublishDrop.cmd` or replace it with SDK publish/staging targets that include the complete app output and samples.
- [ ] Update MSI/WiX authoring for the selected framework-dependent or self-contained deployment model; remove obsolete Framework config/runtime files and include required .NET output.
- [ ] Update the WiX bootstrapper prerequisite or remove it if the deployment model no longer requires a runtime bootstrapper.
- [ ] Update MSIX/Desktop Bridge project integration, manifest, versioning, signing, and package architecture declarations.
- [ ] Validate ClickOnce or document its removal; update README installation guidance accordingly.
- [ ] Verify WebView2 Evergreen Runtime expectations and native loader payloads for all supported architectures.

### Phase 5 — CI, validation, and release readiness

- [ ] Update desktop CI to set up the .NET 10 SDK, restore/build the converted solution, and explicitly build the test project before running tests.
- [ ] Update CodeQL restore/build steps for the converted project graph and supported tooling.
- [ ] Build Debug and Release for the selected configurations and architectures.
- [ ] Run model tests and the selected UI/integration tests on Windows.
- [ ] Smoke-test XML open/edit/save, XSLT transforms and preview, settings migration, high-DPI behavior and override, file associations, analytics opt-out, WebView2, and `XmlStats`.
- [ ] Install, upgrade, launch, and uninstall each retained package type on a clean Windows environment matching the minimum supported OS; test with and without a preinstalled runtime if applicable.
- [ ] Update release documentation and record any intentional changes to runtime requirements or supported delivery channels.

## Main risks and acceptance criteria

1. **Legacy browser/COM:** the XSLT preview must work on the chosen .NET 10 implementation, or an approved replacement must pass equivalent functional tests.
2. **Runtime packaging:** a clean-machine install must launch without missing framework files, native WebView2 loader files, or unhandled runtime prerequisites.
3. **Architecture coverage:** each supported architecture must build, package, install, and launch with the correct native dependencies.
4. **Build reproducibility:** CI must restore and build from a clean checkout using documented SDK/tooling, then run tests without relying on untracked/generated local files.
5. **User behavior:** core editing, settings, DPI, update/install, and file-association behavior must remain intact, except for changes explicitly agreed in the decisions section.

## Progress tracking

Use the checkboxes above as the working checklist. When implementation starts, record decisions in the relevant phase before changing project files; update each checkbox as evidence is gathered or work is completed.