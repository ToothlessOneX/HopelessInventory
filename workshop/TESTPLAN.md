# Hopeless Inventory v0.5.0 -- in-game test plan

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
