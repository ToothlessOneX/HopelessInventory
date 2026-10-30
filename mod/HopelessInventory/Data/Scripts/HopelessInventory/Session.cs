// Hopeless Inventory -- Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.
//
// Registry of manager blocks and the chat probe: "/hinv" prints every manager this machine knows.
using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;

namespace HopelessInventory
{
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class Session : MySessionComponentBase
    {
        static readonly List<InventoryManager> s_all = new List<InventoryManager>();
        public static bool IsServer = true;

        public override void LoadData()
        {
            IsServer = MyAPIGateway.Multiplayer == null || MyAPIGateway.Multiplayer.IsServer;
            MyAPIGateway.Utilities.MessageEnteredSender += OnChat;
            Credit.Log(Credit.Banner() + " loaded (" + (IsServer ? "server" : "client") + ")");
        }

        protected override void UnloadData()
        {
            try { MyAPIGateway.Utilities.MessageEnteredSender -= OnChat; } catch { }
            s_all.Clear();
        }

        /// World save: the server writes every manager's ledger into the world's storage.
        public override void SaveData()
        {
            if (!IsServer) return;
            foreach (var m in s_all) m.SaveLedger();
        }

        public static void Register(InventoryManager m) { if (!s_all.Contains(m)) s_all.Add(m); }
        public static void Unregister(InventoryManager m) { s_all.Remove(m); }

        /// The manager that works for m's construct: the working one with the lowest entity id.
        public static InventoryManager ActiveFor(InventoryManager m)
        {
            InventoryManager best = null;
            foreach (var o in s_all)
            {
                if (o.Block == null || o.Block.MarkedForClose || !o.Block.IsWorking) continue;
                if (o != m && !m.Grids.Contains(o.Block.CubeGrid)) continue;
                if (best == null || o.Block.EntityId < best.Block.EntityId) best = o;
            }
            return best;
        }

        void OnChat(ulong sender, string text, ref bool send)
        {
            if (text == null || !text.StartsWith("/hinv", StringComparison.OrdinalIgnoreCase)) return;
            send = false;
            if (text.Trim().EndsWith("ledger", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var m in s_all)
                {
                    double now = InventoryManager.Now;
                    MyAPIGateway.Utilities.ShowMessage("Ledger", (m.Block != null ? m.Block.CubeGrid.DisplayName : "?") + ": " + m.L.Events.Count + " events, rates over " + (m.L.WindowHours * 60).ToString("0") + " min");
                    for (int e = Math.Max(0, m.L.Events.Count - 10); e < m.L.Events.Count; e++) MyAPIGateway.Utilities.ShowMessage("Ledger", Layout.Ago(now - m.L.Events[e].T) + " ago: " + m.L.Events[e].Text());
                }
                return;
            }
            MyAPIGateway.Utilities.ShowMessage("Inventory", Credit.Banner() + ": " + s_all.Count + " manager(s) on this machine; moved " + InventoryManager.TotalMoves
                + ", queued " + InventoryManager.TotalOrders + ", blocked " + InventoryManager.TotalBlocked + ", screen frames " + Screens.Frames);
            foreach (var m in s_all)
                MyAPIGateway.Utilities.ShowMessage("Inventory", (m.Block != null ? m.Block.CubeGrid.DisplayName : "?") + ": " + m.V.State + ", cycle " + m.V.Cycle + ", last moved " + m.V.Moves + ", queued " + m.V.Orders + ", blocked " + m.V.Blocked
                    + (m.Cfg.Problems.Count > 0 ? ", Custom Data problems: " + string.Join("; ", m.Cfg.Problems) : ""));
        }
    }
}
