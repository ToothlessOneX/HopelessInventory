// Hopeless Inventory v0.3 -- off-game tests: materials-aware quotas, gravel category, supply (Plan.Fuel reuse), bottles rule, settings.
using System; using System.Collections.Generic; using System.Linq; using HopelessInventory;
class V3 {
  static int fails; static void C(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
  static KeyValuePair<string, double> P(string k, double v) { return new KeyValuePair<string, double>(k, v); }
  static void Main() {
    Credit.Sink = s => { };
    // vanilla prerequisites (Blueprints.sbc): Motor = 20 Iron + 5 Nickel; SteelPlate = 21 Iron; Computer = 0.5 Iron + 0.2 Silicon
    Func<string, List<KeyValuePair<string, double>>> per = k =>
      k == "Component/Motor" ? new List<KeyValuePair<string, double>> { P("Ingot/Iron", 20), P("Ingot/Nickel", 5) } :
      k == "Component/SteelPlate" ? new List<KeyValuePair<string, double>> { P("Ingot/Iron", 21) } :
      k == "Component/Computer" ? new List<KeyValuePair<string, double>> { P("Ingot/Iron", 0.5), P("Ingot/Silicon", 0.2) } : null;
    var quota = new List<KeyValuePair<string, double>> { P("Component/Motor", 50), P("Component/SteelPlate", 100), P("Component/Computer", 100) };
    var stock = new Dictionary<string, double> { { "Ingot/Iron", 1000 }, { "Ingot/Nickel", 50 }, { "Ingot/Silicon", 100 } };
    var queued = new Dictionary<string, double>();
    var needs = new List<string>();
    var o = Plan.QueueWithMaterials(quota, stock, queued, 2, (a, k) => true, 100, per, needs);
    double motors = o.Where(x => x.Key == "Component/Motor").Sum(x => x.Amount), plates = o.Where(x => x.Key == "Component/SteelPlate").Sum(x => x.Amount), comps = o.Where(x => x.Key == "Component/Computer").Sum(x => x.Amount);
    C(motors == 10, "motors limited by nickel: 50 / 5 = 10 (got " + motors + ")");
    C(plates == 38, "plates get the iron that is left: (1000 - 200) / 21 = 38 (got " + plates + ")");
    C(comps == 4, "computers get the last iron: (1000-200-798) / 0.5 = 4 (silicon would allow 500): got " + comps);
    C(needs.Any(n => n.StartsWith("Motor: needs") && n.Contains("Nickel Ingot")), "motor waits for nickel: " + needs.FirstOrDefault(n => n.StartsWith("Motor")));
    C(needs.Any(n => n.StartsWith("SteelPlate: needs") && n.Contains("Iron Ingot")), "plates wait for iron: " + needs.FirstOrDefault(n => n.StartsWith("Steel")));
    // ingots already promised to queued orders are kept back
    var o2 = Plan.QueueWithMaterials(new List<KeyValuePair<string, double>> { P("Component/SteelPlate", 100) }, new Dictionary<string, double> { { "Ingot/Iron", 1000 } },
      new Dictionary<string, double> { { "Component/Motor", 40 } }, 1, (a, k) => true, 100, per, null);
    C(o2.Sum(x => x.Amount) == 9, "queued motors (40 x 20 iron) keep 800 iron back: plates (1000-800)/21 = 9 (got " + o2.Sum(x => x.Amount) + ")");
    var o3 = Plan.QueueWithMaterials(new List<KeyValuePair<string, double>> { P("Component/Motor", 10) }, new Dictionary<string, double>(), new Dictionary<string, double>(), 1, (a, k) => true, 100, per, null);
    C(o3.Count == 0, "no ingots at all: no order (the assembler is not blocked)");
    var o4 = Plan.QueueWithMaterials(new List<KeyValuePair<string, double>> { P("Component/Unknown", 10) }, new Dictionary<string, double>(), new Dictionary<string, double>(), 1, (a, k) => true, 100, per, null);
    C(o4.Sum(x => x.Amount) == 10, "item with no known recipe: queued as before (the game decides)");

    // gravel
    C(Items.CatOf("Ingot/Stone") == Cat.Gravel && Items.Targets(Cat.Gravel).SequenceEqual(new[] { Cat.Gravel, Cat.Ingot }), "gravel: own [Gravel] box first, then [Ingot]");
    C(Items.TagsOf("Gravel bin [Gravel]").Contains(Cat.Gravel), "[Gravel] tag");
    var boxes = new List<Box> { new Box { Id = 0, Name = "Cargo", Free = 0 }, new Box { Id = 1, Name = "[Gravel]", Free = 10 }, new Box { Id = 2, Name = "[Ingot]", Free = 10 } };
    boxes[0].Items["Ingot/Stone"] = 500; boxes[0].Items["Ingot/Iron"] = 100; foreach (var b in boxes) b.Tags.AddRange(Items.TagsOf(b.Name));
    var mv = Plan.Sort(boxes, k => 0.000127, k => false, 10);
    C(mv.Any(m => m.Key == "Ingot/Stone" && m.To == 1) && mv.Any(m => m.Key == "Ingot/Iron" && m.To == 2), "sort: gravel to [Gravel], iron to [Ingot]");

    // bottles rule
    C(Plan.NeedsRefill(0.5) && Plan.NeedsRefill(0.98) && !Plan.NeedsRefill(0.99) && !Plan.NeedsRefill(1.0), "bottles below 99% go to refill");

    // supply = Plan.Fuel reused: ice shared between two generators that want 1000 and 3000 kg, 2000 kg in cargo
    var gens = new List<Box> { new Box { Id = 0 }, new Box { Id = 1 } };
    var cargo = new List<Box> { new Box { Id = 2 } }; cargo[0].Items["Ore/Ice"] = 2000;
    var fm = Plan.Fuel("Ore/Ice", gens, new double[] { 1000, 3000 }, cargo, 20);
    C(Math.Abs(fm.Where(m => m.To == 0).Sum(m => m.Amount) - 500) < 1e-6 && Math.Abs(fm.Where(m => m.To == 1).Sum(m => m.Amount) - 1500) < 1e-6, "ice shared by need: 500 / 1500");

    // settings
    bool found; var c = Config.Parse("", out found);
    C(c.Ice && c.Ammo && c.Bottles && c.Gravel && c.Alerts && c.IceFill == 50 && c.AmmoFill == 50 && c.GravelEjectAt == 90 && c.CargoAlert == 90 && c.FuelAlertHours == 1, "new features all on by default");
    var c2 = Config.Parse(Config.Defaults().Write(), out found);
    C(c2.Problems.Count == 0 && c2.Ice && c2.GravelEjectAt == 90, "defaults written and read back without problems");
    var c3 = Config.Parse("[HopelessInventory]\nAmmo=off\nGravelEject=75\nFuelAlertHours=3\n", out found);
    C(!c3.Ammo && c3.GravelEjectAt == 75 && c3.FuelAlertHours == 3 && c3.Problems.Count == 0, "settings read");
    var ev = new Ledger(); ev.Add(0, 'G', "Ingot/Stone", 300, "Cargo", "Eject 1"); ev.Add(0, 'B', "OxygenContainerObject/OxygenBottle", 1, "Cargo", "O2 Gen");
    C(ev.Events[0].Text() == "gravel out 300 Gravel Cargo > Eject 1" && ev.Events[1].Text().StartsWith("bottle 1 OxygenBottle"), "ledger texts: " + ev.Events[0].Text() + " | " + ev.Events[1].Text());
    Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAIL");
  }
}
