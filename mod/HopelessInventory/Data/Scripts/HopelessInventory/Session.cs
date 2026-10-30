// Hopeless Inventory -- Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.
//
// Registry of manager blocks, the chat probe ("/hinv" prints every manager this machine knows), touch ticks and
// the multiplayer messages: Q quota click (client -> server), G tool switch-off (client -> server),
// L ledger page (server -> clients, every 5 manager cycles, about 8 s).
using System;
using System.Collections.Generic;
using System.Text;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.ModAPI;

namespace HopelessInventory
{
    [MySessionComponentDescriptor(MyUpdateOrder.BeforeSimulation)]
    public class Session : MySessionComponentBase
    {
        static readonly List<InventoryManager> s_all = new List<InventoryManager>();
        public static bool IsServer = true;
        public static List<InventoryManager> All { get { return s_all; } }
        public const char MsgQuota = 'Q', MsgGuard = 'G', MsgLedger = 'L';
        static int s_tick; public static int Sent, Received, BadPackets;
        static bool s_net;

        public override void LoadData()
        {
            IsServer = MyAPIGateway.Multiplayer == null || MyAPIGateway.Multiplayer.IsServer;
            MyAPIGateway.Utilities.MessageEnteredSender += OnChat;
            if (MyAPIGateway.Multiplayer != null) { MyAPIGateway.Multiplayer.RegisterSecureMessageHandler(Credit.Channel, OnMessage); s_net = true; }
            Credit.Log(Credit.Banner() + " loaded (" + (IsServer ? "server" : "client") + ")");
        }

        protected override void UnloadData()
        {
            try { MyAPIGateway.Utilities.MessageEnteredSender -= OnChat; } catch { }
            try { if (s_net) MyAPIGateway.Multiplayer.UnregisterSecureMessageHandler(Credit.Channel, OnMessage); } catch { }
            InvTouch.Unload();
            s_all.Clear();
        }

        /// World save: the server writes every manager's ledger into the world's storage.
        public override void SaveData()
        {
            if (!IsServer) return;
            foreach (var m in s_all) m.SaveLedger();
        }

        public override void UpdateBeforeSimulation()
        {
            s_tick++;
            try
            {
                if (IsServer) InvTouch.ServerTick(s_tick);
                if (!MyAPIGateway.Utilities.IsDedicated) InvTouch.ClientTick(s_tick, s_all);
            }
            catch (Exception e) { if (s_tick % 600 == 1) Credit.Log("touch tick error: " + e.Message); }
        }

        // ---------------- network ----------------
        static byte[] Pack(char kind, long id, string body)
        {
            var t = kind + "\n" + id + "\n" + (body ?? "");
            var b = new byte[Encoding.UTF8.GetByteCount(t)]; Encoding.UTF8.GetBytes(t, 0, t.Length, b, 0); return b;
        }

        /// Client -> server.
        public static void Send(char kind, long id, string body)
        {
            if (MyAPIGateway.Multiplayer == null || IsServer) return;
            MyAPIGateway.Multiplayer.SendMessageToServer(Credit.Channel, Pack(kind, id, body)); Sent++;
        }

        /// Server -> every client: a manager's ledger page.
        public static void SendLedger(long managerId, string wire)
        {
            if (MyAPIGateway.Multiplayer == null || !MyAPIGateway.Multiplayer.MultiplayerActive || !IsServer) return;
            MyAPIGateway.Multiplayer.SendMessageToOthers(Credit.Channel, Pack(MsgLedger, managerId, wire)); Sent++;
        }

        static void OnMessage(ushort ch, byte[] data, ulong sender, bool fromServer)
        {
            try
            {
                string t = Encoding.UTF8.GetString(data);
                int a = t.IndexOf('\n'), b = a < 0 ? -1 : t.IndexOf('\n', a + 1);
                long id; if (a != 1 || b < 0 || !long.TryParse(t.Substring(a + 1, b - a - 1), out id)) { BadPackets++; return; }
                char kind = t[0]; string body = t.Substring(b + 1);
                Received++;
                if (kind == MsgLedger && !IsServer && fromServer)
                {
                    foreach (var m in s_all) if (m.Block != null && m.Block.EntityId == id) m.RemoteLedger(body);
                    return;
                }
                if (!IsServer) return;
                long identity = MyAPIGateway.Players.TryGetIdentityId(sender);
                if (identity == 0) { BadPackets++; return; }
                if (kind == MsgGuard) InvTouch.ServerGuard(identity, body == "1", s_tick);
                else if (kind == MsgQuota)
                {
                    int n = body.IndexOf('\n'); int sign;
                    if (n < 0 || !int.TryParse(body.Substring(n + 1), out sign)) { BadPackets++; return; }
                    InvTouch.ServerEdit(identity, id, body.Substring(0, n), sign > 0 ? 1 : -1, s_all);
                }
                else BadPackets++;
            }
            catch (Exception e) { BadPackets++; Credit.Log("network message error: " + e.Message); }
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
            var parts = text.Trim().Split(new[] { ' ' }, 3, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 3 && parts[1].Equals("find", StringComparison.OrdinalIgnoreCase))
            {
                int shown = 0;
                foreach (var m in s_all)
                {
                    if (m.Block == null || !m.Active && s_all.Count > 1) continue;
                    var hits = m.Find(parts[2]);
                    MyAPIGateway.Utilities.ShowMessage("Find", (m.Block.CubeGrid.DisplayName) + ": " + hits.Count + " place(s) with '" + parts[2] + "'");
                    foreach (var h in hits) { if (shown++ >= 15) break; MyAPIGateway.Utilities.ShowMessage("Find", h); }
                }
                return;
            }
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
                + ", queued " + InventoryManager.TotalOrders + ", blocked " + InventoryManager.TotalBlocked + ", screen frames " + Screens.Frames + ", alerts " + InventoryManager.AlertsRaised
                + "; unloads " + InventoryManager.TotalUnloads + ", loads " + InventoryManager.TotalLoads + ", disassembled " + InventoryManager.TotalDisassembled);
            MyAPIGateway.Utilities.ShowMessage("Inventory", InvTouch.Stats() + "; network sent " + Sent + ", received " + Received + " (ledger pages " + InventoryManager.LedgerPackets + "), bad " + BadPackets);
            foreach (var m in s_all)
                MyAPIGateway.Utilities.ShowMessage("Inventory", (m.Block != null ? m.Block.CubeGrid.DisplayName : "?") + ": " + m.V.State + ", cycle " + m.V.Cycle + ", last moved " + m.V.Moves + ", queued " + m.V.Orders + ", blocked " + m.V.Blocked
                    + (m.Cfg.Problems.Count > 0 ? ", Custom Data problems: " + string.Join("; ", m.Cfg.Problems) : ""));
        }
    }
}
