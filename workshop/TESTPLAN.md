# Hopeless Inventory v0.7.0 -- in-game test plan

Setup: a base with conveyors, 3+ cargo containers, 1-2 assemblers, 1-2 refineries, a reactor, an LCD.

1. Build an Inventory Manager. PASS: its screen shows INVENTORY, ACTIVE; Custom Data gets the [HopelessInventory], [Quotas], [OrePriority] sections; log "manager ... ready", "wrote the default settings".
2. Name containers "Ores [Ore]", "Ingots [Ingot]", "Parts [Component]". Put mixed items in an untagged container. PASS within ~10 s: items in their boxes; log "sort: N of N move(s) done".
3. A container not on the conveyor network with items. PASS: nothing taken from it; if it is a tagged target, footer shows "blocked by conveyors".
4. Rename one container "... [Lock]". PASS: nothing moved in or out.
5. Quotas: set Motor=20 with no motors. PASS: assemblers get Motor orders (split), log "quotas: ... order(s) queued"; no more orders once 20 are in stock + queue.
6. Refineries: iron and gold ore in cargo, less gold ingots. PASS: gold goes in first and to the front of the input; log "refinery ...: Gold moved to the front of the input: ok" (if FAILED, tell Claude).
7. Reactors: empty reactor, uranium ingots in cargo. PASS: reactor gets 50 kg (large grid) / 10 kg (small grid).
8. LCD named "Status [Inventory]". PASS: pages rotate. "Quotas [Inventory]" stays on QUOTAS.
9. A second manager on the same ship. PASS: it shows STANDBY; only one does the work.
10. Chat "/hinv". PASS: one line per manager with state and counts.
11. Custom Data: set Sort=false. PASS: sorting stops; others go on. A bad line shows under "Custom Data problems" in the detail panel.

## v0.2.0 ledger
12. Let the base run 3+ minutes with an assembler working. PASS: the LEDGER page lists items with IN/h and OUT/h (e.g. steel plates IN, iron ingots OUT); "measuring" before 2 minutes.
13. Sort something. PASS: RECENT shows "sorted N <item> <from> > <to>"; "/hinv ledger" lists it.
14. Reactor running with uranium in cargo, 10+ minutes. PASS: "URANIUM LASTS ...h" on the LEDGER page.
15. Save the world, quit, load. PASS: log "ledger saved, N events" then "ledger loaded, N events"; RECENT keeps the old events; the reload adds no big OUT.
16. Detail panel shows "Ledger: N events, ... item totals, rates over M min".

## v0.3.0
17. Quota Motor=50 with 1000 iron and 50 nickel ingots. PASS: 10 motors queued, QUOTAS page "WAITING Motor: needs ... Nickel Ingot", red alert line "QUOTA WAITING".
18. O2/H2 generator, ice in cargo. PASS: generator gets ice to IceFill %; RECENT "ice ...".
19. Gatling turret, ammo in cargo. PASS: turret gets ammo; RECENT "ammo ...".
20. Half-empty O2 bottle in cargo. PASS: it goes into a generator or tank, log "auto-refill switched on" if it was off; full bottle comes back to [Bottle] / [Tool].
21. Box "[Gravel]" and gravel in cargo. PASS: gravel goes there. Fill cargo above 90 %, connector "Dump [Eject]". PASS: gravel goes into it, throw-out on, RECENT "gravel out".
22. Light "Lamp [Alert]" and sound block "Horn [Alert]". Fill cargo above 90 %. PASS: lamp red and blinking, horn plays once, log "ALERT: CARGO ...". Empty some cargo. PASS: lamp off, log "alerts cleared".
23. Chat "/hinv find steel". PASS: a line per box with steel plates.
24. The block looks like the rugged laptop; its screen is on the lid (large and small grid).

## v0.4.0
25. Dock a small ship (connector) with iron ore and ice in its cargo. PASS within ~10 s: ore and ice in base cargo; PRODUCTION "DOCKED <ship> unloaded ..."; RECENT "unloaded ..."; log "unload '<ship>'".
26. Name the ship's or the base's docking connector "... [NoUnload]". PASS: nothing comes off.
27. On the ship, a block's Custom Data: [Load] / SteelPlate=200 / Ingot/Uranium=50. PASS: ship cargo gets 200 plates and 50 kg uranium; with too little in base: "load list short: ..." in yellow.
28. A ship owned by an enemy docked. PASS: nothing taken, nothing given.
29. Projector with a blueprint (some armor, some functional blocks). PASS: PRODUCTION "BUILD LIST N blocks left"; QUOTAS lists the parts (e.g. SteelPlate keep = the need); assemblers queue them. Rename projector "... [NoAuto]": build list gone.
30. [Max] SteelPlate=100 with 300 plates and an assembler "Recycler [Disassemble]". PASS: it switches to disassembly, 200 plates go in and are queued, ingots come back to cargo; PRODUCTION "DISASSEMBLY ...". Quota SteelPlate=250: only 50 go.
31. Delete the [Max] lines. PASS: no disassembly.

## v0.5.0
32. Stand 2-5 m in front of the manager, look at its screen. PASS: a small cross follows your aim; tabs INV QUOTA PROD LEDGER AUTO at the top right; log "touch: first aim on ...".
33. Click QUOTA. PASS: the screen stays on QUOTAS. Click AUTO: pages rotate again.
34. On QUOTAS click + on a row. PASS: footer "<item> +N (sent)", the keep number goes up within ~2 s, Custom Data [Quotas] line changed. Hold +: it repeats.
35. With a welder in hand, aim at the screen and click. PASS: the welder does not fire; look away: it works again.
36. Another player without access to the block clicks +. PASS: no change; server log "quota edit refused".
37. Multiplayer: join a server that has run 10+ minutes. PASS: LEDGER page RECENT has the server's events at once (not "(kept by the server)"); "/hinv" shows "ledger pages N" growing.

## v0.6.0
38. Cargo box "Gear [Locker]", Custom Data: [Locker] / SteelPlate=20 / [Locker:<your name>] / Ingot/Uranium=5. PASS within ~10 s: the box fills with 20 plates and 5 kg uranium from cargo; walk within 4 m: your inventory gets them; RECENT "locker ..."; log "locker '...' -> <name>". Walk away: nothing more.
39. "/hinv find steel". PASS: green outlines and GPS markers on the boxes with plates; they go after 60 s.
40. Cut a conveyor to one cargo box. PASS within ~1 min: PLAN "CONVEYORS 1 cut off: <name>", red alert "CONVEYORS: 1 block(s) cut off"; "/hinv conveyors" outlines it red. Fix it: back to "all N blocks on one network".
41. Projector with a blueprint, few ingots. PASS: PLAN shows parts short, ingots short and "MINE: ... Ore ..."; add refinery yield modules: the ore number goes down.
42. Hydrogen and oxygen tanks. PASS: PLAN GAS rows with %; after 2+ minutes "lasts ...". Empty O2 below 20 %: alert "OXYGEN 18%".
43. Dock a welder ship with a projector (blueprint of a ship) and no [Load] list. PASS: its cargo gets the parts the blueprint needs; PRODUCTION "DOCKED ... loaded ... (welder feed)".
44. Batteries only (no reactor), drain below 15 %. PASS: refineries and assemblers switch off, alert "POWER LOW", log "POWER GUARD". Charge to 30 %: they switch on again, log "switched on again". Save while off, reload, charge: they still come on.
45. GRAPH page after 5+ minutes. PASS: a line for uranium (and gas, busiest items); touch < > changes the item.
46. "/hinv export". PASS: chat names the file; it is in the world's Storage folder and opens in a spreadsheet.
47. Two "Ore A [Ore]" / "Ore B [Ore]" boxes, all ore in A. PASS: within ~20 s both are about equally full; it stops moving.

## v0.7.0
48. K menu on the manager. PASS: under "Hopeless Inventory": a quota list, Quota - / + / Urgent / Add, then an on/off box or slider per setting. Untick "Sort": Custom Data shows Sort=false; sorting stops. Move a slider: the number changes in Custom Data.
49. Pick Motor in the list, "Urgent on / off". PASS: Custom Data Motor=...!; the list shows "!"; with other orders queued, the motor order goes in at the front of the assembler queue.
50. Type "thrust" in Add quota, press Add. PASS: Thrust=5 in [Quotas]; notice "Quota added".
51. Box "Drop [Pickup]" near you. Chat "/hinv get 20 steel". PASS: 20 steel plates in that box; chat "sent 20 SteelPlate to 'Drop [Pickup]' (N m)". At a [Locker]: they go into your inventory. Multiplayer client: the answer comes from the server.
52. A second base with a manager and an antenna, both antennas broadcasting with range over the distance. PASS: BASES shows it with distance, cargo, stock. Turn one antenna's range down below the distance: it goes away.
53. Tanks above 95 %. PASS: generators switch off, log "ice saver ... generator(s) off", PLAN "ice saver: ...". Use gas until below 60 %: they come on again.
54. STATS page after 3+ minutes with refineries working. PASS: busy %, waiting %, "... Iron Ingot/h (ore .../h)". A refinery with no ore shows 0 % busy.
55. [Profile:Miner] / Ingot/Uranium=20 in the manager's Custom Data; base connector "Dock [Miner]"; dock a ship there. PASS: it gets 20 kg uranium.
56. [Trash] / Ore/Scrap and a connector "Out [Eject]". Put scrap in cargo. PASS: it goes out through the connector; RECENT "trash out ...".
57. Make an alert happen (e.g. fill cargo). PASS: a red notice on screen and a chat line, once per alert.
58. "/hinv report". PASS: 5 chat lines (made, mined, used per hour, runs out first). Set ReportMinutes=1: one comes each game minute.
59. Medical room with its power off. PASS: PLAN LIFE SUPPORT "not working (Medical Room)", alert "LIFE SUPPORT: ...".
