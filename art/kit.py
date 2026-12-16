"""The modelling kit. Every model of Hot Mitts is drawn by a program: shapes with painted corners, no textures.

Run a pack with   blender -b --factory-startup -P art/<pack>.py -- [preview] [model ...]
It writes game/Assets/Resources/Models/<pack>.bytes, and with "preview" also build/art/<pack>/<model>.png

Axes while modelling: X is right, Z is up, and a model LOOKS TOWARDS -Y. One unit is one metre.
A colour is a name from PALETTE, "#rrggbb", or (r, g, b) in sRGB. Glow (0..1) goes into the corner's alpha: 0 = lit like anything else, 1 = shines by itself.
"""
import bpy, bmesh, math, os, struct, sys, random
from mathutils import Vector, Matrix, Quaternion, noise
from mathutils.bvhtree import BVHTree

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

PALETTE = {
    # iron and metal
    "iron": "#46506e", "iron_dark": "#2b3147", "iron_light": "#6d7a9e", "brass": "#e3a73a", "brass_dark": "#b0742a", "copper": "#d9794a", "steel": "#9fb0c4", "enamel": "#f3efe2",
    # cloth
    "red": "#e8443a", "red_dark": "#b92c35", "cream": "#fff0d2", "cream_dark": "#e6cfa6", "sun": "#ffc93c", "orange": "#ff8a2b", "teal": "#1fa7a0", "teal_dark": "#13747a", "navy": "#26355f", "plum": "#7a3e7c", "pink": "#ff8fa8", "sky": "#6cc4ee", "mint": "#9fe0b6", "lilac": "#b9a0ea",
    # wood, stone, earth
    "wood": "#a8683c", "wood_dark": "#74432a", "wood_light": "#d39a5e", "stone": "#8d93a6", "stone_dark": "#666c82", "stone_light": "#b9bfcc", "terracotta": "#d2683f", "terracotta_dark": "#a24a2e", "brick": "#b4553f", "earth": "#7b5236",
    # plants
    "leaf": "#62b544", "leaf_dark": "#3b8a3d", "leaf_light": "#a3d95b", "pine": "#2f7a5a", "pine_dark": "#1f5a4a", "stem": "#7cc24a", "petal": "#ffd23f", "petal_dark": "#f59a1f", "blossom": "#ffb3cb",
    # cold
    "ice": "#9fe3f7", "ice_light": "#d9f6ff", "ice_deep": "#3c8fd0", "snow": "#f2f7ff",
    # light and faces
    "ember": "#ff7a1f", "flame": "#ffb43a", "white": "#ffffff", "black": "#1b1a24", "eye": "#fffaf0", "pupil": "#221c2b", "blush": "#ff9d8a",
    # walls
    "butter": "#ffdf94", "salmon": "#f79a82", "wall_mint": "#b5e3c2", "wall_blue": "#a8cdea", "plaster": "#f6e7cf",
}


def rgb(c):
    if isinstance(c, str):
        c = PALETTE.get(c, c)
        c = c.lstrip("#")
        return tuple(int(c[i:i + 2], 16) / 255 for i in (0, 2, 4))
    return tuple(c[:3])


def mix(a, b, t):
    a, b = rgb(a), rgb(b)
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def shade(c, k):
    """k > 0 lightens, k < 0 darkens."""
    return mix(c, "white" if k > 0 else "black", abs(k))


# ---- shapes -----------------------------------------------------------------------------------------------------------

class Shape:
    """A mesh under construction. Methods change it and return it, so calls can be chained."""

    def __init__(self, bm, color="white", glow=0.0):
        self.bm = bm
        self.col = bm.loops.layers.float_color.get("c") or bm.loops.layers.float_color.new("c")
        self.smooth = 35.0
        self.ao = 1.0
        self.paint(color, glow)

    # paint
    def paint(self, color, glow=0.0, where=None):
        """where(center: Vector, normal: Vector) -> bool picks faces."""
        c = (*rgb(color), glow)
        self.bm.normal_update()
        for f in self.bm.faces:
            if where is None or where(f.calc_center_median(), f.normal):
                for l in f.loops:
                    l[self.col] = c
        return self

    def fade(self, color, axis=2, start=0.0, end=1.0, amount=1.0):
        """Blends towards color along an axis, from start to end (in the shape's own units)."""
        c = rgb(color)
        for f in self.bm.faces:
            for l in f.loops:
                t = max(0, min(1, (l.vert.co[axis] - start) / (end - start))) * amount
                o = l[self.col]
                l[self.col] = (*(o[i] + (c[i] - o[i]) * t for i in range(3)), o[3])
        return self

    def speckle(self, amount=.06, seed=1):
        """Makes every face a little lighter or darker."""
        r = random.Random(seed)
        for f in self.bm.faces:
            k = 1 + r.uniform(-amount, amount)
            for l in f.loops:
                o = l[self.col]
                l[self.col] = (*(min(1, v * k) for v in o[:3]), o[3])
        return self

    # place
    def move(self, x=0, y=0, z=0):
        bmesh.ops.translate(self.bm, vec=(x, y, z), verts=self.bm.verts)
        return self

    def turn(self, x=0, y=0, z=0):
        """Degrees, around the origin."""
        m = Matrix.Rotation(math.radians(z), 3, "Z") @ Matrix.Rotation(math.radians(y), 3, "Y") @ Matrix.Rotation(math.radians(x), 3, "X")
        bmesh.ops.rotate(self.bm, matrix=m, verts=self.bm.verts, cent=(0, 0, 0))
        return self

    def scale(self, x=1, y=None, z=None):
        y = x if y is None else y
        z = x if z is None else z
        bmesh.ops.scale(self.bm, vec=(x, y, z), verts=self.bm.verts)
        if x * y * z < 0:
            bmesh.ops.reverse_faces(self.bm, faces=self.bm.faces)
        return self

    def bend(self, fn):
        """fn(Vector) -> Vector moves every corner."""
        for v in self.bm.verts:
            v.co = fn(v.co.copy())
        return self

    def rough(self, amount=.03, size=1.0, seed=0):
        """Hand-made wobble."""
        for v in self.bm.verts:
            p = v.co * size + Vector((seed * 7.1, seed * 3.3, seed * 5.7))
            v.co += Vector((noise.noise(p), noise.noise(p + Vector((31, 7, 3))), noise.noise(p + Vector((5, 41, 17))))) * amount
        return self

    def taper(self, top=.8, axis=2):
        lo = min(v.co[axis] for v in self.bm.verts)
        hi = max(v.co[axis] for v in self.bm.verts)
        for v in self.bm.verts:
            k = 1 + (top - 1) * (v.co[axis] - lo) / max(1e-6, hi - lo)
            for i in range(3):
                if i != axis:
                    v.co[i] *= k
        return self

    # change
    def bevel(self, width=.04, steps=2, angle=30):
        self.bm.normal_update()
        edges = [e for e in self.bm.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > math.radians(angle)]
        bmesh.ops.bevel(self.bm, geom=edges, offset=width, segments=steps, profile=.6, affect="EDGES", clamp_overlap=True)
        return self

    def soften(self, steps=1):
        """Catmull-Clark subdivision: turns a rough cage into something round."""
        me = bpy.data.meshes.new("tmp")
        self.bm.to_mesh(me)
        ob = bpy.data.objects.new("tmp", me)
        bpy.context.scene.collection.objects.link(ob)
        mod = ob.modifiers.new("s", "SUBSURF")
        mod.levels = mod.render_levels = steps
        dg = bpy.context.evaluated_depsgraph_get()
        out = bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
        self.bm.free()
        self.bm = bmesh.new()
        self.bm.from_mesh(out)
        self.col = self.bm.loops.layers.float_color.get("c")
        bpy.data.objects.remove(ob)
        bpy.data.meshes.remove(me)
        bpy.data.meshes.remove(out)
        return self

    def flat(self):
        """Hard facets, like cut glass."""
        self.smooth = 0.0
        return self

    def round(self, angle=180.0):
        """Smooth shading wherever the surface bends less than angle."""
        self.smooth = angle
        return self

    def copy(self):
        s = Shape.__new__(Shape)
        s.bm = self.bm.copy()
        s.col = s.bm.loops.layers.float_color.get("c")
        s.smooth, s.ao = self.smooth, self.ao
        return s

    def ring(self, count, radius, face=True, start=0.0, sweep=360.0):
        """Copies of this shape in a circle around Z. Returns a list."""
        out = []
        for i in range(count):
            a = start + sweep * i / count
            s = self.copy().move(0, -radius, 0).turn(z=a) if face else self.copy().move(math.sin(math.radians(a)) * radius, -math.cos(math.radians(a)) * radius, 0)
            out.append(s)
        return out


def box(x=1, y=1, z=1, color="white", glow=0, bevel=0.0, steps=2, base=False):
    """base=True: stands on the ground instead of being centred."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    s = Shape(bm, color, glow).scale(x, y, z)
    if bevel:
        s.bevel(bevel, steps)
    return s.move(0, 0, z / 2) if base else s


def ball(r=1, color="white", glow=0, detail=3, squash=1.0):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=r)
    return Shape(bm, color, glow).scale(1, 1, squash).round()


def rod(r=.1, h=1, color="white", glow=0, seg=16, top=None, bevel=0.0, steps=2, base=True):
    """A cylinder or cone along Z."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r if top is None else top, depth=h)
    s = Shape(bm, color, glow)
    if bevel:
        s.bevel(bevel, steps, 40)
    s.smooth = 50
    return s.move(0, 0, h / 2) if base else s


def lathe(profile, color="white", glow=0, seg=32, smooth=50.0, sweep=360.0):
    """Spins [(radius, z), ...] around Z. Radius 0 closes the shape. Listed from bottom to top."""
    bm = bmesh.new()
    closed = sweep >= 359.9
    n = seg if closed else seg + 1
    rings = []
    for r, z in profile:
        if r < 1e-6:
            rings.append([bm.verts.new((0, 0, z))])
        else:
            rings.append([bm.verts.new((math.sin(math.radians(sweep * i / seg)) * r, -math.cos(math.radians(sweep * i / seg)) * r, z)) for i in range(n)])
    for a, b in zip(rings, rings[1:]):
        for i in range(seg):
            j = (i + 1) % n
            if len(a) == 1 and len(b) == 1:
                continue
            if len(a) == 1:
                bm.faces.new((a[0], b[j], b[i]))
            elif len(b) == 1:
                bm.faces.new((a[i], a[j], b[0]))
            else:
                bm.faces.new((a[i], a[j], b[j], b[i]))
    s = Shape(bm, color, glow)
    s.smooth = smooth
    return s


def tube(points, r=.05, color="white", glow=0, seg=10, caps=True, closed=False, smooth_path=0):
    """A pipe through points. r is a number or a list with one radius per point. smooth_path adds rounded steps between points."""
    pts = [Vector(p) for p in points]
    rad = list(r) if isinstance(r, (list, tuple)) else [r] * len(pts)
    if smooth_path:
        np_, nr = [], []
        n = len(pts)
        last = n if closed else n - 1
        for i in range(last):
            p0, p1, p2, p3 = pts[(i - 1) % n] if closed or i else pts[0] * 2 - pts[1], pts[i], pts[(i + 1) % n], pts[(i + 2) % n] if closed or i + 2 < n else pts[-1] * 2 - pts[-2]
            for k in range(smooth_path + 1):
                t = k / (smooth_path + 1)
                np_.append(.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
                nr.append(rad[i] + (rad[(i + 1) % n] - rad[i]) * t)
        if not closed:
            np_.append(pts[-1])
            nr.append(rad[-1])
        pts, rad = np_, nr
    bm = bmesh.new()
    n = len(pts)
    tang = [((pts[(i + 1) % n] - pts[(i - 1) % n]) if closed else (pts[min(n - 1, i + 1)] - pts[max(0, i - 1)])).normalized() for i in range(n)]
    up = Vector((0, 0, 1)) if abs(tang[0].z) < .9 else Vector((1, 0, 0))
    side = tang[0].cross(up).normalized()
    rings = []
    for i, p in enumerate(pts):
        side = (side - tang[i] * side.dot(tang[i])).normalized()
        o = tang[i].cross(side)
        rings.append([bm.verts.new(p + (side * math.cos(2 * math.pi * k / seg) + o * math.sin(2 * math.pi * k / seg)) * rad[i]) for k in range(seg)])
    for i in range(n if closed else n - 1):
        a, b = rings[i], rings[(i + 1) % n]
        for k in range(seg):
            bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    if caps and not closed:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    s = Shape(bm, color, glow)
    s.smooth = 60
    return s


def plate(outline, thick=.1, color="white", glow=0, bevel=0.0, steps=1):
    """A flat shape cut from [(x, z), ...] (listed counter-clockwise as seen from the front), standing in the XZ plane and thick along Y, centred."""
    bm = bmesh.new()
    front = [bm.verts.new((x, -thick / 2, z)) for x, z in outline]
    back = [bm.verts.new((x, thick / 2, z)) for x, z in outline]
    bm.faces.new(front)
    bm.faces.new(list(reversed(back)))
    n = len(outline)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((front[j], front[i], back[i], back[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    s = Shape(bm, color, glow)
    if bevel:
        s.bevel(bevel, steps, 40)
    bmesh.ops.triangulate(s.bm, faces=[f for f in s.bm.faces if len(f.verts) > 4])
    return s


def star(points=5, outer=1.0, inner=.5, start=90):
    return [((outer if i % 2 == 0 else inner) * math.cos(math.radians(start + i * 180 / points)), (outer if i % 2 == 0 else inner) * math.sin(math.radians(start + i * 180 / points))) for i in range(points * 2)]


def oval(rx=1.0, rz=None, n=24):
    rz = rx if rz is None else rz
    return [(rx * math.cos(2 * math.pi * i / n), rz * math.sin(2 * math.pi * i / n)) for i in range(n)]


def heart(size=1.0, n=28):
    out = []
    for i in range(n):
        t = 2 * math.pi * i / n
        out.append((-size * 16 * math.sin(t) ** 3 / 17, size * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 17))
    return out


def hull(points, color="white", glow=0):
    """The convex skin around points."""
    bm = bmesh.new()
    for p in points:
        bm.verts.new(p)
    res = bmesh.ops.convex_hull(bm, input=bm.verts)
    junk = [g for g in res["geom_interior"] + res["geom_unused"] if isinstance(g, bmesh.types.BMVert)]
    bmesh.ops.delete(bm, geom=list(set(junk)), context="VERTS")
    bmesh.ops.dissolve_limit(bm, angle_limit=math.radians(1), verts=bm.verts, edges=bm.edges)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return Shape(bm, color, glow)


def cut(a, b, keep="DIFFERENCE"):
    """a minus b (or "INTERSECT"/"UNION"). b's colour shows on the cut."""
    def ob(s):
        me = bpy.data.meshes.new("cut")
        s.bm.to_mesh(me)
        o = bpy.data.objects.new("cut", me)
        bpy.context.scene.collection.objects.link(o)
        return o
    oa, obb = ob(a), ob(b)
    mod = oa.modifiers.new("b", "BOOLEAN")
    mod.operation, mod.object, mod.solver = keep, obb, "EXACT"
    out = bpy.data.meshes.new_from_object(oa.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    a.bm.free()
    a.bm = bmesh.new()
    a.bm.from_mesh(out)
    a.col = a.bm.loops.layers.float_color.get("c")
    for o in (oa, obb):
        bpy.data.objects.remove(o)
    return a


# ---- models ----------------------------------------------------------------------------------------------------------

class Node:
    def __init__(self, name, parent=-1, at=(0, 0, 0), turn=(0, 0, 0)):
        self.name, self.parent, self.at, self.turn, self.shapes = name, parent, Vector(at), turn, []

    def add(self, *shapes):
        for s in shapes:
            if isinstance(s, (list, tuple)):
                self.add(*s)
            else:
                self.shapes.append(s)
        return self


class Model:
    """Nodes with their own pivot, so the game can move them. Shapes are drawn in the node's own space."""

    def __init__(self, name, ao=.55, ao_reach=.6, ground=True):
        self.name, self.nodes, self.ao, self.ao_reach, self.ground = name, [], ao, ao_reach, ground

    def node(self, name="body", parent=None, at=(0, 0, 0), turn=(0, 0, 0)):
        """at is relative to the parent node."""
        p = -1 if parent is None else next(i for i, n in enumerate(self.nodes) if n.name == parent)
        n = Node(name, p, at, turn)
        self.nodes.append(n)
        return n

    def matrix(self, i):
        n = self.nodes[i]
        r = Matrix.Rotation(math.radians(n.turn[2]), 4, "Z") @ Matrix.Rotation(math.radians(n.turn[1]), 4, "Y") @ Matrix.Rotation(math.radians(n.turn[0]), 4, "X")
        m = Matrix.Translation(n.at) @ r
        return self.matrix(n.parent) @ m if n.parent >= 0 else m


def corners(shape):
    """Triangles with one normal per corner, honouring the shape's smoothing angle."""
    bm = shape.bm
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3], quad_method="BEAUTY", ngon_method="BEAUTY")
    bm.normal_update()
    limit = math.cos(math.radians(shape.smooth))
    out = []
    for f in bm.faces:
        tri = []
        for l in f.loops:
            if shape.smooth <= 0:
                n = f.normal
            else:
                n = Vector((0, 0, 0))
                for g in l.vert.link_faces:
                    if g.normal.dot(f.normal) >= limit - 1e-5:
                        k = next(x for x in g.loops if x.vert is l.vert)
                        n += g.normal * (g.calc_area() * k.calc_angle())
                n = n.normalized() if n.length > 1e-9 else f.normal
            tri.append((l.vert.co.copy(), n.copy(), tuple(l[shape.col])))
        out.append(tri)
    return out


def finish(model):
    """Bakes soft shadows into the colours and returns [(node, positions, normals, colours, indices)]."""
    tris = []
    for i, n in enumerate(model.nodes):
        m = model.matrix(i)
        for s in n.shapes:
            tris.append((i, m, s, corners(s)))
    tree = None
    if model.ao > 0:
        verts, faces = [], []
        for _, m, s, t in tris:
            for tri in t:
                faces.append((len(verts), len(verts) + 1, len(verts) + 2))
                verts += [m @ c[0] for c in tri]
        tree = BVHTree.FromPolygons(verts, faces) if faces else None
    rnd = random.Random(5)
    dirs = []
    while len(dirs) < 40:
        v = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
        if .05 < v.length < 1:
            dirs.append(v.normalized())
    memo = {}

    def open_sky(p, n, reach):
        key = (round(p.x, 3), round(p.y, 3), round(p.z, 3), round(n.x, 1), round(n.y, 1), round(n.z, 1))
        if key in memo:
            return memo[key]
        hit = total = 0.0
        o = p + n * .012
        for d in dirs:
            k = d.dot(n)
            if k < .08:
                d = -d
                k = -k
            if k < .08:
                continue
            total += k
            loc, _, _, dist = tree.ray_cast(o, d, reach)
            if loc is not None:
                hit += k * (1 - dist / reach * .7)
            elif model.ground and d.z < 0 and o.z + d.z * reach < 0:
                hit += k * .6
        memo[key] = 1 - hit / max(total, 1e-6)
        return memo[key]

    out = []
    for i, n in enumerate(model.nodes):
        pos, nor, col, idx, seen = [], [], [], [], {}
        for j, m, s, t in tris:
            if j != i:
                continue
            rot = m.to_3x3().normalized()
            for tri in t:
                for p, q, c in tri:
                    k = 1.0
                    if tree and c[3] < .5 and s.ao > 0:
                        o = open_sky(m @ p, (rot @ q).normalized(), model.ao_reach)
                        k = 1 - model.ao * s.ao * (1 - min(1, o * 1.12)) ** 1.15
                    # shadows lean towards blue instead of grey
                    cc = (c[0] * (k ** 1.1), c[1] * (k ** 1.04), c[2] * (k ** .82), c[3])
                    key = (round(p.x, 4), round(p.y, 4), round(p.z, 4), round(q.x, 2), round(q.y, 2), round(q.z, 2), *(round(v, 2) for v in cc))
                    if key not in seen:
                        seen[key] = len(pos)
                        pos.append(p)
                        nor.append(q)
                        col.append(cc)
                    idx.append(seen[key])
        out.append((n, pos, nor, col, idx))
    return out


def write(pack, models):
    """unity = (-x, z, -y): a model that looks towards -Y here looks along +Z there."""
    path = os.path.join(ROOT, "game/Assets/Resources/Models", pack + ".bytes")
    os.makedirs(os.path.dirname(path), exist_ok=True)

    def text(s):
        b = s.encode()
        return struct.pack("<B", len(b)) + b
    data = bytearray(b"MITT" + struct.pack("<I", len(models)))
    for name, parts in models:
        data += text(name) + struct.pack("<H", len(parts))
        total = 0
        for n, pos, nor, col, idx in parts:
            r = Matrix.Rotation(math.radians(n.turn[2]), 3, "Z") @ Matrix.Rotation(math.radians(n.turn[1]), 3, "Y") @ Matrix.Rotation(math.radians(n.turn[0]), 3, "X")
            c = Matrix(((-1, 0, 0), (0, 0, 1), (0, -1, 0)))
            q = (c @ r @ c.transposed()).to_quaternion()
            # a rotation keeps its axis under the mirror but turns the other way
            data += text(n.name) + struct.pack("<h", n.parent) + struct.pack("<3f", -n.at.x, n.at.z, -n.at.y) + struct.pack("<4f", q.x, q.y, q.z, q.w)
            data += struct.pack("<II", len(pos), len(idx))
            for p in pos:
                data += struct.pack("<3f", -p.x, p.z, -p.y)
            for q_ in nor:
                data += struct.pack("<4b", *(max(-127, min(127, round(v * 127))) for v in (-q_.x, q_.z, -q_.y)), 0)
            for c_ in col:
                data += struct.pack("<4B", *(max(0, min(255, round(v * 255))) for v in c_))
            for t in range(0, len(idx), 3):
                data += struct.pack("<3H" if len(pos) < 65536 else "<3I", idx[t], idx[t + 2], idx[t + 1])
            total += len(idx) // 3
        print(f"  {name}: {len(parts)} nodes, {total} triangles")
    open(path, "wb").write(data)
    print("wrote", path, len(data) // 1024, "KB")


# ---- pictures --------------------------------------------------------------------------------------------------------

def picture(pack, name, parts, model, angle=(74, 0, 28), size=(900, 900), back=False):
    """A quick look at a finished model."""
    sc = bpy.context.scene
    for o in list(sc.collection.objects):
        bpy.data.objects.remove(o)
    mat = bpy.data.materials.get("corner") or bpy.data.materials.new("corner")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    attr = nt.nodes.new("ShaderNodeVertexColor")
    attr.layer_name = "c"
    diff = nt.nodes.new("ShaderNodeBsdfPrincipled")
    diff.inputs["Roughness"].default_value = .55
    emit = nt.nodes.new("ShaderNodeEmission")
    emit.inputs["Strength"].default_value = 1.6
    blend = nt.nodes.new("ShaderNodeMixShader")
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(attr.outputs["Color"], diff.inputs["Base Color"])
    nt.links.new(attr.outputs["Color"], emit.inputs["Color"])
    nt.links.new(attr.outputs["Alpha"], blend.inputs[0])
    nt.links.new(diff.outputs[0], blend.inputs[1])
    nt.links.new(emit.outputs[0], blend.inputs[2])
    nt.links.new(blend.outputs[0], out.inputs[0])
    lo, hi = Vector((1e9,) * 3), Vector((-1e9,) * 3)
    lin = lambda v: v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4
    for i, (n, pos, nor, col, idx) in enumerate(parts):
        if not pos:
            continue
        me = bpy.data.meshes.new(n.name)
        me.from_pydata([tuple(p) for p in pos], [], [tuple(idx[k:k + 3]) for k in range(0, len(idx), 3)])
        at = me.color_attributes.new("c", "FLOAT_COLOR", "POINT")
        for k, c in enumerate(col):
            at.data[k].color = (*(lin(v) for v in c[:3]), c[3])
        me.materials.append(mat)
        me.shade_smooth()
        me.normals_split_custom_set_from_vertices([tuple(q) for q in nor])
        o = bpy.data.objects.new(n.name, me)
        o.matrix_world = model.matrix(i)
        sc.collection.objects.link(o)
        for p in pos:
            w = o.matrix_world @ p
            for a in range(3):
                lo[a], hi[a] = min(lo[a], w[a]), max(hi[a], w[a])
    mid, r = (lo + hi) / 2, max((hi - lo).length / 2, .05)
    if model.ground:
        gm = bpy.data.meshes.new("ground")
        gm.from_pydata([(-60 * r, -60 * r, 0), (60 * r, -60 * r, 0), (60 * r, 60 * r, 0), (-60 * r, 60 * r, 0)], [], [(0, 1, 2, 3)])
        g = bpy.data.objects.new("ground", gm)
        gmat = bpy.data.materials.new("g")
        gmat.use_nodes = True
        gmat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (.42, .55, .72, 1)
        gm.materials.append(gmat)
        sc.collection.objects.link(g)
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.lens = 70
    cam.data.clip_end = 5000
    rot = Matrix.Rotation(math.radians(angle[2] + (180 if back else 0)), 4, "Z") @ Matrix.Rotation(math.radians(angle[0]), 4, "X")
    cam.matrix_world = Matrix.Translation(mid) @ rot @ Matrix.Translation((0, 0, r * 4.4))
    sc.collection.objects.link(cam)
    sc.camera = cam
    for e, a, c, s in ((3.2, (50, 0, 60), (1, .93, .82), .12), (.9, (60, 0, -70), (.55, .72, 1), .6)):
        l = bpy.data.objects.new("l", bpy.data.lights.new("l", "SUN"))
        l.data.energy, l.data.color, l.data.angle = e, c, s
        l.rotation_euler = [math.radians(v) for v in a]
        sc.collection.objects.link(l)
    w = bpy.data.worlds.get("w") or bpy.data.worlds.new("w")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (.5, .66, .88, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = .75
    sc.world = w
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 48
    sc.cycles.use_denoising = False
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.view_settings.view_transform = "Standard"
    d = os.path.join(ROOT, "build/art", pack)
    os.makedirs(d, exist_ok=True)
    sc.render.filepath = os.path.join(d, name + ("_back" if back else "") + ".png")
    bpy.ops.render.render(write_still=True)


def run(pack, makers):
    """makers: {name: function that returns a Model}. Writes every model; pictures only for the ones named after --, or all with "preview" alone."""
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    want = [a for a in args if a not in ("preview", "back")]
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    done = []
    for name, make in makers.items():
        m = make()
        m.name = name
        parts = finish(m)
        done.append((name, parts))
        if "preview" in args and (not want or name in want):
            picture(pack, name, parts, m)
            if "back" in args:
                picture(pack, name, parts, m, back=True)
    write(pack, done)
