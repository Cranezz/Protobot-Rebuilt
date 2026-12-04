"""STEP -> GLB with one node per part (leaf of the assembly), named by its assembly path, in world position.

Used to test CAD import (Docs/CAD import concept.md) until the app reads STEP itself. Needs OpenCascade's Python
binding (cadquery-ocp), e.g. the field pipeline's venv:
  "C:/Dev/PartSources/Field CAD/tools/venv/Scripts/python.exe" -I step_to_bodies.py IN.step|FOLDER OUT.glb
A folder: every .step in it is one part (Onshape's "one file per part" export: each at its own origin).
Node names: "Assembly/Sub/Part" (instance suffixes like ":1" removed). Units: metres, y up (glTF's).
"""
import json, os, re, struct, sys, time
from OCP.STEPCAFControl import STEPCAFControl_Reader
from OCP.TDocStd import TDocStd_Document
from OCP.TCollection import TCollection_ExtendedString
from OCP.XCAFDoc import XCAFDoc_DocumentTool, XCAFDoc_ColorType
from OCP.TDF import TDF_Label
from OCP.OCP.collections import Sequence_TDF_Label
from OCP.TDataStd import TDataStd_Name
from OCP.TopLoc import TopLoc_Location
from OCP.BRepMesh import BRepMesh_IncrementalMesh
from OCP.BRep import BRep_Tool
from OCP.TopAbs import TopAbs_FACE, TopAbs_REVERSED
from OCP.TopExp import TopExp_Explorer
from OCP.TopoDS import TopoDS
from OCP.Quantity import Quantity_Color
from OCP.IFSelect import IFSelect_RetDone

LINEAR = 0.05    # mm
ANGULAR = 0.35   # rad

def name_of(label):
    a = TDataStd_Name()
    return a.Get().ToExtString() if label.FindAttribute(TDataStd_Name.GetID_s(), a) else ""

def mesh_of(shape):
    BRepMesh_IncrementalMesh(shape, LINEAR, False, ANGULAR, True)
    pts, tris = [], []
    ex = TopExp_Explorer(shape, TopAbs_FACE)
    while ex.More():
        face = TopoDS.Face(ex.Current())
        loc = TopLoc_Location()
        tri = BRep_Tool.Triangulation_s(face, loc)
        if tri is not None:
            trsf = loc.Transformation()
            base = len(pts)
            for i in range(1, tri.NbNodes() + 1):
                p = tri.Node(i).Transformed(trsf)
                pts.append((p.X(), p.Y(), p.Z()))
            flip = face.Orientation() == TopAbs_REVERSED
            for i in range(1, tri.NbTriangles() + 1):
                a, b, c = tri.Triangle(i).Get()
                tris.append((base + a - 1, base + c - 1, base + b - 1) if flip else (base + a - 1, base + b - 1, base + c - 1))
        ex.Next()
    return pts, tris

def read(path, prefix, bodies):
    doc = TDocStd_Document(TCollection_ExtendedString("doc"))
    r = STEPCAFControl_Reader(); r.SetNameMode(True); r.SetColorMode(True)
    if r.ReadFile(path) != IFSelect_RetDone:
        print("cannot read", path); return
    r.Transfer(doc)
    st = XCAFDoc_DocumentTool.ShapeTool_s(doc.Main())
    colors = XCAFDoc_DocumentTool.ColorTool_s(doc.Main())
    def clean(n): return re.sub(r":\d+$", "", n).strip()
    def walk(label, loc, names):
        target = label
        if st.IsReference_s(label):
            target = TDF_Label(); st.GetReferredShape_s(label, target)
            loc = loc.Multiplied(st.GetLocation_s(label))
        kids = Sequence_TDF_Label(); st.GetComponents_s(target, kids)
        here = names + [clean(name_of(target))]
        if kids.Length():
            for i in range(1, kids.Length() + 1): walk(kids.Value(i), loc, here)
            return
        shape = st.GetShape_s(target)
        if shape.IsNull(): return
        pts, tris = mesh_of(shape.Moved(loc))
        if not tris: return
        col = None
        c = Quantity_Color()
        for kind in (XCAFDoc_ColorType.XCAFDoc_ColorSurf, XCAFDoc_ColorType.XCAFDoc_ColorGen):
            try:
                if colors.GetColor_s(target, kind, c): col = (c.Red(), c.Green(), c.Blue()); break
            except Exception:
                break
        bodies.append(("/".join(x for x in here if x), pts, tris, col))
    roots = Sequence_TDF_Label(); st.GetFreeShapes(roots)
    for i in range(1, roots.Length() + 1):
        walk(roots.Value(i), TopLoc_Location(), [prefix] if prefix else [])

def write_glb(bodies, out):
    blob = bytearray(); views = []; accessors = []; meshes = []; nodes = []; materials = []; mat_index = {}
    def view(data, target):
        while len(blob) % 4: blob.append(0)
        views.append({"buffer": 0, "byteOffset": len(blob), "byteLength": len(data), "target": target}); blob.extend(data)
        return len(views) - 1
    for name, pts, tris, col in bodies:
        flat = [c / 1000.0 for p in pts for c in (p[0], p[2], -p[1])]   # mm -> m; STEP is z up, glTF y up
        xs, ys, zs = flat[0::3], flat[1::3], flat[2::3]
        v = view(struct.pack("<%df" % len(flat), *flat), 34962)
        accessors.append({"bufferView": v, "componentType": 5126, "count": len(pts), "type": "VEC3",
                          "min": [min(xs), min(ys), min(zs)], "max": [max(xs), max(ys), max(zs)]})
        idx = [i for t in tris for i in t]
        i = view(struct.pack("<%dI" % len(idx), *idx), 34963)
        accessors.append({"bufferView": i, "componentType": 5125, "count": len(idx), "type": "SCALAR"})
        prim = {"attributes": {"POSITION": len(accessors) - 2}, "indices": len(accessors) - 1}
        if col is not None:
            key = tuple(round(x, 3) for x in col)
            if key not in mat_index:
                mat_index[key] = len(materials)
                materials.append({"pbrMetallicRoughness": {"baseColorFactor": [key[0], key[1], key[2], 1.0]}})
            prim["material"] = mat_index[key]
        meshes.append({"name": name, "primitives": [prim]})
        nodes.append({"name": name, "mesh": len(meshes) - 1})
    gltf = {"asset": {"version": "2.0", "generator": "Protobot step_to_bodies.py"}, "scene": 0,
            "scenes": [{"nodes": list(range(len(nodes)))}], "nodes": nodes, "meshes": meshes,
            "accessors": accessors, "bufferViews": views, "buffers": [{"byteLength": len(blob)}]}
    if materials: gltf["materials"] = materials
    js = json.dumps(gltf).encode("utf-8")
    while len(js) % 4: js += b" "
    while len(blob) % 4: blob.append(0)
    total = 12 + 8 + len(js) + 8 + len(blob)
    with open(out, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, total))
        f.write(struct.pack("<II", len(js), 0x4E4F534A)); f.write(js)
        f.write(struct.pack("<II", len(blob), 0x004E4942)); f.write(blob)

if __name__ == "__main__":
    src, out = sys.argv[1], sys.argv[2]
    t = time.time(); bodies = []
    if os.path.isdir(src):
        for f in sorted(os.listdir(src)):
            if f.lower().endswith((".step", ".stp")):
                read(os.path.join(src, f), "", bodies)
    else:
        read(src, "", bodies)
    write_glb(bodies, out)
    print("%d parts, %d triangles, %.1f s -> %s" % (len(bodies), sum(len(b[2]) for b in bodies), time.time() - t, out))
