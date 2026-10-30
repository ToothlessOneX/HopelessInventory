// Hopeless Inventory -- off-game tests of the ledger (Ledger.cs).
using System; using System.Collections.Generic; using System.Linq; using HopelessInventory;
class LT {
  static int fails; static void C(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
  static Dictionary<string, double> D(params object[] a) { var d = new Dictionary<string, double>(); for (int i = 0; i < a.Length; i += 2) d[(string)a[i]] = Convert.ToDouble(a[i + 1]); return d; }
  static void Main() {
    Credit.Sink = s => { };
    var L = new Ledger();
    L.Observe(1000, D("Ingot/Iron", 500, "Component/SteelPlate", 100));
    C(L.In.Count == 0 && L.Out.Count == 0, "first scan only sets the base");
    L.Observe(1001.7, D("Ingot/Iron", 479, "Component/SteelPlate", 103));   // assembler: 21 iron -> 3 plates
    C(Math.Abs(L.Out["Ingot/Iron"] - 21) < 1e-9 && Math.Abs(L.In["Component/SteelPlate"] - 3) < 1e-9, "made 3 plates from 21 iron: plates IN 3, iron OUT 21");
    L.Observe(1003.4, D("Ingot/Iron", 479, "Component/SteelPlate", 103));
    C(Math.Abs(L.Out["Ingot/Iron"] - 21) < 1e-9, "a move inside the ship changes no total, so nothing is counted");
    L.Observe(1005, D("Component/SteelPlate", 103));
    C(Math.Abs(L.Out["Ingot/Iron"] - 500) < 1e-9, "an item that is gone counts its last amount as OUT");
    C(!L.Rate("Ingot/Iron", out var i0, out var o0), "no rate before 2 minutes of data");

    // one simulated hour, a scan every 100 frames (1.667 s): uranium used 6 kg/h, steel made 120/h and used 30/h
    var R = new Ledger(); double t = 0, u = 100, steel = 0;
    for (int k = 0; k <= 2160; k++) { t = k * 100 / 60.0; R.Observe(t, D("Ingot/Uranium", u, "Component/SteelPlate", steel)); u -= 6.0 / 2160; steel += 90.0 / 2160; }
    double ui, uo, si, so;
    R.Rate("Ingot/Uranium", out ui, out uo); R.Rate("Component/SteelPlate", out si, out so);
    C(Math.Abs(uo - 6) < 0.1 && ui < 1e-6, "uranium OUT rate " + uo.ToString("0.00") + "/h (true 6)");
    C(Math.Abs(si - 90) < 1.5, "steel net IN rate " + si.ToString("0.0") + "/h (true 90)");
    double lasts = Ledger.Lasts(u, ui, uo);
    C(Math.Abs(lasts - 94.0 / 6) < 0.3, "uranium lasts " + lasts.ToString("0.0") + " h (true " + (94.0 / 6).ToString("0.0") + ")");
    C(double.IsPositiveInfinity(Ledger.Lasts(10, 5, 3)), "stock going up: lasts forever");
    C(R.WindowHours > 0.99 && R.WindowHours < 1.05, "rate window is one hour: " + R.WindowHours.ToString("0.000") + " h");
    C(R.Busiest(1)[0] == "Component/SteelPlate", "busiest first");

    // events
    var E = new Ledger();
    for (int k = 0; k < Ledger.MaxEvents + 50; k++) E.Add(k, 'S', "Ore/Iron", k, "Cargo\t1", "[Ore]\n");
    C(E.Events.Count == Ledger.MaxEvents && E.Events[0].Amount == 50, "events capped at " + Ledger.MaxEvents + ", oldest dropped");
    C(!E.Events[0].From.Contains("\t") && !E.Events[0].To.Contains("\n"), "tabs and line breaks removed from names (save format is safe)");
    E.Add(1, 'Q', "Component/Motor", 20, "", "Assembler 2");
    C(E.Events.Last().Text() == "queued 20 Motor on Assembler 2", "event text: " + E.Events.Last().Text());

    // save / load
    R.Add(t, 'F', "Ingot/Uranium", 12.5, "Ingots [Ingot]", "Reactor 1");
    int bad; var R2 = Ledger.Load(R.Save(), out bad);
    double ui2, uo2; R2.Rate("Ingot/Uranium", out ui2, out uo2);
    C(bad == 0 && R2.Events.Count == 1 && R2.Events[0].To == "Reactor 1" && Math.Abs(uo2 - uo) < 1e-9 && R2.In.Count == R.In.Count, "save -> load keeps events, totals and the rate window");
    R2.Observe(t + 5, D("Ingot/Uranium", 0, "Component/SteelPlate", 0));
    double o3; R2.Out.TryGetValue("Ingot/Uranium", out o3); double o4; R.Out.TryGetValue("Ingot/Uranium", out o4);
    C(Math.Abs(o3 - o4) < 1e-9, "first scan after a load sets the base again (a reload is not counted as OUT)");
    var R3 = Ledger.Load("HILEDGER\t1\t0\t0\nI\tOre/Iron\tx\nZZ\n" + "E\t1\tS\tOre/Iron\t5\ta\tb\n", out bad);
    C(bad == 2 && R3.Events.Count == 1, "bad lines skipped and counted (" + bad + ")");
    C(Ledger.Load("", out bad).Events.Count == 0 && bad == 0, "empty file: new ledger");

    Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAIL");
  }
}
