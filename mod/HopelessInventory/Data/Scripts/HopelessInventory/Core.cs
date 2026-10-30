// Hopeless Inventory -- Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.
//
// PURE logic: no game types here, so every rule is tested off the game (sim/CoreTest.cs).
// Item keys are "Type/Subtype" with the MyObjectBuilder_ prefix removed, e.g. "Component/SteelPlate".
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HopelessInventory
{
    public enum Cat { Ore, Ice, Ingot, Component, Tool, Ammo, Bottle, Misc }

    public static class Items
    {
        public static readonly string[] CatTag = { "[Ore]", "[Ice]", "[Ingot]", "[Component]", "[Tool]", "[Ammo]", "[Bottle]", "[Misc]" };
        public const string LockTag = "[Lock]", NoAutoTag = "[NoAuto]", ScreenTag = "[Inventory]";

        public static string Key(string typeId, string subtype)
        {
            if (typeId.StartsWith("MyObjectBuilder_")) typeId = typeId.Substring(16);
            return typeId + "/" + subtype;
        }
        public static string TypeOf(string key) { int i = key.IndexOf('/'); return i < 0 ? "Component" : key.Substring(0, i); }
        public static string SubOf(string key) { int i = key.IndexOf('/'); return i < 0 ? key : key.Substring(i + 1); }

        public static Cat CatOf(string key)
        {
            string t = TypeOf(key), s = SubOf(key);
            switch (t)
            {
                case "Ore": return s == "Ice" ? Cat.Ice : Cat.Ore;
                case "Ingot": return Cat.Ingot;
                case "Component": return Cat.Component;
                case "PhysicalGunObject": return Cat.Tool;
                case "AmmoMagazine": return Cat.Ammo;
                case "OxygenContainerObject": case "GasContainerObject": return Cat.Bottle;
                default: return Cat.Misc;
            }
        }

        /// Container categories an item may go to, best first (ice falls back to [Ore], bottles to [Tool]).
        public static Cat[] Targets(Cat c)
        {
            switch (c)
            {
                case Cat.Ice: return new[] { Cat.Ice, Cat.Ore };
                case Cat.Bottle: return new[] { Cat.Bottle, Cat.Tool };
                default: return new[] { c };
            }
        }

        /// Category tags in a block name. Case-insensitive. [Ingots] and [Components] also match.
        public static List<Cat> TagsOf(string name)
        {
            var l = new List<Cat>();
            if (string.IsNullOrEmpty(name)) return l;
            string n = name.ToLowerInvariant();
            for (int i = 0; i < CatTag.Length; i++)
            {
                string tag = CatTag[i].ToLowerInvariant();
                string plural = tag.Substring(0, tag.Length - 1) + "s]";
                if (n.Contains(tag) || n.Contains(plural)) l.Add((Cat)i);
            }
            return l;
        }
        public static bool Has(string name, string tag) { return name != null && name.IndexOf(tag, StringComparison.OrdinalIgnoreCase) >= 0; }

        /// Quota names: "SteelPlate" means a component; "Ammo/NATO_25x184mm" or "AmmoMagazine/..." are full keys.
        public static string QuotaKey(string name)
        {
            name = name.Trim();
            int i = name.IndexOf('/');
            if (i < 0) return "Component/" + name;
            string t = name.Substring(0, i), s = name.Substring(i + 1);
            if (t.Equals("Ammo", StringComparison.OrdinalIgnoreCase)) t = "AmmoMagazine";
            if (t.Equals("Tool", StringComparison.OrdinalIgnoreCase)) t = "PhysicalGunObject";
            if (t.Equals("Bottle", StringComparison.OrdinalIgnoreCase)) t = "OxygenContainerObject";
            return t + "/" + s;
        }
        /// Name for screens: ore and ingots say which ("Iron Ore", "Iron Ingot"); ice, stone gravel stay short.
        public static string Display(string key)
        {
            string t = TypeOf(key), sub = SubOf(key);
            if (t == "Ore") return sub == "Ice" || sub == "Stone" ? sub : sub + " Ore";
            if (t == "Ingot") return sub == "Stone" ? "Gravel" : sub + " Ingot";
            return sub;
        }
        public static string QuotaName(string key) { return TypeOf(key) == "Component" ? SubOf(key) : key; }
    }

    /// Settings in the manager's CustomData (INI style). Every feature defaults ON.
    public class Config
    {
        public bool Sort = true, Quotas = true, Refineries = true, Reactors = true, Screens = true, DockedShips = false;
        public double FuelLarge = 50, FuelSmall = 10, RefineryFill = 50, QueueBatch = 100;
        public readonly List<KeyValuePair<string, double>> Quota = new List<KeyValuePair<string, double>>();
        public readonly List<string> OrePriority = new List<string>();   // empty = auto (lowest ingot stock first)
        public readonly List<string> Problems = new List<string>();

        public static readonly string[,] DefaultQuota =
        {
            { "SteelPlate", "1000" }, { "InteriorPlate", "300" }, { "Construction", "500" }, { "Computer", "200" },
            { "MetalGrid", "200" }, { "Motor", "200" }, { "LargeTube", "100" }, { "SmallTube", "300" },
            { "Display", "50" }, { "BulletproofGlass", "100" }, { "PowerCell", "50" }, { "Girder", "100" },
            { "Detector", "20" }, { "RadioCommunication", "20" }, { "Medical", "10" }, { "Reactor", "20" },
            { "Thrust", "50" }, { "SolarCell", "20" },
        };

        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static Config Defaults()
        {
            var c = new Config();
            for (int i = 0; i < DefaultQuota.GetLength(0); i++) c.Quota.Add(new KeyValuePair<string, double>(Items.QuotaKey(DefaultQuota[i, 0]), double.Parse(DefaultQuota[i, 1], Inv)));
            return c;
        }

        /// Parse CustomData. Text outside our sections is kept by Write. Unknown or bad lines go to Problems.
        public static Config Parse(string text, out bool found)
        {
            found = false;
            var c = new Config();
            if (text == null) text = "";
            string sec = null; bool quotaSeen = false;
            foreach (var raw in text.Split('\n'))
            {
                string l = raw.Trim();
                if (l.Length == 0 || l.StartsWith("#") || l.StartsWith(";")) continue;
                if (l.StartsWith("[") && l.EndsWith("]")) { sec = l.Substring(1, l.Length - 2).Trim(); if (sec == Credit.Section) found = true; if (sec == "Quotas") quotaSeen = true; continue; }
                if (sec == Credit.Section)
                {
                    int e = l.IndexOf('='); if (e < 0) { c.Problems.Add("not key=value: " + l); continue; }
                    string k = l.Substring(0, e).Trim(), v = l.Substring(e + 1).Trim();
                    bool b; double d;
                    switch (k.ToLowerInvariant())
                    {
                        case "sort": if (Bool(v, out b)) c.Sort = b; else c.Problems.Add("Sort: " + v); break;
                        case "quotas": if (Bool(v, out b)) c.Quotas = b; else c.Problems.Add("Quotas: " + v); break;
                        case "refineries": if (Bool(v, out b)) c.Refineries = b; else c.Problems.Add("Refineries: " + v); break;
                        case "reactors": if (Bool(v, out b)) c.Reactors = b; else c.Problems.Add("Reactors: " + v); break;
                        case "screens": if (Bool(v, out b)) c.Screens = b; else c.Problems.Add("Screens: " + v); break;
                        case "dockedships": if (Bool(v, out b)) c.DockedShips = b; else c.Problems.Add("DockedShips: " + v); break;
                        case "reactorfuellarge": if (Num(v, 0, 100000, out d)) c.FuelLarge = d; else c.Problems.Add("ReactorFuelLarge: " + v); break;
                        case "reactorfuelsmall": if (Num(v, 0, 100000, out d)) c.FuelSmall = d; else c.Problems.Add("ReactorFuelSmall: " + v); break;
                        case "refineryfill": if (Num(v, 1, 100, out d)) c.RefineryFill = d; else c.Problems.Add("RefineryFill: " + v); break;
                        case "queuebatch": if (Num(v, 1, 100000, out d)) c.QueueBatch = d; else c.Problems.Add("QueueBatch: " + v); break;
                        default: c.Problems.Add("unknown setting " + k); break;
                    }
                }
                else if (sec == "Quotas")
                {
                    int e = l.IndexOf('='); double d;
                    if (e < 0 || !Num(l.Substring(e + 1).Trim(), 0, 1e9, out d)) { c.Problems.Add("quota line: " + l); continue; }
                    c.Quota.Add(new KeyValuePair<string, double>(Items.QuotaKey(l.Substring(0, e)), d));
                }
                else if (sec == "OrePriority")
                {
                    foreach (var p in l.Split(','))
                    {
                        var o = p.Trim(); if (o.Length == 0 || o.Equals("auto", StringComparison.OrdinalIgnoreCase)) continue;
                        c.OrePriority.Add(o);
                    }
                }
            }
            if (!quotaSeen) c.Quota.AddRange(Defaults().Quota);          // no [Quotas] section yet: the defaults
            return c;
        }

        static bool Bool(string v, out bool b)
        {
            v = v.ToLowerInvariant(); b = v == "true" || v == "on" || v == "yes" || v == "1";
            return b || v == "false" || v == "off" || v == "no" || v == "0";
        }
        static bool Num(string v, double lo, double hi, out double d)
        {
            return double.TryParse(v, NumberStyles.Float, Inv, out d) && d >= lo && d <= hi;
        }

        /// Our three sections, written in full (used the first time, so the player sees every setting).
        public string Write()
        {
            var sb = new StringBuilder();
            sb.Append('[').Append(Credit.Section).Append("]\n");
            sb.Append("# ").Append(Credit.Banner()).Append(". Every feature is on by default.\n");
            sb.Append("Sort=").Append(Sort).Append('\n');
            sb.Append("Quotas=").Append(Quotas).Append('\n');
            sb.Append("Refineries=").Append(Refineries).Append('\n');
            sb.Append("Reactors=").Append(Reactors).Append('\n');
            sb.Append("Screens=").Append(Screens).Append('\n');
            sb.Append("# DockedShips=true also sorts ships docked by connector (they may belong to someone else).\n");
            sb.Append("DockedShips=").Append(DockedShips).Append('\n');
            sb.Append("# Uranium (kg) kept in each reactor.\n");
            sb.Append("ReactorFuelLarge=").Append(FuelLarge.ToString(Inv)).Append('\n');
            sb.Append("ReactorFuelSmall=").Append(FuelSmall.ToString(Inv)).Append('\n');
            sb.Append("# Refinery input kept this full (percent of its volume).\n");
            sb.Append("RefineryFill=").Append(RefineryFill.ToString(Inv)).Append('\n');
            sb.Append("# Most of one item put in the assembler queues at one time.\n");
            sb.Append("QueueBatch=").Append(QueueBatch.ToString(Inv)).Append('\n');
            sb.Append("\n[Quotas]\n# Keep this many in stock. Name = component; use Ammo/<subtype>, Tool/<subtype> or Bottle/<subtype> for others.\n");
            foreach (var q in Quota) sb.Append(Items.QuotaName(q.Key)).Append('=').Append(q.Value.ToString(Inv)).Append('\n');
            sb.Append("\n[OrePriority]\n# Ore names, best first, e.g. Platinum, Uranium, Iron. Empty or auto = the ingot you have least of first.\nauto\n");
            return sb.ToString();
        }
    }

    // ------------------------------------------------------------------ planners (PURE)

    public struct Move { public int From, To; public string Key; public double Amount; public override string ToString() { return Key + " " + Amount + " " + From + "->" + To; } }
    public struct Order { public int Assembler; public string Key; public double Amount; }

    public class Box   // one inventory as the planner sees it
    {
        public int Id; public string Name = ""; public double Free;            // free volume, m3
        public readonly List<Cat> Tags = new List<Cat>();
        public bool Locked, Source = true;                                     // Source: items may be taken out
        public readonly Dictionary<string, double> Items = new Dictionary<string, double>();
    }

    public static class Plan
    {
        /// Sorting: every item in a source box that is not tagged for its category goes to a box tagged for it,
        /// the one with most free volume first. vol(key) = m3 per unit; whole(key) = whole units only.
        public static List<Move> Sort(List<Box> boxes, Func<string, double> vol, Func<string, bool> whole, int budget)
        {
            var moves = new List<Move>();
            foreach (var src in boxes)
            {
                if (src.Locked || !src.Source) continue;
                foreach (var kv in src.Items)
                {
                    if (moves.Count >= budget) return moves;
                    var cat = Items.CatOf(kv.Key);
                    var targets = Items.Targets(cat);
                    bool home = false; foreach (var t in targets) if (src.Tags.Contains(t)) home = true;
                    if (home) continue;
                    double left = kv.Value, v = Math.Max(vol(kv.Key), 1e-9);
                    foreach (var t in targets)
                    {
                        if (left <= 0) break;
                        var dests = boxes.FindAll(b => !b.Locked && b != src && b.Tags.Contains(t) && b.Free > v * 0.999);
                        dests.Sort((a, b) => b.Free.CompareTo(a.Free));
                        foreach (var d in dests)
                        {
                            if (left <= 0 || moves.Count >= budget) break;
                            double fit = d.Free / v; if (whole(kv.Key)) fit = Math.Floor(fit);
                            double amt = Math.Min(left, fit); if (amt <= 0) continue;
                            moves.Add(new Move { From = src.Id, To = d.Id, Key = kv.Key, Amount = amt });
                            d.Free -= amt * v; left -= amt;
                        }
                    }
                }
            }
            return moves;
        }

        /// Quotas: shortfall = quota - stock - already queued; split over the assemblers that can make it.
        /// canMake(assembler, key). At most batch per item per call.
        public static List<Order> Queue(List<KeyValuePair<string, double>> quota, Dictionary<string, double> stock, Dictionary<string, double> queued,
            int assemblers, Func<int, string, bool> canMake, double batch)
        {
            var o = new List<Order>();
            foreach (var q in quota)
            {
                double have, inQ; stock.TryGetValue(q.Key, out have); queued.TryGetValue(q.Key, out inQ);
                double need = Math.Min(Math.Floor(q.Value - have - inQ), batch);
                if (need < 1) continue;
                var able = new List<int>(); for (int a = 0; a < assemblers; a++) if (canMake(a, q.Key)) able.Add(a);
                if (able.Count == 0) continue;
                double each = Math.Floor(need / able.Count), rest = need - each * able.Count;
                for (int i = 0; i < able.Count; i++)
                {
                    double amt = each + (i < rest ? 1 : 0);
                    if (amt >= 1) o.Add(new Order { Assembler = able[i], Key = q.Key, Amount = amt });
                }
            }
            return o;
        }

        /// Ore order for the refineries: the priority list first (ores in stock only), then the rest by the
        /// ingot you have least of. ingotOf(ore) = the ingot key that ore makes, or null.
        public static List<string> OreOrder(List<string> priority, Dictionary<string, double> oreStock, Dictionary<string, double> ingotStock, Func<string, string> ingotOf)
        {
            var l = new List<string>();
            foreach (var p in priority) { string k = "Ore/" + p; double a; if (oreStock.TryGetValue(k, out a) && a > 0 && !l.Contains(k)) l.Add(k); }
            var rest = new List<string>();
            foreach (var kv in oreStock) if (kv.Value > 0 && !l.Contains(kv.Key) && ingotOf(kv.Key) != null) rest.Add(kv.Key);
            rest.Sort((a, b) =>
            {
                double ia, ib; ingotStock.TryGetValue(ingotOf(a), out ia); ingotStock.TryGetValue(ingotOf(b), out ib);
                int c = ia.CompareTo(ib); return c != 0 ? c : string.CompareOrdinal(a, b);
            });
            l.AddRange(rest);
            return l;
        }

        /// Refineries: fill each refinery's input with the first ore in order it can refine, up to fill (m3 free
        /// to use = Free). Ore in cargo is shared equally between the refineries that want the same ore.
        public static List<Move> Refine(List<string> order, List<Box> refineries, List<Box> cargo, Func<int, string, bool> canRefine,
            Func<string, double> vol, int budget)
        {
            var moves = new List<Move>();
            var want = new Dictionary<string, List<Box>>();
            foreach (var r in refineries)
            {
                if (r.Free <= 0) continue;
                foreach (var ore in order) if (canRefine(r.Id, ore)) { List<Box> l; if (!want.TryGetValue(ore, out l)) want[ore] = l = new List<Box>(); l.Add(r); break; }
            }
            foreach (var ore in order)
            {
                List<Box> rs; if (!want.TryGetValue(ore, out rs)) continue;
                double v = Math.Max(vol(ore), 1e-9), total = 0;
                foreach (var c in cargo) { double a; if (!c.Locked && c.Items.TryGetValue(ore, out a)) total += a; }
                if (total <= 0) continue;
                double share = total / rs.Count;
                foreach (var r in rs)
                {
                    double need = Math.Min(share, r.Free / v);
                    foreach (var c in cargo)
                    {
                        if (need <= 1e-6 || moves.Count >= budget) break;
                        double a; if (c.Locked || !c.Items.TryGetValue(ore, out a) || a <= 0) continue;
                        double amt = Math.Min(a, need);
                        moves.Add(new Move { From = c.Id, To = r.Id, Key = ore, Amount = amt });
                        c.Items[ore] = a - amt; need -= amt; r.Free -= amt * v;
                    }
                }
            }
            return moves;
        }

        /// Reactors: bring each up to its target (kg of fuel). Not enough fuel: share it so all get the same
        /// fraction of their target. fuel = the fuel key. target[i] = kg wanted, have[i] = kg now.
        public static List<Move> Fuel(string fuel, List<Box> reactors, double[] target, List<Box> cargo, int budget)
        {
            var moves = new List<Move>();
            double avail = 0; foreach (var c in cargo) { double a; if (!c.Locked && c.Items.TryGetValue(fuel, out a)) avail += a; }
            double needAll = 0; var need = new double[reactors.Count];
            for (int i = 0; i < reactors.Count; i++) { double h; reactors[i].Items.TryGetValue(fuel, out h); need[i] = Math.Max(0, target[i] - h); needAll += need[i]; }
            if (needAll <= 0 || avail <= 0) return moves;
            double f = Math.Min(1, avail / needAll);
            for (int i = 0; i < reactors.Count; i++)
            {
                double give = need[i] * f;
                foreach (var c in cargo)
                {
                    if (give <= 1e-6 || moves.Count >= budget) break;
                    double a; if (c.Locked || !c.Items.TryGetValue(fuel, out a) || a <= 0) continue;
                    double amt = Math.Min(a, give);
                    moves.Add(new Move { From = c.Id, To = reactors[i].Id, Key = fuel, Amount = amt });
                    c.Items[fuel] = a - amt; give -= amt;
                }
            }
            return moves;
        }
    }
}
