// Hopeless Inventory -- Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.
//
// Draws Layout's sprites on the manager's own screen (surface 0) and on every screen block named with
// [Inventory] in the construct. An active manager draws all of them; a standby manager only its own.
// [Inventory:2] picks surface 2 of a block with several screens (cockpits, PBs); the default is surface 0.
using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage.Game.GUI.TextPanel;
using VRage.Game.ModAPI;
using VRageMath;

namespace HopelessInventory
{
    public static class Screens
    {
        static readonly List<MySprite> s_sprites = new List<MySprite>();
        public static int Frames;

        public static void Draw(InventoryManager m, List<IMyTerminalBlock> screens, int page)
        {
            var own = m.Block as Sandbox.ModAPI.Ingame.IMyTextSurfaceProvider;
            if (own != null && own.SurfaceCount > 0) DrawOn(own.GetSurface(0), m.V, page);
            if (!m.Active) return;
            int p = page;
            foreach (var b in screens)
            {
                var prov = b as Sandbox.ModAPI.Ingame.IMyTextSurfaceProvider; if (prov == null || prov.SurfaceCount == 0) continue;
                int idx = Layout.SurfaceIndex(b.CustomName);
                if (idx >= prov.SurfaceCount) idx = 0;
                DrawOn(prov.GetSurface(idx), m.V, Layout.PageFor(b.CustomName, p++));
            }
        }

        static void DrawOn(Sandbox.ModAPI.Ingame.IMyTextSurface s, View v, int page)
        {
            if (s.ContentType != ContentType.SCRIPT) s.ContentType = ContentType.SCRIPT;
            if (s.Script != "") s.Script = "";
            s.ScriptBackgroundColor = Color.Black;
            var vp = new RectangleF((s.TextureSize - s.SurfaceSize) / 2f, s.SurfaceSize);
            s_sprites.Clear(); Layout.Build(v, vp, page, s_sprites);
            using (var f = s.DrawFrame()) foreach (var sp in s_sprites) f.Add(sp);
            Frames++;
        }
    }
}
