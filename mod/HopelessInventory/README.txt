Hopeless Inventory v0.7.0 by David Mulkey (Hopeless Engineering)
Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.

Block: "Inventory Manager" (large and small grid). Build one on the ship or base. Everything is ON by default.
One manager works per construct (rotors, pistons, hinges); a second one shows STANDBY.

What it does (the server does the work; every move uses the game's own conveyor check):
- SORT: items go to cargo containers whose name has a tag: [Ore] [Ice] [Ingot] [Component] [Tool] [Ammo]
  [Bottle] [Misc] (plural also works: [Ingots]). Ice goes to [Ore] if there is no [Ice] box; bottles go to
  [Tool] if there is no [Bottle] box. Taken from: untagged cargo, connectors, drills, grinders, assembler
  and refinery outputs. [Lock] in a name = never touched.
- QUOTAS: keeps the stock in [Quotas] (Custom Data) by queueing the assemblers. At most QueueBatch of one item
  at a time, split over the assemblers that can make it. [NoAuto] on an assembler = left alone.
- REFINERIES: keeps each refinery input RefineryFill % full with ore from cargo; the ore you have the least
  ingots of goes first (or the [OrePriority] list), and is moved to the front of the input.
- REACTORS: keeps ReactorFuelLarge / ReactorFuelSmall kg of uranium in each reactor; not enough uranium is
  shared out.
- LEDGER (0.2.0): a record of every move and assembler order (time, item, amount, from, to; the last 300),
  and IN / OUT per item: each scan compares the ship's stock with the last one, so a rise is IN (made, mined,
  ground) and a fall is OUT (used, welded, removed). Moves inside the ship are never counted. Rates are per
  hour over the last hour; "lasts" = stock / net use (uranium too). Saved with the world (world storage file
  ledger_<block id>.txt, written by the server on each save). In multiplayer, clients see IN/OUT from the
  moment they joined; the event list is kept by the server. Chat "/hinv ledger" lists the last 10 events.
- SCREENS: the manager's own screen and every screen named [Inventory] show INVENTORY / QUOTAS / PRODUCTION /
  LEDGER (they rotate; put STOCK, QUOTAS, PRODUCTION or LEDGER in the name to keep one page; [Inventory:2] =
  surface 2).

v0.3.0
- INGOT CHECK: quotas only queue what the ingots in stock can make (blueprint inputs / assembler efficiency;
  ingots promised to queued orders are kept back). QUOTAS page: "WAITING Motor: needs 140 Nickel Ingot".
- ICE: each O2/H2 generator kept IceFill % full of ice. AMMO: each gun kept AmmoFill % full of the ammo
  it takes that the ship has most of. BOTTLES: bottles below full go into a generator or tank to refill,
  full ones come back to [Bottle] (else [Tool]). NOTE: the mod switches ON "auto-refill bottles" on the
  generator or tank it puts a bottle in (measured: they refill only with it on); the log says when.
- GRAVEL: its own [Gravel] box (else [Ingot]). Cargo above GravelEject % full: gravel goes into connectors
  named [Eject] with throw-out on. Only connectors you name [Eject] are ever used.
- ALERTS: lights named [Alert] go red and blink, sound blocks named [Alert] play once, for: cargo above
  CargoAlert %, uranium lasts less than FuelAlertHours, an empty reactor, a quota waiting for ingots.
  The screens show a red alert line.
- FIND: chat "/hinv find <text>" lists every box that holds that item.
- BLOCK: own model, a rugged laptop (large grid: scaled to fill the block; small grid: 1/5 size).

v0.4.0
- DOCKED SHIPS (by connector, yours or your faction's): ore, ice and gravel come off them into base cargo
  (UNLOAD). A ship with a [Load] list in any block's Custom Data, e.g.
      [Load]
      SteelPlate=200
      Ingot/Uranium=50
  is topped up from base cargo (RESTOCK); nothing is taken back if it has more. Items in a ship's [Load]
  list are never unloaded from it. [NoUnload] on either docking connector = do not unload that ship.
  [Lock] boxes on the ship are not touched. The ship is not counted in the base stock.
- BUILD LIST: parts that working projectors still need (every block left, armor blocks too) count as a
  floor for the quotas: keep = the larger of your quota and the build need. [NoAuto] on a projector = left
  out. PRODUCTION page: "BUILD LIST 412 blocks left...".
- DISASSEMBLY: only when [Max] (Custom Data) has lines, e.g. SteelPlate=20000, AND one assembler is named
  [Disassemble]. Stock above [Max] (never below the quota or build need) is moved into that assembler
  and queued to take apart; the ingots come back to cargo by sorting. The assembler is switched to
  disassembly mode only when its own queue is empty. No [Max] lines = nothing happens.

v0.5.0
- TOUCH: aim at the manager's own screen and left-click (reach TouchReach, default 10 m): page tabs
  INV / QUOTA / PROD / LEDGER (the page stays) / AUTO (pages rotate again), and - / + on each QUOTAS row
  (hold to repeat; steps 5 / 25 / 100 / 1000). A quota click is sent to the server, which checks terminal
  access and writes the [Quotas] line in Custom Data. While you aim at the screen your tool buttons, toolbar
  wheel and zoom are off (on again when you look away). The page you pick is for your screen view only.
- MULTIPLAYER LEDGER: the server sends each manager's ledger page to every client (about every 8 s), so
  clients see the server's IN/OUT rates and event list, not only what they saw since joining.

v0.6.0
- LOCKER: name a cargo box [Locker] and put a list in its Custom Data:
      [Locker]
      SteelPlate=20
      OxygenContainerObject/OxygenBottle=1
      [Locker:David]
      Ingot/Uranium=5
  The box is kept stocked from cargo (the most any list asks). A player within LockerReach m (default 4)
  who has access gets their list topped up in their own inventory. [Locker:Name] lines are for that player.
- FIND OUTLINE: "/hinv find <text>" also outlines each box in green and adds a GPS marker (60 s, your view only).
- CONVEYORS: every ~50 s the mod asks the game which blocks with an inventory can reach each other. Blocks off
  the main network: PLAN page, red alert line, and "/hinv conveyors" outlines them in red with GPS markers.
- PLAN page (new): what the projectors still need in parts, the ingots for them, and the ore to mine
  ("MINE: Iron Ore 25 t"). The ore uses your best refinery's yield (measured: blueprint x MaterialEfficiency x
  Effectiveness upgrades).
- GAS: hydrogen and oxygen tank levels and how long they last (PLAN page); alert below GasAlert % (20).
- WELDER FEED: a docked ship with a working projector gets the parts its blueprint still needs (with RESTOCK).
- POWER GUARD: battery charge below PowerLow % (15) switches OFF the refineries and assemblers (not [NoAuto],
  not [Disassemble]). They come on again at PowerResume % (30). NOTE: while it is off, nothing is refined
  or made, and quotas wait. Only the blocks the mod switched off are switched on again; the list survives a
  save. PowerGuard=false turns it off.
- GRAPH page (new): stock of uranium, gas and the busiest items, a point a minute over the last hour; < > to
  change the item by touch.
- EXPORT: "/hinv export" writes ledger_<block id>.csv (events, then IN / OUT per hour and how long stock lasts)
  in the world's Storage folder. On a multiplayer client it holds that machine's own ledger.
- BALANCE: boxes with the same tag are kept equally full (within 5 %).
- Pages are now INVENTORY / QUOTAS / PRODUCTION / LEDGER / PLAN / GRAPH. Put PLAN or GRAPH in a screen's name to keep one.

v0.7.0
- TERMINAL: every setting is an on/off box or a slider in the manager's terminal (K menu). Quotas: a list with
  "Quota -", "Quota +", "Urgent on / off", and "Add quota" (type an item name). They write Custom Data for you.
- URGENT QUOTAS: Motor=50! in [Quotas] (or "Urgent on / off"). Urgent items are planned first (ingots go to them
  first) and go to the FRONT of the assembler queue.
- REQUEST: chat "/hinv get 50 steel plate". The nearest manager you have access to (within 1 km) sends it to the
  nearest box named [Pickup], or into your own inventory if you stand at a [Locker]. No number = 1.
- BASES page: your other bases and ships with a working manager, if they are in two-way radio range (each side's
  biggest broadcasting antenna covers the distance) or laser-linked. Relays are not followed. Look only.
- ICE SAVER: O2/H2 generators are switched OFF when every gas that has tanks is at IceSaverHigh % (95), and ON again
  when one is below IceSaverLow % (60). Only the generators the mod switched off are switched on again (kept over a save).
  NOTE: while they are off they make no gas and do not refill bottles; the tanks do that.
- STATS page: each refinery and assembler, most waiting first: busy %, waiting % (on, has work, not making),
  and what it made per hour (measured from its output inventory); refineries also show the ore per hour.
- SHIP PROFILES: in the manager's Custom Data, [Profile:Miner] with lines like Ingot/Uranium=20. A ship docked to a
  base connector named "Dock 1 [Miner]" gets that list (with its own [Load] list and welder feed).
- TRASH: a [Trash] list in the manager's Custom Data (one item per line, e.g. Ore/Scrap). Those items always go out
  through [Eject] connectors.
- HUD ALERTS: a new alert shows on your screen and in chat, if you have access and are within HudAlertRange m (2000).
- SHIFT REPORT: every ReportMinutes (60) in chat, and on "/hinv report": made, mined and used per hour, and what
  runs out first.
- LIFE SUPPORT: medical rooms and survival kits are checked: working (power), and oxygen in tanks or from a working
  generator. PLAN page line; alerts "LIFE SUPPORT: ...". Measured: medical rooms have no inventory, so there is
  nothing to stock in them; they take gas through the conveyors. Medkits and powerkits go in a [Locker] list.
- Pages: INVENTORY / QUOTAS / PRODUCTION / LEDGER / PLAN / GRAPH / BASES / STATS.

Settings: the manager's Custom Data. It writes every setting the first time. DockedShips=false: ships docked
by connector are not sorted (they may belong to someone else); set it true to include them.

Probes: the block's detail panel (terminal), the screen footer, chat "/hinv" (counts for sort, quotas, unload,
load, disassembly, touch and network), log lines "[HopelessInventory]".

Settings added since v0.2 (all ON by default): Ice, Ammo, Bottles, Gravel, Alerts, Unload, Restock, BuildList,
Disassemble, Touch, Locker, WelderFeed, PowerGuard, Balance, Gas, Request, Bases, IceSaver, Stats, Trash, HudAlerts,
Report, LifeSupport; numbers IceFill 50, AmmoFill 50, GravelEject 90,
CargoAlert 90, FuelAlertHours 1, TouchReach 10, LockerReach 4, PowerLow 15, PowerResume 30, GasAlert 20, IceSaverHigh 95, IceSaverLow 60,
HudAlertRange 2000, ReportMinutes 60.
Chat: /hinv, /hinv ledger, /hinv find <text>, /hinv conveyors, /hinv export, /hinv get <n> <item>, /hinv report.
