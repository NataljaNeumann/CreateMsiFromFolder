# Copilot Instructions

## Project Guidelines
- In this repository, C# coding guidance is referenced, see instructions/coding.instructions.md when editing C# code.

## Project purpose and constraints

- This repository contains `CreateMsiFromFolder`, a C# 7.3 / .NET Framework 4.8 utility that creates or updates WiX installer projects for .NET applications.
- `CreateMsiFromFolder/Program.cs` is the generator’s source. Keep its WiX scaffolding consistent with the checked-in setup example in `CreateMsiFromFolder.Setup/Product.wxs`.
- When changing generator behavior, update both the initial generated WiX template and the generation/update logic where applicable. A change made only to the checked-in `Product.wxs` will not appear in newly generated projects.
- Preserve C# 7.3 and .NET Framework 4.8 compatibility when editing the generator.

## Generation behavior and invariants

- The generator creates the `.wixproj` only if it does not already exist. Its current template uses `WixToolset.Sdk/4.0.5`, `PlatformTarget` `x86`, `WixToolset.UI.wixext` `4.0.5`, and a project reference to the application.
- It creates the `.wxs` scaffold only if it does not already exist, then calls `GenerateWxsFileContent` on every run. That method updates the package version and adds missing files from the release directory; it may create new components and feature references for files in subdirectories.
- `GenerateWxsFileContent` relies on specific WiX identifiers and layout, including `INSTALLFOLDER`, a `DirectoryRef` for `INSTALLFOLDER`, `WindowsMenuFolder`, `WindowsMenuShortcuts`, and the application `Feature`. If renaming or moving these elements, update the generator’s XPath queries and element-generation logic too.
- The generator can make the upgrade code stable across future runs when the existing `.wxs` is retained or `--guid` is supplied. Do not casually regenerate an existing `UpgradeCode` or component GUID: these identify installed products/components and must remain stable for upgrades.
- The release directory is collected recursively. PDB files are skipped by default (`--skippdb`); executable files receive generated shortcuts. File IDs are derived from relative file paths, so preserve valid, deterministic IDs when changing that logic.

## WiX authoring decisions

- This project intentionally targets WiX 4. Keep the WiX v4 namespace (`http://wixtoolset.org/schemas/v4/wxs`) and the matching UI extension namespace (`http://wixtoolset.org/schemas/v4/wxs/ui`). Keep the SDK and UI extension versions compatible; the current template pins both to 4.0.5.
- The package is `perMachine` and targets x86. `ProgramFilesFolder` is the intended 32-bit application location. Do not switch to a 64-bit folder or platform.
- The standard folder-selection and license flow uses `<ui:WixUI Id="WixUI_InstallDir" InstallDirectory="INSTALLFOLDER" />`. The `WixUILicenseRtf` variable must point to an existing RTF file; a plain text license file is not a substitute. Keep the license path, generated project target directory, and packaged license file in sync.
- Do not replace the WiX 4 UI extension authoring with WiX 3-style unprefixed `<UIRef>` elements or raw core-namespace `<Dialog>` / `<InstallUISequence>` elements. `WixUI_FeatureTree` is an alternative that provides feature selection but does not preserve the current install-directory chooser. The current template intentionally keeps the install-directory UI.
- The template creates Start Menu and desktop shortcuts for discovered `.exe` files. Its shortcut component is separate from the executable file component; shortcut `Target` values are formatted from `[INSTALLFOLDER]` plus the relative executable path, rather than `[#FileId]`. Preserve this pattern unless the component/shortcut authoring is redesigned and validated. A `[#FileId]` target across components triggered ICE69 in the support conversation.
- The Start Menu shortcut component uses a registry value as its key path and removes the application Start Menu folder on uninstall. Keep its component and feature references coherent.
- The checked-in `Product.wxs` currently adds the install folder to the system `PATH` using an `Environment` element. The generator’s initial `.wxs` scaffold does not currently emit that element. If PATH modification is meant to be part of every newly generated template, add it to the initial WiX scaffold in `Program.cs` as well. Keep the value based on `[INSTALLFOLDER]` (never a hard-coded machine path), and preserve uninstall behavior.
