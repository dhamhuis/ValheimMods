# ValheimMods

Valheim mods by Hoose: focused BepInEx plugins that make everyday adventures a little smoother.

## Mods

| Mod | Purpose |
| --- | --- |
| [AutoRepair](AutoRepair/README.md) | Repairs eligible inventory equipment when you interact with a crafting station. |
| [WorldClock](WorldClock/README.md) | Displays configurable Valheim world time in a local HUD label. |
| [ServerAliases](ServerAliases/README.md) | Gives Join Game server favorites friendly local labels while retaining their host and port. |
| [CraftFromStorage](CraftFromStorage/README.md) | Crafts and upgrades at non-food stations using accessible storage near the player (20 m by default, configurable). |
| [BuildFromStorage](BuildFromStorage/README.md) | Builds with the Hammer using accessible nearby storage (20 m by default, configurable). |
| [FarmFromStorage](FarmFromStorage/README.md) | Plants Cultivator crops and saplings using accessible nearby storage (20 m by default, configurable). |
| [CookFromStorage](CookFromStorage/README.md) | Prepares food-station recipes and supplies cooking racks/ovens and Fermenters from nearby accessible storage. |
| [SupplyFromStorage](SupplyFromStorage/README.md) | Supplies one accepted fuel or processing input from nearby accessible storage per machine E interaction. |

CookFromStorage and SupplyFromStorage are separate plugins: cooking ingredients and Fermenter bases belong to CookFromStorage; machine fuel and Smelter processing inputs belong to SupplyFromStorage.

If you enjoy these mods and would ever like to support my work, [I'm on Ko-fi](https://ko-fi.com/hoose_builds). Thanks for using them!

## Download and install

Each mod's `dist/` folder contains its prepared DLL and, where available, a versioned ZIP:

- [AutoRepair downloads](AutoRepair/dist/)
- [WorldClock downloads](WorldClock/dist/)
- [ServerAliases downloads](ServerAliases/dist/)
- [CraftFromStorage downloads](CraftFromStorage/dist/)
- [BuildFromStorage downloads](BuildFromStorage/dist/)
- [FarmFromStorage downloads](FarmFromStorage/dist/)
- [CookFromStorage downloads](CookFromStorage/dist/)
- [SupplyFromStorage downloads](SupplyFromStorage/dist/)

Install with BepInExPack_Valheim using the mod's installation instructions. Mods that use shared runtime helpers include `ValheimMods.Common.dll` alongside their plugin. Distribution files represent the last prepared build, not necessarily every subsequent source or artwork edit.

## Development

[ValheimMods.sln](ValheimMods.sln) contains the mod projects and the reusable [ValheimMods.Common](ValheimMods.Common/src/) runtime library. Each mod keeps source in `src/`, command wrappers in `scripts/`, and its player-facing package files in `Thunderstore/`. Shared build and packaging tools live in the root `scripts/` folder.

See the [build, deployment, and packaging guide](docs/Development.md) for prerequisites, commands, and testing. Packaging creates a local ZIP; it does not publish a release.

Repository-wide [C# coding standards and AI instructions](AGENTS.md) apply to source and tests.

The [mod API reference](docs/reference/README.md) maps supporting libraries and verified API usage. Agents consult its index before discovery and maintain relevant findings during normal work; see the [API discovery skill](.github/skills/valheim-api-discovery/SKILL.md) for investigating gaps.

## Artwork

The [background panel](assets/icons/valheim-panel.svg) and [carved-wood frame](assets/icons/valheim-wood-frame.svg) are shared across mod icons: the panel is the first layer and the frame the last. Each mod owns its composition, such as [AutoRepair's icon source](AutoRepair/assets/icon.svg), and its 256x256 package PNG.

## License

Unless otherwise noted, original materials in this repository are licensed under the [MIT License](LICENSE). This does not grant rights to Valheim or other third-party names, trademarks, or materials.