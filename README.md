# Hopeless Inventory

Space Engineers inventory management mod by David Mulkey (Hopeless Engineering).
Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.

Build an **Inventory Manager** block. Everything is on by default:

- **Sort** cargo into containers tagged `[Ore] [Ice] [Ingot] [Component] [Tool] [Ammo] [Bottle] [Misc]` (`[Lock]` = never touched).
- **Quotas**: keep stock levels by queueing the assemblers (`[Quotas]` in the manager's Custom Data).
- **Refineries**: fed by priority (least ingots first, or `[OrePriority]`).
- **Reactors**: kept fuelled with uranium.
- **Ledger** (v0.2.0): every move and order recorded; IN / OUT per item per hour; how long stock (and uranium) lasts. Saved with the world.
- **Screens**: INVENTORY / QUOTAS / PRODUCTION / LEDGER on the manager and on screens named `[Inventory]`.
- **v0.3**: quotas check ingots first; ice, ammo and bottle supply; `[Gravel]` and `[Eject]`; `[Alert]` lights and sound; `/hinv find`; own rugged-laptop block model.
- **v0.4**: docked ships unloaded (ore, ice, gravel) and restocked from a `[Load]` list; projector build lists feed the quotas; surplus above `[Max]` disassembled in an assembler named `[Disassemble]`.
- **v0.5**: touch on the manager's screen (page tabs, - / + on quotas); the server's ledger page is sent to multiplayer clients.
- **v0.6**: `[Locker]` boxes restock players; `/hinv find` outlines boxes; conveyor fault finder (`/hinv conveyors`); PLAN page (blueprint parts, ingots and ore to mine; gas; power; conveyors); welder-ship feed; power guard; GRAPH page; `/hinv export` CSV; box balancing.
- **v0.7**: terminal controls for every setting and quota; urgent quotas (`Motor=50!`); `/hinv get` to a `[Pickup]` box; BASES page (antenna range); ice saver; STATS page; ship profiles (`[Profile:Miner]`); `[Trash]` list; HUD alerts; shift report; life support check.

Details: `mod/HopelessInventory/README.txt`. In-game test plan: `workshop/TESTPLAN.md`.

![screens](docs/screens-v0.5.0.png)

![plan and graph](docs/screens-v0.6.0.png)

![stats and bases](docs/screens-v0.7.0.png)

![block](docs/laptop-block.png)

## Layout
| Path | What |
|---|---|
| `mod/HopelessInventory/` | The mod as installed in `%AppData%\SpaceEngineers\Mods\HopelessInventory` |
| `sim/CoreTest.cs` | Off-game tests of every rule (sort, quotas, refineries, fuel, settings) |
| `sim/LedgerTest.cs` | Off-game tests of the ledger (in/out, rates, save/load) |
| `sim/V3Test.cs` ... `V7Test.cs` | Off-game tests of v0.3 - v0.7 (ingot check, unload/restock, build list, disassembly, touch, quota edits, ledger wire) |
| `model/` | Laptop block model generator (Blender-free mesh, `Build.cs` writes the .mwm with the game's own packers) |
| `tools/IlCalls.cs`, `IlBody.cs`, `Enum.cs` | Read game IL to measure behaviour (Mono.Cecil) |
| `sim/ScreenDump.cs`, `sim/raster3.py` | Screen previews rendered from the real layout code |
| `tools/make_blocks.py` | Writes the block definitions |
| `tools/WlCompile.cs` | Compiles the scripts with the game's own compiler and Mod whitelist |

## Build and test
Copy the game's `Bin64` DLLs to `bin64/` (not in the repo), then:
```
cd sim && mcs -out:CoreTest.exe $(cat mcsrefs.txt) CoreTest.cs ../mod/HopelessInventory/Data/Scripts/HopelessInventory/{Core,Credit,Layout}.cs && MONO_PATH=../bin64 mono CoreTest.exe
```
