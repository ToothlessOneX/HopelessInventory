# Hopeless Inventory v0.2.0 -- in-game test plan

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
