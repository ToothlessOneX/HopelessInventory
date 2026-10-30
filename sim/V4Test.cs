// Hopeless Inventory v0.4 -- off-game tests: docked unload, [Load] restock, build list merge, [Max] surplus, settings.
using System; using System.Collections.Generic; using System.Linq; using HopelessInventory;
class V4 {
  static int fails; static void C(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
  static KeyValuePair<string, double> P(string k, double v) { return new KeyValuePair<string, double>(k, v); }
  static Box B(int id, string name, double free) { var b = new Box { Id = id, Name = name, Free = free }; b.Tags.AddRange(Items.TagsOf(name)); return b; }
  static void Main() {
    Credit.Sink = s => { };
    Func<string, double> vol = k => k.StartsWith("Ore/") ? 0.00037 : 0.008; Func<string, bool> whole = k => k.StartsWith("Component/");
    // unload: ore + ice from the ship; components stay
    var ship = new List<Box> { B(10, "Drill ship cargo", 0) }; ship[0].Items["Ore/Iron"] = 1000; ship[0].Items["Ore/Ice"] = 500; ship[0].Items["Component/SteelPlate"] = 30;
    var bases = new List<Box> { B(0, "Ore box [Ore]", 0.2), B(1, "Cargo", 10), B(2, "Locked [Ore]", 10) }; bases[2].Locked = true;
    Func<string, bool> take = k => k.StartsWith("Ore/") || k == "Ingot/Stone";
    var mv = Plan.Unload(ship, bases, take, vol, whole, 20);
    double toOre = mv.Where(m => m.To == 0).Sum(m => m.Amount * 0.00037), toCargo = mv.Where(m => m.To == 1).Sum(m => m.Amount);
    C(mv.All(m => m.Key.StartsWith("Ore/")), "unload takes ore and ice only, not components");
    C(Math.Abs(toOre - 0.2) < 1e-9, "[Ore] box filled first (0.2 m3)");
    C(Math.Abs(mv.Sum(m => m.Amount) - 1500) < 1e-6, "all 1500 kg leave the ship");
    C(!mv.Any(m => m.To == 2), "locked base box not used");
    var lockedShip = new List<Box> { B(11, "x", 0) }; lockedShip[0].Locked = true; lockedShip[0].Items["Ore/Iron"] = 5;
    C(Plan.Unload(lockedShip, bases, take, vol, whole, 20).Count == 0, "locked ship box not emptied");

    // [Load] list
    var probs = new List<string>();
    var load = LoadList.Parse("[Other]\nx=1\n[Load]\nSteelPlate=200\nIngot/Uranium = 50\nbad\n# c\n[Next]\nMotor=5\n", probs);
    C(load.Count == 2 && load[0].Key == "Component/SteelPlate" && load[1].Key == "Ingot/Uranium" && load[1].Value == 50 && probs.Count == 1, "load list parsed, other sections ignored, bad line reported");
    C(LoadList.Has("[load]") && !LoadList.Has("cargo"), "load list found ignoring case");
    var have = new Dictionary<string, double> { { "Component/SteelPlate", 150 } };
    var bc = new List<Box> { B(0, "Base [Component]", 0), B(1, "Base 2", 0) }; bc[0].Items["Component/SteelPlate"] = 30; bc[1].Items["Component/SteelPlate"] = 100; bc[1].Items["Ingot/Uranium"] = 20;
    var sb = new List<Box> { B(10, "Ship small", 0.1), B(11, "Ship big", 10) };
    var shortOut = new Dictionary<string, double>();
    var rm = Plan.Restock(load, have, bc, sb, vol, whole, 20, shortOut);
    C(rm.Where(m => m.Key == "Component/SteelPlate").Sum(m => m.Amount) == 50, "steel topped up 150 -> 200 (moves 50)");
    C(Math.Abs(rm.Where(m => m.Key == "Ingot/Uranium").Sum(m => m.Amount) - 20) < 1e-9 && Math.Abs(shortOut["Ingot/Uranium"] - 30) < 1e-9, "uranium: base has 20 of 50, short 30 reported");
    C(rm.All(m => m.To == 11 || m.To == 10) && rm.First().To == 11, "ship box with most room first");
    var full = new Dictionary<string, double> { { "Component/SteelPlate", 250 }, { "Ingot/Uranium", 50 } };
    C(Plan.Restock(load, full, bc, sb, vol, whole, 20, null).Count == 0, "ship already at or above its list: nothing moves (nothing is taken back)");

    // build list merge
    var q = new List<KeyValuePair<string, double>> { P("Component/SteelPlate", 500), P("Component/Motor", 20) };
    var bl = new Dictionary<string, double> { { "Component/SteelPlate", 800 }, { "Component/Motor", 4 }, { "Component/Thrust", 12 } };
    var mg = Plan.Merge(q, bl).ToDictionary(x => x.Key, x => x.Value);
    C(mg["Component/SteelPlate"] == 800 && mg["Component/Motor"] == 20 && mg["Component/Thrust"] == 12 && mg.Count == 3, "merge = larger of quota and build need; build-only items added");

    // surplus
    var max = new List<KeyValuePair<string, double>> { P("Component/SteelPlate", 1000), P("Component/Motor", 50) };
    var st = new Dictionary<string, double> { { "Component/SteelPlate", 1250.5 }, { "Component/Motor", 40 } };
    var sp = Plan.Surplus(max, st, new Dictionary<string, double> { { "Component/SteelPlate", 100 } });
    C(sp.Count == 1 && sp["Component/SteelPlate"] == 150, "surplus = stock - being disassembled - max, whole units (150)");
    C(Plan.Surplus(new List<KeyValuePair<string, double>>(), st, new Dictionary<string, double>()).Count == 0, "no [Max] lines: no surplus");

    var sm = Plan.SafeMax(new List<KeyValuePair<string, double>> { P("Component/SteelPlate", 100), P("Component/Motor", 50) }, new List<KeyValuePair<string, double>> { P("Component/SteelPlate", 800) });
    C(sm[0].Value == 800 && sm[1].Value == 50, "[Max] below the stock-level target is raised to it (no make/take-apart loop)");
    // settings
    bool found; var c = Config.Parse("", out found);
    C(c.Unload && c.Restock && c.BuildList && c.Disassemble && c.Max.Count == 0, "v0.4 features on by default, [Max] empty");
    var c2 = Config.Parse(Config.Defaults().Write(), out found);
    C(c2.Problems.Count == 0 && c2.Unload, "defaults round trip");
    var c3 = Config.Parse("[HopelessInventory]\nUnload=off\nDisassemble=no\n[Max]\nSteelPlate=20000\n", out found);
    C(!c3.Unload && !c3.Disassemble && c3.Max.Count == 1 && c3.Max[0].Key == "Component/SteelPlate" && c3.Max[0].Value == 20000 && c3.Problems.Count == 0, "settings and [Max] read");
    var c4 = Config.Parse(c3.Write(), out found);
    C(c4.Max.Count == 1 && c4.Max[0].Value == 20000 && !c4.Unload, "[Max] written back");
    Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAIL");
  }
}
