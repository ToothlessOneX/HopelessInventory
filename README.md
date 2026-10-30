# Hopeless Inventory

Space Engineers inventory management mod by David Mulkey (Hopeless Engineering).
Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.

Build an **Inventory Manager** block. Everything is on by default:

- **Sort** cargo into containers tagged `[Ore] [Ice] [Ingot] [Component] [Tool] [Ammo] [Bottle] [Misc]` (`[Lock]` = never touched).
- **Quotas**: keep stock levels by queueing the assemblers (`[Quotas]` in the manager's Custom Data).
- **Refineries**: fed by priority (least ingots first, or `[OrePriority]`).
- **Reactors**: kept fuelled with uranium.
- **Screens**: INVENTORY / QUOTAS / PRODUCTION on the manager and on screens named `[Inventory]`.

Details: `mod/HopelessInventory/README.txt`. In-game test plan: `workshop/TESTPLAN.md`.

![screens](docs/screens-v0.1.0.png)

## Layout
| Path | What |
|---|---|
| `mod/HopelessInventory/` | The mod as installed in `%AppData%\SpaceEngineers\Mods\HopelessInventory` |
| `sim/CoreTest.cs` | Off-game tests of every rule (sort, quotas, refineries, fuel, settings) |
| `sim/ScreenDump.cs`, `sim/raster3.py` | Screen previews rendered from the real layout code |
| `tools/make_blocks.py` | Writes the block definitions |
| `tools/WlCompile.cs` | Compiles the scripts with the game's own compiler and Mod whitelist |

## Build and test
Copy the game's `Bin64` DLLs to `bin64/` (not in the repo), then:
```
cd sim && mcs -out:CoreTest.exe $(cat mcsrefs.txt) CoreTest.cs ../mod/HopelessInventory/Data/Scripts/HopelessInventory/{Core,Credit,Layout}.cs && MONO_PATH=../bin64 mono CoreTest.exe
```
