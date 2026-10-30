// Hopeless Inventory v0.6 -- off-game tests: box balance, power guard, blueprint bill, locker lists, stock history, CSV export, settings.
using System; using System.Collections.Generic; using System.Linq; using HopelessInventory;
class V6 {
  static int fails; static void C(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
  static KeyValuePair<string, double> P(string k, double v) { return new KeyValuePair<string, double>(k, v); }
  static Box B(int id, string name, double cap, double used) { var b = new Box { Id = id, Name = name, Cap = cap, Free = cap - used }; b.Tags.AddRange(Items.TagsOf(name)); return b; }
  static void Main() {
    Credit.Sink = s => { };
    Func<string, double> vol = k => k.StartsWith("Ore/") ? 0.00037 : 0.008; Func<string, bool> whole = k => k.StartsWith("Component/");
    // balance: two [Ore] boxes 15.6 m3, one full of iron ore (14 m3), one empty; a [Component] box alone; an untagged box
    var bx = new List<Box> { B(0, "Ore 1 [Ore]", 15.625, 14), B(1, "Ore 2 [Ore]", 15.625, 0), B(2, "Parts [Component]", 15.625, 15), B(3, "Cargo", 15.625, 15) };
    bx[0].Items["Ore/Iron"] = 14 / 0.00037;
    var mv = Plan.Balance(bx, vol, whole, 20, 0.05);
    double movedV = mv.Sum(m => m.Amount * vol(m.Key));
    C(mv.All(m => m.From == 0 && m.To == 1) && Math.Abs(movedV - 7) < 0.01, "full [Ore] box gives half to the empty one: " + movedV.ToString("0.00") + " m3 (true 7)");
    C(Math.Abs((bx[0].Cap - bx[0].Free) / bx[0].Cap - (bx[1].Cap - bx[1].Free) / bx[1].Cap) < 0.001, "both [Ore] boxes now 45% full");
    C(Plan.Balance(bx, vol, whole, 20, 0.05).Count == 0, "second run: nothing to move (no ping-pong)");
    var lk = new List<Box> { B(0, "A [Ore]", 10, 9), B(1, "B [Ore]", 10, 0) }; lk[1].Locked = true; lk[0].Items["Ore/Iron"] = 9 / 0.00037;
    C(Plan.Balance(lk, vol, whole, 20, 0.05).Count == 0, "locked box is not a partner");
    var cp = new List<Box> { B(0, "A [Component]", 1, 0.8), B(1, "B [Component]", 1, 0) }; cp[0].Items["Component/SteelPlate"] = 100;
    var cm = Plan.Balance(cp, vol, whole, 20, 0.05);
    C(cm.Count == 1 && cm[0].Amount == 50, "whole items: 50 plates move (0.4 m3)");

    // power guard: off below 15, on again at 30
    C(!Plan.PowerPause(false, 20, 15, 30) && Plan.PowerPause(false, 14.9, 15, 30) && Plan.PowerPause(true, 25, 15, 30) && !Plan.PowerPause(true, 30, 15, 30), "pause below 15 %, stay paused until 30 %");
    C(!Plan.PowerPause(true, 16, 15, 10), "resume below low: uses low");

    // bill: build needs 100 plates (have 20) and 10 motors (have 10); 1000 iron ingots, 0 nickel; refinery iron 0.7 x 1 eff
    Func<string, List<KeyValuePair<string, double>>> per = k => k == "Component/SteelPlate" ? new List<KeyValuePair<string, double>> { P("Ingot/Iron", 21) } :
      k == "Component/Motor" ? new List<KeyValuePair<string, double>> { P("Ingot/Iron", 20), P("Ingot/Nickel", 5) } : null;
    OreFor ore = (string ing, out string o, out double r) => { o = "Ore/" + ing.Substring(6); r = ing == "Ingot/Iron" ? 1 / 0.7 : 1 / 0.4; return ing != "Ingot/Unobtainium"; };
    var stock = new Dictionary<string, double> { { "Component/SteelPlate", 20 }, { "Component/Motor", 10 }, { "Ingot/Iron", 1000 }, { "Ore/Iron", 100 } };
    var bill = Bill.Of(new Dictionary<string, double> { { "Component/SteelPlate", 100 }, { "Component/Motor", 10 }, { "Component/Thrust", 2 } }, stock, per, ore);
    C(bill.PartsShort["Component/SteelPlate"] == 80 && !bill.PartsShort.ContainsKey("Component/Motor") && bill.NoRecipe.Contains("Component/Thrust"), "parts short: 80 plates; motors in stock; thrust has no recipe here");
    C(Math.Abs(bill.IngotNeed["Ingot/Iron"] - 1680) < 1e-9 && Math.Abs(bill.IngotShort["Ingot/Iron"] - 680) < 1e-9, "iron ingots: need 1680, short 680");
    C(Math.Abs(bill.OreShort["Ore/Iron"] - (680 / 0.7 - 100)) < 1e-6, "iron ore to mine: 680 / 0.7 - 100 in stock = " + bill.OreShort["Ore/Iron"].ToString("0.0") + " kg");
    OreFor shared = (string ing, out string o, out double r) => { o = "Ore/Stone"; r = 10; return true; };
    var b2 = Bill.Of(new Dictionary<string, double> { { "Component/Motor", 1 } }, new Dictionary<string, double> { { "Ore/Stone", 50 } }, per, shared);
    C(Math.Abs(b2.OreShort["Ore/Stone"] - (250 - 50)) < 1e-9, "two ingots from one ore: stock taken off once (200)");

    // locker lists
    string cd = "[Locker]\nSteelPlate=20\nOxygenContainerObject/OxygenBottle=1\n[Locker:David]\nSteelPlate=50\nIngot/Uranium=5\n[Locker:Roman]\nConstruction=10\n";
    var dl = LoadList.Locker(cd, "David", null);
    C(dl.Count == 3 && dl.First(x => x.Key == "Component/SteelPlate").Value == 50 && dl.Any(x => x.Key == "Ingot/Uranium"), "David: own SteelPlate 50 replaces 20, uranium added, bottle kept");
    var ol = LoadList.Locker(cd, "Someone", null);
    C(ol.Count == 2 && ol[0].Value == 20, "a player with no own list gets [Locker]");
    var ls = LoadList.LockerStock(cd, new List<string> { "David", "Roman" });
    C(ls.First(x => x.Key == "Component/SteelPlate").Value == 50 && ls.Any(x => x.Key == "Component/Construction") && ls.Count == 4, "locker box keeps the most any list asks (4 items)");

    // stock history (one simulated hour), CSV
    var L = new Ledger(); double u = 60;
    for (int k = 0; k <= 2160; k++) { L.Observe(k * 100 / 60.0, new Dictionary<string, double> { { "Ingot/Uranium", u }, { "Component/SteelPlate", 5 } }); u -= 6.0 / 2160; }
    var h = L.History("Ingot/Uranium");
    C(h.Count >= 59 && h.Count <= 62 && Math.Abs(h.Last().Value - u - 6.0 / 2160) < 0.05 && h.First().Value > h.Last().Value + 5.5, "uranium history: " + h.Count + " points a minute apart, 60 -> 54 kg");
    C(L.HistoryKeys().Contains("Component/SteelPlate"), "history keys");
    int bad; var L2 = Ledger.Load(L.Save(), out bad);
    C(bad == 0 && L2.History("Ingot/Uranium").Count == h.Count, "history survives save / load");
    L.Add(3600, 'S', "Ore/Iron", 2400, "Drill, Ship", "Ores [Ore]");
    string csv = L.Csv(k => k == "Ingot/Uranium" ? u : 5);
    var lines = csv.Split('\n');
    C(lines[0] == "game time,kind,item,amount,from,to" && lines[1].EndsWith(",sorted,Iron Ore,2400,\"Drill, Ship\",Ores [Ore]"), "CSV event line, comma in a name quoted: " + lines[1]);
    C(csv.Contains("Uranium Ingot,") && csv.Contains("item,stock,in per hour"), "CSV rate table");

    bool found; var c = Config.Parse("", out found);
    C(c.Locker && c.WelderFeed && c.PowerGuard && c.Balance && c.Gas && c.PowerLow == 15 && c.PowerResume == 30 && c.GasAlert == 20, "v0.6 settings on by default");
    C(Config.Parse(Config.Defaults().Write(), out found).Problems.Count == 0, "defaults round trip");
    Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAIL");
  }
}
