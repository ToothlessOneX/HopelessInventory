// Hopeless Inventory v0.5 -- off-game tests: touch (screen quad ray, tabs, - / + repeat), quota editing of Custom Data,
// the multiplayer ledger page text, the network channel.
using System; using System.Collections.Generic; using System.Linq; using HopelessInventory; using VRageMath;
class V5 {
  static int fails; static void C(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
  static void Main(string[] a) {
    Credit.Sink = s => { };
    // screen quad: large block (half 1.25 m). Centre of the quad, seen from 2 m in front along its normal.
    double h = 1.25; Vector3D tl = ScreenQuad.TL * h, tr = ScreenQuad.TR * h, bl = ScreenQuad.BL * h;
    Vector3D c = (tr + bl) * 0.5, nOut = Vector3D.Normalize(Vector3D.Cross(bl - tl, tr - tl));
    C(nOut.Z < -0.9 && nOut.Y > 0.2, "screen faces the block front (-Z), tilted up: n = " + nOut.ToString());
    double u, v, t;
    C(ScreenQuad.Ray(c + nOut * 2, -nOut, h, 10, out u, out v, out t) && Math.Abs(u - 0.5) < 1e-9 && Math.Abs(v - 0.5) < 1e-9 && Math.Abs(t - 2) < 1e-9, "centre hit: u v 0.5 0.5 at 2 m");
    var eye = new Vector3D(0, 0.6, -3.0);                      // a standing player in front of the block
    var aimTL = Vector3D.Normalize(tl + (tr - tl) * 0.02 + (bl - tl) * 0.02 - eye);
    C(ScreenQuad.Ray(eye, aimTL, h, 10, out u, out v, out t) && Math.Abs(u - 0.02) < 1e-9 && Math.Abs(v - 0.02) < 1e-9, "near the viewer's top-left corner: u " + u.ToString("0.000") + " v " + v.ToString("0.000") + " (UV 0,0 = top-left)");
    var aimR = Vector3D.Normalize(tl + (tr - tl) * 0.9 + (bl - tl) * 0.5 - eye);
    C(ScreenQuad.Ray(eye, aimR, h, 10, out u, out v, out t) && u > 0.89 && u < 0.91, "u grows to the viewer's right (local -X)");
    C(!ScreenQuad.Ray(c - nOut * 2, nOut, h, 10, out u, out v, out t), "from behind the lid: no hit");
    C(!ScreenQuad.Ray(c + nOut * 20, -nOut, h, 10, out u, out v, out t), "out of reach: no hit");
    C(!ScreenQuad.Ray(eye, Vector3D.Normalize(new Vector3D(3, 0, 1)), h, 10, out u, out v, out t), "looking away: no hit");
    // small block (half 0.25): same u v
    C(ScreenQuad.Ray(c / 5 + nOut * 1, -nOut, 0.25, 10, out u, out v, out t) && Math.Abs(u - 0.5) < 1e-9, "small block: same quad scaled");

    // touch UI: tab on release, - / + on press and every redraw after 4 held
    var ui = new TouchUi(); var cmds = new List<TouchCmd>();
    ui.Hits.Add(new Hit { R = new RectangleF(10, 10, 40, 20), Id = Btn.Tab + 1 });
    ui.Hits.Add(new Hit { R = new RectangleF(100, 100, 20, 20), Id = Btn.Plus, Key = "Component/Motor" });
    ui.Hits.Add(new Hit { R = new RectangleF(100, 130, 20, 20), Id = Btn.Plus, Key = "Component/SteelPlate" });
    var L = new TouchLatch(); L.Press(20, 15); L.Release(true, 22, 16); L.Move(true, 22, 16, false); L.Drain(ui, Vector2.Zero, cmds);
    C(ui.Page == 1 && cmds.Count == 0, "tab QUOTA: page sticks on 1 after one quick click inside one redraw");
    L.Press(105, 105); L.Move(true, 105, 105, true); L.Drain(ui, Vector2.Zero, cmds);
    C(cmds.Count == 1 && cmds[0].Key == "Component/Motor" && cmds[0].Sign == 1, "+ fires on press with the row's item");
    for (int i = 0; i < 6; i++) L.Drain(ui, Vector2.Zero, cmds);
    C(cmds.Count == 1 + 4, "held: repeats from the 4th redraw counting the press redraw (0.5 s at 6 a second) (got " + (cmds.Count - 1) + " repeats in 6 redraws)");
    L.Move(true, 105, 135, true); L.Drain(ui, Vector2.Zero, cmds); int n = cmds.Count;
    L.Drain(ui, Vector2.Zero, cmds); L.Drain(ui, Vector2.Zero, cmds);
    C(cmds.Count == n && cmds.All(x => x.Key == "Component/Motor"), "slide onto another row's + while held: no repeat there");
    L.Release(true, 105, 135); L.Move(true, 105, 135, false); L.Drain(ui, Vector2.Zero, cmds);
    ui.Hits.Add(new Hit { R = new RectangleF(200, 10, 40, 20), Id = Btn.Auto });
    L.Press(210, 15); L.Release(true, 210, 15); L.Drain(ui, Vector2.Zero, cmds);
    C(ui.Page == -1, "AUTO: pages rotate again");
    var L2 = new TouchLatch(); var ui2 = new TouchUi(); ui2.Hits.Add(new Hit { R = new RectangleF(10, 10, 40, 20), Id = Btn.Tab + 2 });
    L2.Press(20, 15); L2.Release(true, 80, 80); L2.Drain(ui2, Vector2.Zero, cmds);
    C(ui2.Page == -1, "press on a tab, release outside: nothing");
    var L3 = new TouchLatch(); var ui3 = new TouchUi(); ui3.Hits.Add(new Hit { R = new RectangleF(10, 60, 40, 20), Id = Btn.Tab + 3 });
    L3.Press(20, 15); L3.Release(true, 20, 15); L3.Drain(ui3, new Vector2(0, 50), cmds);
    C(ui3.Page == 3, "viewport offset added (surface pixel -> texture pixel)");

    // quota steps
    C(QuotaEdit.Next(30, 1) == 35 && QuotaEdit.Next(48, 1) == 50 && QuotaEdit.Next(50, 1) == 75 && QuotaEdit.Next(50, -1) == 45 && QuotaEdit.Next(100, -1) == 75
      && QuotaEdit.Next(500, 1) == 600 && QuotaEdit.Next(5000, 1) == 6000 && QuotaEdit.Next(5000, -1) == 4900 && QuotaEdit.Next(3, -1) == 0 && QuotaEdit.Next(0, -1) == 0, "steps: 5 / 25 / 100 / 1000, never below 0");
    string cd = "keep me\n[HopelessInventory]\nSort=true\n\n[Quotas]\n# comment\nSteelPlate=500\nMotor = 40\n\n[Max]\nSteelPlate=9000\n";
    double nv; string cd2 = QuotaEdit.Apply(cd, "Component/Motor", 1, out nv);
    C(nv == 45 && cd2.Contains("Motor=45") && cd2.Contains("SteelPlate=500") && cd2.Contains("SteelPlate=9000") && cd2.StartsWith("keep me\n"), "Motor 40 -> 45; [Max] SteelPlate untouched; other text kept");
    bool found; var cfg = Config.Parse(cd2, out found);
    C(cfg.Quota.Any(q => q.Key == "Component/Motor" && q.Value == 45) && cfg.Problems.Count == 0, "edited Custom Data reads back");
    string cd3 = QuotaEdit.Apply(cd2, "Component/Thrust", 1, out nv);
    var cfg3 = Config.Parse(cd3, out found);
    C(nv == 5 && cfg3.Quota.Any(q => q.Key == "Component/Thrust" && q.Value == 5) && cfg3.Max.Count == 1, "item not in [Quotas] (build list item): added to [Quotas], not to [Max]");
    string cd4 = QuotaEdit.Apply("[HopelessInventory]\nSort=true", "Ingot/Uranium", 1, out nv);
    C(Config.Parse(cd4, out found).Quota.Any(q => q.Key == "Ingot/Uranium" && q.Value == 5), "no [Quotas] section: made; Ingot/ key kept");

    // ledger page wire
    var V = new View(); V.LedgerHours = 0.75; V.FuelLasts = "3.2h";
    V.Ledger.Add(new View.Row { Name = "Iron\tIngot", Have = 1234.5, Target = 60, Queued = 12.25, Text = "> 99h" });
    V.Events.Add("2m  sorted 30 Iron Ore Cargo > [Ore]\nx");
    var W = new View(); bool ok = W.ApplyLedgerWire(V.LedgerWire());
    C(ok && W.Ledger.Count == 1 && W.Ledger[0].Have == 1234.5 && W.Ledger[0].Queued == 12.25 && W.Ledger[0].Text == "> 99h" && W.Events.Count == 1 && W.FuelLasts == "3.2h" && W.LedgerHours == 0.75 && W.LedgerServer, "ledger page survives the wire (tabs and line breaks cleaned)");
    C(!W.ApplyLedgerWire("junk") && W.Ledger.Count == 1, "not ledger text: view unchanged");

    // network channel differs from Hopeless Missile's (same rule, its own table)
    if (a.Length > 0) C(Credit.Channel.ToString() != a[0], "channel " + Credit.Channel + " differs from Hopeless Missile " + a[0]);
    C(Credit.Channel >= 20000 && Credit.Channel < 60000, "channel in 20000..59999: " + Credit.Channel);
    Console.WriteLine(fails == 0 ? "ALL PASS" : fails + " FAIL");
  }
}
