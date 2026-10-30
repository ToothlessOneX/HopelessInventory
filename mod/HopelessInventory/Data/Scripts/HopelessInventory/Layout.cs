// Hopeless Inventory -- Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.
//
// Screen layout. PURE: View in, sprites out. The game draws these sprites; sim/ScreenDump.cs writes the same
// sprites to files so the previews are rendered from this exact code.
using System;
using System.Collections.Generic;
using VRage.Game.GUI.TextPanel;
using VRageMath;

namespace HopelessInventory
{
    public class View
    {
        public string Ship = "", State = "ACTIVE";                 // ACTIVE / STANDBY / OFF
        public double CargoUsed, CargoMax;                         // m3, all cargo containers
        public readonly double[] CatAmount = new double[9];        // per Cat: kg for ore/ice/ingot, count for the rest
        public readonly bool[] CatHasBox = new bool[9];            // a container is tagged for the category
        public readonly List<Row> Quotas = new List<Row>();        // Have, Target, Queued
        public readonly List<Row> Refineries = new List<Row>();    // Name, Text (ore), Have = fill %
        public readonly List<Row> Reactors = new List<Row>();      // Name, Have kg, Target kg
        public int Assemblers, AssemblersBusy, Moves, Orders, Blocked, Cycle;
        public readonly List<Row> Ledger = new List<Row>();        // Name, Have, Target = IN/h, Queued = OUT/h, Text = lasts
        public readonly List<string> Events = new List<string>();  // newest first
        public double LedgerHours; public bool LedgerServer = true; public string FuelLasts = "";
        public readonly List<string> Needs = new List<string>();   // "Motor: needs 140 Iron Ingot"
        public readonly List<string> Alerts = new List<string>();
        public string Note = "";
        public readonly List<string> Extra = new List<string>();   // PRODUCTION page: build list, docked ships, disassembly; "!" first = warning
        public class Row { public string Name = "", Text = "", Key; public double Have, Target, Queued; }

        /// Multiplayer: the server's ledger page (rows, events, fuel time) as text, for clients. PURE.
        public string LedgerWire()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("HILW1\t").Append(LedgerHours.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append('\t').Append(Clean(FuelLasts)).Append('\n');
            foreach (var r in Ledger) sb.Append("R\t").Append(Clean(r.Name)).Append('\t').Append(N(r.Have)).Append('\t').Append(N(r.Target)).Append('\t').Append(N(r.Queued)).Append('\t').Append(Clean(r.Text)).Append('\n');
            foreach (var e in Events) sb.Append("E\t").Append(Clean(e)).Append('\n');
            return sb.ToString();
        }
        /// Read LedgerWire text into this view. False (and nothing changed) when it is not ledger text.
        public bool ApplyLedgerWire(string w)
        {
            if (w == null || !w.StartsWith("HILW1\t")) return false;
            var lines = w.Split('\n'); var h = lines[0].Split('\t'); double d;
            var rows = new List<Row>(); var ev = new List<string>();
            for (int i = 1; i < lines.Length; i++)
            {
                var f = lines[i].Split('\t');
                if (f[0] == "R" && f.Length >= 6) rows.Add(new Row { Name = f[1], Have = P(f[2]), Target = P(f[3]), Queued = P(f[4]), Text = f[5] });
                else if (f[0] == "E" && f.Length >= 2) ev.Add(f[1]);
            }
            Ledger.Clear(); Ledger.AddRange(rows); Events.Clear(); Events.AddRange(ev);
            LedgerHours = h.Length > 1 && double.TryParse(h[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d) ? d : 0;
            FuelLasts = h.Length > 2 ? h[2] : ""; LedgerServer = true;
            return true;
        }
        static string Clean(string t) { return (t ?? "").Replace('\t', ' ').Replace('\n', ' ').Replace('\r', ' '); }
        static string N(double v) { return v.ToString("R", System.Globalization.CultureInfo.InvariantCulture); }
        static double P(string t) { double d; return double.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d) ? d : 0; }
    }

    public static class Layout
    {
        public static readonly string[] CatName = { "ORE", "ICE", "INGOTS", "COMPONENTS", "TOOLS", "AMMO", "BOTTLES", "OTHER", "GRAVEL" };
        static Color Bg = new Color(6, 12, 24), Panel = new Color(14, 26, 46), Line = new Color(40, 110, 200), Txt = new Color(200, 225, 255),
            Dim = new Color(100, 130, 170), Ok = new Color(60, 200, 110), Warn = new Color(230, 180, 40), Bad = new Color(230, 70, 60);

        public const int Pages = 4;

        /// page 0 STOCK, 1 QUOTAS, 2 PRODUCTION. vp = the visible part of the surface texture.
        public static void Build(View v, RectangleF vp, int page, List<MySprite> o, TouchUi ui = null)
        {
            if (ui != null) ui.Hits.Clear();
            float W = vp.Width, H = vp.Height, X = vp.X, Y = vp.Y, s = Math.Min(W / 512f, H / 400f);     // a 512x400 design area
            Rect(o, X + W / 2, Y + H / 2, W, H, Bg);
            Rect(o, X + W / 2, Y + 31 * s, W, 62 * s, Panel);
            Rect(o, X + W / 2, Y + 63 * s, W, 2 * s, Line);
            string[] title = { "INVENTORY", "QUOTAS", "PRODUCTION", "LEDGER" };
            Text(o, title[page % Pages], X + 14 * s, Y + 8 * s, 0.8f * s, Txt, TextAlignment.LEFT);
            Color sc = v.State == "ACTIVE" ? Ok : v.State == "STANDBY" ? Warn : Bad;
            Text(o, v.State, X + W - 14 * s, Y + 8 * s, 0.6f * s, sc, TextAlignment.RIGHT);
            if (ui == null) Text(o, Trim(v.Ship, 34) + "   page " + (page % Pages + 1) + "/" + Pages, X + 14 * s, Y + 38 * s, 0.42f * s, Dim, TextAlignment.LEFT);
            else
            {
                // touch tabs on the right of the second header line
                Text(o, Trim(v.Ship, 16), X + 14 * s, Y + 38 * s, 0.42f * s, Dim, TextAlignment.LEFT);
                string[] tab = { "INV", "QUOTA", "PROD", "LEDGER", "AUTO" }; float[] tw = { 44, 62, 52, 66, 54 };
                float tx = X + W - 8 * s; for (int i = tab.Length - 1; i >= 0; i--) tx -= (tw[i] + 4) * s;
                for (int i = 0; i < tab.Length; i++)
                {
                    int id = i < Pages ? Btn.Tab + i : Btn.Auto;
                    bool on = i < Pages ? ui.Page == i : ui.Page < 0;
                    Button(o, ui, id, null, tx, Y + 36 * s, tw[i] * s, 22 * s, tab[i], on, s);
                    tx += (tw[i] + 4) * s;
                }
            }
            float y = Y + 76 * s;
            switch (page % Pages)
            {
                case 0: Stock(v, o, X, y, W, s); break;
                case 1: Quota(v, o, X, y, W, H - (y - Y) - 30 * s, s, ui); break;
                case 2: Production(v, o, X, y, W, H - (y - Y) - 30 * s, s); break;
                default: LedgerPage(v, o, X, y, W, H - (y - Y) - 30 * s, s); break;
            }
            // footer: what the manager did in its last cycle (probe)
            if (v.Alerts.Count > 0)
            {
                Rect(o, X + W / 2, Y + H - 14 * s, W, 28 * s, new Color(120, 20, 20));
                Text(o, Trim("! " + v.Alerts[0] + (v.Alerts.Count > 1 ? "  (+" + (v.Alerts.Count - 1) + ")" : ""), 58), X + 14 * s, Y + H - 25 * s, 0.42f * s, new Color(255, 225, 225), TextAlignment.LEFT);
                return;
            }
            Rect(o, X + W / 2, Y + H - 14 * s, W, 28 * s, Panel);
            if (ui != null && ui.ShowToast) { Text(o, Trim(ui.Toast, 60), X + 14 * s, Y + H - 24 * s, 0.4f * s, Txt, TextAlignment.LEFT); Cursor(o, ui, s); return; }
            string f = v.State == "ACTIVE" ? "cycle " + v.Cycle + ": moved " + v.Moves + ", queued " + v.Orders + (v.Blocked > 0 ? ", " + v.Blocked + " blocked by conveyors" : "") : v.Note;
            Text(o, Trim(f, 60), X + 14 * s, Y + H - 24 * s, 0.4f * s, v.Blocked > 0 ? Warn : Dim, TextAlignment.LEFT);
            Cursor(o, ui, s);
        }

        /// A touch button: drawn, and its rectangle kept for the click test (top-left x, y).
        static void Button(List<MySprite> o, TouchUi ui, int id, string key, float x, float y, float w, float h, string label, bool on, float s)
        {
            bool hov = ui.Hover == id && ui.HoverKey == key, prs = ui.Pressed == id && ui.PressedKey == key;
            Rect(o, x + w / 2, y + h / 2, w, h, prs ? Line : hov ? new Color(30, 60, 100) : on ? new Color(24, 48, 84) : Bg);
            Rect(o, x + w / 2, y + h - 1 * s, w, 2 * s, on ? Ok : Line);
            Text(o, label, x + w / 2, y + 2 * s, 0.38f * s, on || hov ? Txt : Dim, TextAlignment.CENTER);
            ui.Hits.Add(new Hit { R = new RectangleF(x, y, w, h), Id = id, Key = key });
        }

        static void Cursor(List<MySprite> o, TouchUi ui, float s)
        {
            if (ui == null || !ui.Over) return;
            Rect(o, ui.X, ui.Y, 10 * s, 2 * s, Txt); Rect(o, ui.X, ui.Y, 2 * s, 10 * s, Txt);
        }

        static void Stock(View v, List<MySprite> o, float X, float y, float W, float s)
        {
            double pct = v.CargoMax > 0 ? v.CargoUsed / v.CargoMax : 0;
            Text(o, "CARGO " + Pct(pct) + "  (" + Vol(v.CargoUsed) + " / " + Vol(v.CargoMax) + ")", X + 14 * s, y, 0.5f * s, Txt, TextAlignment.LEFT);
            y += 26 * s; Bar(o, X + 14 * s, y, W - 28 * s, 14 * s, pct, pct > 0.9 ? Bad : pct > 0.75 ? Warn : Ok);
            y += 28 * s;
            for (int i = 0; i < CatName.Length; i++)
            {
                bool kg = i <= 2 || i == (int)Cat.Gravel;
                Text(o, CatName[i], X + 14 * s, y, 0.5f * s, Txt, TextAlignment.LEFT);
                Text(o, kg ? Kg(v.CatAmount[i]) : Count(v.CatAmount[i]), X + W * 0.62f, y, 0.5f * s, Txt, TextAlignment.RIGHT);
                Text(o, v.CatHasBox[i] ? Items.CatTag[i] : "no " + Items.CatTag[i] + " box", X + W - 14 * s, y + 3 * s, 0.4f * s, v.CatHasBox[i] ? Dim : Warn, TextAlignment.RIGHT);
                y += 30 * s;
            }
        }

        static void Quota(View v, List<MySprite> o, float X, float y, float W, float room, float s, TouchUi ui)
        {
            if (v.Quotas.Count == 0) { Text(o, "No quotas. Add them in [Quotas] in the manager's Custom Data.", X + 14 * s, y, 0.45f * s, Dim, TextAlignment.LEFT); return; }
            Text(o, "ITEM", X + 14 * s, y, 0.42f * s, Dim, TextAlignment.LEFT);
            Text(o, "HAVE / KEEP   QUEUED", X + W - 14 * s, y, 0.42f * s, Dim, TextAlignment.RIGHT);
            y += 24 * s;
            int needLines = Math.Min(2, v.Needs.Count);
            int rows = Math.Max(1, (int)((room - 24 * s - needLines * 22 * s) / (30 * s)));
            var list = new List<View.Row>(v.Quotas);
            list.Sort((a, b) => Ratio(a).CompareTo(Ratio(b)));                    // shortest first
            for (int i = 0; i < list.Count && i < rows; i++)
            {
                var r = list[i]; double q = Ratio(r);
                Color c = q >= 1 ? Ok : r.Queued > 0 ? Warn : Bad;
                Text(o, Trim(r.Name, 18), X + 14 * s, y, 0.45f * s, Txt, TextAlignment.LEFT);
                if (ui == null)
                {
                    Bar(o, X + W * 0.40f, y + 6 * s, W * 0.22f, 12 * s, q, c);
                    Text(o, Count(r.Have) + " / " + Count(r.Target), X + W * 0.86f, y, 0.42f * s, c, TextAlignment.RIGHT);
                }
                else
                {
                    Bar(o, X + W * 0.36f, y + 6 * s, W * 0.14f, 12 * s, q, c);
                    Text(o, Count(r.Have) + " / " + Count(r.Target), X + W * 0.73f, y, 0.42f * s, c, TextAlignment.RIGHT);
                    Button(o, ui, Btn.Minus, r.Key, X + W * 0.745f, y - 1 * s, W * 0.06f, 24 * s, "-", false, s);
                    Button(o, ui, Btn.Plus, r.Key, X + W * 0.81f, y - 1 * s, W * 0.06f, 24 * s, "+", false, s);
                }
                Text(o, r.Queued > 0 ? Count(r.Queued) : "-", X + W - 14 * s, y, 0.42f * s, Dim, TextAlignment.RIGHT);
                y += 30 * s;
            }
            if (list.Count > rows && needLines == 0) Text(o, "+ " + (list.Count - rows) + " more (all others full first)", X + 14 * s, y, 0.38f * s, Dim, TextAlignment.LEFT);
            for (int i = 0; i < needLines; i++) { Text(o, Trim("WAITING  " + v.Needs[i], 60), X + 14 * s, y, 0.38f * s, Warn, TextAlignment.LEFT); y += 22 * s; }
        }

        static void Production(View v, List<MySprite> o, float X, float y, float W, float room, float s)
        {
            Text(o, "ASSEMBLERS  " + v.AssemblersBusy + " of " + v.Assemblers + " working", X + 14 * s, y, 0.5f * s, Txt, TextAlignment.LEFT);
            y += 32 * s;
            Text(o, "REFINERIES", X + 14 * s, y, 0.45f * s, Dim, TextAlignment.LEFT); y += 24 * s;
            int extra = Math.Min(4, v.Extra.Count);
            // rows that fit: 92 = the fixed lines (title 32, two labels 24 + 24, gaps 8 + 4); refineries get what reactors leave
            int total = Math.Max(2, (int)((room - 92 * s - extra * 22 * s) / (26 * s)));
            int refRows = Math.Min(v.Refineries.Count, Math.Max(1, total - Math.Min(v.Reactors.Count, total / 2)));
            int reaRows = Math.Max(1, total - Math.Max(1, refRows));
            if (v.Refineries.Count == 0) { Text(o, "none", X + 24 * s, y, 0.42f * s, Dim, TextAlignment.LEFT); y += 26 * s; }
            for (int i = 0; i < v.Refineries.Count && i < refRows; i++)
            {
                var r = v.Refineries[i];
                Text(o, Trim(r.Name, 16), X + 24 * s, y, 0.42f * s, Txt, TextAlignment.LEFT);
                Text(o, r.Text.Length > 0 ? r.Text : "empty", X + W * 0.58f, y, 0.42f * s, r.Text.Length > 0 ? Txt : Warn, TextAlignment.RIGHT);
                Bar(o, X + W * 0.62f, y + 6 * s, W * 0.34f, 12 * s, r.Have / 100.0, r.Have > 5 ? Ok : Warn);
                y += 26 * s;
            }
            y += 8 * s;
            Text(o, "REACTORS (uranium)", X + 14 * s, y, 0.45f * s, Dim, TextAlignment.LEFT); y += 24 * s;
            if (v.Reactors.Count == 0) Text(o, "none", X + 24 * s, y, 0.42f * s, Dim, TextAlignment.LEFT);
            for (int i = 0; i < v.Reactors.Count && i < reaRows; i++)
            {
                var r = v.Reactors[i]; double q = r.Target > 0 ? r.Have / r.Target : 1;
                Color c = q >= 0.99 ? Ok : q > 0.25 ? Warn : Bad;
                Text(o, Trim(r.Name, 16), X + 24 * s, y, 0.42f * s, Txt, TextAlignment.LEFT);
                Text(o, Kg(r.Have) + " / " + Kg(r.Target), X + W * 0.58f, y, 0.42f * s, c, TextAlignment.RIGHT);
                Bar(o, X + W * 0.62f, y + 6 * s, W * 0.34f, 12 * s, q, c);
                y += 26 * s;
            }
            if (v.Reactors.Count == 0) y += 26 * s;
            y += 4 * s;
            for (int i = 0; i < extra; i++)
            {
                string t = v.Extra[i]; bool warn = t.StartsWith("!");
                Text(o, Trim(warn ? t.Substring(1) : t, 60), X + 14 * s, y, 0.38f * s, warn ? Warn : Txt, TextAlignment.LEFT); y += 22 * s;
            }
        }

        /// "[Inventory:2]" -> 2. PURE.
        public static int SurfaceIndex(string name)
        {
            int i = name.IndexOf("[Inventory:", StringComparison.OrdinalIgnoreCase); if (i < 0) return 0;
            int e = name.IndexOf(']', i); if (e < 0) return 0;
            int n; return int.TryParse(name.Substring(i + 11, e - i - 11), out n) && n >= 0 ? n : 0;
        }
        /// A screen named with QUOTAS / PRODUCTION / STOCK / LEDGER keeps that page; others rotate (each one a page ahead). PURE.
        public static int PageFor(string name, int rotating)
        {
            string n = name.ToUpperInvariant();
            if (n.Contains("QUOTA")) return 1;
            if (n.Contains("PRODUCTION")) return 2;
            if (n.Contains("STOCK")) return 0;
            if (n.Contains("LEDGER")) return 3;
            return rotating % Layout.Pages;
        }

        static void LedgerPage(View v, List<MySprite> o, float X, float y, float W, float room, float s)
        {
            float yEnd = y + room;
            Text(o, "LAST " + (v.LedgerHours >= 0.95 ? "HOUR" : (v.LedgerHours * 60).ToString("0") + " MIN") + (v.FuelLasts.Length > 0 ? "     URANIUM LASTS " + v.FuelLasts : ""), X + 14 * s, y, 0.45f * s, Txt, TextAlignment.LEFT);
            y += 24 * s;
            Text(o, "ITEM", X + 14 * s, y, 0.38f * s, Dim, TextAlignment.LEFT);
            Text(o, "STOCK", X + W * 0.52f, y, 0.38f * s, Dim, TextAlignment.RIGHT);
            Text(o, "IN/h", X + W * 0.67f, y, 0.38f * s, Dim, TextAlignment.RIGHT);
            Text(o, "OUT/h", X + W * 0.82f, y, 0.38f * s, Dim, TextAlignment.RIGHT);
            Text(o, "LASTS", X + W - 14 * s, y, 0.38f * s, Dim, TextAlignment.RIGHT);
            y += 20 * s;
            int rows = Math.Max(1, (int)((room * 0.55f - 44 * s) / (22 * s)));          // the top half: rates
            if (v.Ledger.Count == 0) { Text(o, v.LedgerHours < 2.0 / 60 ? "measuring (needs 2 minutes)" : "nothing came in or went out", X + 14 * s, y, 0.4f * s, Dim, TextAlignment.LEFT); y += 22 * s; }
            for (int i = 0; i < v.Ledger.Count && i < rows; i++)
            {
                var r = v.Ledger[i]; bool low = r.Text != "-" && !r.Text.StartsWith("> ") && r.Text.EndsWith("h") && Lt(r.Text, 2);
                Text(o, Trim(r.Name, 16), X + 14 * s, y, 0.4f * s, Txt, TextAlignment.LEFT);
                Text(o, Count(r.Have), X + W * 0.52f, y, 0.4f * s, Txt, TextAlignment.RIGHT);
                Text(o, r.Target > 0 ? "+" + Count(r.Target) : "-", X + W * 0.67f, y, 0.4f * s, r.Target > 0 ? Ok : Dim, TextAlignment.RIGHT);
                Text(o, r.Queued > 0 ? "-" + Count(r.Queued) : "-", X + W * 0.82f, y, 0.4f * s, r.Queued > 0 ? Warn : Dim, TextAlignment.RIGHT);
                Text(o, r.Text, X + W - 14 * s, y, 0.4f * s, low ? Bad : Dim, TextAlignment.RIGHT);
                y += 22 * s;
            }
            y += 8 * s;
            Text(o, "RECENT" + (v.LedgerServer ? "" : " (kept by the server)"), X + 14 * s, y, 0.4f * s, Dim, TextAlignment.LEFT); y += 20 * s;
            for (int i = 0; i < v.Events.Count; i++)
            {
                if (y + 19 * s > yEnd) break;
                Text(o, Trim(v.Events[i], 64), X + 14 * s, y, 0.36f * s, i == 0 ? Txt : Dim, TextAlignment.LEFT);
                y += 19 * s;
            }
            if (v.Events.Count == 0) Text(o, v.LedgerServer ? "no moves or orders yet" : "", X + 14 * s, y, 0.36f * s, Dim, TextAlignment.LEFT);
        }
        static bool Lt(string hours, double max) { double h; return double.TryParse(hours.TrimEnd('h'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out h) && h < max; }
        public static string Hours(double h) { return double.IsInfinity(h) || h > 999 ? "-" : h >= 10 ? h.ToString("0") + "h" : h.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "h"; }
        public static string Ago(double sec) { return sec < 60 ? sec.ToString("0") + "s" : sec < 3600 ? (sec / 60).ToString("0") + "m" : (sec / 3600).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "h"; }

        static double Ratio(View.Row r) { return r.Target > 0 ? r.Have / r.Target : 1; }

        // ---- primitives
        static void Rect(List<MySprite> o, float cx, float cy, float w, float h, Color c)
        { o.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", new Vector2(cx, cy), new Vector2(w, h), c, null, TextAlignment.CENTER, 0)); }
        static void Text(List<MySprite> o, string t, float x, float y, float scale, Color c, TextAlignment a)
        { o.Add(new MySprite(SpriteType.TEXT, t, new Vector2(x, y), null, c, "White", a, scale)); }
        static void Bar(List<MySprite> o, float x, float y, float w, float h, double f, Color c)
        {
            f = Math.Max(0, Math.Min(1, f));
            Rect(o, x + w / 2, y + h / 2, w, h, Panel);
            if (f > 0) Rect(o, x + (float)(w * f) / 2, y + h / 2, (float)(w * f), h, c);
        }
        public static string Trim(string t, int n) { return t == null ? "" : t.Length <= n ? t : t.Substring(0, n - 1) + "~"; }
        public static string Pct(double f) { return (f * 100).ToString("0") + "%"; }
        public static string Kg(double kg) { return kg >= 1e6 ? (kg / 1e6).ToString("0.0") + " kt" : kg >= 1e4 ? (kg / 1e3).ToString("0") + " t" : kg >= 1e3 ? (kg / 1e3).ToString("0.0") + " t" : kg.ToString("0") + " kg"; }
        public static string Count(double n) { return n >= 1e6 ? (n / 1e6).ToString("0.0") + "M" : n >= 1e4 ? (n / 1e3).ToString("0") + "k" : n.ToString("0"); }
        public static string Vol(double m3) { return m3 >= 100 ? m3.ToString("0") + " m3" : m3.ToString("0.0") + " m3"; }
    }
}
