# Changelog

## 1.0.3

- Ship the updated shared `ValheimMods.Common.dll` (1.0.1). Update every storage mod together so each folder has the same copy. No BuildFromStorage behavior changes.

## 1.0.2

- Fix nearby chests being ignored on multiplayer servers when another player's game was holding them. BuildFromStorage now takes over idle chests when you build, so there's no need to open and close them first; chests someone has open are never touched.
- Ship the updated shared `ValheimMods.Common.dll`. Update every storage mod together so each folder has the same copy.

## 1.0.1

- Show inventory and nearby storage counts below each Hammer build requirement, with missing-material feedback accounting for both.
- Keep Hammer and farming radius settings separate; use matching current common DLLs beside companion plugins.
- Fix 1.0.0 also supplying Cultivator planting and other placement tools from storage; BuildFromStorage now handles only the Hammer, and farming from storage requires FarmFromStorage.

## 1.0.0

- Add Hammer building with materials from nearby, closed storage owned by the local client.
- Keep inventory-first consumption, nearby-storage ordering, access permissions and vanilla placement checks.
- Add a configurable player-centered storage radius (1-100 m, default 20 m).