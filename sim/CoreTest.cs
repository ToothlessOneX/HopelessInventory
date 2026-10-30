// Hopeless Inventory -- off-game tests of every pure rule (Core.cs, Layout.SurfaceIndex/PageFor).
using System; using System.Collections.Generic; using System.Linq; using HopelessInventory;
class T {
  static int fails; static void C(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
  static double Vol(string k) { var c = Items.CatOf(k); return c == Cat.Ore || c == Cat.Ice ? 0.00037 : c == Cat.Ingot ? 0.000127 : k == "Component/SteelPlate" ? 0.003 : 0.001; }
  static bool Whole(string k) { var c = Items.CatOf(k); return c != Cat.Ore && c != Cat.Ice && c != Cat.Ingot; }
  static Box B(int id, string name, double free, params object[] items) {
    var b = new Box { Id = id, Name = name, Free = free }; b.Tags.AddRange(Items.TagsOf(name)); b.Locked = Items.Has(name, Items.LockTag);
    for (int i = 0; i < items.Length; i += 2) b.Items[(string)items[i]] = Convert.ToDouble(items[i + 1]); return b; }

  static void Main() {
    Credit.Sink = s => { };
    // ---- items and tags
    C(Items.CatOf("Ore/Iron") == Cat.Ore && Items.CatOf("Ore/Ice") == Cat.Ice && Items.CatOf("Ingot/Iron") == Cat.Ingot, "ore / ice / ingot categories");
    C(Items.CatOf("Component/SteelPlate") == Cat.Component && Items.CatOf("PhysicalGunObject/Welder4Item") == Cat.Tool && Items.CatOf("AmmoMagazine/NATO_25x184mm") == Cat.Ammo, "component / tool / ammo");
    C(Items.CatOf("OxygenContainerObject/OxygenBottle") == Cat.Bottle && Items.CatOf("GasContainerObject/HydrogenBottle") == Cat.Bottle && Items.CatOf("ConsumableItem/Medkit") == Cat.Misc, "bottles and misc");
    C(Items.Key("MyObjectBuilder_Ore", "Iron") == "Ore/Iron", "MyObjectBuilder_ prefix removed");
    var tg = Items.TagsOf("Cargo 3 [ingots] [Components]"); C(tg.Contains(Cat.Ingot) && tg.Contains(Cat.Component) && tg.Count == 2, "tags: case-insensitive, plural forms, two tags");
    C(Items.TagsOf("Large Cargo Container").Count == 0 && Items.Has("Safe [LOCK]", Items.LockTag), "no tag / lock tag");
    C(Items.Targets(Cat.Ice).SequenceEqual(new[] { Cat.Ice, Cat.Ore }) && Items.Targets(Cat.Bottle).SequenceEqual(new[] { Cat.Bottle, Cat.Tool }), "ice falls back to [Ore], bottles to [Tool]");
    C(Items.QuotaKey("SteelPlate") == "Component/SteelPlate" && Items.QuotaKey("Ammo/NATO_25x184mm") == "AmmoMagazine/NATO_25x184mm" && Items.QuotaName("Component/Motor") == "Motor", "quota names");

    C(Items.Display("Ore/Iron") == "Iron Ore" && Items.Display("Ingot/Iron") == "Iron Ingot" && Items.Display("Ore/Ice") == "Ice" && Items.Display("Ingot/Stone") == "Gravel" && Items.Display("Component/Motor") == "Motor", "screen names tell ore and ingot apart");
    // ---- config
    bool found; var c0 = Config.Parse("", out found);
    C(!found && c0.Sort && c0.Quotas && c0.Refineries && c0.Reactors && c0.Screens && !c0.DockedShips, "empty Custom Data: every feature on (docked ships off)");
    C(c0.Quota.Count == Config.DefaultQuota.GetLength(0) && c0.Quota[0].Key == "Component/SteelPlate" && c0.Quota[0].Value == 1000, "empty Custom Data: default quotas");
    string w = Config.Defaults().Write(); var c1 = Config.Parse("my notes\n" + w, out found);
    C(found && c1.Problems.Count == 0 && c1.Quota.Count == c0.Quota.Count && c1.FuelLarge == 50 && c1.RefineryFill == 50, "write -> parse round trip, no problems");
    C(w.StartsWith("[HopelessInventory]"), "section name comes from the watermark table: [HopelessInventory]");
    var c2 = Config.Parse("[HopelessInventory]\nSort=off\nReactorFuelLarge=200\nBogus=1\n[Quotas]\nMotor=5\nAmmo/NATO_25x184mm=40\n[OrePriority]\nPlatinum, Uranium\n", out found);
    C(!c2.Sort && c2.FuelLarge == 200 && c2.Quota.Count == 2 && c2.Quota[1].Key == "AmmoMagazine/NATO_25x184mm" && c2.OrePriority.SequenceEqual(new[] { "Platinum", "Uranium" }), "parse settings, quotas, ore priority");
    C(c2.Problems.Count == 1 && c2.Problems[0].Contains("Bogus"), "unknown setting reported as a problem");
    var c3 = Config.Parse("[HopelessInventory]\n[Quotas]\n", out found); C(c3.Quota.Count == 0, "an empty [Quotas] section means no quotas (defaults not forced back)");
    var c4 = Config.Parse("[HopelessInventory]\nRefineryFill=500\n", out found); C(c4.RefineryFill == 50 && c4.Problems.Count == 1, "out-of-range value refused, default kept");

    // ---- sort
    var boxes = new List<Box> { B(0, "Cargo A", 1, "Ore/Iron", 1000, "Component/SteelPlate", 50, "Ingot/Iron", 300),
                                B(1, "Ore box [Ore]", 10), B(2, "Parts [Component]", 0.06), B(3, "Safe [Lock]", 10, "Ore/Gold", 5), B(4, "Ingots [Ingot]", 10, "Ingot/Gold", 1) };
    var mv = Plan.Sort(boxes, Vol, Whole, 50);
    C(mv.Any(m => m.Key == "Ore/Iron" && m.From == 0 && m.To == 1 && m.Amount == 1000), "ore goes to the [Ore] box");
    C(mv.Any(m => m.Key == "Component/SteelPlate" && m.To == 2 && m.Amount == 20), "components limited by free volume: 0.06 m3 / 3 L = 20 plates (whole units)");
    C(!mv.Any(m => m.From == 3) && !mv.Any(m => m.From == 4), "[Lock] box and items already at home are not moved");
    C(Plan.Sort(boxes, Vol, Whole, 1).Count <= 1, "budget respected");
    var ice = new List<Box> { B(0, "Cargo", 1, "Ore/Ice", 100), B(1, "Ores [Ore]", 1) };
    C(Plan.Sort(ice, Vol, Whole, 10).Any(m => m.Key == "Ore/Ice" && m.To == 1), "ice goes to [Ore] when there is no [Ice] box");
    // convergence on a whole base: run until no moves, then check everything is home
    var basebx = new List<Box> { B(0, "Cargo 1", 2, "Ore/Iron", 2000, "Ingot/Iron", 500, "Component/Motor", 30, "AmmoMagazine/NATO_25x184mm", 10, "OxygenContainerObject/OxygenBottle", 1),
      B(1, "Cargo 2", 2, "Ore/Ice", 900, "Component/SteelPlate", 120), B(2, "[Ore]", 3), B(3, "[Ingot]", 1), B(4, "[Component]", 1), B(5, "[Tool] [Ammo]", 1) };
    int rounds = 0, total = 0;
    for (; rounds < 10; rounds++) { var m = Plan.Sort(basebx, Vol, Whole, 30); if (m.Count == 0) break; total += m.Count;
      foreach (var x in m) { basebx[x.From].Items[x.Key] -= x.Amount; if (basebx[x.From].Items[x.Key] <= 1e-9) basebx[x.From].Items.Remove(x.Key); double a; basebx[x.To].Items.TryGetValue(x.Key, out a); basebx[x.To].Items[x.Key] = a + x.Amount; basebx[x.From].Free += x.Amount * Vol(x.Key); } }
    bool home = basebx[0].Items.Count == 0 && basebx[1].Items.Count == 0;
    C(home && rounds <= 2, "whole base sorted in " + rounds + " round(s), " + total + " moves; then nothing left to move");

    // ---- quotas
    var quota = new List<KeyValuePair<string, double>> { new KeyValuePair<string, double>("Component/SteelPlate", 1000), new KeyValuePair<string, double>("Component/Motor", 50), new KeyValuePair<string, double>("Component/Display", 10) };
    var stock = new Dictionary<string, double> { { "Component/SteelPlate", 400 }, { "Component/Motor", 60 } };
    var queued = new Dictionary<string, double> { { "Component/SteelPlate", 450 } };
    var or = Plan.Queue(quota, stock, queued, 3, (a, k) => !(a == 2 && k == "Component/Display"), 100);
    C(or.Where(o => o.Key == "Component/SteelPlate").Sum(o => o.Amount) == 100, "steel: need 1000-400-450=150, capped by batch 100");
    C(or.Where(o => o.Key == "Component/SteelPlate").Select(o => o.Amount).OrderBy(x => x).SequenceEqual(new double[] { 33, 33, 34 }), "split over 3 assemblers 33/33/34");
    C(!or.Any(o => o.Key == "Component/Motor"), "motor above quota: nothing queued");
    C(or.Where(o => o.Key == "Component/Display").Sum(o => o.Amount) == 10 && !or.Any(o => o.Key == "Component/Display" && o.Assembler == 2), "display only on assemblers that can make it");
    C(Plan.Queue(quota, stock, queued, 0, (a, k) => true, 100).Count == 0, "no assemblers: no orders");

    // ---- refineries
    var oreStock = new Dictionary<string, double> { { "Ore/Iron", 5000 }, { "Ore/Gold", 100 }, { "Ore/Stone", 900 }, { "Ore/Ice", 50 } };
    var ingots = new Dictionary<string, double> { { "Ingot/Iron", 9000 }, { "Ingot/Gold", 5 }, { "Ingot/Stone", 100 } };
    Func<string, string> ingotOf = o => o == "Ore/Ice" ? null : "Ingot/" + o.Substring(4);
    var order = Plan.OreOrder(new List<string>(), oreStock, ingots, ingotOf);
    C(order.SequenceEqual(new[] { "Ore/Gold", "Ore/Stone", "Ore/Iron" }), "auto ore order = least ingot first; ice is not refined: " + string.Join(",", order));
    var order2 = Plan.OreOrder(new List<string> { "Iron", "Platinum" }, oreStock, ingots, ingotOf);
    C(order2[0] == "Ore/Iron" && !order2.Contains("Ore/Platinum"), "priority list first; ore not in stock skipped");
    var refs = new List<Box> { B(10, "Ref 1", 1.0), B(11, "Ref 2", 1.0), B(12, "Basic", 1.0) };
    var cargo = new List<Box> { B(20, "[Ore]", 0, "Ore/Gold", 100, "Ore/Stone", 900, "Ore/Iron", 5000) };
    var rm = Plan.Refine(order, refs, cargo, (id, o) => id != 12 || o == "Ore/Stone", Vol, 50);
    C(rm.Where(m => m.Key == "Ore/Gold").Select(m => m.To).OrderBy(x => x).SequenceEqual(new[] { 10, 11 }) && rm.Where(m => m.Key == "Ore/Gold").All(m => Math.Abs(m.Amount - 50) < 1e-6), "gold shared 50/50 between the two refineries that can refine it");
    C(rm.Any(m => m.To == 12 && m.Key == "Ore/Stone"), "the basic refinery gets the first ore it can refine (stone)");

    // ---- reactors
    var rea = new List<Box> { B(30, "R1", 1, "Ingot/Uranium", 10), B(31, "R2", 1) };
    var uc = new List<Box> { B(40, "[Ingot]", 0, "Ingot/Uranium", 60) };
    var fm = Plan.Fuel("Ingot/Uranium", rea, new double[] { 50, 50 }, uc, 20);
    double g1 = fm.Where(m => m.To == 30).Sum(m => m.Amount), g2 = fm.Where(m => m.To == 31).Sum(m => m.Amount);
    C(Math.Abs(g1 + g2 - 60) < 1e-6 && Math.Abs((10 + g1) / 50 - g2 / 50) < 0.35, "not enough uranium (need 90, have 60): shared " + g1.ToString("0.0") + " / " + g2.ToString("0.0"));
    var fm2 = Plan.Fuel("Ingot/Uranium", new List<Box> { B(30, "R1", 1, "Ingot/Uranium", 60) }, new double[] { 50 }, uc, 20);
    C(fm2.Count == 0, "reactor at or above target: nothing moved");

    // ---- screens
    C(Layout.SurfaceIndex("Cockpit [Inventory:2]") == 2 && Layout.SurfaceIndex("LCD [Inventory]") == 0 && Layout.SurfaceIndex("x [Inventory:abc]") == 0, "surface index from the name");
    C(Layout.PageFor("LCD [Inventory] Quotas", 0) == 1 && Layout.PageFor("LCD [Inventory] production", 0) == 2 && Layout.PageFor("LCD [Inventory]", 9) == 1 && Layout.PageFor("x [Inventory] Ledger", 0) == 3 && Layout.PageFor("x [Inventory] Plan", 0) == 4 && Layout.PageFor("x [Inventory] Graph", 0) == 5 && Layout.PageFor("x [Inventory] Bases", 0) == 6 && Layout.PageFor("x [Inventory] Stats", 0) == 7, "fixed pages by name (incl. LEDGER, PLAN, GRAPH), others rotate over 8 pages");
    Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAIL");
  }
}
