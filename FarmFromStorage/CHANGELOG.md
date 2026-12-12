# Changelog

## 1.0.2

- Ship the updated shared `ValheimMods.Common.dll` (1.0.1). Update every storage mod together so each folder has the same copy. No FarmFromStorage behavior changes.

## 1.0.1

- Fix nearby chests being ignored on multiplayer servers when another player's game was holding them. FarmFromStorage now takes over idle chests when you plant, so there's no need to open and close them first; chests someone has open are never touched.
- Ship the updated shared `ValheimMods.Common.dll`. Update every storage mod together so each folder has the same copy.

## 1.0.0

- Plant anything available in the Cultivator menu using materials from nearby accessible, closed, locally owned storage.
- Use player inventory first, then storage in nearest-first order, with a configurable 1-100 meter radius (20 meters by default).
- Show inventory and nearby storage counts below each Cultivator requirement, with missing-material feedback accounting for both.
- Preserve vanilla discovery, placement restrictions, tool costs and no-cost modes.