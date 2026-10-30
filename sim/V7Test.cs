// Hopeless Inventory v0.7 -- off-game tests: terminal settings table, urgent quotas, item requests, ship profiles, trash list,
// ice saver, production throughput, shift report, bases on the wire.
using System; using System.Collections.Generic; using System.Linq; using HopelessInventory;
class V7 {
  static int fails; static void C(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
  static KeyValuePair<string, double> P(string k, double v) { return new KeyValuePair<string, double>(k, v); }
  static void Main() {
    Credit.Sink = s => { };
    bool found;
    // every terminal setting: written by CfgEdit, read back by Config.Parse, with no problem
    string cd = "keep this line\n" + Config.Defaults().Write();
    int bad = 0;
    foreach (var st in Setting.All)
    {
      double want = st.IsBool ? 1 - st.Get(Config.Parse(cd, out found)) : Math.Min(st.Max, st.Min + st.Step * 3);
      string t2 = CfgEdit.Set(cd, st.Key, Setting.Format(st, want)); var c2 = Config.Parse(t2, out found);
      if (Math.Abs(st.Get(c2) - want) > 1e-9 || c2.Problems.Count > 0 || !t2.StartsWith("keep this line")) { bad++; Console.WriteLine("  setting " + st.Key + ": got " + st.Get(c2) + " want " + want + " " + string.Join(";", c2.Problems)); }
    }
    C(bad == 0, "all " + Setting.All.Length + " terminal settings write and read back");
    var c0 = Config.Parse(CfgEdit.Set("[HopelessInventory]\n", "Sort", "false"), out found);
    C(!c0.Sort && c0.Problems.Count == 0, "setting added to a section that does not have it");
    C(Config.Parse(CfgEdit.Set("", "Ice", "false"), out found).Ice == false, "no section: made");
    var noDup = CfgEdit.Set(CfgEdit.Set(cd, "Ice", "false"), "Ice", "true");
    C(noDup.Split('\n').Count(x => x.StartsWith("Ice=")) == 1, "a key is never written twice");

    // urgent quotas
    var cu = Config.Parse("[Quotas]\nMotor=50!\nSteelPlate=100\n", out found);
    C(cu.Urgent.Contains("Component/Motor") && !cu.Urgent.Contains("Component/SteelPlate") && cu.Quota[0].Value == 50 && cu.Problems.Count == 0, "Motor=50! is urgent");
    C(Config.Parse(cu.Write(), out found).Urgent.Contains("Component/Motor"), "urgent mark written back");
    var order = Plan.UrgentFirst(new List<KeyValuePair<string, double>> { P("Component/SteelPlate", 1), P("Component/Motor", 1), P("Component/Display", 1) }, new HashSet<string> { "Component/Display" });
    C(order[0].Key == "Component/Display" && order[1].Key == "Component/SteelPlate", "urgent first, others keep their order");
    double nv; string e1 = QuotaEdit.Apply("[Quotas]\nMotor=50!\n", "Component/Motor", 1, out nv);
    C(e1.Contains("Motor=75!") && nv == 75, "+ keeps the urgent mark: " + e1.Replace("\n", " | "));
    string e2 = QuotaEdit.Apply(e1, "Component/Motor", 0, out nv);
    C(e2.Contains("Motor=75\n") || e2.EndsWith("Motor=75"), "sign 0 switches urgent off");
    C(QuotaEdit.Apply(e2, "Component/Motor", 0, out nv).Contains("Motor=75!"), "and on again");

    // requests
    double amt; string term;
    C(Request.Parse("/hinv get 50 steel plate", out amt, out term) && amt == 50 && term == "steel plate", "parse amount and name");
    C(Request.Parse("/hinv get motor", out amt, out term) && amt == 1 && term == "motor", "no amount: 1");
    C(!Request.Parse("/hinv get", out amt, out term), "no name: refused");
    var stock = new Dictionary<string, double> { { "Component/SteelPlate", 500 }, { "Component/InteriorPlate", 100 }, { "Ingot/Iron", 9000 }, { "Ore/Iron", 50 }, { "Component/Motor", 0 } };
    C(Request.Match("steel plate", stock) == "Component/SteelPlate" && Request.Match("SteelPlate", stock) == "Component/SteelPlate", "steel plate -> SteelPlate");
    C(Request.Match("iron", stock) == "Ingot/Iron", "iron -> Iron Ingot (starts-with on the display name beats contains; more in stock)");
    C(Request.Match("iron ore", stock) == "Ore/Iron", "iron ore -> Iron Ore");
    C(Request.Match("plate", stock) == "Component/SteelPlate", "plate -> the component with most in stock");
    C(Request.Match("motor", stock) == null, "none in stock: no match");

    // profiles
    string mcd = "[HopelessInventory]\n[Profile:Miner]\nIngot/Uranium=20\nComponent/Drill=0\n[Profile:Welder]\nSteelPlate=500\n";
    var pm = Profiles.For("Dock 1 [Miner]", mcd);
    C(pm.Count == 2 && pm[0].Key == "Ingot/Uranium" && pm[0].Value == 20, "Dock [Miner] -> Miner profile");
    C(Profiles.For("Dock [Eject] [Welder]", mcd).Single().Key == "Component/SteelPlate", "known tags skipped, Welder found");
    C(Profiles.For("Dock 2", mcd).Count == 0 && Profiles.For("Dock [Nothing]", mcd).Count == 0, "no tag or no such profile: nothing");

    // trash
    var ct = Config.Parse("[Trash]\nOre/Scrap\nSpaceCredit\n# x\n", out found);
    C(ct.TrashList.Count == 2 && ct.TrashList[0] == "Ore/Scrap" && ct.TrashList[1] == "Component/SpaceCredit", "[Trash] list read");
    C(Config.Parse(ct.Write(), out found).TrashList.Contains("Ore/Scrap"), "[Trash] written back");

    // ice saver: off when every gas is at 95, on again when any is below 60
    C(Plan.IceOff(false, new List<double> { 96, 97 }, 60, 95) && !Plan.IceOff(false, new List<double> { 96, 80 }, 60, 95), "off only when all gases full");
    C(Plan.IceOff(true, new List<double> { 80, 70 }, 60, 95) && !Plan.IceOff(true, new List<double> { 80, 59 }, 60, 95), "stays off until one is below 60");
    C(!Plan.IceOff(false, new List<double>(), 60, 95), "no tanks: never off");

    // throughput: one hour sampled every 100 frames, busy 3/4 of the time, waiting 1/8; made 600 iron ingot
    var tp = new Throughput(); double t = 0;
    for (int k = 0; k < 2160; k++) { t = k * 100 / 60.0; tp.Sample(t, k % 4 != 0, k % 8 == 0); if (k % 36 == 0) tp.Made(t, "Ingot/Iron", 10); }
    var ph = new Dictionary<string, double>(); bool okR = tp.PerHour(t, ph);
    C(Math.Abs(tp.BusyPct - 75) < 1, "busy " + tp.BusyPct.ToString("0.0") + " % (true 75)");
    C(Math.Abs(tp.WaitPct - 12.5) < 1, "waiting " + tp.WaitPct.ToString("0.0") + " % (true 12.5)");
    C(okR && Math.Abs(ph["Ingot/Iron"] - 600) < 15, "made " + ph["Ingot/Iron"].ToString("0") + " iron ingot per hour (true 600)");

    // shift report
    var L = new Ledger(); double u = 60, st2 = 100, ore = 1000;
    for (int k = 0; k <= 2160; k++) { L.Observe(k * 100 / 60.0, new Dictionary<string, double> { { "Ingot/Uranium", u }, { "Component/SteelPlate", st2 }, { "Ore/Iron", ore } }); u -= 6.0 / 2160; st2 += 120.0 / 2160; ore += 9000.0 / 2160; }
    var rep = L.Report("Base", k => k == "Ingot/Uranium" ? u : 0);
    C(rep[1].StartsWith("made per hour: SteelPlate 12") && rep[2].StartsWith("mined per hour: Iron Ore 9.0 t") && rep[3].Contains("Uranium Ingot 6 kg") && rep[4].StartsWith("runs out first: Uranium Ingot"), "report: " + string.Join(" | ", rep));

    // bases on the wire
    var V = new View(); V.Bases.Add(new View.Row { Name = "Moon Base", Have = 0.62, Target = 41200, Text = "ore 12 t, ingots 4 t", Key = "CARGO 95% FULL" });
    var W = new View(); W.ApplyLedgerWire(V.LedgerWire());
    C(W.Bases.Count == 1 && W.Bases[0].Name == "Moon Base" && W.Bases[0].Target == 41200 && W.Bases[0].Key == "CARGO 95% FULL", "bases survive the wire");
    var cd7 = Config.Parse("", out found);
    C(cd7.Request && cd7.Bases && cd7.IceSaver && cd7.Stats && cd7.Trash && cd7.HudAlerts && cd7.Report && cd7.LifeSupport && cd7.ReportMinutes == 60, "v0.7 features on by default");
    C(Config.Parse(Config.Defaults().Write(), out found).Problems.Count == 0, "defaults round trip");
    Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAIL");
  }
}
