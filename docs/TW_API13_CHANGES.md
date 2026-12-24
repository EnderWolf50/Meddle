# Meddle.Plugin Taiwan API 13 maintenance

## Lineage

- Upstream: <https://github.com/PassiveModding/Meddle> (remote `upstream`, branch `main`). Fork: <https://github.com/EnderWolf50/Meddle> (remote `origin`, branch `api13`).
- Base: `002959938daf99a969096e7b247beedf1d039adc`, 2025-12-09, "Update repo.json for v0.1.46". It is tag `v0.1.46` (`3f997e6a8f8ca307b96324eaf4f81f79ad94eccc`) plus upstream's `repo.json` update; the source is identical.
- API boundary: the next upstream code commit, `41cd69fc4d954e164f58243f1644676ec6aebc82` (2025-12-16, "Package bump & net 10 init"), has the base as its parent and moves both projects from `net9.0-windows` to `net10.0-windows`. The base uses `Dalamud.NET.Sdk/13.1.0`. No step back was required.
- Reference: <https://github.com/ffxiv-tc-port/Meddle> (remote `reference`, branch `tc-7.30`), tip `8535a7d`, one squashed commit on `v0.1.46`; it ships 7.30.0.6. It changes no signature and no `[FieldOffset]`. Everything in it is skipped:
  - Interface translation (ours is separate, see Changes), manifest text, version and SDK version (13.1.0 to 13.0.0; 13.1.0 builds here).
  - Behaviour changes: the material parameter tab hidden by default, the layout overlay, decals and environment light off by default, layout parsing throttled and disabled after five failures, the material window closed on zone change, the update window hidden on a new install.
  - Guards against bugs that upstream has on every client: characters kept across frames, texture cache locking, undisposed bitmaps, unreadable textures skipped, bounds on structure sizes.
  - The game folder taken from the process path instead of the working directory. The Taiwan client's working directory is its `game` folder (read from the running process, 2026-12-24), which is what the base needs.
- Submodules: none.

## Changes

Behaviour is the upstream base's; the one change to the source is the interface language.

- Traditional Chinese (Taiwan) interface: `Meddle/Meddle.Plugin/Loc.cs` (from the home repo's `scripts/zh_tw/template/Loc.cs`) loads the embedded catalog `Localization/zh-TW.json` (458 entries, `EmbeddedResource` in `Meddle.Plugin.csproj`) and translates only while Dalamud's `UiLanguage` is `tw`; any other language shows upstream's English. `Plugin.cs` calls `Loc.Init` first in the constructor and `Loc.Dispose` last on dispose. `UI/EnumLabels.cs` gives the enums shown on screen their labels, so exports, search and the saved configuration keep the enum names; `EnumExtensions.GetDescription` translates the drop-down entries, and `OriginAdjustment` gained `[Description]` attributes for it. Sentences upstream splits over `+` became single literals. `docs/zh-TW-inventory.tsv` records every string. The manifest's Punchline and Description are Chinese in `Meddle.Plugin.json`, which has no language switch. Switching the language while the plugin runs collapses open headers, and the update and debug window titles and the `/meddle` help change only when the plugin reloads.
- Kept in English: exported node, file and folder names and glTF extras, which MeddleTools reads (`UIUtil.GetCharacterName`, "Child of" in `Services/LayoutService.cs`); the layout search keywords in `Models/Layout/ParsedInstance.cs`; log messages, and so the notifications `Services/PluginLoggerProvider.cs` raises from them; `InstanceType` names of unsupported layout objects; and the developer interface (`DebugTab.cs`, `TerrainDebugTab.cs`, `MdlMaterialWindow.cs`, shader constant names).

Upstream fixed these on its newer line. They are not specific to the Taiwan client and are left out until the problem shows in game; each is the first place to look when it does:

- `733b441`: crash when changing zones with the layout tab open (mixed with 7.5 housing changes). It was committed five days after the first 7.5 update and does not say which versions crash, so the base may not have the bug. Of what it changes, the housing sgb reads in `Services/LayoutService.cs` (`ParseTerritoryFurniture`) run only in housing areas.
- `4bbf355`, `8517830`, `04a8ffd`: crashes during texture export.
- `48949bc`: game folder resolved from the process path.

## Build and package

`$DALAMUD_HOME` (machine-local environment variable) points at the Taiwan Dalamud API 13 injector directory. Upstream sets the version only in CI from the release tag, so the build passes it.

```bash
dotnet restore Meddle/Meddle.Plugin/Meddle.Plugin.csproj --locked-mode "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
dotnet build Meddle/Meddle.Plugin/Meddle.Plugin.csproj -c Release --no-restore "-p:DalamudLibPath=$DALAMUD_HOME/" -p:Version=0.1.46 -p:AssemblyVersion=0.1.46 -p:FileVersion=0.1.46 --nologo
```

Last verified build: 2026-12-24, with the Traditional Chinese interface:

- `DalamudApiLevel`: 13.
- `AssemblyVersion`: 0.1.46.0 in the DLL. 0.1.46.1, published, is the base's source without the interface translation; 0.1.46.2 adds it.
- Package: `Meddle/Meddle.Plugin/bin/Release/Meddle.Plugin/latest.zip`.

Signature scan against the Taiwan executable: none missing. The only live one is `HumanCreateDeformerSig` in `Services/PbdHooks.cs`; it matches once, on a function taking the human and the slot, as the hook declares. `ResourceHooks.cs` and `DtorHooks.cs` are commented out upstream.

## Runtime verification

Confirmed in game on 2026-12-24 with 0.1.46.1, from the log and the exported files:

- The plugin loads and logs no error.
- A character export writes a glTF with 41 meshes, its texture cache and finite vertices.
- Teleporting to another zone with the layout tab open did not crash (reported by the user, one try).
- A 30-second animation export writes the actor and its weapons, all keyframes finite.
- Both exports render correctly in Blender 5.3.1 with MeddleTools `013647b`: every material maps, and the motion plays on the character with identical rest poses.
- The layout tab lists nearby objects and lights (reported by the user).

"Transform contains zero or near-zero scale" is upstream's own warning, one per bone read. `Models/Transform.cs` exports a bone scaled below 1e-6 at scale 1, on upstream's newest line too, so a bone hidden in game by shrinking it comes out at normal size.

Pending in the Taiwan client:

- The layout tab in houses, and its terrain, decals and exports. Its structures in `Models/Structs` use fixed offsets that the scan does not cover.
- Entering and leaving a housing ward and a house with the layout tab open (see `733b441` above).
- Traditional Chinese interface, 0.1.46.2: with Dalamud's language set to `tw`, the main window's tabs, the character, animation, layout and options tabs and the export popup show Chinese, and the save dialogs still open and write files with the right extension; after switching to English, the same places show upstream's English.

## Rebase policy

Do not fast-forward `api13` across `41cd69f`; the base is its parent, so no newer upstream revision stays on API 13. Review and backport later upstream fixes individually.
