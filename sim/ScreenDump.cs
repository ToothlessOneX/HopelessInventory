// Hopeless Inventory -- writes the screen sprites from the real Layout code; raster3.py turns them into PNGs.
using System; using System.Linq; using System.IO; using System.Collections.Generic; using System.Globalization; using VRageMath; using VRage.Game.GUI.TextPanel; using HopelessInventory;
class S {
  static CultureInfo inv = CultureInfo.InvariantCulture;
  static void Dump(string name, View v, RectangleF vp, int page, TouchUi ui = null) {
    var list = new List<MySprite>(); Layout.Build(v, vp, page, list, ui);
    using (var f = new StreamWriter(name + ".sprites")) foreach (var s in list) {
      var col = s.Color ?? Color.White;
      f.WriteLine(string.Join("\t", s.Type.ToString(), (s.Data ?? "").Replace("\t", " "), (s.Position.Value.X - vp.X).ToString(inv), (s.Position.Value.Y - vp.Y).ToString(inv),
        (s.Size.HasValue ? s.Size.Value.X : 0).ToString(inv), (s.Size.HasValue ? s.Size.Value.Y : 0).ToString(inv), col.R + "," + col.G + "," + col.B + "," + col.A, s.Alignment.ToString(), s.RotationOrScale.ToString(inv)));
    }
    Console.WriteLine(name + ": " + list.Count + " sprites");
  }
  static void Main() {
    var v = new View { Ship = "Hopeless Base", State = "ACTIVE", CargoUsed = 61.4, CargoMax = 84.4, Assemblers = 4, AssemblersBusy = 3, Moves = 12, Orders = 3, Cycle = 128 };
    double[] amt = { 48200, 3100, 22150, 6840, 9, 340, 6, 2, 5400 }; bool[] has = { true, false, true, true, true, true, false, false, true };
    for (int i = 0; i < amt.Length; i++) { v.CatAmount[i] = amt[i]; v.CatHasBox[i] = has[i]; }
    string[] q = { "SteelPlate", "InteriorPlate", "Construction", "Computer", "MetalGrid", "Motor", "LargeTube", "SmallTube", "Display", "BulletproofGlass", "PowerCell", "Girder" };
    double[] have = { 1240, 120, 512, 88, 200, 40, 100, 310, 12, 100, 50, 0 }, tgt = { 1000, 300, 500, 200, 200, 200, 100, 300, 50, 100, 50, 100 }, qd = { 0, 180, 0, 100, 0, 100, 0, 0, 38, 0, 0, 0 };
    for (int i = 0; i < q.Length; i++) v.Quotas.Add(new View.Row { Name = q[i], Key = "Component/" + q[i], Have = have[i], Target = tgt[i], Queued = qd[i] });
    v.Refineries.Add(new View.Row { Name = "Refinery 1", Text = "Platinum", Have = 48 }); v.Refineries.Add(new View.Row { Name = "Refinery 2", Text = "Iron", Have = 50 }); v.Refineries.Add(new View.Row { Name = "Basic Refinery", Text = "", Have = 0 });
    v.Reactors.Add(new View.Row { Name = "Large Reactor", Have = 50, Target = 50 }); v.Reactors.Add(new View.Row { Name = "Small Reactor", Have = 4.2, Target = 10 });
    // ledger page: a real Ledger fed one simulated hour (uranium 6 kg/h out, steel 120/h in 30/h out, iron ore mined, ingots used)
    var L = new Ledger(); double u = 54, st = 1100, ore = 30000, ing = 23000;
    for (int k = 0; k <= 2160; k++) { double t = k * 100 / 60.0;
      L.Observe(t, new Dictionary<string, double> { { "Ingot/Uranium", u }, { "Component/SteelPlate", st }, { "Ore/Iron", ore }, { "Ingot/Iron", ing }, { "Component/Motor", 40 + k / 216 } });
      u -= 6.0 / 2160; st += 90.0 / 2160; ore += 18000.0 / 2160; ing -= 4000.0 / 2160; }
    foreach (var k in L.Busiest(8)) { double i, o, h = k == "Ingot/Uranium" ? u : k == "Component/SteelPlate" ? st : k == "Ore/Iron" ? ore : k == "Ingot/Iron" ? ing : 50; L.Rate(k, out i, out o);
      v.Ledger.Add(new View.Row { Name = Items.Display(k), Have = h, Target = i, Queued = o, Text = Layout.Hours(Ledger.Lasts(h, i, o)) }); }
    double now = 3600; double fi, fo; L.Rate("Ingot/Uranium", out fi, out fo); v.FuelLasts = Layout.Hours(Ledger.Lasts(u, fi, fo)); v.LedgerHours = L.WindowHours;
    L.Add(3480, 'S', "Ore/Iron", 2400, "Drill Ship Cargo", "Ores [Ore]"); L.Add(3540, 'R', "Ore/Platinum", 310, "Ores [Ore]", "Refinery 1");
    L.Add(3560, 'F', "Ingot/Uranium", 12.5, "Ingots [Ingot]", "Small Reactor"); L.Add(3590, 'Q', "Component/Motor", 100, "", "Assembler 2");
    for (int e = L.Events.Count - 1; e >= 0; e--) v.Events.Add(Layout.Ago(now - L.Events[e].T) + "  " + L.Events[e].Text());
    v.Needs.Add("Motor: needs 140 Nickel Ingot"); v.Needs.Add("Display: needs 9 Silicon Ingot");
    var alert = new View { Ship = "Hopeless Base", State = "ACTIVE", CargoUsed = 80.1, CargoMax = 84.4, Cycle = 129 };
    for (int i = 0; i < amt.Length; i++) { alert.CatAmount[i] = amt[i]; alert.CatHasBox[i] = has[i]; }
    alert.Alerts.Add("CARGO 95% FULL"); alert.Alerts.Add("URANIUM LASTS 0.6h");
    Dump("lcd_alert", alert, new RectangleF(0, 0, 512, 512), 0);
    var lcd = new RectangleF(0, 0, 512, 512);               // LCD panel, 1:1
    var pb = new RectangleF(0, 96, 512, 320);              // the manager's own screen: 16:10 in a 512 texture
    for (int p = 0; p < Layout.Pages; p++) { Dump("lcd_p" + p, v, lcd, p); Dump("pb_p" + p, v, pb, p); }
    // v0.4 PRODUCTION extras and v0.5 touch (the manager's own screen with tabs, - / +, a hovered + and the cursor)
    v.Extra.Add("BUILD LIST  412 blocks left, 1 projector, 14 part types");
    v.Extra.Add("DISASSEMBLY  2 item type(s) above [Max], 340 in queue");
    v.Extra.Add("DOCKED Drill Ship 2  unloaded 18.4 t");
    v.Extra.Add("!DOCKED Fighter 1  load list short: Uranium Ingot 30 kg");
    Dump("pb_p2_v4", v, pb, 2);
    var ui = new TouchUi { Page = 1 }; Dump("pb_touch_q", v, pb, 1, ui);
    foreach (var h in ui.Hits) if (h.Id == Btn.Plus && h.Key == "Component/Motor") { ui.Hover = Btn.Plus; ui.HoverKey = h.Key; ui.Over = true; ui.X = h.R.X + h.R.Width / 2 + 2; ui.Y = h.R.Y + h.R.Height / 2 + 2; }
    ui.Say("Motor +25 (sent)"); Dump("pb_touch_q", v, pb, 1, ui);
    var ui2 = new TouchUi { Page = 0 }; Dump("pb_touch_inv", v, pb, 0, ui2);
    var ui3 = new TouchUi { Page = 2 }; Dump("pb_touch_prod", v, pb, 2, ui3);
    // v0.6: PLAN and GRAPH from the real planners (Bill.Of, View.FillPlan, View.FillGraphs) on a real Ledger hour
    Func<string, List<KeyValuePair<string, double>>> per = k => k == "Component/SteelPlate" ? new List<KeyValuePair<string, double>> { new KeyValuePair<string, double>("Ingot/Iron", 21) } :
      k == "Component/Motor" ? new List<KeyValuePair<string, double>> { new KeyValuePair<string, double>("Ingot/Iron", 20), new KeyValuePair<string, double>("Ingot/Nickel", 5) } :
      k == "Component/Construction" ? new List<KeyValuePair<string, double>> { new KeyValuePair<string, double>("Ingot/Iron", 8) } : null;
    OreFor of = (string ig, out string o, out double r) => { o = "Ore/" + ig.Substring(6); r = ig == "Ingot/Iron" ? 1 / 0.7 : 1 / 0.4; return true; };
    var bstock = new Dictionary<string, double> { { "Component/SteelPlate", 1240 }, { "Component/Motor", 40 }, { "Component/Construction", 512 }, { "Ingot/Iron", 9000 }, { "Ingot/Nickel", 30 }, { "Ore/Iron", 4000 } };
    var bill = Bill.Of(new Dictionary<string, double> { { "Component/SteelPlate", 2400 }, { "Component/Motor", 120 }, { "Component/Construction", 900 } }, bstock, per, of);
    v.Gas.Add(new View.Row { Name = "HYDROGEN", Key = "Gas/Hydrogen", Have = 2.1e6, Target = 5e6, Text = "6.2h" }); v.Gas.Add(new View.Row { Name = "OXYGEN", Key = "Gas/Oxygen", Have = 0.18e6, Target = 1e6, Text = "1.4h" });
    v.FillPlan(bill, 412, 1, true, 63, 4, 0, true, 15, 30, 2, 41, new List<string> { "Cargo 7", "Gatling Turret 2" });
    v.FillGraphs(L, new List<string> { "Ingot/Uranium" }, k => k.StartsWith("Component/"));
    var u6 = new TouchUi { Page = 4 }; Dump("pb_plan", v, pb, 4, u6);
    var u7 = new TouchUi { Page = 5 }; Dump("pb_graph", v, pb, 5, u7);
    var u8 = new TouchUi { Page = 5, Graph = 1 }; Dump("pb_graph2", v, pb, 5, u8);
    Dump("lcd_plan", v, lcd, 4);
    // v0.7: BASES (through the real wire), STATS (real Throughput over one simulated hour), PLAN with life support
    var srv = new View(); srv.Bases.Add(new View.Row { Name = "Moon Base", Have = 0.62, Target = 41200, Text = "ore 12 t, ingots 4.0 t, parts 8200, U 31.0h", Key = "" });
    srv.Bases.Add(new View.Row { Name = "Drill Rig 2", Have = 0.96, Target = 3800, Text = "ore 54 t, ingots 0 kg, parts 120 (laser)", Key = "CARGO 96% FULL" });
    v.ApplyLedgerWire(srv.LedgerWire());
    string[] names = { "Refinery 1", "Refinery 2", "Basic Refinery", "Assembler 1", "Assembler 2" }; double[] busy = { 0.95, 0.7, 0.3, 0.8, 0.4 }, wait = { 0, 0.2, 0.6, 0.1, 0.5 };
    string[] made = { "Ingot/Iron", "Ingot/Nickel", "Ingot/Silicon", "Component/SteelPlate", "Component/Motor" }; double[] rate = { 1400, 260, 90, 120, 35 };
    for (int b = 0; b < names.Length; b++) { var tp = new Throughput(); var rnd = new Random(b);
      for (int k = 0; k < 2160; k++) { double t = k * 100 / 60.0; double x = rnd.NextDouble(); tp.Sample(t, x < busy[b], x >= busy[b] && x < busy[b] + wait[b]); if (k % 36 == 0) tp.Made(t, made[b], rate[b] / 60); }
      var ph = new Dictionary<string, double>(); tp.PerHour(2159 * 100 / 60.0, ph); var kv = ph.First();
      v.Stats.Add(new View.Row { Name = names[b], Have = tp.BusyPct, Target = tp.WaitPct, Text = (made[b].StartsWith("Ingot") ? Layout.Kg(kv.Value) : Layout.Count(kv.Value)) + " " + Items.Display(kv.Key) + "/h" + (made[b] == "Ingot/Iron" ? " (ore " + Layout.Kg(kv.Value / 0.7) + "/h)" : "") }); }
    v.Stats.Sort((a1, b1) => b1.Target.CompareTo(a1.Target));
    v.FillPlan(bill, 412, 1, true, 63, 4, 0, true, 15, 30, 2, 41, new List<string>(), "2 med rooms, 1 survival kit: working; O2 18%, H2 42%", "ice saver: 3 generator(s) off, tanks full");
    Dump("pb_bases", v, pb, 6, new TouchUi { Page = 6 }); Dump("pb_stats", v, pb, 7, new TouchUi { Page = 7 }); Dump("pb_plan7", v, pb, 4, new TouchUi { Page = 4 }); Dump("lcd_stats", v, lcd, 7);
    var sb = new View { Ship = "Hopeless Base", State = "STANDBY", Note = "another manager runs this ship" }; Dump("pb_standby", sb, pb, 0);
  }
}
