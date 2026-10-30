# Copied from Hopeless Missile model/gen2.py (geometry + DDS helpers). Copyright (c) 2026 David Mulkey, Hopeless Engineering.
import math, struct, os
import numpy as np
from PIL import Image
A = 1024
REG = {}
import etcpak
def write_dds(path, img, srgb):
    img = img.convert("RGBA"); w, h = img.size; mips = []; cur = img
    while True:
        a = np.ascontiguousarray(np.asarray(cur, np.uint8))            # etcpak takes RGBA (measured)
        cw, ch = cur.size; pw, ph = max(4, (cw + 3) // 4 * 4), max(4, (ch + 3) // 4 * 4)
        if (pw, ph) != (cw, ch):
            pad = np.zeros((ph, pw, 4), np.uint8); pad[:ch, :cw] = a; a = pad
        mips.append(etcpak.compress_bc7(a.tobytes(), pw, ph))
        if cw == 1 and ch == 1: break
        cur = cur.resize((max(1, cw // 2), max(1, ch // 2)), Image.LANCZOS)
    hdr = bytearray(148); hdr[0:4] = b"DDS "
    struct.pack_into("<IIIIIII", hdr, 4, 124, 0x1 | 0x2 | 0x4 | 0x1000 | 0x20000 | 0x80000, h, w, max(1, (w + 3) // 4) * 16, 0, len(mips))
    struct.pack_into("<II4s", hdr, 76, 32, 0x4, b"DX10"); struct.pack_into("<I", hdr, 108, 0x1000 | 0x400000 | 0x8)
    struct.pack_into("<IIIII", hdr, 128, 99 if srgb else 98, 3, 0, 1, 0)
    with open(path, "wb") as f: f.write(hdr); [f.write(m) for m in mips]
    return len(mips)

# ------------------------------------------------------------------ geometry
V = []; PARTS = {}
UP = {(1, 0, 0): (0, 1, 0), (-1, 0, 0): (0, 1, 0), (0, 0, 1): (0, 1, 0), (0, 0, -1): (0, 1, 0), (0, 1, 0): (0, 0, 1), (0, -1, 0): (0, 0, -1)}

def frame_of(n):
    """right/up as seen from outside for the axis nearest to n"""
    ax = max(range(3), key=lambda i: abs(n[i])); key = [0, 0, 0]; key[ax] = 1 if n[ax] > 0 else -1; key = tuple(key)
    up = np.array(UP[key], float); right = np.cross(-np.array(key, float), up)
    return right, up

def poly(mat, pts, n, uvs):
    """Convex polygon, any winding; emitted clockwise as seen from the normal side (vanilla measured)."""
    pts = [np.array(p, float) for p in pts]; n = np.array(n, float); n /= np.linalg.norm(n)
    c = sum(np.cross(pts[i] - pts[0], pts[i + 1] - pts[0]) for i in range(1, len(pts) - 1))
    if np.dot(c, n) > 0: pts = pts[::-1]; uvs = uvs[::-1]                    # make it clockwise
    # tangent frame from UV gradients of the first triangle
    p0, p1, p2 = pts[0], pts[1], pts[2]; (u0, v0), (u1, v1), (u2, v2) = uvs[0], uvs[1], uvs[2]
    e1, e2 = p1 - p0, p2 - p0; du1, dv1, du2, dv2 = u1 - u0, v1 - v0, u2 - u0, v2 - v0
    det = du1 * dv2 - du2 * dv1
    if abs(det) < 1e-12: t = frame_of(n)[0]; b = -frame_of(n)[1]
    else: t = (e1 * dv2 - e2 * dv1) / det; b = (e2 * du1 - e1 * du2) / det
    t = t - n * np.dot(n, t); t /= np.linalg.norm(t); b = b - n * np.dot(n, b) - t * np.dot(t, b); b /= np.linalg.norm(b)
    base = len(V)
    for p, uv in zip(pts, uvs): V.append((p, n, t, b, uv))
    for i in range(1, len(pts) - 1): PARTS.setdefault(mat, []).extend([base, base + i, base + i + 1])

def planar_uv(p, n, tile=0.9):
    r, u = frame_of(n); return (float(p @ r) / tile, float(-(p @ u)) / tile)

def region_uv(reg, fu, fv, rot=False):
    """rot=True: texture +u runs toward viewer-down. rot='mirror': texture +u runs toward viewer-left."""
    if rot == "mirror": fu = 1 - fu
    elif rot: fu, fv = fv, 1 - fu
    x0, y0, x1, y1 = REG[reg]
    return ((x0 + 0.5 + fu * (x1 - x0 - 1)) / A, (y0 + 0.5 + fv * (y1 - y0 - 1)) / A)

def cbox(mat, mn, mx, bev=0.0, faces=None, edge_mat=None):
    """Chamfered axis box. faces: {normal_tuple: region or (region, rot)} for atlas faces; others use planar
    tiling (Armor/Yellow) or the 'dark' region for atlas materials. bev=0 gives a plain box."""
    mn, mx = np.array(mn, float), np.array(mx, float); c = (mn + mx) / 2; h = (mx - mn) / 2
    b = min(bev, *(h * 0.9)) if bev > 0 else 0.0
    faces = faces or {}
    atlas = mat in ("HI_Detail", "Emissive")
    def fp(sx, sy, sz, ax):   # corner point pushed in by b on the two other axes
        q = np.array([sx * h[0], sy * h[1], sz * h[2]])
        for i in range(3):
            if i != ax: q[i] -= np.sign(q[i]) * b
        return c + q
    for key in UP:
        n = np.array(key, float); ax = int(np.argmax(np.abs(n))); s = n[ax]
        right, up = frame_of(n)
        others = [i for i in range(3) if i != ax]
        cs = []
        for su, sv in ((-1, -1), (1, -1), (1, 1), (-1, 1)):            # bl br tr tl in face frame
            q = c + n * h[ax]
            q = q + right * (su * (abs(right @ h) - b)) + up * (sv * (abs(up @ h) - b))
            cs.append(q)
        reg = faces.get(key)
        if reg is not None:
            rname, rot = (reg if isinstance(reg, tuple) else (reg, False))
            uvs = [region_uv(rname, fu, fv, rot) for fu, fv in ((0, 1), (1, 1), (1, 0), (0, 0))]
            poly(mat, cs, n, uvs)
        elif atlas:
            poly(mat, cs, n, [region_uv("dark", fu, fv) for fu, fv in ((0, 1), (1, 1), (1, 0), (0, 0))])
        else:
            poly(mat, cs, n, [planar_uv(p, n) for p in cs])
    if b <= 0: return
    em = edge_mat or mat
    eatlas = em in ("HI_Detail", "Emissive")
    for ax in range(3):                                   # 12 chamfer strips, along axis ax
        o = [i for i in range(3) if i != ax]
        for s1 in (-1, 1):
            for s2 in (-1, 1):
                n = np.zeros(3); n[o[0]] = s1; n[o[1]] = s2
                pts = []
                for sa in (-1, 1):
                    sg = [0, 0, 0]; sg[ax] = sa; sg[o[0]] = s1; sg[o[1]] = s2
                    pts.append(fp(*sg, o[0])); pts.append(fp(*sg, o[1]))
                pts = [pts[0], pts[1], pts[3], pts[2]]
                uvs = [region_uv("dark", fu, fv) for fu, fv in ((0, 1), (1, 1), (1, 0), (0, 0))] if eatlas else [planar_uv(p, n) for p in pts]
                poly(em, pts, n, uvs)
    for sx in (-1, 1):                                    # 8 corner triangles
        for sy in (-1, 1):
            for sz in (-1, 1):
                pts = [fp(sx, sy, sz, 0), fp(sx, sy, sz, 1), fp(sx, sy, sz, 2)]
                n = np.array([sx, sy, sz], float)
                uvs = [region_uv("dark", 0.5, 0.5)] * 3 if eatlas else [planar_uv(p, n) for p in pts]
                poly(em, pts, n, uvs)

# face helpers: place a box on a face by viewer coordinates (ux right, uy up as seen from outside), depth range d0..d1
def on_face(face, ux0, ux1, uy0, uy1, d0, d1):
    n = np.array(face, float); right, up = frame_of(n)
    pts = []
    for ux in (ux0, ux1):
        for uy in (uy0, uy1):
            for dd in (d0, d1):
                pts.append(right * ux + up * uy + n * dd)
    pts = np.array(pts); return pts.min(0), pts.max(0)

def fquad(mat, face, ux0, ux1, uy0, uy1, d):
    """Single quad on a face, full 0..1 UV with (0,0) at the viewer's top-left (measured on vanilla LCDs)."""
    n = np.array(face, float); right, up = frame_of(n)
    cs = [right * ux0 + up * uy0 + n * d, right * ux1 + up * uy0 + n * d, right * ux1 + up * uy1 + n * d, right * ux0 + up * uy1 + n * d]  # bl br tr tl
    poly(mat, cs, n, [(0, 1), (1, 1), (1, 0), (0, 0)])

def fbox(mat, face, ux0, ux1, uy0, uy1, d0, d1, region=None, bev=0.0, rot=False):
    mn, mx = on_face(face, ux0, ux1, uy0, uy1, d0, d1)
    fc = {tuple(face): (region, rot)} if region else None
    cbox(mat, mn, mx, bev, fc)

