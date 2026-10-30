// Hopeless Inventory (copied from Hopeless Missile) -- .mwm builder. Uses the game's own packers (VF_Packer), BVH (GImpactQuantizedBvh)
// and writer (MyModelExporter.ExportModelData), then reads the file back with the game's MyModelImporter.
// Copyright (c) 2026 David Mulkey, Hopeless Engineering. All rights reserved.
using System; using System.IO; using System.Linq; using System.Globalization; using System.Collections.Generic;
using VRageMath; using VRageMath.PackedVector; using VRage.Import; using VRageRender.Import; using VRageRender.Animations;
using BulletXNA.BulletCollision; using BulletXNA.LinearMath;

class Tri : IPrimitiveManagerBase
{
    public Vector3[] P; public int[] I;
    public void Cleanup() { }
    public bool IsTrimesh() { return true; }
    public int GetPrimitiveCount() { return I.Length / 3; }
    public void GetPrimitiveBox(int i, out AABB box)
    {
        var bb = BoundingBox.CreateInvalid();
        bb.Include(P[I[3 * i]]); bb.Include(P[I[3 * i + 1]]); bb.Include(P[I[3 * i + 2]]);
        box = new AABB(); box.m_min = new IndexedVector3(bb.Min.X, bb.Min.Y, bb.Min.Z); box.m_max = new IndexedVector3(bb.Max.X, bb.Max.Y, bb.Max.Z);
    }
    public void GetPrimitiveTriangle(int i, PrimitiveTriangle t)
    {
        for (int k = 0; k < 3; k++) { var p = P[I[3 * i + k]]; t.m_vertices[k] = new IndexedVector3(p.X, p.Y, p.Z); }
    }
}

class B
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    // args: mesh.txt scale out.mwm [objOut]
    static int Main(string[] a)
    {
        float s = float.Parse(a[1], Inv);
        var lines = File.ReadAllLines(a[0]);
        int n = int.Parse(lines[0].Split(' ')[1]);
        var pos = new Vector3[n]; var nor = new Vector3[n]; var tan = new Vector4[n]; var bin = new Vector3[n]; var uv = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            var f = lines[1 + i].Split(' ').Select(x => float.Parse(x, Inv)).ToArray();
            pos[i] = new Vector3(f[0], f[1], f[2]) * s;
            nor[i] = new Vector3(f[3], f[4], f[5]);
            var t = new Vector3(f[6], f[7], f[8]); bin[i] = new Vector3(f[9], f[10], f[11]);
            float w = Vector3.Dot(Vector3.Cross(nor[i], t), bin[i]) >= 0 ? 1 : -1;
            tan[i] = new Vector4(t, w);
            uv[i] = new Vector2(f[12], f[13]);
        }
        var parts = new List<MyMeshPartInfo>(); var allIdx = new List<int>();
        for (int li = 1 + n; li < lines.Length; li += 2)
        {
            var h = lines[li].Split(' ');
            var idx = lines[li + 1].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
            var p = new MyMeshPartInfo();
            p.m_indices = idx; allIdx.AddRange(idx);
            p.m_MaterialDesc = Material(h[1]);
            p.Technique = MyMeshDrawTechnique.MESH;
            p.m_MaterialHash = h[1].GetHashCode();
            parts.Add(p);
        }

        var bb = BoundingBox.CreateInvalid(); foreach (var p in pos) bb.Include(p);
        var sphere = BoundingSphere.CreateFromBoundingBox(bb);
        var bvh = new GImpactQuantizedBvh(new Tri { P = pos, I = allIdx.ToArray() });
        bvh.BuildSet();

        var d = new Dictionary<string, object>();
        d["Debug"] = new string[0];   // the exporter appends "Version:01157002"; the importer reads entry 0
        d["Dummies"] = new Dictionary<string, MyModelDummy>();
        d["Vertices"] = pos.Select(p => { var q = p; return VF_Packer.PackPosition(ref q); }).ToArray();
        d["Normals"] = nor.Select(x => { var q = x; return VF_Packer.PackNormalB4(ref q); }).ToArray();
        d["TexCoords0"] = uv.Select(x => new HalfVector2(x)).ToArray();
        d["Binormals"] = bin.Select(x => { var q = x; return VF_Packer.PackNormalB4(ref q); }).ToArray();
        d["Tangents"] = tan.Select(x => { var q = x; return VF_Packer.PackTangentSignB4(ref q); }).ToArray();
        d["TexCoords1"] = new HalfVector2[0];
        d["BlendIndices"] = new Vector4I[0];
        d["BlendWeights"] = new Vector4[0];
        d["ModelBvh"] = bvh;
        d["MeshParts"] = parts;
        d["RescaleFactor"] = 0.01f;
        d["UseChannelTextures"] = false;
        d["BoundingBox"] = bb;
        d["BoundingSphere"] = sphere;
        d["SwapWindingOrder"] = false;
        d["Sections"] = new List<MyMeshSectionInfo>();
        d["ModelInfo"] = new MyModelInfo(allIdx.Count / 3, n, bb.Size);
        d["Animations"] = new ModelAnimations();
        d["Bones"] = new MyModelBone[0];
        d["BoneMapping"] = new Vector3I[0];
        d["HavokCollisionGeometry"] = new byte[0];   // empty = no Havok shape; the grid then uses the block box (MyCubeBlockCollector.AddShapesBox)
        d["PatternScale"] = 1f;
        d["LODs"] = new MyLODDescriptor[0];
        MyModelExporter.ExportModelData(a[2], d, true);

        // ---- read back with the game's importer and check ----
        var imp = new MyModelImporter(); imp.ImportData(Path.GetFullPath(a[2]), null);
        var r = imp.GetTagData();
        var rv = (HalfVector4[])r["Vertices"]; var rn = (Byte4[])r["Normals"]; var ruv = (HalfVector2[])r["TexCoords0"];
        var rp = (List<MyMeshPartInfo>)r["MeshParts"];
        float maxErr = 0; for (int i = 0; i < n; i++) maxErr = Math.Max(maxErr, (VF_Packer.UnpackPosition(rv[i]) - pos[i]).Length());
        int cw = 0, ccw = 0;
        foreach (var p in rp) for (int i = 0; i < p.m_indices.Count; i += 3)
        {
            var v0 = VF_Packer.UnpackPosition(rv[p.m_indices[i]]); var v1 = VF_Packer.UnpackPosition(rv[p.m_indices[i + 1]]); var v2 = VF_Packer.UnpackPosition(rv[p.m_indices[i + 2]]);
            var c = Vector3.Cross(v1 - v0, v2 - v0); if (Vector3.Dot(c, VF_Packer.UnpackNormal(rn[p.m_indices[i]])) < 0) cw++; else ccw++;
        }
        var rb = r["ModelBvh"] as GImpactQuantizedBvh;
        Console.WriteLine(Path.GetFileName(a[2]) + ": version " + imp.DataVersion + ", tags " + r.Count + ", vertices " + rv.Length + ", parts " + rp.Count
            + ", tris " + rp.Sum(p => p.m_indices.Count) / 3 + ", max pos err " + maxErr.ToString("0.0000") + " m, winding CW " + cw + " / CCW " + ccw
            + ", bvh " + (rb != null ? rb.Size + " nodes" : "MISSING") + ", bbox " + (BoundingBox)r["BoundingBox"]);
        foreach (var p in rp) Console.WriteLine("   part " + p.m_MaterialDesc.MaterialName + " tech " + p.Technique + " tris " + p.m_indices.Count / 3 + " tex " + string.Join(",", p.m_MaterialDesc.Textures.Select(kv => kv.Key + "=" + kv.Value)));

        // OBJ of what the importer read back (for the preview render)
        if (a.Length > 3)
        {
            using (var w = new StreamWriter(a[3]))
            {
                for (int i = 0; i < n; i++) { var p = VF_Packer.UnpackPosition(rv[i]); w.WriteLine(string.Format(Inv, "v {0} {1} {2}", p.X, p.Y, p.Z)); }
                for (int i = 0; i < n; i++) { var t = ruv[i].ToVector2(); w.WriteLine(string.Format(Inv, "vt {0} {1}", t.X, 1 - t.Y)); }
                for (int i = 0; i < n; i++) { var q = VF_Packer.UnpackNormal(rn[i]); w.WriteLine(string.Format(Inv, "vn {0} {1} {2}", q.X, q.Y, q.Z)); }
                foreach (var p in rp)
                {
                    w.WriteLine("usemtl " + p.m_MaterialDesc.MaterialName);
                    for (int i = 0; i < p.m_indices.Count; i += 3)
                    {   // OBJ is counter-clockwise front: reverse the game's clockwise order
                        int x = p.m_indices[i] + 1, y = p.m_indices[i + 2] + 1, z = p.m_indices[i + 1] + 1;
                        w.WriteLine("f " + x + "/" + x + "/" + x + " " + y + "/" + y + "/" + y + " " + z + "/" + z + "/" + z);
                    }
                }
            }
        }
        return (cw > 0 && ccw == 0 && maxErr < 0.01f && rb != null) ? 0 : 1;
    }

    static MyMaterialDescriptor Material(string name)
    {
        var m = new MyMaterialDescriptor(name);
        m.Technique = "MESH";
        const string V = @"Textures\Models\Cubes\";
        const string M = @"Textures\Models\HopelessInventory\";
        switch (name)
        {
            case "CockpitScreen_01":   // LCD surface: the game swaps in the screen render target (same textures as vanilla screens)
                m.Textures["ColorMetalTexture"] = V + "CockpitScreen_cm.dds";
                m.Textures["NormalGlossTexture"] = V + "CockpitScreen_ng.dds";
                m.Textures["AddMapsTexture"] = V + "CockpitScreen_add.dds";
                break;
            default: // HI_Detail and Emissive use the mod's own atlas
                m.Textures["ColorMetalTexture"] = M + "HI_Detail_cm.dds";
                m.Textures["NormalGlossTexture"] = M + "HI_Detail_ng.dds";
                m.Textures["AddMapsTexture"] = M + "HI_Detail_add.dds";
                break;
        }
        return m;
    }
}
