// Hopeless Inventory -- Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.
//
// THE MANAGER BLOCK. One manager per construct does the work (the working one with the lowest entity id);
// the others show STANDBY. Every 100 frames it scans the construct; the server then runs one stage:
//   0 reactor fuel, 1 sorting, 2 refineries, 3 assembler quotas (each stage every 400 frames, about 6.7 s).
// Every move uses the game's own conveyor check (TransferItemTo checkConnection = true, measured in
// MyInventory.TransferItemsFrom: it calls CanTransferTo), so nothing moves where a conveyor could not take it.
// Screens are drawn on every machine from its own scan. Probes: the block's detail panel, the screen footer,
// and log lines "[HopelessInventory] ...".
using System;
using System.Collections.Generic;
using Sandbox.Common.ObjectBuilders;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using VRage;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;
using IngameInv = VRage.Game.ModAPI.Ingame.IMyInventory;

namespace HopelessInventory
{
    [MyEntityComponentDescriptor(typeof(MyObjectBuilder_UpgradeModule), false, "HopelessInventoryManager_Large", "HopelessInventoryManager_Small")]
    public class InventoryManager : MyGameLogicComponent
    {
        public IMyTerminalBlock Block;
        public Config Cfg = new Config();
        public readonly View V = new View();
        int m_cycle; bool m_ready; int m_errors; string m_lastErr = "";
        public bool Active;
        public Ledger L = new Ledger();
        public int LedgerBad; public string LedgerFile { get { return "ledger_" + Block.EntityId + ".txt"; } }
        /// The game clock in seconds: GameDateTime = start date + ElapsedGameTime, which the world save keeps (measured).
        public static double Now { get { return MyAPIGateway.Session.GameDateTime.Ticks / 1e7; } }
        public static int TotalMoves, TotalOrders, TotalBlocked, Reorders, ReorderFails;

        // the scan, rebuilt every cycle
        enum Kind { Cargo, Source, Refinery, Reactor }
        class Inv { public IMyInventory I; public IMyTerminalBlock B; public Kind K; public Box Box; }
        readonly List<Inv> m_inv = new List<Inv>();
        readonly List<IMyAssembler> m_asm = new List<IMyAssembler>();
        readonly List<IMyRefinery> m_ref = new List<IMyRefinery>();
        readonly List<IMyReactor> m_rea = new List<IMyReactor>();
        readonly List<IMyTerminalBlock> m_screens = new List<IMyTerminalBlock>();
        readonly Dictionary<string, double> m_stock = new Dictionary<string, double>();
        readonly Dictionary<string, double> m_queued = new Dictionary<string, double>();
        public readonly List<IMyCubeGrid> Grids = new List<IMyCubeGrid>();
        static readonly List<IMySlimBlock> s_slims = new List<IMySlimBlock>();
        static readonly List<VRage.Game.ModAPI.Ingame.MyInventoryItem> s_items = new List<VRage.Game.ModAPI.Ingame.MyInventoryItem>();
        /// The items of inv into s_items (non-allocating); keys in the same order as the game's item index.
        static List<VRage.Game.ModAPI.Ingame.MyInventoryItem> ItemsOf(IMyInventory inv) { s_items.Clear(); ((IngameInv)inv).GetItems(s_items, null); return s_items; }
        static string KeyOf(VRage.Game.ModAPI.Ingame.MyInventoryItem it) { return Items.Key(it.Type.TypeId, it.Type.SubtypeId); }

        public override void Init(MyObjectBuilder_EntityBase ob)
        {
            NeedsUpdate |= MyEntityUpdateEnum.BEFORE_NEXT_FRAME;
        }

        public override void UpdateOnceBeforeFrame()
        {
            Block = Entity as IMyTerminalBlock;
            if (Block == null || Block.CubeGrid == null || Block.CubeGrid.Physics == null) return;   // projection
            Session.Register(this);
            if (Session.IsServer) LoadLedger();
            Block.AppendingCustomInfo += Info;
            m_ready = true;
            NeedsUpdate |= MyEntityUpdateEnum.EACH_100TH_FRAME;
            Credit.Log("manager " + Id + " on '" + Block.CubeGrid.DisplayName + "' ready (" + (Session.IsServer ? "server" : "client") + ")");
        }

        public override void Close()
        {
            Session.Unregister(this);
            if (Block != null) Block.AppendingCustomInfo -= Info;
        }

        void LoadLedger()
        {
            try
            {
                if (!MyAPIGateway.Utilities.FileExistsInWorldStorage(LedgerFile, typeof(InventoryManager))) { Credit.Log("manager " + Id + ": new ledger"); return; }
                using (var r = MyAPIGateway.Utilities.ReadFileInWorldStorage(LedgerFile, typeof(InventoryManager))) L = Ledger.Load(r.ReadToEnd(), out LedgerBad);
                Credit.Log("manager " + Id + ": ledger loaded, " + L.Events.Count + " events, " + L.In.Count + "/" + L.Out.Count + " item totals" + (LedgerBad > 0 ? ", " + LedgerBad + " bad line(s) skipped" : ""));
            }
            catch (Exception e) { Credit.Log("manager " + Id + ": ledger load failed: " + e.Message); }
        }

        public void SaveLedger()
        {
            if (!Session.IsServer || Block == null) return;
            try
            {
                string t = L.Save();
                using (var w = MyAPIGateway.Utilities.WriteFileInWorldStorage(LedgerFile, typeof(InventoryManager))) w.Write(t);
                Credit.Log("manager " + Id + ": ledger saved, " + L.Events.Count + " events, " + t.Length + " chars");
            }
            catch (Exception e) { Credit.Log("manager " + Id + ": ledger save failed: " + e.Message); }
        }

        public string Id { get { return Block != null ? Block.CustomName + " [" + Block.EntityId + "]" : "?"; } }

        public override void UpdateBeforeSimulation100()
        {
            if (!m_ready) return;
            try { Cycle(); }
            catch (Exception e)
            {
                m_errors++; m_lastErr = e.Message;
                if (m_errors < 5 || m_errors % 60 == 0) Credit.Log("manager " + Id + " error " + m_errors + ": " + e);
            }
        }

        void Cycle()
        {
            m_cycle++;
            bool found;
            Cfg = Config.Parse(Block.CustomData, out found);
            if (!found && Session.IsServer)
            {
                string old = (Block.CustomData ?? "").Trim();
                Block.CustomData = (old.Length > 0 ? old + "\n\n" : "") + Config.Defaults().Write();
                Credit.Log("manager " + Id + ": wrote the default settings into Custom Data");
                Cfg = Config.Parse(Block.CustomData, out found);
            }
            long t0 = DateTime.UtcNow.Ticks;
            Scan();
            L.Observe(Now, m_stock);
            Active = Session.ActiveFor(this) == this;
            V.Cycle = m_cycle; V.State = !Block.IsWorking ? "OFF" : Active ? "ACTIVE" : "STANDBY";
            V.Note = V.State == "STANDBY" ? "another manager runs this ship" : V.State == "OFF" ? "manager off or not working" : "";
            if (Session.IsServer && Active && Block.IsWorking)
            {
                V.Moves = 0; V.Orders = 0; V.Blocked = 0;
                switch (m_cycle % 4)
                {
                    case 0: if (Cfg.Reactors) Reactors(); break;
                    case 1: if (Cfg.Sort) Sort(); break;
                    case 2: if (Cfg.Refineries) Refineries(); break;
                    case 3: if (Cfg.Quotas) Quotas(); break;
                }
            }
            FillView();
            double ms = (DateTime.UtcNow.Ticks - t0) / 10000.0;
            if (m_cycle % 60 == 1) Credit.Log("manager " + Id + " " + V.State + ": " + Grids.Count + " grid(s), " + m_inv.Count + " inventories, " + m_asm.Count + " assemblers, "
                + m_ref.Count + " refineries, " + m_rea.Count + " reactors, " + m_screens.Count + " [Inventory] screens; cycle " + ms.ToString("0.00") + " ms; totals: moved "
                + TotalMoves + ", queued " + TotalOrders + ", blocked " + TotalBlocked + ", reorders " + Reorders + "/" + ReorderFails + " failed");
            if (Cfg.Screens && !MyAPIGateway.Utilities.IsDedicated) Screens.Draw(this, m_screens, (m_cycle / 5) % Layout.Pages);
            Block.RefreshCustomInfo();
        }

        // ------------------------------------------------------------ scan
        void Scan()
        {
            m_inv.Clear(); m_asm.Clear(); m_ref.Clear(); m_rea.Clear(); m_screens.Clear(); m_stock.Clear(); m_queued.Clear(); Grids.Clear();
            MyAPIGateway.GridGroups.GetGroup(Block.CubeGrid, Cfg.DockedShips ? GridLinkTypeEnum.Physical : GridLinkTypeEnum.Mechanical, Grids);
            int id = 0;
            foreach (var g in Grids)
            {
                s_slims.Clear(); g.GetBlocks(s_slims, b => b.FatBlock is IMyTerminalBlock);
                foreach (var sl in s_slims)
                {
                    var tb = (IMyTerminalBlock)sl.FatBlock;
                    if (!Friendly(tb)) continue;
                    string name = tb.CustomName ?? "";
                    if (tb != Block && Items.Has(name, Items.ScreenTag) && tb is IMyTextSurfaceProvider) m_screens.Add(tb);
                    if (!tb.HasInventory) continue;
                    for (int i = 0; i < tb.InventoryCount; i++) Count(tb.GetInventory(i), m_stock);
                    bool locked = Items.Has(name, Items.LockTag);
                    var asm = tb as IMyAssembler;
                    if (asm != null)
                    {
                        if (asm.IsFunctional && asm.Enabled && !Items.Has(name, Items.NoAutoTag) && asm.Mode == Sandbox.ModAPI.Ingame.MyAssemblerMode.Assembly) m_asm.Add(asm);
                        CountQueue(asm);
                        if (!locked && asm.Mode == Sandbox.ModAPI.Ingame.MyAssemblerMode.Assembly) Add(ref id, tb, tb.GetInventory(1), Kind.Source, false);
                        continue;
                    }
                    var rf = tb as IMyRefinery;
                    if (rf != null)
                    {
                        if (rf.IsFunctional && rf.Enabled && !Items.Has(name, Items.NoAutoTag)) { m_ref.Add(rf); Add(ref id, tb, tb.GetInventory(0), Kind.Refinery, false); }
                        if (!locked) Add(ref id, tb, tb.GetInventory(1), Kind.Source, false);
                        continue;
                    }
                    var re = tb as IMyReactor;
                    if (re != null) { if (re.IsFunctional && !Items.Has(name, Items.NoAutoTag)) { m_rea.Add(re); Add(ref id, tb, tb.GetInventory(0), Kind.Reactor, false); } continue; }
                    if (tb is IMyCargoContainer) { Add(ref id, tb, tb.GetInventory(0), Kind.Cargo, locked); continue; }
                    if (!locked && (tb is IMyShipConnector || tb is IMyShipDrill || tb is IMyShipGrinder)) Add(ref id, tb, tb.GetInventory(0), Kind.Source, false);
                }
            }
            s_slims.Clear();
        }

        bool Friendly(IMyTerminalBlock tb)
        {
            if (tb.OwnerId == 0) return true;
            var rel = tb.GetUserRelationToOwner(Block.OwnerId);
            return rel == MyRelationsBetweenPlayerAndBlock.Owner || rel == MyRelationsBetweenPlayerAndBlock.FactionShare || rel == MyRelationsBetweenPlayerAndBlock.NoOwnership;
        }

        void Add(ref int id, IMyTerminalBlock b, IMyInventory inv, Kind k, bool locked)
        {
            if (inv == null) return;
            var box = new Box { Id = id++, Name = b.CustomName ?? "", Locked = locked, Source = k == Kind.Cargo || k == Kind.Source };
            if (k == Kind.Cargo) box.Tags.AddRange(Items.TagsOf(box.Name));
            var ii = (IngameInv)inv;
            box.Free = Math.Max(0, (double)ii.MaxVolume - (double)ii.CurrentVolume);
            Count(inv, box.Items);
            m_inv.Add(new Inv { I = inv, B = b, K = k, Box = box });
        }

        static void Count(IMyInventory inv, Dictionary<string, double> into)
        {
            if (inv == null) return;
            foreach (var it in ItemsOf(inv))
            {
                string k = KeyOf(it);
                double a; into.TryGetValue(k, out a); into[k] = a + (double)it.Amount;
            }
        }

        void CountQueue(IMyAssembler a)
        {
            foreach (var q in a.GetQueue())
            {
                var bp = q.Blueprint as MyBlueprintDefinitionBase; if (bp == null || bp.Results == null) continue;
                foreach (var r in bp.Results)
                {
                    string k = Items.Key(r.Id.TypeId.ToString(), r.Id.SubtypeName);
                    double v; m_queued.TryGetValue(k, out v); m_queued[k] = v + (double)q.Amount * (double)r.Amount;
                }
            }
        }

        List<Box> Boxes(Func<Inv, bool> f) { var l = new List<Box>(); foreach (var i in m_inv) if (f(i)) l.Add(i.Box); return l; }

        // ------------------------------------------------------------ item facts (game definitions, cached)
        static readonly Dictionary<string, double> s_vol = new Dictionary<string, double>();
        static readonly Dictionary<string, MyBlueprintDefinitionBase> s_bp = new Dictionary<string, MyBlueprintDefinitionBase>();
        static readonly Dictionary<string, MyBlueprintDefinitionBase> s_ingotBp = new Dictionary<string, MyBlueprintDefinitionBase>();

        public static bool DefId(string key, out MyDefinitionId id) { return MyDefinitionId.TryParse("MyObjectBuilder_" + key, out id); }

        public static double Vol(string key)
        {
            double v; if (s_vol.TryGetValue(key, out v)) return v;
            v = 0.001; MyDefinitionId id; MyPhysicalItemDefinition d;
            if (DefId(key, out id) && MyDefinitionManager.Static.TryGetPhysicalItemDefinition(id, out d)) v = d.Volume;
            s_vol[key] = v; return v;
        }
        static bool Whole(string key) { var c = Items.CatOf(key); return c != Cat.Ore && c != Cat.Ice && c != Cat.Ingot; }

        static MyBlueprintDefinitionBase Bp(string key)
        {
            MyBlueprintDefinitionBase bp; if (s_bp.TryGetValue(key, out bp)) return bp;
            MyDefinitionId id; bp = null;
            if (DefId(key, out id)) MyDefinitionManager.Static.TryGetBlueprintDefinitionByResultId(id, out bp);
            s_bp[key] = bp; return bp;
        }
        static MyBlueprintDefinitionBase IngotBp(string ore)
        {
            MyBlueprintDefinitionBase bp; if (s_ingotBp.TryGetValue(ore, out bp)) return bp;
            MyDefinitionId id; bp = null;
            if (DefId(ore, out id)) MyDefinitionManager.Static.TryGetIngotBlueprintDefinition(id, out bp);
            s_ingotBp[ore] = bp; return bp;
        }
        static string IngotOf(string ore)
        {
            var bp = IngotBp(ore);
            if (bp == null || bp.Results == null || bp.Results.Length == 0) return null;
            return Items.Key(bp.Results[0].Id.TypeId.ToString(), bp.Results[0].Id.SubtypeName);
        }

        // ------------------------------------------------------------ move items (conveyor check on)
        bool Do(Move m)
        {
            var src = m_inv[m.From].I; var dst = m_inv[m.To].I;
            double left = m.Amount; bool any = false;
            for (int guard = 0; guard < 8 && left > 1e-6; guard++)
            {
                var items = ItemsOf(src); int idx = -1;
                for (int i = 0; i < items.Count; i++) if (KeyOf(items[i]) == m.Key) { idx = i; break; }
                if (idx < 0) break;
                double amt = Math.Min(left, (double)items[idx].Amount);
                if (Whole(m.Key)) amt = Math.Floor(amt);
                if (amt <= 0) break;
                if (!src.TransferItemTo(dst, idx, null, true, (MyFixedPoint)amt, true)) { V.Blocked++; TotalBlocked++; break; }
                any = true; left -= amt;
            }
            if (any) { V.Moves++; TotalMoves++; }
            return any;
        }

        int Run(List<Move> moves, string what, char kind)
        {
            int ok = 0; double t = Now;
            foreach (var m in moves) if (Do(m)) { ok++; L.Add(t, kind, m.Key, m.Amount, m_inv[m.From].Box.Name, m_inv[m.To].Box.Name); }
            if (moves.Count > 0) Credit.Log("manager " + Id + " " + what + ": " + ok + " of " + moves.Count + " move(s) done" + (V.Blocked > 0 ? ", " + V.Blocked + " blocked by conveyors" : "")
                + " (first: " + Describe(moves[0]) + ")");
            return ok;
        }
        string Describe(Move m) { return m.Amount.ToString("0.##") + " " + Items.SubOf(m.Key) + " '" + m_inv[m.From].Box.Name + "' -> '" + m_inv[m.To].Box.Name + "'"; }

        // ------------------------------------------------------------ stages
        void Sort()
        {
            var boxes = Boxes(i => i.K == Kind.Cargo || i.K == Kind.Source);
            Run(Plan.Sort(boxes, Vol, Whole, 30), "sort", 'S');
        }

        void Reactors()
        {
            if (m_rea.Count == 0) return;
            var reactors = Boxes(i => i.K == Kind.Reactor);
            var cargo = Boxes(i => i.K == Kind.Cargo);
            string fuel = FuelKey(m_rea[0]);
            if (fuel == null) return;
            var target = new double[reactors.Count]; int n = 0;
            foreach (var i in m_inv) if (i.K == Kind.Reactor) target[n++] = i.B.CubeGrid.GridSizeEnum == MyCubeSize.Large ? Cfg.FuelLarge : Cfg.FuelSmall;
            Run(Plan.Fuel(fuel, reactors, target, cargo, 20), "reactor fuel", 'F');
        }

        static readonly List<VRage.Game.ModAPI.Ingame.MyItemType> s_types = new List<VRage.Game.ModAPI.Ingame.MyItemType>();
        static string FuelKey(IMyReactor r)
        {
            s_types.Clear(); ((IngameInv)r.GetInventory(0)).GetAcceptedItems(s_types, null);
            return s_types.Count > 0 ? Items.Key(s_types[0].TypeId, s_types[0].SubtypeId) : null;
        }

        void Refineries()
        {
            if (m_ref.Count == 0) return;
            var ore = new Dictionary<string, double>();
            foreach (var i in m_inv) if (i.K == Kind.Cargo && !i.Box.Locked) foreach (var kv in i.Box.Items) if (Items.TypeOf(kv.Key) == "Ore") { double a; ore.TryGetValue(kv.Key, out a); ore[kv.Key] = a + kv.Value; }
            var order = Plan.OreOrder(Cfg.OrePriority, ore, m_stock, IngotOf);
            var refs = new List<Box>(); var refInv = new List<Inv>();
            foreach (var i in m_inv) if (i.K == Kind.Refinery)
                {
                    var ii = (IngameInv)i.I;
                    i.Box.Free = Math.Max(0, (double)ii.MaxVolume * Cfg.RefineryFill / 100.0 - (double)ii.CurrentVolume);
                    refs.Add(i.Box); refInv.Add(i);
                }
            var cargo = Boxes(i => i.K == Kind.Cargo);
            Func<int, string, bool> can = (boxId, o) =>
            {
                var bp = IngotBp(o); if (bp == null) return false;
                var rf = m_inv[boxId].B as IMyRefinery; return rf != null && rf.CanUseBlueprint(bp);
            };
            Run(Plan.Refine(order, refs, cargo, can, Vol, 20), "refineries", 'R');
            // the refinery works its input from slot 0 (measured: MyRefinery.RebuildQueue walks the input in order)
            foreach (var i in refInv)
            {
                var items = ItemsOf(i.I); if (items.Count < 2) continue;
                string first = null;
                foreach (var o in order) if (can(i.Box.Id, o)) { first = o; break; }
                if (first == null) continue;
                int idx = -1;
                for (int k = 0; k < items.Count; k++) if (KeyOf(items[k]) == first) { idx = k; break; }
                if (idx <= 0) continue;
                bool ok = i.I.TransferItemTo(i.I, idx, 0, true, null, false);
                if (ok) Reorders++; else ReorderFails++;
                if (Reorders + ReorderFails <= 5) Credit.Log("manager " + Id + " refinery '" + i.Box.Name + "': " + Items.SubOf(first) + " moved to the front of the input: " + (ok ? "ok" : "FAILED"));
            }
        }

        void Quotas()
        {
            if (m_asm.Count == 0 || Cfg.Quota.Count == 0) return;
            var orders = Plan.Queue(Cfg.Quota, m_stock, m_queued, m_asm.Count, (a, key) => { var bp = Bp(key); return bp != null && m_asm[a].CanUseBlueprint(bp); }, Cfg.QueueBatch);
            int n = 0;
            foreach (var o in orders)
            {
                var bp = Bp(o.Key); double per = 1;
                foreach (var r in bp.Results) if (Items.Key(r.Id.TypeId.ToString(), r.Id.SubtypeName) == o.Key) per = Math.Max(1e-6, (double)r.Amount);
                double runs = Math.Ceiling(o.Amount / per);
                m_asm[o.Assembler].AddQueueItem(bp, (MyFixedPoint)runs);
                L.Add(Now, 'Q', o.Key, runs * per, "", m_asm[o.Assembler].CustomName);
                n++; V.Orders++; TotalOrders++;
            }
            if (n > 0) Credit.Log("manager " + Id + " quotas: " + n + " order(s) queued (first: " + orders[0].Amount + " " + Items.SubOf(orders[0].Key) + " on '" + m_asm[orders[0].Assembler].CustomName + "')");
        }

        // ------------------------------------------------------------ view (screens, detail panel)
        void FillView()
        {
            V.Ship = Block.CubeGrid.DisplayName;
            V.CargoUsed = 0; V.CargoMax = 0;
            for (int i = 0; i < 8; i++) { V.CatAmount[i] = 0; V.CatHasBox[i] = false; }
            foreach (var i in m_inv) if (i.K == Kind.Cargo)
                {
                    var ii = (IngameInv)i.I; V.CargoUsed += (double)ii.CurrentVolume; V.CargoMax += (double)ii.MaxVolume;
                    foreach (var t in i.Box.Tags) V.CatHasBox[(int)t] = true;
                }
            foreach (var kv in m_stock) V.CatAmount[(int)Items.CatOf(kv.Key)] += kv.Value;
            V.Quotas.Clear();
            foreach (var q in Cfg.Quota)
            {
                double h, qd; m_stock.TryGetValue(q.Key, out h); m_queued.TryGetValue(q.Key, out qd);
                V.Quotas.Add(new View.Row { Name = Items.SubOf(q.Key), Have = h, Target = q.Value, Queued = qd });
            }
            V.Refineries.Clear();
            foreach (var i in m_inv) if (i.K == Kind.Refinery)
                {
                    var items = ItemsOf(i.I); var ii = (IngameInv)i.I;
                    V.Refineries.Add(new View.Row { Name = i.Box.Name, Text = items.Count > 0 ? items[0].Type.SubtypeId : "", Have = (double)ii.MaxVolume > 0 ? 100.0 * (double)ii.CurrentVolume / (double)ii.MaxVolume : 0 });
                }
            V.Reactors.Clear();
            foreach (var i in m_inv) if (i.K == Kind.Reactor)
                {
                    double h = 0; foreach (var kv in i.Box.Items) h += kv.Value;
                    V.Reactors.Add(new View.Row { Name = i.Box.Name, Have = h, Target = i.B.CubeGrid.GridSizeEnum == MyCubeSize.Large ? Cfg.FuelLarge : Cfg.FuelSmall });
                }
            // ledger page
            V.Ledger.Clear(); V.Events.Clear(); V.LedgerHours = L.WindowHours; V.LedgerServer = Session.IsServer;
            foreach (var k in L.Busiest(8))
            {
                double i, o, h; L.Rate(k, out i, out o); m_stock.TryGetValue(k, out h);
                V.Ledger.Add(new View.Row { Name = Items.Display(k), Have = h, Target = i, Queued = o, Text = Layout.Hours(Ledger.Lasts(h, i, o)) });
            }
            double now = Now;
            for (int e = L.Events.Count - 1; e >= 0 && V.Events.Count < 8; e--) V.Events.Add(Layout.Ago(now - L.Events[e].T) + "  " + L.Events[e].Text());
            V.FuelLasts = "";
            if (m_rea.Count > 0)
            {
                string fk = FuelKey(m_rea[0]); double fi, fo, fh = 0;
                if (fk != null) { m_stock.TryGetValue(fk, out fh); V.FuelLasts = L.Rate(fk, out fi, out fo) ? Layout.Hours(Ledger.Lasts(fh, fi, fo)) : "measuring"; }
            }
            V.Assemblers = m_asm.Count; V.AssemblersBusy = 0; foreach (var a in m_asm) if (!a.IsQueueEmpty) V.AssemblersBusy++;
        }

        void Info(IMyTerminalBlock b, System.Text.StringBuilder sb)
        {
            sb.Append(Credit.Banner()).Append('\n');
            sb.Append("State: ").Append(V.State).Append(V.Note.Length > 0 ? " (" + V.Note + ")" : "").Append('\n');
            sb.Append("Ship: ").Append(Grids.Count).Append(" grid(s), ").Append(m_inv.Count).Append(" inventories\n");
            sb.Append("Assemblers ").Append(m_asm.Count).Append(", refineries ").Append(m_ref.Count).Append(", reactors ").Append(m_rea.Count).Append(", [Inventory] screens ").Append(m_screens.Count).Append('\n');
            sb.Append("Last cycle: moved ").Append(V.Moves).Append(", queued ").Append(V.Orders).Append(", blocked ").Append(V.Blocked).Append('\n');
            sb.Append("Features: ").Append(Cfg.Sort ? "sort " : "").Append(Cfg.Quotas ? "quotas " : "").Append(Cfg.Refineries ? "refineries " : "").Append(Cfg.Reactors ? "reactors " : "").Append(Cfg.Screens ? "screens" : "").Append('\n');
            sb.Append("Ledger: ").Append(L.Events.Count).Append(" events, ").Append(L.In.Count + L.Out.Count).Append(" item totals, rates over ").Append((L.WindowHours * 60).ToString("0")).Append(" min").Append(Session.IsServer ? "" : " (this machine only)").Append('\n');
            if (Cfg.Problems.Count > 0) sb.Append("Custom Data problems: ").Append(string.Join("; ", Cfg.Problems)).Append('\n');
            if (m_errors > 0) sb.Append("Errors: ").Append(m_errors).Append(" (last: ").Append(m_lastErr).Append(")\n");
            sb.Append("Tags: [Ore] [Ice] [Ingot] [Component] [Tool] [Ammo] [Bottle] [Misc] on cargo; [Lock] = never touched; [NoAuto] on assemblers, refineries, reactors; [Inventory] on screens.\n");
        }
    }
}
