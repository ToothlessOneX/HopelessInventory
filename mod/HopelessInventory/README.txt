Hopeless Inventory v0.2.0 by David Mulkey (Hopeless Engineering)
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

Settings: the manager's Custom Data. It writes every setting the first time. DockedShips=false: ships docked
by connector are not sorted (they may belong to someone else); set it true to include them.

Probes: the block's detail panel (terminal), the screen footer, chat "/hinv", log lines "[HopelessInventory]".

v0.1 uses the vanilla Programmable Block model for the manager block (own model to follow).
