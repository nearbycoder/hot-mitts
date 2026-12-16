"""The sixteen neighbours of Dapplebrook, animals in clothes, and the block of ice they are frozen in.

All of them share one skeleton (see Folk):  root > leg_l, leg_r, body > arm_l, arm_r > prop, head > eye, pupil, lid.
Arms and legs are drawn hanging straight down, so a node without any turn is a limb at rest.
The turn that is stored in the node is the pose the neighbour was frozen in.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *


# ---- soft shapes ------------------------------------------------------------------------------------------------------

def blob(rings, color="white", seg=16, steps=0, glow=0):
    """A soft body stacked from ovals along Z: [(z, half width, half depth, y of the middle)]. A ring without width closes the shape."""
    pts = [Vector((*r, 0) if len(r) == 3 else r) for r in rings]
    if steps:
        fine = []
        for i in range(len(pts) - 1):
            p0, p1, p2, p3 = pts[max(0, i - 1)], pts[i], pts[i + 1], pts[min(len(pts) - 1, i + 2)]
            for k in range(steps + 1):
                t = k / (steps + 1)
                fine.append(.5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3))
        pts = fine + [pts[-1]]
    bm = bmesh.new()
    loops = []
    for z, w, d, y in pts:
        if max(w, d) < 1e-6:
            loops.append([bm.verts.new((0, y, z))])
        else:
            loops.append([bm.verts.new((math.sin(2 * math.pi * i / seg) * w, y - math.cos(2 * math.pi * i / seg) * d, z)) for i in range(seg)])
    for a, b in zip(loops, loops[1:]):
        for i in range(seg):
            j = (i + 1) % seg
            if len(a) == 1:
                bm.faces.new((a[0], b[j], b[i]))
            elif len(b) == 1:
                bm.faces.new((a[i], a[j], b[0]))
            else:
                bm.faces.new((a[i], a[j], b[j], b[i]))
    return Shape(bm, color, glow).round()


def egg(w, d, h, color="white", seg=12, rings=7, glow=0):
    """A ball with its own half width, half depth and half height, with few faces."""
    lat = [math.pi * (i / rings - .5) for i in range(rings + 1)]
    return blob([(math.sin(a) * h, 0 if i in (0, rings) else math.cos(a) * w, 0 if i in (0, rings) else math.cos(a) * d) for i, a in enumerate(lat)], color, seg, glow=glow)


def slices(rings, heights):
    """The rings of a blob() again, but cut exactly at these heights: for stripes."""
    r = [Vector((*q, 0) if len(q) == 3 else q) for q in rings]
    out = []
    for z in heights:
        k = max(0, min(len(r) - 2, next((i for i in range(len(r) - 1) if r[i + 1][0] >= z), len(r) - 2)))
        p0, p1, p2, p3 = r[max(0, k - 1)], r[k], r[k + 1], r[min(len(r) - 1, k + 2)]
        t = (z - p1[0]) / (p2[0] - p1[0])
        q = .5 * ((2 * p1) + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t ** 3)
        out.append((z, q[1], q[2], q[3]))
    return out


def bands(shape, colors, seg, each=1):
    """Stripes along a tube() or blob(): the colour changes after every few rings."""
    shape.bm.faces.ensure_lookup_table()
    for i, f in enumerate(shape.bm.faces):
        for l in f.loops:
            l[shape.col] = (*rgb(colors[i // seg // each % len(colors)]), 0)
    return shape


def pull(shape, x, z, width, height, amount, pinch=.0):
    """Pulls the front of a shape forward around (x, z), like clay: snouts, cheeks, bellies."""
    def go(v):
        if v.y < 0:
            k = math.exp(-((v.x - x) / width) ** 2 - ((v.z - z) / height) ** 2)
            v.y -= amount * k
            v.x += (x - v.x) * pinch * k
            v.z += (z - v.z) * pinch * k
        return v
    return shape.bend(go)


def split(shape, inside):
    """Cuts new edges into a shape along the line where inside(point) changes its sign. Returns the value of every corner."""
    bm = shape.bm
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    val = {v: inside(v.co) for v in bm.verts}
    fresh = set()
    for e in list(bm.edges):
        a, b = e.verts
        if val[a] * val[b] >= 0:
            continue
        lo, hi = 0.0, 1.0
        for _ in range(12):
            t = (lo + hi) / 2
            if inside(a.co.lerp(b.co, t)) * val[a] > 0:
                lo = t
            else:
                hi = t
        # a cut right next to a corner only makes splinters: move the corner instead
        if t < .08 or t > .92:
            v = a if t < .08 else b
            v.co = a.co.lerp(b.co, t)
            val[v] = 0
            continue
        _, v = bmesh.utils.edge_split(e, a, t)
        val[v] = 0
        fresh.add(v)
    for f in list(bm.faces):
        new = [v for v in f.verts if v in fresh]
        if len(new) == 2 and len(f.verts) > 3:
            bmesh.utils.face_split(f, *new)
        elif len(new) == 1 and len(f.verts) == 4:
            other = next(v for v in f.verts if v not in new and not any(v in e.verts for e in new[0].link_edges))
            bmesh.utils.face_split(f, new[0], other)
    bm.normal_update()
    return val


def stain(shape, color, inside, glow=0):
    """Colours the part of a shape where inside(point) > 0, with a clean border. Markings, shirts, open mouths."""
    val = split(shape, inside)
    c = (*rgb(color), glow)
    for f in shape.bm.faces:
        if sum(val[v] for v in f.verts) > 0:
            for l in f.loops:
                l[shape.col] = c
    return shape


def applique(shape, color, inside, lift=.014):
    """A piece of cloth with its own thickness, cut out of a copy of the surface where inside(point) > 0."""
    s = shape.copy()
    val = split(s, inside)
    bm = s.bm
    push = {v: v.normal.copy() for v in bm.verts}
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if sum(val[v] for v in f.verts) <= 0], context="FACES")
    top = list(bm.verts)
    rim = [e for e in bm.edges if len(e.link_faces) == 1]
    bmesh.ops.extrude_edge_only(bm, edges=rim)
    for v in top:
        v.co += push[v] * lift
    s.paint(color)
    s.smooth = 60
    return s


def within(tree, p):
    """Is p inside a closed surface? A ray from inside goes through it an odd number of times."""
    way, hits = Vector((.31, .22, .93)).normalized(), 0
    while hits < 9:
        q = tree.ray_cast(p, way)[0]
        if q is None:
            break
        hits, p = hits + 1, q + way * 1e-4
    return hits % 2 == 1


def trim(shape, test):
    """Leaves out the faces where test(middle) is true, because something covers them."""
    bmesh.ops.delete(shape.bm, geom=[f for f in shape.bm.faces if test(f.calc_center_median())], context="FACES")
    return shape


def clean(model):
    """Throws away what nobody can see: faces without any area, and faces inside another part of the same node."""
    for n in model.nodes:
        for s in n.shapes:
            for _ in range(2):
                bmesh.ops.triangulate(s.bm, faces=[q for q in s.bm.faces if len(q.verts) > 3])
                bmesh.ops.dissolve_degenerate(s.bm, dist=.0004, edges=s.bm.edges)
            bmesh.ops.triangulate(s.bm, faces=[q for q in s.bm.faces if len(q.verts) > 3])
            bmesh.ops.delete(s.bm, geom=[q for q in s.bm.faces if q.calc_area() < 1e-8], context="FACES")
        solid = [(s, BVHTree.FromBMesh(s.bm)) for s in n.shapes if all(len(e.link_faces) == 2 for e in s.bm.edges)]
        for s in n.shapes:
            others = [t for o, t in solid if o is not s]
            inside = {v: {k for k, t in enumerate(others) if within(t, v.co)} for v in s.bm.verts}
            gone = [q for q in s.bm.faces if set.intersection(*(inside[v] for v in q.verts))]
            bmesh.ops.delete(s.bm, geom=gone, context="FACES")
    return model


def grow(model, k):
    """The same model, k times as big."""
    for n in model.nodes:
        n.at = n.at * k
        for s in n.shapes:
            s.scale(k)
    return model


def sheet(outline, color, glow=0):
    """Only the front of a plate(): for things that nobody sees from behind."""
    bm = bmesh.new()
    cx, cz = (sum(p[k] for p in outline) / len(outline) for k in (0, 1))
    middle, rim = bm.verts.new((cx, 0, cz)), [bm.verts.new((x, 0, z)) for x, z in outline]
    for i in range(len(rim)):
        bm.faces.new((middle, rim[i], rim[(i + 1) % len(rim)]))
    return Shape(bm, color, glow)


def both(test):
    """The same marking left and right."""
    return lambda v: test(Vector((abs(v.x), v.y, v.z)))


def place(shape, matrix):
    bmesh.ops.transform(shape.bm, matrix=matrix, verts=shape.bm.verts)
    return shape


class Skin:
    """The surface of some shapes, to lay other things on."""

    def __init__(self, *shapes):
        verts, faces = [], []
        for s in shapes:
            s.bm.verts.ensure_lookup_table()
            s.bm.verts.index_update()
            faces += [[len(verts) + v.index for v in f.verts] for f in s.bm.faces]
            verts += [v.co.copy() for v in s.bm.verts]
        self.tree = BVHTree.FromPolygons(verts, faces)

    def ray(self, start, way):
        p, n, _, _ = self.tree.ray_cast(Vector(start), Vector(way).normalized())
        return (p, n) if p is not None else self.near(start)

    def near(self, p):
        p, n, _, _ = self.tree.find_nearest(Vector(p))
        return p, n

    def front(self, x, z, back=False):
        return self.ray((x, 3 if back else -3, z), (0, -1 if back else 1, 0))

    def pin(self, shape, x, z, lift=0.0, back=False):
        """Sticks a shape that was drawn looking at -Y onto the front, turned the way the surface looks there."""
        p, n = self.front(x, z, back)
        return place(shape, Matrix.Translation(p + n * lift) @ n.to_track_quat("-Y", "Z").to_matrix().to_4x4())

    def loop(self, z=0.0, tilt=(0, 0), seg=20, middle=(0, 0), start=0.0, sweep=360.0, off=0.0):
        """Points around the surface in a (tilted) plane, with the way out: [(point, out, up)]."""
        m = Matrix.Rotation(math.radians(tilt[1]), 3, "Y") @ Matrix.Rotation(math.radians(tilt[0]), 3, "X")
        up, out = m @ Vector((0, 0, 1)), []
        for i in range(seg if sweep >= 360 else seg + 1):
            a = math.radians(start + sweep * i / seg)
            d = m @ Vector((math.sin(a), -math.cos(a), 0))
            c = Vector((*middle, z)) + up * off
            out.append((self.ray(c + d * 3, -d)[0], d, up))
        return out

    def decal(self, outline, color, lift=.004, glow=0):
        """Something flat that follows the surface: the outline [(x, z), ...] is thrown onto the front."""
        cx, cz = (sum(p[k] for p in outline) / len(outline) for k in (0, 1))
        bm = bmesh.new()
        on = lambda x, z: bm.verts.new((lambda p, n: p + n * lift)(*self.front(x, z)))
        middle, rows = on(cx, cz), [[on(cx + (x - cx) * k, cz + (z - cz) * k) for x, z in outline] for k in (.55, 1)]
        n = len(outline)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((middle, rows[0][i], rows[0][j]))
            bm.faces.new((rows[0][i], rows[1][i], rows[1][j], rows[0][j]))
        bm.normal_update()
        if sum(f.normal.y for f in bm.faces) > 0:
            bmesh.ops.reverse_faces(bm, faces=bm.faces)
        return Shape(bm, color, glow).round()

    def belt(self, width, color, lift=.014, z=0.0, tilt=(0, 0), seg=20, **more):
        """A band that lies around the surface."""
        lo, hi = self.loop(z, tilt, seg, off=-width / 2, **more), self.loop(z, tilt, seg, off=width / 2, **more)
        bm = bmesh.new()
        rows = [[bm.verts.new(p) for p in (a - d * .01, a + d * lift + up * width * .12, b + d * lift - up * width * .12, b - d * .01)] for (a, d, up), (b, _, _) in zip(lo, hi)]
        for i in range(len(rows) if len(rows) == seg else seg):
            p, q = rows[i], rows[(i + 1) % len(rows)]
            for k in range(3):
                bm.faces.new((p[k], q[k], q[k + 1], p[k + 1]))
        s = Shape(bm, color)
        s.smooth = 60
        return s

    def sew(self, points, color="cream", gap=.05, size=.007, lift=.003):
        """A running stitch along a line near the surface."""
        pts = [Vector(p) for p in points]
        far = [0.0]
        for p, q in zip(pts, pts[1:]):
            far.append(far[-1] + (q - p).length)

        def at(d):
            i = next((k for k in range(len(far) - 2) if far[k + 1] >= d), len(far) - 2)
            p, n = self.near(pts[i].lerp(pts[i + 1], (d - far[i]) / (far[i + 1] - far[i])))
            return p + n * lift
        n = max(1, round(far[-1] / gap))
        return [tube([at((k + .22) / n * far[-1]), at((k + .78) / n * far[-1])], size, color, seg=3, caps=False) for k in range(n)]

    def patch(self, x, z, w, h, color, thread="cream", roll=0):
        """A patch with eight stitches that hold it on."""
        out = [box(w, .014, h, color)]
        for s in (-1, 1):
            for t in (-.27, .27):
                out.append(tube([(s * w * .40, -.009, t * h), (s * (w * .5 + .014), -.004, t * h)], .006, thread, seg=3, caps=False))
                out.append(tube([(t * w, -.009, s * h * .40), (t * w, -.004, s * (h * .5 + .014))], .006, thread, seg=3, caps=False))
        return [self.pin(p.turn(y=roll), x, z, .002) for p in out]


# ---- the shared skeleton ----------------------------------------------------------------------------------------------

class Folk:
    """One neighbour: the skeleton with its pivots, and the parts everybody has. Each maker adds the face, the clothes and the fun."""

    def __init__(self, hip, neck, nod=(0, 0, 0), lean=(0, 0, 0), floor=0.0):
        """hip and neck are heights, the neck counted from the hip. floor is what the feet stand on."""
        self.m = Model("", ao=.46, ao_reach=.32)
        self.hip, self.leg = hip, hip - floor
        self.root = self.m.node("root")
        self.body = self.m.node("body", "root", at=(0, 0, hip), turn=lean)
        self.head = self.m.node("head", "body", at=neck if isinstance(neck, tuple) else (0, 0, neck), turn=nod)
        self.hand = {}

    def torso(self, shape):
        self.body.add(shape)
        self.skin = Skin(shape)
        return shape

    def skull(self, shape):
        self.head.add(shape)
        self.face = Skin(shape)
        return shape

    def eyes(self, x, z, r=.12, lid="cream", look=(0, 0), rest=-62, width=.92, sink=.42, out=0, lash=None, size=.54):
        """Round eyes. The lid is a half shell around the eye: at rest it is folded up and back, turning it forward (x = +75) closes the eye."""
        for s, side in ((-1, "r"), (1, "l")):
            y = self.face.front(s * x, z)[0].y
            e = self.m.node("eye_" + side, "head", at=(s * x, y + r * sink, z), turn=(0, 0, s * out))
            arc = lambda k, angles: [(math.cos(math.radians(a)) * r * k if a < 90 else 0, math.sin(math.radians(a)) * r * k) for a in angles]
            white = lathe(arc(1, (-12, 24, 58, 90)), "eye", .22, seg=14).turn(x=90).scale(width, 1, 1).round()
            white.ao = .45
            e.add(white)
            p = self.m.node("pupil_" + side, "eye_" + side, at=(look[0] - s * r * .08, -math.sqrt(.80 * r * r - look[0] ** 2 - look[1] ** 2), look[1]))
            b = r * size
            p.add(lathe([(b, -r * .10), (b * .84, r * .035), (0, r * .11)], "pupil", seg=12).turn(x=90).scale(.92, 1, 1.12).round())
            p.add(lathe([(b * .36, 0), (0, r * .03)], "white", 1, seg=7).turn(x=90 - 16, z=8).move(b * .34, -r * .058, b * .46))
            p.add(lathe([(b * .17, 0), (0, r * .03)], "white", .8, seg=5).turn(x=90 + 12).move(-b * .36, -r * .055, -b * .45))
            l = self.m.node("lid_" + side, "eye_" + side, turn=(rest, 0, 0))
            l.add(lathe(arc(1.15, (0, 30, 62, 90)), lid, seg=14).scale(width * 1.02, 1, 1).round(80))
            if lash:
                for k in range(3):
                    a = math.radians(s * (22 + k * 24))
                    d = Vector((math.sin(a) * width, -math.cos(a), 0)) * r * 1.05
                    l.add(tube([d, d * 1.22 + Vector((0, 0, -.12 * r)), d * 1.42 + Vector((0, 0, -.02 * r))], [r * .075, r * .06, r * .015], lash, seg=3, caps=False))

    def brows(self, x, z, color, w=.075, r=.02, slant=0, lift=.015, arch=.02):
        """slant > 0: worried, slant < 0: cross."""
        for s in (-1, 1):
            pts = []
            for k in range(4):
                t = -1 + k * 2 / 3
                p, n = self.face.front(s * (x + t * w), z - t * slant + (1 - t * t) * arch)
                pts.append(p + n * lift)
            self.head.add(tube(pts, [r * .5, r, r, r * .5], color, seg=5))

    def smile(self, w, z, curve=.04, r=.009, color="pupil", x=0.0, lift=.002):
        pts = []
        for k in range(7):
            t = -1 + k / 3
            p, n = self.face.front(x + t * w, z + t * t * curve)
            pts.append(p + n * lift)
        self.head.add(tube(pts, [r * .7] + [r] * 5 + [r * .7], color, seg=5))

    def mouth(self, z, w, h, curl=.02, x=0.0, skin=None, color="#6a2233", tongue="#f2707a"):
        """An open mouth. The upper lip is at z, the corners are curl higher (or lower, if negative), the chin is h below."""
        skin = skin or self.face
        up, low = (lambda t: z + curl * t * t), (lambda t: z + curl - (h + curl) * math.sqrt(max(0, 1 - t * t)))
        line = [(x + t * w, up(t)) for t in (1, .5, 0, -.5)] + [(x + t * w, low(t)) for t in (-1, -.86, -.5, 0, .5, .86)]
        self.head.add(skin.decal(line, color))
        if tongue:
            t = [(x + math.cos(a) * w * .52, low(0) + h * .06 + (math.sin(a) + .7) * h * .26) for a in [2 * math.pi * k / 8 for k in range(8)]]
            self.head.add(skin.decal(t, tongue, .008))

    def blush(self, x, z, w=.06, h=.04, color="blush"):
        for s in (-1, 1):
            self.head.add(self.face.pin(lathe([(1, -.006), (.6, .004), (0, .006)], color, .1, seg=9).turn(x=90).scale(w, 1, h).round(), s * x, z))

    def legs(self, x, r, color, foot, turns=((0, 0, 0), (0, 0, 0)), y=0.0, low=.09, toes=14):
        """foot() draws one foot standing on z=0. turns = right leg, left leg."""
        for s, side, t in ((-1, "r", turns[0]), (1, "l", turns[1])):
            n = self.m.node("leg_" + side, "root", at=(s * x, y, self.hip), turn=t)
            n.add(tube([(0, 0, .06), (0, 0, low - self.leg)], [r * 1.12, r * .88], color, seg=8, caps=False))
            n.add([p.turn(z=s * toes).move(0, 0, -self.leg) for p in foot()])

    def arms(self, x, z, length, r, color, paw="cream", cuff=None, right=(0, 0, 0), left=(0, 0, 0), y=0.0, wing=False, bow=.04):
        for s, side, t in ((-1, "r", right), (1, "l", left)):
            n = self.m.node("arm_" + side, "body", at=(s * x, y, z), turn=t)
            n.add(wings(s, length, r, color, paw) if wing else sleeve(s, length, r, color, paw, cuff, bow))
            self.hand[side] = n

    def done(self):
        return clean(self.m)

    def prop(self, length, hold=(0, 0, 0), shift=(0, 0, 0)):
        """The thing in the right hand. hold is how it is turned as seen from the body while in the frozen pose."""
        e = lambda t: Matrix.Rotation(math.radians(t[2]), 3, "Z") @ Matrix.Rotation(math.radians(t[1]), 3, "Y") @ Matrix.Rotation(math.radians(t[0]), 3, "X")
        local = (e(self.hand["r"].turn).inverted() @ e(hold)).to_euler("XYZ")
        n = self.m.node("prop", "arm_r", at=(shift[0], shift[1], -length + shift[2]), turn=tuple(math.degrees(v) for v in local))
        return n


def sleeve(s, length, r, color, paw, cuff, bow):
    """An arm with a mitten paw, hanging down from the shoulder."""
    out = [tube([(0, 0, r * 1.05), (0, 0, r * .72), (s * bow * .1, 0, r * .1), (s * bow, 0, -length * .5), (s * bow * .5, -bow * .4, -length)], [r * .03, r * .74, r * 1.04, r * 1.04, r * .92], color, seg=8, caps=False).round()]
    if cuff:
        out.append(lathe([(r * .8, -.035), (r * 1.22, -.03), (r * 1.22, .03), (r * .8, .035)], cuff, seg=7).move(s * bow * .5, -bow * .4, -length + .02))
    out.append(egg(r * 1.25, r * 1.2, r * 1.4, paw, 7, 5).move(s * bow * .5, -bow * .4, -length - r * .95))
    out.append(egg(r * .5, r * .55, r * .75, paw, 5, 3).turn(x=28).move(-s * r * .5, -r * 1.25, -length - r * .55))
    return out


def wings(s, length, r, color, tip):
    """A wing to wave with, ending in three feathers."""
    out = [blob([(r * .8, 0, 0), (r * .62, r * .5, r * .7), (-length * .25, r * .62, r * 1.35), (-length * .62, r * .58, r * 1.55, .01), (-length * .95, r * .42, r * 1.25, .015), (-length * 1.05, 0, 0, .015)][::-1], color, 8)]
    for k in range(3):
        out.append(egg(r * .34, r * .55, length * .34, tip, 6, 4).turn(x=(k - 1) * -20).move(0, (k - 1) * r * .85, -length * 1.0 - (.05 if k == 1 else .02) * length))
    return out


def shoe(color, sole="cream", w=.10, d=.15, h=.11, heel=.04):
    """Returns a maker for legs()."""
    def make():
        s = blob([(0, 0, 0, -heel), (0, w * .92, d * .94, -heel), (h * .34, w, d, -heel), (h * .85, w * .88, d * .80, -heel * .8), (h * 1.28, w * .55, d * .46, -heel * .3), (h * 1.42, 0, 0, 0)], color, 10)
        return [s.paint(sole, where=lambda c, n: c.z < h * .3)]
    return make


def boot(color, sole="cream", trim=None, w=.12, d=.16, top=.24):
    """A rubber boot that is a size too big."""
    def make():
        b = blob([(0, 0, 0, -.03), (0, w * .95, d, -.04), (.035, w * 1.02, d * 1.05, -.04), (.10, w, d * .95, -.035), (.145, w * .86, d * .66, -.005), (top - .04, w * .84, d * .60, 0), (top - .035, w, d * .70, 0), (top, w * .98, d * .69, 0), (top - .03, 0, 0, 0)], color, 10).round(60)
        return [b.paint(sole, where=lambda c, n: c.z < .03).paint(trim or color, where=lambda c, n: c.z > top - .039)]
    return make


def claw(color="orange", size=.15, r=.024):
    """A bird's foot."""
    def make():
        out = [tube([(0, 0, .05), (math.sin(a) * size * .55, -math.cos(a) * size * .55, .035), (math.sin(a) * size, -math.cos(a) * size, .016)], [r, r * 1.2, r * .7], color, seg=6) for a in (math.radians(-34), 0, math.radians(34))]
        return out + [tube([(0, 0, .05), (0, size * .45, .016)], [r, r * .6], color, seg=5)]
    return make


def bare(color, pad=None, w=.09, d=.13, h=.085):
    """A bare paw with three toes."""
    def make():
        out = [egg(w, d, h, color, 9, 5).bend(lambda v: Vector((v.x, v.y - .03, max(-h * .4, v.z) + h * .4)))]
        return out + [egg(w * .34, w * .34, w * .36, pad or color, 5, 3).move(x * w * .62, -d - .02 + abs(x) * .02, w * .30) for x in (-1, 0, 1)]
    return make


def button(r=.022, color="brass"):
    return lathe([(r, 0), (r * .9, r * .5), (0, r * .55)], color, seg=7).turn(x=90)


def ear(w, h, color, inner=None, d=None, tip=.0, seg=8, dish=.4, rings=0):
    """A long or pointed ear, hollow in front. It grows from z=0."""
    d = d or w * .5
    form = [(-h * .08, 0, 0), (0, w * .72, d), (h * .25, w, d * .95), (h * .55, w * (.86 - tip * .22), d * .7), (h * .82, w * (.56 - tip * .22), d * .45), (h, 0, 0)]
    s = blob([form[0], *slices(form, [h * .94 * k / rings for k in range(rings + 1)]), form[-1]] if rings else form, color, seg)
    s.bend(lambda v: Vector((v.x, v.y + dish * d * max(0, 1 - (v.x / w) ** 2) if v.y < 0 else v.y, v.z)))
    if inner:
        stain(s, inner, lambda v: 1 - (v.x / (w * .62)) ** 2 - ((v.z - h * .42) / (h * .40)) ** 2 if v.y < d * .1 else -1)
    return s


def flop(shape, at, r, angle):
    """Folds whatever is above z = at over to +X, around a bend of radius r."""
    def go(v):
        if v.z <= at:
            return v
        far = v.z - at
        a = min(far / r, math.radians(angle))
        rest = far - a * r
        return Vector((r * (1 - math.cos(a)) + rest * math.sin(a) + v.x * math.cos(a), v.y, at + r * math.sin(a) + rest * math.cos(a) - v.x * math.sin(a)))
    return shape.bend(go)


def round_ear(r, color, inner=None, d=.05, seg=10):
    out = [egg(r, d, r, color, seg, 5).bend(lambda v: Vector((v.x, v.y * (.35 if v.y < 0 else 1), v.z)))]
    if inner:
        out.append(egg(r * .70, d * .42, r * .70, inner, seg, 4).move(0, -d * .10, -r * .04))
    return Group(out).move(0, 0, r * .8)


class Group(list):
    """Some shapes that are moved and turned together."""

    def move(self, *a, **k):
        [s.move(*a, **k) for s in self]
        return self

    def turn(self, *a, **k):
        [s.turn(*a, **k) for s in self]
        return self


def spikes(skin, spots, length, r, color, tip, seg=5, sweep=(0, .6, -.35)):
    """Cones on the surface near each spot, all combed the same way."""
    out = []
    for p in spots:
        at, n = skin.near(p)
        way = (n + Vector(sweep)).normalized()
        c = lathe([(r, -.01), (0, length)], color, seg=seg).fade(tip, 2, 0, length)
        out.append(place(c, Matrix.Translation(at) @ way.to_track_quat("Z", "Y").to_matrix().to_4x4()))
    return out


def ribbon(points, width, thick, colors, across=None, piece=.1, fringe=None):
    """A knitted strip through points, striped along its length. across(i, way) tells which way is sideways."""
    pts = []
    for (p, q) in zip(points, points[1:]):
        p, q = Vector(p), Vector(q)
        n = max(1, round((q - p).length / piece))
        pts += [p.lerp(q, i / n) for i in range(n)]
    pts.append(Vector(points[-1]))
    bm = bmesh.new()
    rows = []
    for i, p in enumerate(pts):
        way = (pts[min(len(pts) - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        side = (across(p, way) if across else Vector((1, 0, 0))).normalized()
        up = side.cross(way).normalized()
        rows.append([bm.verts.new(p + side * a * width / 2 + up * b * thick / 2) for a, b in ((-1, 0), (-.8, 1), (.8, 1), (1, 0), (.8, -1), (-.8, -1))])
    for p, q in zip(rows, rows[1:]):
        for k in range(6):
            bm.faces.new((p[k], p[(k + 1) % 6], q[(k + 1) % 6], q[k]))
    bm.faces.new(list(reversed(rows[0])))
    bm.faces.new(rows[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    s = bands(Shape(bm), colors, 6)
    s.smooth = 55
    return s


# ---- the neighbours ---------------------------------------------------------------------------------------------------

def badger():
    """Mr. Thistle, the postman. Neither snow nor ice stops him. Well, ice does."""
    f = Folk(hip=.33, neck=.42, nod=(2, 0, 12), lean=(6, 0, 0))
    f.torso(blob([(-.07, 0, 0), (-.065, .18, .16), (.0, .255, .225), (.12, .29, .26, -.015), (.26, .25, .22, -.005), (.37, .175, .155), (.43, 0, 0)], "red", 16))
    f.body.add(lathe([(.16, -.03), (.315, -.105), (.34, -.10), (.325, -.085), (.24, .05)], "red", seg=16).scale(1, .9, 1).round(60))
    for z in (.13, .22, .31):
        f.body.add(f.skin.pin(button(.024), 0, z, .002))
    f.body.add(f.skin.belt(.05, "cream", z=.395, lift=.03, seg=12))
    # the bag, with everybody's letters in it
    f.body.add(f.skin.belt(.05, "wood_dark", z=.17, tilt=(0, 40), seg=14))
    bag = [box(.12, .30, .23, "wood", bevel=.03, steps=1).taper(.9), box(.135, .315, .12, "wood_light", bevel=.03, steps=1).move(.004, 0, .07), button(.022).turn(z=90).move(.072, 0, .03)]
    bag += [box(.012, .17, .12, c).turn(x=a).move(x, y, .145) for c, x, y, a in (("cream", -.03, -.05, 14), ("sky", .0, .04, -12), ("white", .03, -.02, 4))]
    f.body.add([p.turn(y=-8, z=-8).move(.335, .0, .02) for p in bag])
    f.legs(.13, .085, "navy", shoe("wood_dark", "black"), turns=((22, 0, 0), (-20, 0, 0)))
    f.arms(.22, .31, .25, .072, "red", "#4a4656", "cream", right=(-108, -8, -6), left=(28, -22, 0))
    # ---- head
    h = pull(egg(.345, .31, .30, "cream", 16, 10).move(0, 0, .25), 0, .15, .20, .15, .20, .18)
    f.skull(h)
    stain(h, "#5d5a70", lambda v: v.y - .05 + max(0, .2 - v.z) * .5)
    stain(h, "black", lambda v: .062 + v.z * .06 - abs(abs(v.x) - .055 - v.z * .33) if v.y < .06 and v.z > .13 and v.y > -.42 else -1)
    f.mouth(.105, .085, .055, .028)
    f.eyes(.135, .285, .098, "#3a3746", out=8)
    f.head.add(egg(.062, .045, .045, "black", 8, 5).move(0, f.face.front(0, .19)[0].y - .005, .205))
    f.blush(.235, .13)
    for s in (-1, 1):
        f.head.add(round_ear(.095, "black", "cream", .05).turn(y=s * 38).move(s * .24, .04, .42))
    cap = [lathe([(.205, .0), (.215, .05), (.25, .10), (.235, .135), (0, .16)], "red", seg=14).round(50), lathe([(.21, -.005), (.224, .0), (.224, .045), (.21, .05)], "navy", seg=14)]
    cap.append(plate([(math.cos(a) * .2, math.sin(a) * .15) for a in [math.radians(180 + 22.5 * k) for k in range(9)]], .035, "navy").turn(x=-100).move(0, -.175, -.0).turn(x=8))
    cap += [plate(star(5, .055, .028), .03, "brass").move(0, -.238, .075), button(.018).move(.20, -.10, .03), button(.018).move(-.20, -.10, .03)]
    f.head.add([p.turn(x=-6, y=9).move(.02, .0, .50) for p in cap])
    # ---- "Express!"
    p = f.prop(.36, hold=(-12, 10, 14))
    p.add(box(.30, .022, .20, "white").move(0, 0, .10))
    p.add([tube([(x * .145, -.012, .195), (0, -.016, .09)], .007, "sky", seg=4) for x in (-1, 1)])
    p.add(plate(heart(.045, 12), .02, "red").move(0, -.02, .09))
    p.add(box(.05, .004, .06, "orange").move(.105, .014, .145))
    return f.done()


def hen():
    """Henrietta, the baker. Her buns are legendary, her temper too."""
    f = Folk(hip=.24, neck=(0, -.03, .46), nod=(0, 6, 10))
    fur, light = "#dd7a35", "#f6b26b"
    b = f.torso(blob([(-.11, 0, 0), (-.095, .17, .18), (-.02, .29, .31), (.10, .335, .35, -.01), (.24, .30, .31, -.02), (.38, .215, .22, -.03), (.52, .12, .12, -.03), (.53, 0, 0, -.03)], fur, 18))
    b.fade(light, 2, .20, .5)
    # the apron: bib and skirt in one piece, with a pocket
    apron = lambda v: max(min(.15 - v.z, .30 - abs(v.x), v.z + .085 - abs(v.x) * .10), min(.145 - abs(v.x) * 1.0, .36 - v.z, v.z - .10)) if v.y < .02 else -1
    f.body.add(applique(b, "cream", apron, .018))
    skin = Skin(b, f.body.shapes[-1])
    f.body.add(skin.belt(.06, "red", z=.145, lift=.03, seg=16))
    f.body.add(skin.decal([(-.085, .10), (-.08, .03), (-.04, -.005), (.04, -.005), (.08, .03), (.085, .10), (0, .10)], "sun", .010), [q.move(0, -.012, 0) for q in skin.sew([(x, -.4, .078) for x in (-.07, 0, .07)], "red", .035, .006)])
    f.body.add(skin.sew([(x, -.40 + x * x * 1.6, -.05 + abs(x) * .12) for x in (-.26, -.18, -.09, 0, .09, .18, .26)], "red", .05, .007))
    f.body.add(skin.pin(plate(heart(.045, 12), .02, "red"), 0, .25, .006))
    for s in (-1, 1):
        f.body.add(egg(.075, .025, .045, "red", 6, 4).turn(y=s * 24).move(s * .065, .345, .16))
        f.body.add(tube([(s * .13, -.245, .33), (s * .14, -.14, .42), (s * .10, .02, .46)], .016, "red", seg=5))
    f.legs(.11, .032, "orange", claw("orange", .17, .026))
    f.arms(.27, .30, .27, .075, fur, light, wing=True, right=(-132, -26, 0), left=(-20, -38, 0))
    t = f.m.node("tail", "body", at=(0, .30, .16))
    for k in range(5):
        a = (k - 2) * 24
        t.add(egg(.075, .04, .21, light if k % 2 else fur, 6, 4).move(0, 0, .17).turn(x=-38).turn(z=a * 1.1, y=a * 1.1))
    # ---- head
    h = f.skull(egg(.265, .25, .265, fur, 16, 9).move(0, 0, .21))
    h.fade(light, 2, .25, .0)
    f.eyes(.125, .27, .105, light, look=(.008, .0), out=14, lash="black")
    f.brows(.13, .405, "#9a4a1c", .05, .014, -.022)
    for up in (1, -1):
        q = blob([(-.05, 0, 0), (.0, .085, .05), (.07, .06, .035), (.15, 0, 0)], "sun" if up > 0 else "petal_dark", 8).turn(x=90)
        f.head.add(q.turn(x=14 if up > 0 else 34).move(0, -.215, .185 if up > 0 else .145))
    for s in (-1, 1):
        f.head.add(egg(.035, .03, .065, "red", 6, 4).turn(y=s * -10).move(s * .04, -.245, .055))
    f.blush(.19, .155, .05, .035)
    f.head.add([egg(.035, .06, .085 * k, "red", 6, 4).move(0, y, z) for y, z, k in ((-.20, .46, .8), (-.13, .52, 1))])
    hat = [lathe([(.185, -.03), (.20, -.02), (.20, .085), (.18, .09)], "white", seg=14), lathe([(.17, .06), (.255, .12), (.275, .19), (.22, .26), (.10, .29), (0, .28)], "white", seg=14).round()]
    hat[1].bend(lambda v: v * (1 + .05 * math.cos(7 * math.atan2(v.x, v.y))) if v.z < .25 else v)
    hat[1].fade("cream_dark", 2, .13, .05, .7)
    f.head.add([p.turn(x=-14, y=-8).move(0, .05, .42) for p in hat])
    # ---- a rolling pin, ready for anybody who steals buns
    p = f.prop(.36, hold=(-14, -24, 0))
    p.add(lathe([(0, -.07), (.03, -.065), (.024, .06), (.062, .075), (.066, .11), (.066, .36), (.062, .39), (.024, .405), (.03, .52), (0, .53)], "wood_light", seg=10))
    p.add([lathe([(.0, 0), (.032, .005), (.034, .05), (.026, .08)], "red", seg=8).move(0, 0, z) for z in (-.075, .45)])
    return f.done()


def goose():
    """Commodore Gus. Commands a fleet of one rowing boat."""
    f = Folk(hip=.27, neck=(0, -.02, .40), nod=(0, 0, -10))
    b = f.torso(blob([(-.10, 0, 0), (-.09, .16, .16), (-.02, .255, .27, .02), (.10, .295, .31, .0), (.24, .25, .25, -.01), (.36, .16, .16, -.02), (.42, 0, 0, -.02)], "navy", 18))
    stain(b, "white", lambda v: .10 + max(0, v.z - .1) * .12 - abs(v.x) if v.y < 0 else -1)
    stain(b, "white", lambda v: -.045 - v.z)
    for s in (-1, 1):
        f.body.add([f.skin.pin(button(.024), s * .145, z, .002) for z in (.06, .16, .26)])
        f.body.add(egg(.085, .075, .035, "brass", 9, 4).move(s * .225, -.01, .335))
        f.body.add([tube([(0, 0, 0), (s * .02, 0, -.06)], [.017, .010], "sun", seg=4).move(s * (.225 + math.sin(a) * .075), -.01 - math.cos(a) * .065, .33) for a in [math.radians(s * d) for d in (15, 55, 95, 135)]])
    f.body.add(f.skin.belt(.045, "brass", z=-.03, lift=.014, seg=16))
    f.legs(.11, .034, "orange", lambda: [webbed()], toes=16)
    f.arms(.25, .30, .31, .07, "navy", "white", wing=True, right=(-150, -12, 0), left=(34, -20, 0))
    t = f.m.node("tail", "body", at=(0, .27, .04))
    t.add([egg(.06, .17, .035, "white", 6, 5).move(0, .12, 0).turn(x=40 - abs(a) * .4, z=a) for a in (-30, 0, 30)])
    # ---- neck and head
    f.head.add(tube([(0, 0, -.05), (0, .035, .13), (0, .02, .28), (0, -.03, .42)], [.135, .098, .092, .11], "white", seg=10, smooth_path=1, caps=False).round())
    f.head.add(lathe([(.10, .02), (.155, .01), (.165, .05), (.12, .085), (.09, .08)], "red", seg=10).round())
    f.head.add([egg(.05, .03, .085, "red", 6, 4).turn(y=s * 24).move(s * .05, -.155, -.02) for s in (-1, 1)])
    f.skull(trim(egg(.20, .235, .19, "white", 16, 9).move(0, -.045, .50), lambda c: c.z > .672))
    f.eyes(.10, .545, .085, "white", out=16, rest=-48)
    f.brows(.10, .645, "navy", .045, .014, -.016)
    bill = egg(.105, .17, .06, "orange", 12, 7).bend(lambda v: Vector((v.x * (1 + max(0, -v.y) * 1.2), v.y, v.z + max(0, v.y + .02) * .5)))
    f.head.add(stain(bill, "#c9560f", lambda v: .010 - abs(v.z + .012) if v.y < 0 else -1).move(0, -.29, .465))
    f.head.add(egg(.045, .05, .045, "orange", 7, 4).move(0, -.265, .525))
    f.blush(.155, .45, .035, .025)
    # the hat that makes the commodore
    hat = []
    side = [(-.36, .03), (-.22, -.03), (0, -.05), (.22, -.03), (.36, .03), (.33, .10), (.20, .17), (0, .23), (-.20, .17), (-.33, .10)]
    hat.append(plate(side, .20, "navy", bevel=.03).bend(lambda v: Vector((v.x, v.y * (1 - abs(v.x) * 1.2) * (1.25 - v.z * 2.2) + v.x * v.x * .5, v.z))).round(50))
    hat.append(tube([(x * 1.0, -.10 * (1 - abs(x) * 1.2) * (1.25 - z * 2.2) + x * x * .5, z + .006) for x, z in [side[k] for k in (4, 5, 6, 7, 8, 9, 0)]], .016, "brass", seg=5))
    hat += [p.move(.0, -.105, .10) for p in (lathe([(.058, 0), (.05, .015), (0, .018)], "red", seg=10).turn(x=90), lathe([(.034, .014), (0, .026)], "cream", seg=8).turn(x=90))]
    f.head.add([p.turn(x=-6, y=-7).move(0, -.02, .665) for p in hat])
    # ---- the telescope
    p = f.prop(.42, hold=(94, 0, 0))
    p.add(lathe([(0, -.14), (.040, -.14), (.044, -.12), (.030, -.10), (.030, .05)], "brass_dark", seg=8))
    p.add(lathe([(.030, .03), (.044, .035), (.044, .05), (.040, .20)], "wood", seg=8), lathe([(.044, .04), (.050, .045), (.050, .07), (.044, .075)], "brass", seg=8))
    p.add(lathe([(.040, .18), (.054, .185), (.056, .34), (.068, .36), (.068, .40), (.05, .405), (.05, .37)], "brass", seg=9), lathe([(.05, .38), (0, .385)], "ice_light", .35, seg=9))
    return f.done()


def webbed(color="orange"):
    """A flat foot with skin between the toes."""
    out = [(.0, .05), (-.045, .0), (-.10, -.15), (-.05, -.135), (0, -.175), (.05, -.135), (.10, -.15), (.045, .0)]
    return plate([(x, -y) for x, y in reversed(out)], .035, color, bevel=.012).turn(x=90).bend(lambda v: Vector((v.x, v.y, v.z + .015 + max(0, v.y + .06) * .35)))


def hedgehog():
    """Prickle started a scarf in autumn and never found a reason to stop."""
    f = Folk(hip=.17, neck=.34, nod=(8, 0, -8))
    fur, dark = "#f0cfa0", "#6e4632"
    vest = f.torso(blob([(-.09, 0, 0), (-.085, .17, .16), (-.02, .27, .25), (.09, .30, .28, -.01), (.22, .255, .24), (.33, .17, .16), (.38, 0, 0)], "teal", 16))
    stain(vest, fur, lambda v: .0 - v.z)
    f.legs(.12, .075, fur, bare(fur, "blush"), toes=20)
    f.arms(.23, .25, .19, .062, "teal", fur, "sun", right=(-68, 14, 30), left=(-74, -14, -30))
    h = pull(egg(.33, .30, .30, fur, 15, 10).move(0, 0, .24), 0, .16, .13, .11, .21, .2)
    stain(h, dark, lambda v: v.y + .075 - .30 * v.x ** 2 + max(0, v.z - .36) * -1.4 + max(0, .12 - v.z) * .9)
    f.skull(h)
    f.eyes(.135, .27, .105, fur, look=(0, -.014), out=10)
    f.head.add(egg(.052, .045, .045, "black", 8, 5).move(0, f.face.front(0, .18)[0].y, .19))
    f.smile(.07, .075, .04)
    f.blush(.215, .155)
    f.brows(.14, .42, dark, .05, .014, .012)
    for s in (-1, 1):
        f.head.add(round_ear(.07, fur, "blush", .045, 8).turn(y=s * 46).move(s * .25, -.06, .36))
    # prickles, combed back
    spots = []
    for k in range(110):
        z = 1 - 2 * (k + .5) / 110
        a = k * 2.39996
        q = Vector((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z))
        if q.y > -.10 + max(0, q.z - .5) * -.75 and q.z > -.75:
            spots.append(Vector((q.x * .33, q.y * .30, q.z * .30 + .24)))
    f.head.add(spikes(f.face, spots, .15, .074, dark, "#e9c48e"))
    spots = [Vector((math.sin(a) * .3, math.cos(a) * .28, z)) for z, n in ((.06, 7), (.17, 6)) for a in [math.radians(-66 + 132 * k / (n - 1)) for k in range(n)]]
    f.body.add(spikes(f.skin, spots, .14, .07, dark, "#e9c48e"))
    # ---- the scarf: around the neck, down the front, over the needles, and on, and on
    wool = ("red", "cream", "sun", "cream")
    f.body.add(f.skin.belt(.10, "red", z=.325, lift=.065, seg=14))
    tail = f.m.node("scarf", "root")
    run = [(.20, -.26, .40), (.30, -.34, .24), (.40, -.36, .07), (.56, -.26, .05), (.66, .02, .05), (.52, .30, .05), (.24, .42, .05), (-.10, .46, .05), (-.40, .34, .05), (-.60, .08, .05), (-.56, -.20, .05), (-.40, -.42, .07), (-.12, -.52, .09), (.16, -.56, .07), (.40, -.60, .05)]
    tail.add(ribbon(run, .15, .05, wool, across=lambda p, way: Vector((way.y, -way.x, 0)) if Vector((way.x, way.y)).length > .2 else Vector((1, 0, 0)), piece=.13))
    tail.add([tube([(0, 0, 0), (.06, -.005, -.02)], .012, "cream", seg=4).move(.40 + i * .012, -.60 + i * .032, .045) for i in (-2, -1, 0, 1, 2)])
    p = f.prop(.27, hold=(0, 0, 0))
    for s in (-1, 1):
        p.add(tube([(s * .13 + .16, -.02, .18), (-s * .10 + .16, -.03 - s * .02, -.05)], [.013, .010], "wood_light", seg=5), ball(.03, "red", detail=1).move(s * .13 + .16, -.02, .185))
    p.add(ribbon([(.16, -.035, .05), (.16, -.05, -.06), (.16, -.08, -.17), (.17, -.10, -.26)], .17, .035, wool, piece=.06))
    return f.done()


def fox():
    """Vesper, the magician. For his last trick he vanished under four metres of ice."""
    f = Folk(hip=.37, neck=.42, nod=(-4, 8, 14))
    fur, dark = "#f2792b", "#3b2b3a"
    b = f.torso(blob([(-.08, 0, 0), (-.07, .14, .13), (.0, .195, .175), (.12, .205, .185), (.25, .215, .18), (.36, .15, .13), (.42, 0, 0)], "plum", 16))
    stain(b, "cream", lambda v: .035 + max(0, v.z - .06) * .30 - abs(v.x) if v.y < 0 and v.z > .0 else -1)
    for z in (.10, .18):
        f.body.add(f.skin.pin(button(.02, "black"), 0, z, .002))
    tie = [egg(.07, .03, .05, "red", 8, 5).bend(lambda v, s=s: Vector((v.x, v.y, v.z * (.55 + .55 * min(1, abs(v.x + s * .07) / .10))))).move(s * .068, 0, 0) for s in (-1, 1)] + [egg(.028, .035, .03, "red_dark", 7, 4)]
    f.body.add([p.move(0, -.165, .355) for p in tie])
    # the cape: plum outside, sunny inside
    fall = [(.13, .40), (.20, .34), (.29, .08), (.36, -.22)]
    folds = lambda v: Vector((v.x * (1 + .05 * math.cos(6 * math.atan2(v.x, v.y)) * max(0, .3 - v.z)), v.y * .95, v.z))
    f.body.add(lathe(fall[::-1], "#5b2d66", seg=12, sweep=196).turn(z=82).bend(folds), lathe([(r - .012, z) for r, z in fall], "sun", seg=12, sweep=196).turn(z=82).bend(folds))
    f.body.add([sheet(star(5, r, r * .45), "sun").turn(z=180).turn(x=-15).move(x, y, z) for x, y, z, r in ((0, .317, .0, .085), (.13, .262, .12, .04), (-.12, .27, .14, .03), (.11, .31, -.11, .03))])
    f.body.add(lathe([(.12, .365), (.17, .37), (.20, .45), (.19, .455)], "plum", seg=10, sweep=200).turn(z=80), lathe([(.185, .455), (.15, .37)], "sun", seg=10, sweep=200).turn(z=80))
    f.legs(.095, .068, dark, shoe("black", "wood_dark", .085, .145, .095), turns=((0, 0, 0), (-8, 0, 0)))
    f.arms(.175, .32, .27, .058, "plum", dark, "cream", right=(-128, -30, 0), left=(-34, -62, 0))
    t = f.m.node("tail", "body", at=(0, .14, -.02))
    brush = tube([(0, -.02, 0), (.04, .16, -.10), (.16, .33, -.02), (.30, .40, .22), (.36, .36, .46), (.31, .33, .66)], [.04, .085, .135, .155, .115, .012], fur, seg=10, smooth_path=1).round()
    t.add(stain(brush, "cream", lambda v: v.z - .40 + .035 * math.sin(math.atan2(v.y - .37, v.x - .34) * 5)))
    # ---- head
    h = pull(egg(.30, .265, .25, fur, 16, 10).move(0, 0, .21), 0, .12, .13, .11, .27, .30)
    h.bend(lambda v: Vector((v.x * (1 + .22 * math.exp(-((v.z - .13) / .09) ** 2)), v.y, v.z)))
    f.skull(h)
    stain(h, "cream", lambda v: .155 + abs(v.x) * .25 - v.z - max(0, v.y + .02) * 2.4 - max(0, .09 - abs(v.x)) * .55 if v.y < .1 else -1)
    f.mouth(.075, .07, .035, .022)
    f.eyes(.125, .245, .098, fur, look=(0, .0), out=12, rest=-46)
    f.brows(.135, .375, dark, .05, .014, .016, arch=.03)
    f.head.add(egg(.042, .038, .035, "black", 8, 5).move(0, f.face.front(0, .12)[0].y, .135))
    for s in (-1, 1):
        e = ear(.115, .27, dark, "cream", d=.05, tip=.9)
        stain(e, fur, lambda v: min(.15 - v.z, v.y + .002))
        f.head.add(e.turn(y=s * 20).move(s * .19, .02, .37))
    hat = [lathe([(.0, .005), (.215, .0), (.235, .02), (.215, .035), (.135, .035), (.128, .12), (.155, .27), (.145, .28), (0, .275)], "plum", seg=12).fade("#4a2355", 2, .28, .05), lathe([(.142, .04), (.142, .085), (.134, .09)], "red", seg=12)]
    hat += [box(.075, .012, .105, "white").turn(y=14, x=-8).move(.06, -.155, .12), plate(heart(.02, 8), .02, "red").turn(y=14, x=-8).move(.06, -.157, .12)]
    f.head.add([p.turn(x=-8, y=-14).move(-.02, .0, .425) for p in hat])
    # ---- the wand
    p = f.prop(.35, hold=(26, -22, 0))
    p.add(rod(.016, .30, "black", seg=7).move(0, 0, -.06), rod(.0175, .05, "white", seg=7).move(0, 0, -.08), rod(.0175, .05, "white", seg=7).move(0, 0, .22))
    p.add(plate(star(5, .075, .036), .035, "sun", .9).move(0, 0, .33))
    p.add([plate(star(4, .028, .010), .012, "cream", 1).move(x, 0, z) for x, z in ((.11, .40), (-.10, .42), (.02, .47))])
    return f.done()


def mole():
    """Dot. Has read every book in the village twice, from very close."""
    f = Folk(hip=.13, neck=.33, nod=(10, 0, 4))
    fur, pink = "#80609c", "#ff9fa8"
    f.torso(blob([(-.05, 0, 0), (-.045, .24, .22), (-.03, .30, .28), (.08, .27, .255), (.20, .225, .21), (.31, .16, .15), (.36, 0, 0)], "red", 16))
    for z, n, o in ((.0, 9, 0), (.085, 8, 20), (.17, 7, 0)):
        for k in range(n):
            a = math.radians(o + 360 * k / n)
            p, q = f.skin.ray((math.sin(a) * 2, -math.cos(a) * 2, z), (-math.sin(a), math.cos(a), 0))
            f.body.add(place(lathe([(.027, 0), (0, .006)], "cream", seg=7), Matrix.Translation(p + q * .001) @ q.to_track_quat("Z", "Y").to_matrix().to_4x4()))
    f.body.add(f.skin.belt(.06, "cream", z=.30, lift=.035, seg=14))
    f.legs(.11, .07, fur, bare(pink), toes=16)
    f.arms(.20, .24, .17, .058, "red", pink, "cream", right=(-62, 22, 0), left=(-62, -22, 0))
    h = pull(egg(.34, .30, .29, fur, 16, 10).move(0, 0, .23), 0, .15, .13, .11, .20, .22)
    h.fade("#9f80b8", 2, .25, .52, .8)
    f.skull(h)
    stain(h, "#c9b3d6", lambda v: 1 - (v.x / .14) ** 2 - ((v.z - .09) / .10) ** 2 if v.y < -.1 else -1)
    f.mouth(.075, .05, .035, .015)
    nose = f.face.front(0, .15)[0]
    f.head.add(egg(.062, .05, .05, pink, 9, 6).move(0, nose.y, .165))
    f.eyes(.145, .27, .125, fur, look=(0, -.022), out=0)
    f.blush(.25, .12, .045, .03)
    # glasses as thick as jam jar bottoms
    y = f.face.front(.145, .27)[0].y - .05
    for s in (-1, 1):
        f.head.add(lathe([(.128, -.018), (.152, -.018), (.160, 0), (.152, .018), (.128, .018), (.128, -.018)], "sun", seg=16).turn(x=90).move(s * .148, y, .27).round(80))
        f.head.add(tube([(s * .295, y, .28), (s * .315, y + .10, .285), (s * .315, .0, .29)], .013, "sun", seg=4))
    bow = [egg(.085, .035, .06, "red", 8, 5).bend(lambda v, s=s: Vector((v.x, v.y, v.z * (.5 + .6 * min(1, abs(v.x + s * .085) / .12))))).move(s * .085, 0, 0) for s in (-1, 1)] + [egg(.034, .04, .036, "cream", 7, 4)]
    f.head.add([p.turn(y=14).move(.11, -.05, .52) for p in bow])
    # ---- the book (upside down, but she has not noticed)
    p = f.prop(.24, hold=(-30, 0, 0))
    for t in (-1, 1):
        half = [box(.21, .02, .29, "sun").move(t * .105, 0, 0), box(.19, .035, .265, "cream").taper(.92, 1).move(t * .098, .026, 0)]
        half += [box(w, .004, .012, "stone").move(t * .09, .046, z) for z, w in ((-.08, .12), (-.03, .14), (.02, .10), (.07, .13))]
        half += [plate(star(5, .055, .026), .012, "red").turn(y=180).move(.11, -.014, -.01)] if t > 0 else [box(.12, .012, .03, "red").move(-.11, -.012, z) for z in (-.07, -.02)]
        p.add([q.turn(z=t * 16).move(.215, -.05, .10) for q in half])
    p.add(box(.03, .03, .30, "orange").move(.215, -.055, .10))
    return grow(f.done(), 1.06)


def frog():
    """Lilo went for a swim in October."""
    f = Folk(hip=.24, neck=.37, nod=(0, -5, 0))
    fur, light = "#63bf45", "#d8f08a"
    suit = [(-.09, 0, 0), (-.08, .15, .14), (-.01, .235, .21), (.10, .255, .235, -.01), (.23, .225, .20), (.33, .15, .14), (.39, 0, 0)]
    b = f.torso(blob([suit[0], suit[1], *slices(suit, [-.04 + .055 * k for k in range(7)]), (.34, .145, .135), suit[-1]], fur, 14))
    b.paint("red", where=lambda c, n: c.z < .29).paint("cream", where=lambda c, n: -.04 < c.z < .29 and int((c.z + .04) / .055) % 2 == 0)
    r = f.m.node("ring", "body", at=(0, 0, .03), turn=(6, -4, 0))
    ring = lathe([(.335 + math.cos(a) * .095, math.sin(a) * .085) for a in [2 * math.pi * k / 7 for k in range(8)]], "sun", seg=16).round()
    r.add(ring.paint("white", where=lambda c, n: int((math.degrees(math.atan2(c.x, c.y)) + 360) / 45) % 2 == 0))
    r.add(egg(.085, .085, .085, "sun", 9, 6).move(0, -.43, .155), egg(.05, .05, .07, "sun", 8, 4).move(0, -.42, .07), egg(.045, .06, .02, "orange", 8, 4).move(0, -.53, .145), [egg(.016, .012, .02, "black", 5, 4).move(s * .045, -.50, .185) for s in (-1, 1)])
    f.legs(.13, .062, fur, lambda: [webbed("teal").scale(1.35, 1.35, 1.5)], toes=24)
    f.arms(.20, .27, .24, .052, fur, light, right=(-112, 0, -22), left=(-60, -74, 0))
    h = egg(.36, .27, .21, fur, 18, 10).move(0, -.01, .18)
    f.skull(h)
    stain(h, light, lambda v: .115 + v.x * v.x * .5 - v.z if v.y < .06 else -1)
    bumps = [egg(.135, .125, .13, fur, 10, 6).move(s * .19, -.02, .375) for s in (-1, 1)]
    f.head.add(bumps)
    f.face = Skin(h, *bumps)
    f.mouth(.135, .23, .10, .045)
    f.eyes(.19, .385, .112, fur, out=6, sink=.30)
    f.blush(.275, .16, .045, .03)
    f.head.add([egg(.011, .006, .008, "leaf_dark", 5, 3).move(s * .03, f.face.front(.03, .25)[0].y, .25) for s in (-1, 1)])
    # goggles on tight
    y = f.face.front(.19, .385)[0].y
    for s in (-1, 1):
        f.head.add(lathe([(.112, -.03), (.142, -.03), (.142, .012), (.126, .03), (.112, .02)], "sun", seg=14).turn(x=90).turn(z=s * 6).move(s * .19, y + .01, .385))
        f.head.add(tube([(s * .305, y + .04, .385), (s * .322, .0, .38), (s * .24, .11, .37), (0, .13, .33)], .016, "orange", seg=5))
    f.head.add(tube([(-.06, y, .385), (.06, y, .385)], .02, "orange", seg=5))
    # ---- an ice lolly. In this weather.
    p = f.prop(.32, hold=(8, -16, 0))
    lolly = blob([(.07, 0, 0), (.08, .065, .035), (.12, .075, .042), (.28, .075, .042), (.335, .05, .03), (.355, 0, 0)], "red", 10)
    stain(lolly, "cream", lambda v: v.z - .16)
    stain(lolly, "orange", lambda v: v.z - .25)
    p.add(box(.035, .014, .16, "wood_light").move(0, 0, .03), lolly)
    return f.done()


def goat():
    """Old Barnaby has seen worse winters. He will tell you about each of them."""
    f = Folk(hip=.36, neck=(0, -.06, .42), nod=(-6, 0, 8), lean=(9, 0, 0))
    fur, horn = "#f1e7d6", "#b98a5a"
    b = f.torso(blob([(-.09, 0, 0), (-.08, .16, .15), (.0, .225, .21), (.13, .24, .225, -.005), (.27, .22, .20, -.01), (.38, .14, .13, -.02), (.43, 0, 0, -.02)], "#5f8f46", 16))
    stain(b, "cream", lambda v: max(0, v.z - .16) * .42 - abs(v.x) if v.y < 0 else -1)
    stain(b, "#6b4a3a", lambda v: -.015 - v.z - .04 * math.exp(-(v.x / .06) ** 2) * (1 if v.y < 0 else 0))
    f.body.add([f.skin.pin(button(.018, "sun"), 0, z, .002) for z in (.04, .11)])
    f.body.add(tube([f.skin.front(x, z)[0] + Vector((0, -.012, 0)) for x, z in ((.01, .08), (.06, .045), (.11, .05), (.15, .085))], .009, "brass", seg=4), f.skin.pin(box(.08, .012, .05, "#4c7638"), .15, .06, .004))
    f.body.add(f.skin.patch(-.13, .07, .09, .09, "orange", "cream", 12))
    f.legs(.11, .07, "#6b4a3a", shoe("black", "#4a3a3a", .085, .11, .10, .01))
    f.arms(.19, .30, .27, .062, "cream", fur, "sun", right=(-44, 12, 0), left=(44, -16, 0))
    # ---- a long face
    h = blob([(-.02, 0, 0, -.16), (-.01, .085, .08, -.16), (.06, .135, .125, -.15), (.16, .155, .16, -.10), (.28, .20, .20, -.03), (.40, .205, .205, .0), (.49, .13, .14, .02), (.53, 0, 0, .02)], fur, 14)
    f.skull(h)
    stain(h, "#f7c3b4", lambda v: 1 - (v.x / .10) ** 2 - ((v.z - .07) / .05) ** 2 if v.y < -.2 else -1)
    f.head.add([egg(.014, .01, .018, "#8a4a4a", 5, 3).turn(y=s * 24).move(s * .04, f.face.front(.04, .09)[0].y, .09) for s in (-1, 1)])
    f.smile(.06, .035, .02)
    f.eyes(.115, .315, .085, "#d9c7ae", out=16, rest=-30, look=(0, -.004))
    for s in (-1, 1):
        y = f.face.front(s * .12, .41)[0].y
        f.head.add([egg(.045, .03, .022, "white", 6, 4).turn(y=s * (18 + k * 16)).move(s * (.085 + k * .05), y - .03 + k * .02, .425 - k * .012) for k in (0, 1)])
        f.head.add(ear(.055, .20, fur, "blush", .03, .6).turn(y=s * 112).move(s * .18, .03, .37))
        curl = [(0, 0, 0), (s * .05, .06, .13), (s * .12, .17, .17), (s * .20, .25, .08), (s * .24, .22, -.05), (s * .25, .12, -.10)]
        ram = tube(curl, [.062, .056, .048, .038, .026, .008], horn, seg=8, smooth_path=1)
        f.head.add(ram.fade("cream", 2, .10, -.12, .5).move(s * .085, .03, .46))
    beard = f.m.node("beard", "head", at=(0, -.18, .0))
    beard.add(blob([(.05, 0, 0), (.04, .075, .06), (-.04, .085, .065, -.005), (-.14, .06, .045, -.02), (-.23, .025, .02, -.015), (-.27, 0, 0, .01)][::-1], "white", 9).fade("#cfc3d6", 2, -.05, -.27))
    cap = [egg(.15, .17, .07, "#8a4f7d", 12, 6).bend(lambda v: Vector((v.x, v.y, max(v.z, -.02)))), plate([(math.cos(a) * .125, math.sin(a) * .09) for a in [math.radians(180 + 30 * k) for k in range(7)]], .022, "#6d3b64").turn(x=-100).move(0, -.12, -.01), button(.02, "#6d3b64").turn(x=-90).move(0, 0, .062)]
    f.head.add([p.turn(x=8).move(0, -.02, .52) for p in cap])
    # ---- his grandfather's stick
    p = f.prop(.35, hold=(-9, 0, 0))
    z = f.hip + .02
    p.add(tube([(0, 0, -z), (.012, 0, -.3), (-.008, 0, -.1), (0, 0, .08), (0, -.02, .17), (0, -.085, .21), (0, -.145, .16), (0, -.14, .10)], [.018, .021, .019, .023, .024, .025, .024, .020], "wood", seg=7, smooth_path=1))
    p.add(egg(.026, .026, .026, "wood_light", 5, 4).move(.016, -.004, -.2), lathe([(.018, 0), (.026, .005), (.026, .05), (.018, .055)], "brass", seg=7).move(0, 0, -z))
    return f.done()


def rabbit():
    """Clementine, the gardener. This is the small carrot."""
    f = Folk(hip=.26, neck=.38, nod=(-4, -6, 8))
    fur, denim = "#f5e3cc", "#3f74bd"
    b = f.torso(blob([(-.09, 0, 0), (-.085, .16, .15), (-.01, .25, .235), (.10, .265, .25, -.01), (.22, .22, .205), (.33, .145, .135), (.39, 0, 0)], "sun", 16))
    stain(b, denim, lambda v: max(.115 - v.z, min(.13 - abs(v.x), .265 - v.z) if v.y < 0 else -1))
    for s in (-1, 1):
        f.body.add(tube([f.skin.near((s * a, y, z))[0] for a, y, z in ((.105, -.22, .255), (.125, -.15, .31), (.13, -.05, .345), (.12, .07, .33), (.10, .16, .27), (.07, .22, .19), (.05, .25, .10))], .022, denim, seg=5))
        f.body.add(f.skin.pin(button(.022), s * .10, .245, .014))
    f.body.add(f.skin.pin(box(.13, .016, .085, "#315f9f"), 0, .165, .004), f.skin.patch(.14, .0, .10, .10, "orange", "cream", -10))
    f.body.add([q.move(0, -.014, 0) for q in f.skin.sew([(x, -.3, .193) for x in (-.06, .06)], "sun", .03, .006)], [f.skin.sew([(s * .26, -.08, .10), (s * .21, -.17, .10), (s * .15, -.24, .10)], "sun", .05, .006) for s in (-1, 1)])
    f.legs(.12, .085, denim, boot("leaf_dark", "cream", "leaf_light", .10, .14, .17))
    f.arms(.20, .27, .23, .058, "sun", fur, None, right=(-134, -50, 0), left=(22, -42, 0))
    f.m.node("tail", "body", at=(0, .24, .02)).add(egg(.085, .08, .085, "white", 7, 5).rough(.02, 9).move(0, .03, 0))
    # ---- head
    h = f.skull(trim(egg(.285, .26, .265, fur, 16, 10).move(0, 0, .23), lambda c: c.z > .46))
    stain(h, "white", lambda v: 1 - (v.x / .17) ** 2 - ((v.z - .10) / .12) ** 2 if v.y < -.05 else -1)
    f.mouth(.085, .045, .045, .0)
    f.head.add([egg(.055, .045, .045, "white", 6, 5).move(s * .042, -.235, .125) for s in (-1, 1)], egg(.036, .03, .027, "pink", 7, 4).move(0, -.28, .16), [box(.026, .016, .04, "white").move(s * .0145, -.247, .072) for s in (-1, 1)])
    f.eyes(.125, .265, .10, fur, out=10, lash="#6b4a3a")
    f.blush(.20, .155, .05, .033)
    for s, side in ((-1, "r"), (1, "l")):
        e = f.m.node("ear_" + side, "head", at=(s * .105, .015, .44), turn=(-6, s * 12, 0))
        q = ear(.075, .46, fur, "pink", .04, .25)
        if s > 0:
            q = flop(ear(.075, .50, fur, "pink", .04, .25, rings=6), .20, .085, 135)
        e.add(q)
    hat = [lathe([(.0, .02), (.20, .015), (.31, -.02), (.375, -.01), (.37, .012), (.185, .045), (.175, .12), (.12, .165), (0, .17)], "#f3cd6a", seg=14).speckle(.05, 2), lathe([(.195, .035), (.195, .085), (.18, .09)], "orange", seg=14)]
    hat[0].bend(lambda v: Vector((v.x, v.y, v.z + .18 * v.x * v.x * (1 if abs(v.x) > .2 else 0))))
    hat += [egg(.037, .02, .037, c, 5, 3).move(x, -.195, z) for c, x, z in (("white", .10, .075), ("pink", .145, .05), ("white", .06, .05))]
    f.head.add([p.turn(x=-8).move(0, .03, .425) for p in hat])
    # ---- first prize at the fair, 1931
    p = f.prop(.31, hold=(6, -20, 0))
    root = blob([(-.20, 0, 0), (-.17, .022, .022), (-.02, .075, .075), (.14, .115, .115), (.24, .12, .12), (.295, .07, .07), (.30, 0, 0)], "orange", 10)
    p.add(root.fade("#ff6a1a", 2, .2, -.2, .8), [lathe([(r, -.006), (r + .006, 0), (r, .006)], "#d9601a", seg=6, sweep=150).turn(z=a).move(0, 0, z) for r, z, a in ((.058, -.06, 0), (.093, .06, 120), (.115, .16, -60))])
    p.add([tube([(0, 0, .28), (math.sin(a) * .05, -math.cos(a) * .05, .40), (math.sin(a) * .13, -math.cos(a) * .13, .50)], [.02, .04, .006], c, seg=5, smooth_path=1) for a, c in ((.3, "leaf"), (2.4, "leaf_light"), (4.4, "leaf_dark"))])
    return f.done()


def bear():
    """Big Tam knitted the jumper himself and bought the umbrella by post. Both came out small."""
    f = Folk(hip=.24, neck=.60, nod=(-6, 6, 8))
    fur, light = "#9c5f39", "#e0ac73"
    form = [(-.13, 0, 0), (-.115, .20, .18), (-.03, .345, .31, -.01), (.12, .405, .375, -.02), (.28, .385, .345, -.01), (.43, .31, .27), (.55, .20, .18), (.62, 0, 0)]
    b = f.torso(blob(form[:5] + form[6:], fur, 16))
    stain(b, light, lambda v: 1 - (v.x / .25) ** 2 - ((v.z - .09) / .20) ** 2 if v.y < 0 else -1)
    # the jumper: zigzags in three colours, and it ends far too early
    knit = [(z, w + o, d + o, y) for (z, w, d, y), o in zip(slices(form, [.225, .215, .25, .275, .315, .355, .395, .435, .475, .555, .57]), (-.03, .03, .035, .02, .02, .02, .02, .02, .02, .04, -.02))]
    jumper = blob(knit, "teal", 16).round(60)
    for k, c in ((2, "teal_dark"), (4, "cream"), (5, "sun"), (6, "cream"), (9, "teal_dark"), (1, "teal_dark"), (0, "teal_dark")):
        jumper.paint(c, where=lambda p, n: knit[k][0] - .011 < p.z < knit[k + 1][0] + .001 and (knit[k][0] + knit[k + 1][0]) / 2 - .003 < p.z < (knit[k][0] + knit[k + 1][0]) / 2 + .003)
    jumper.bend(lambda v: Vector((v.x, v.y, v.z + (.013 if round(math.atan2(v.x, -v.y) * 8 / math.pi) % 2 else -.013) * (.30 < v.z < .45))))
    f.body.add(jumper)
    f.body.add(tube([f.skin.front(0, .10)[0], f.skin.front(0, .085)[0] + Vector((0, -.004, 0))], .014, fur, seg=5))
    f.legs(.19, .13, fur, bare(fur, light, .14, .17, .11), toes=16)
    f.arms(.335, .46, .34, .098, "teal", fur, "teal_dark", right=(-164, -14, 0), left=(-70, -26, 0))
    f.m.node("tail", "body", at=(0, .33, .02)).add(egg(.085, .075, .08, fur, 7, 5).move(0, .02, 0))
    f.skull(egg(.32, .28, .275, fur, 16, 10).move(0, 0, .22))
    muzzle = egg(.145, .12, .105, light, 12, 8).move(0, -.25, .13)
    f.mouth(.085, .05, .035, .012, skin=Skin(muzzle))
    f.head.add(muzzle, egg(.06, .04, .042, "black", 8, 5).move(0, -.355, .185))
    f.eyes(.125, .275, .088, fur, look=(-.006, .012), out=8)
    f.brows(.13, .395, "#6b3d24", .05, .018, .02)
    f.blush(.235, .15)
    for s in (-1, 1):
        f.head.add(round_ear(.105, fur, light, .055).turn(y=s * 36).move(s * .22, .03, .38))
    # ---- keeps one ear dry
    p = f.prop(.48, hold=(0, -10, 0))
    top = lathe([(.20, .30), (.165, .365), (.09, .41), (0, .425)], "red", seg=8).round(30)
    top.paint("cream", where=lambda c, n: int((math.degrees(math.atan2(c.x, c.y)) + 360) / 45) % 2 == 0)
    p.add(top, lathe([(0, .405), (.10, .385), (.20, .30)], "red_dark", seg=8), rod(.011, .52, "wood_dark", seg=6).move(0, 0, -.06), egg(.016, .016, .03, "brass", 6, 4).move(0, 0, .445), tube([(0, 0, -.05), (0, -.02, -.09), (0, -.05, -.085), (0, -.055, -.06)], .015, "wood", seg=6))
    return f.done()


def mouse():
    """Pim, the town crier. Too small to be seen, so he stands on a cheese. Too slow, so it has wheels."""
    f = Folk(hip=.57, neck=.28, nod=(-6, 8, 12), floor=.388)
    fur, pink = "#b9a7c4", "#ffa3b1"
    b = f.torso(blob([(-.07, 0, 0), (-.065, .11, .10), (.0, .165, .15), (.09, .18, .165), (.18, .155, .14), (.26, .10, .09), (.30, 0, 0)], "#2f7fc4", 14))
    stain(b, "cream", lambda v: .035 + max(0, v.z - .1) * .3 - abs(v.x) if v.y < 0 else -1)
    f.body.add(lathe([(.11, -.03), (.208, -.086), (.222, -.078), (.205, -.05), (.15, .03)], "#2f7fc4", seg=14).scale(1, .92, 1).paint("sun", where=lambda c, n: c.z < -.055))
    for s in (-1, 1):
        f.body.add([f.skin.pin(button(.016), s * .075, z, .002) for z in (.06, .13)])
    f.body.add(egg(.05, .03, .07, "white", 6, 4).move(0, -.135, .20), f.skin.belt(.05, "white", z=.255, lift=.025, seg=9))
    f.legs(.075, .042, "cream", shoe("black", "brass", .06, .095, .07, .025), toes=14)
    f.arms(.135, .22, .17, .044, "#2f7fc4", fur, "sun", right=(-140, -42, 0), left=(-40, -50, 0))
    t = f.m.node("tail", "body", at=(0, .13, -.02))
    t.add(tube([(0, 0, 0), (0, .10, -.06), (.06, .20, .02), (.14, .24, .16), (.12, .20, .28), (.18, .17, .34)], [.022, .02, .018, .015, .012, .006], pink, seg=4, smooth_path=1))
    # ---- head
    h = pull(egg(.25, .23, .225, fur, 15, 9).move(0, 0, .19), 0, .11, .11, .09, .16, .22)
    f.skull(h)
    stain(h, "cream", lambda v: 1 - (v.x / .15) ** 2 - ((v.z - .07) / .10) ** 2 if v.y < -.04 else -1)
    f.mouth(.07, .055, .065, .012)
    f.head.add(egg(.036, .032, .03, pink, 8, 5).move(0, f.face.front(0, .11)[0].y, .125))
    f.eyes(.10, .215, .085, fur, out=8)
    f.blush(.175, .105, .04, .027)
    for s in (-1, 1):
        f.head.add(round_ear(.165, fur, pink, .05, 10).turn(y=s * 44, z=s * -8).move(s * .145, .04, .28))
        f.head.add([tube([(s * .05, -.30, .10), (s * .19, -.28, z)], [.005, .002], "cream", seg=3, caps=False) for z in (.125, .08)])
    crown = lathe([(.12, -.01), (.115, .08), (0, .105)], "#2f7fc4", seg=10)
    brim = lathe([(.11, .0), (.19, .0), (.212, .07), (.215, .088), (.15, .02)], "#256aa8", seg=15).paint("sun", where=lambda c, n: c.z > .075)
    # three corners: the brim stands up on the sides and reaches out at the points
    c3 = lambda v: math.cos(3 * math.atan2(v.x, -v.y))
    brim.bend(lambda v: Vector((v.x * (.96 + .34 * max(0, c3(v)) ** 2), v.y * (.96 + .34 * max(0, c3(v)) ** 2), v.z * (1.25 - .65 * max(0, c3(v))))) if math.hypot(v.x, v.y) > .14 else v)
    hat = [crown, brim, egg(.018, .045, .12, "white", 6, 4).turn(x=24, y=14).move(.13, .02, .16), egg(.03, .03, .03, "red", 6, 4).move(.115, -.02, .085)]
    f.head.add([p.turn(x=-4, y=-8).move(0, -.02, .385) for p in hat])
    # ---- the cheese
    c = f.m.node("cheese", "root")
    wedge = plate([(-.12, .46), (-.39, -.20), (-.34, -.31), (-.18, -.375), (0, -.395), (.18, -.375), (.34, -.31), (.39, -.20), (.12, .46)], .30, "sun", bevel=.03).turn(x=90).round(40).move(0, 0, .24)
    wedge.paint("#ffdf7a", where=lambda c, n: n.z > .9).paint("orange", where=lambda c, n: c.y > .2 and abs(n.z) < .9)
    for x, y, z, r in ((0, -.47, .27, .06), (.22, -.30, .20, .07), (.31, .0, .28, .07), (-.22, -.28, .26, .07), (-.32, .02, .20, .065)):
        wedge = cut(wedge, egg(r, r, r, "#e8961e", 6, 4).move(x, y, z))
    c.add(wedge.round(40))
    for name, y, x in (("wheels_front", -.27, .23), ("wheels_back", .20, .40)):
        w = f.m.node(name, "cheese", at=(0, y, .085))
        w.add(tube([(-x, 0, 0), (x, 0, 0)], .018, "wood_dark", seg=5))
        for s in (-1, 1):
            w.add(lathe([(0, -.025), (.085, -.02), (.085, .02), (0, .035)], "wood", seg=10).turn(y=s * 90).move(s * x, 0, 0))
    # ---- hear ye, hear ye
    p = f.prop(.23, hold=(4, -30, 0))
    p.add(lathe([(0, -.07), (.027, -.06), (.022, .0), (.022, .07)], "wood_dark", seg=6))
    p.add(lathe([(0, .065), (.03, .07), (.055, .10), (.07, .17), (.10, .225), (.11, .24), (0, .16)], "brass", seg=9).round(50), egg(.028, .028, .03, "brass_dark", 7, 5).move(.02, 0, .235))
    return f.done()


def owl():
    """Professor Hoot lectures on warm fronts. Nobody has seen one."""
    f = Folk(hip=.11, neck=.40, nod=(0, -8, -6))
    fur, light, dark = "#a0684a", "#f7dfb4", "#6b4032"
    b = f.torso(blob([(-.04, 0, 0), (-.035, .23, .21), (.02, .295, .27), (.14, .31, .285, -.01), (.28, .265, .24), (.39, .19, .17), (.46, 0, 0)], fur, 16))
    stain(b, light, lambda v: 1 - (v.x / .19) ** 2 - ((v.z - .12) / .23) ** 2 if v.y < 0 else -1)
    for z, n in ((.20, 3), (.12, 4), (.04, 3)):
        for k in range(n):
            f.body.add(f.skin.pin(plate([(-.025, .015), (0, -.022), (.025, .015)], .01, fur), (k - (n - 1) / 2) * .075, z, .002))
    # the gown
    f.body.add(applique(b, "#2f3f86", lambda v: abs(v.x) - .135 + max(0, v.z - .22) * .75 + max(0, v.y) * 4, .025))
    skin = Skin(b, f.body.shapes[-1])
    f.body.add(lathe([(.25, .0), (.335, -.055), (.345, -.045), (.28, .06)], "#2f3f86", seg=14, sweep=290).turn(z=35).scale(1, .93, 1))
    for s in (-1, 1):
        f.body.add(tube([skin.near((s * x, y, z))[0] for x, y, z in ((.15, -.27, .0), (.15, -.28, .14), (.12, -.24, .26), (.05, -.2, .345), (.0, -.20, .33))], .02, "sun", seg=5))
    f.legs(.11, .05, "orange", claw("orange", .13, .028))
    f.arms(.26, .30, .25, .072, "#2f3f86", fur, wing=True, right=(-92, 30, 0), left=(-30, -40, 0))
    # ---- head
    h = f.skull(egg(.35, .29, .265, fur, 18, 10).move(0, 0, .20))
    stain(h, light, both(lambda v: .165 - math.hypot(v.x - .145, v.z - .22) if v.y < 0 else -1))
    f.eyes(.145, .225, .125, fur, look=(0, 0), out=4, sink=.5, size=.60)
    f.head.add(blob([(-.06, 0, 0, .02), (-.05, .02, .02, -.0), (.0, .048, .05, .01), (.05, .03, .03, .02), (.07, 0, 0, .03)], "sun", 8).move(0, -.315, .145))
    for s in (-1, 1):
        y = f.face.front(s * .14, .36)[0].y
        f.head.add(tube([(s * .02, y - .06, .315), (s * .13, y - .035, .385), (s * .26, y + .06, .455), (s * .345, y + .12, .53)], [.018, .042, .042, .006], dark, seg=6, smooth_path=1))
    board = [lathe([(.215, -.04), (.205, .06), (0, .07)], "navy", seg=12), box(.46, .46, .03, "navy", bevel=.008, steps=1).turn(z=45).move(0, 0, .075), button(.025, "sun").turn(x=-90).move(0, 0, .09)]
    at = lambda p: p.turn(x=12, y=8).move(.0, -.01, .445)
    f.head.add([at(p) for p in board])
    t = f.m.node("tassel", "head", at=(.013, -.03, .54), turn=(12, 8, 0))
    t.add(tube([(0, 0, 0), (.12, -.14, .0), (.165, -.20, -.03), (.17, -.205, -.13)], .010, "sun", seg=4), lathe([(0, -.045), (.034, -.05), (.016, .02), (.02, .05), (0, .06)], "sun", seg=7).move(.17, -.205, -.18))
    # ---- the pointer, with a hand of its own
    p = f.prop(.33, hold=(32, -34, 0))
    p.add(tube([(0, 0, -.10), (0, 0, .40)], [.015, .010], "wood_light", seg=6), lathe([(.018, .37), (.032, .38), (.032, .41), (.018, .42)], "red", seg=8))
    p.add(egg(.045, .03, .045, "white", 8, 5).move(0, 0, .455), tube([(.012, 0, .48), (.014, 0, .575)], [.018, .015], "white", seg=6), [egg(.014, .02, .026, "white", 5, 4).move(x, -.012, .485) for x in (-.016, -.036)], egg(.026, .018, .014, "white", 6, 4).turn(y=-30).move(.05, 0, .46))
    return f.done()


def pig():
    """Rosalind had just reached the high note."""
    f = Folk(hip=.13, neck=.52, nod=(-12, 0, 6))
    fur, dark, gown = "#ffb0ad", "#f0827f", "#a03a86"
    b = f.torso(blob([(-.10, 0, 0), (-.095, .36, .33), (-.04, .385, .355), (.06, .33, .305), (.18, .255, .235), (.26, .235, .215), (.36, .255, .235, -.01), (.46, .19, .165), (.55, 0, 0)], gown, 16))
    b.fade("#6d2768", 2, .15, -.1)
    stain(b, fur, lambda v: v.z - .385 + (.03 * math.cos(v.x * 22) if v.y < 0 else 0) + max(0, -v.y - .1) * .15)
    f.body.add(f.skin.belt(.045, "brass", z=.215, lift=.016, seg=14), f.skin.pin(plate(heart(.045, 10), .03, "red"), 0, .215, .022))
    # frills along the hem and a swag above them
    frill = lathe([(.36, -.115), (.41, -.105), (.34, -.02)], "pink", seg=24).scale(1, .925, 1)
    f.body.add(frill.bend(lambda v: Vector((v.x * (1 + .03 * (round(math.atan2(v.x, -v.y) * 12 / math.pi) % 2)), v.y * (1 + .03 * (round(math.atan2(v.x, -v.y) * 12 / math.pi) % 2)), v.z)) if v.z < -.07 else v))
    pearls = f.skin.loop(.43, (14, 0), 11)
    f.body.add([ball(.032, "white", .12, 1).move(*(p + d * .018)) for p, d, _ in pearls])
    f.legs(.13, .06, fur, lambda: [egg(.075, .12, .06, "brass", 7, 4).move(0, -.05, .04).bend(lambda v: Vector((v.x, v.y, max(0, v.z))))])
    f.arms(.245, .42, .25, .066, "white", "white", "sun", right=(-70, 62, 0), left=(-62, -66, 0), bow=.06)
    f.m.node("tail", "body", at=(0, .30, .09)).add(tube([(0, 0, 0), (.04, .06, .03), (0, .09, .07), (-.04, .07, .03), (0, .12, .0), (.04, .15, .05)], .018, fur, seg=4))
    # ---- head
    f.skull(trim(egg(.32, .28, .28, fur, 14, 9).move(0, 0, .23), lambda c: c.z > .43))
    f.mouth(.085, .085, .11, -.035)
    f.eyes(.135, .275, .10, "#f79b9a", look=(0, .02), out=10, rest=-40, lash="#5b2340")
    snout = lathe([(.085, -.06), (.094, .04), (0, .05)], dark, seg=12).turn(x=90).scale(1.12, 1, .86)
    f.head.add(snout.move(0, -.295, .175), [sheet(oval(.015, .022, 7), "#a8434f").move(s * .034, -.348, .175) for s in (-1, 1)])
    f.blush(.225, .15, .06, .04, "#ff7f8d")
    for s in (-1, 1):
        f.head.add(ear(.085, .18, fur, dark, .03, .7, seg=6).bend(lambda v: Vector((v.x, v.y - v.z * v.z * 2.2, v.z))).turn(y=s * 58).move(s * .25, -.03, .36))
        f.head.add(ball(.03, "white", .12, 1).move(s * .315, -.06, .17))
        # yellow plaits
        n = f.m.node("braid_" + ("l" if s > 0 else "r"), "head", at=(s * .27, -.02, .22))
        n.add(tube([(s * (.03 + .010 * k), -.03 - .014 * k, .02 - k * .055) for k in range(8)], [.03, .064, .042, .062, .040, .056, .038, .046], "sun", seg=6, caps=False).round(), tube([(s * .115, -.145, -.36), (s * .125, -.16, -.46)], [.045, .005], "#f5b532", seg=6, caps=False), lathe([(.02, -.02), (.046, -.015), (.046, .015), (.02, .02)], "red", seg=6).move(s * .112, -.142, -.355))
    # the helmet from the third act
    helm = [lathe([(.26, -.02), (.262, .04), (.23, .14), (.13, .225), (0, .255)], "brass", seg=13).round(), lathe([(.255, -.04), (.285, -.015), (.26, .035)], "brass_dark", seg=13), egg(.03, .03, .05, "sun", 5, 4).move(0, 0, .27)]
    helm.append(tube([(0, -.275, .0), (0, -.25, .12), (0, -.15, .225), (0, 0, .262)], .02, "brass_dark", seg=5))
    for s in (-1, 1):
        for k, (a, l) in enumerate(((16, .36), (42, .31), (68, .24))):
            helm.append(egg(.05, .022, l / 2, "white" if k != 1 else "#dfe9f7", 5, 4).move(0, 0, l / 2).turn(x=-10, y=s * a).move(s * .262, .03 + k * .02, .05))
        helm.append(button(.035, "brass_dark").turn(z=s * 90).move(s * .268, .0, .05))
    f.head.add([p.turn(x=-8).move(0, .02, .40) for p in helm])
    # ---- the fan
    p = f.prop(.35, hold=(0, -34, 0))
    for k in range(7):
        a = (k - 3) * 21
        p.add(plate([(-.008, 0), (.008, 0), (.052, .24), (.0, .275), (-.052, .24)], .008, "red" if k % 2 else "sun").move(0, (k % 2) * .008, 0).turn(y=a))
    p.add(ball(.026, "brass", detail=1))
    return f.done()


def raccoon():
    """Scraps can repair anything, as long as you do not ask what it was before."""
    f = Folk(hip=.28, neck=.41, nod=(0, 7, -10))
    fur, dark, light, suit = "#98a0b8", "#3a3b52", "#eef0f5", "#f08a2c"
    f.torso(blob([(-.10, 0, 0), (-.09, .17, .16), (-.01, .245, .225), (.12, .255, .235, -.01), (.26, .235, .205), (.37, .155, .14), (.42, 0, 0)], suit, 16))
    f.body.add(f.skin.belt(.055, "wood_dark", z=.04, lift=.02, seg=14), f.skin.pin(box(.07, .02, .065, "brass", bevel=.008, steps=1), 0, .04, .024))
    f.body.add(tube([f.skin.front(0, z)[0] + Vector((0, -.003, 0)) for z in (.08, .18, .28, .36)], .010, "brass", seg=4))
    f.body.add(f.skin.pin(box(.11, .03, .10, "wood", bevel=.010, steps=1), .17, .0, .02), tube([(.15, -.225, .03), (.145, -.23, .12)], .016, "red", seg=5), tube([(.19, -.205, .03), (.195, -.21, .10)], .012, "steel", seg=5))
    f.body.add(f.skin.patch(-.13, .21, .095, .085, "sky", "cream", -8), f.skin.belt(.055, "#c96a16", z=.375, lift=.03, seg=12))
    cog = [(math.cos(math.radians(a + d)) * r, math.sin(math.radians(a + d)) * r) for a in range(0, 360, 60) for d, r in ((-14, .07), (14, .07), (20, .05), (40, .05))]
    f.body.add([f.skin.pin(q, -.16, -.005, .022) for q in (plate(cog, .025, "copper").turn(y=10), button(.022, "iron_dark").move(0, -.012, 0))])
    f.legs(.12, .085, suit, shoe("#5a4a48", "cream", .10, .15, .115))
    f.arms(.21, .31, .25, .066, suit, dark, "#c96a16", right=(-132, -34, 0), left=(16, -40, 0))
    t = f.m.node("tail", "body", at=(0, .19, .0))
    brush = tube([(0, -.02, 0), (.05, .14, -.06), (.16, .27, .0), (.27, .31, .18), (.30, .27, .36), (.26, .22, .50)], [.05, .09, .12, .125, .10, .02], seg=8, smooth_path=2, caps=False).round()
    t.add(bands(brush, (fur, dark), 8, 2))
    # ---- head
    h = pull(egg(.32, .28, .265, fur, 15, 10).move(0, 0, .225), 0, .12, .13, .10, .20, .2)
    h.bend(lambda v: Vector((v.x * (1 + .12 * math.exp(-((v.z - .13) / .08) ** 2)), v.y, v.z)))
    f.skull(h)
    stain(h, light, lambda v: min(.36 - v.z - abs(v.x) * .10, .31 - abs(v.x) * .9) if v.y < 0 else -1)
    stain(h, dark, lambda v: .085 - abs(v.z - .235 + abs(v.x) * .28) + abs(v.x) * .05 - max(0, .06 - abs(v.x)) * 1.4 if v.y < .03 else -1)
    f.mouth(.08, .075, .045, .025)
    f.eyes(.13, .235, .10, "#55576f", out=10)
    f.head.add(egg(.048, .04, .038, "black", 8, 5).move(0, f.face.front(0, .13)[0].y, .145))
    for s in (-1, 1):
        f.head.add(ear(.10, .17, dark, light, .05, .35).turn(y=s * 30).move(s * .22, .04, .38))
    # goggles, always ready
    f.head.add(f.face.belt(.045, "wood_dark", z=.37, tilt=(-12, 0), lift=.014, seg=16))
    for s in (-1, 1):
        g = [lathe([(.078, -.03), (.088, -.02), (.088, .03), (.066, .035)], "brass", seg=12), lathe([(.068, .030), (.04, .042), (0, .046)], "#63d6d0", .25, seg=12)]
        f.head.add([q.turn(x=62).turn(z=s * 14).move(s * .09, -.215, .405) for q in g])
    # ---- the spanner
    p = f.prop(.35, hold=(16, -26, 0))
    p.add(plate([(-.032, -.12), (.032, -.12), (.026, .24), (.085, .30), (.092, .385), (.045, .42), (.040, .335), (-.040, .335), (-.045, .42), (-.092, .385), (-.085, .30), (-.026, .24)], .05, "steel", bevel=.010), box(.085, .07, .15, "red", bevel=.02, steps=1).move(0, 0, -.06))
    return f.done()


def duck():
    """Mabel waters the flowers when it rains, to be fair to both."""
    f = Folk(hip=.25, neck=.38, nod=(0, 10, 10))
    fur, coat = "#ffd54a", "#3c9fe0"
    f.torso(blob([(-.10, 0, 0), (-.095, .28, .26), (-.06, .315, .295), (.06, .275, .26, -.005), (.20, .225, .21, -.005), (.32, .16, .15), (.38, 0, 0)], coat, 16))
    f.body.add(tube([f.skin.front(0, z)[0] for z in (-.08, .05, .18, .31)], .016, "#2a7fbd", seg=5), [f.skin.pin(button(.026, "sun"), .05, z, .002) for z in (.0, .10, .20)])
    f.body.add(lathe([(.317, -.075), (.327, -.06), (.307, -.04)], "cream", seg=16).scale(1, .935, 1))
    f.body.add([f.skin.pin(box(.11, .018, .085, "#2a7fbd"), s * .17, .02, .003) for s in (-1, 1)])
    f.body.add(f.skin.belt(.06, "#2a7fbd", z=.335, lift=.035, seg=12))
    f.legs(.12, .07, "orange", boot("red", "cream", "cream", .115, .165, .22), toes=18)
    f.arms(.205, .27, .23, .062, coat, fur, "cream", right=(-70, 22, 0), left=(-20, -52, 0))
    t = f.m.node("tail", "body", at=(0, .25, .0))
    t.add([egg(.06, .14, .035, fur, 6, 5).move(0, .10, 0).turn(x=46 - abs(a) * .6, z=a) for a in (-28, 0, 28)])
    # ---- head
    f.skull(trim(egg(.275, .265, .26, fur, 16, 10).move(0, 0, .22), lambda c: c.z > .43))
    f.eyes(.12, .265, .10, "petal_dark", out=12, lash="#7a4a1c")
    for up in (1, -1):
        q = egg(.125 if up > 0 else .10, .15, .032, "orange" if up > 0 else "#d9641a", 11, 5)
        q.bend(lambda v: Vector((v.x * (1 - max(0, v.y) * 1.5), v.y, v.z + (v.y + .02) ** 2 * 1.6 * up)))
        f.head.add(q.turn(x=-6 if up > 0 else 14).move(0, -.31, .165 if up > 0 else .125))
    f.head.add(egg(.085, .09, .022, "#f2707a", 8, 4).turn(x=6).move(0, -.275, .145))
    f.blush(.205, .15, .05, .035)
    hat = [lathe([(0, .19), (.10, .175), (.20, .10), (.235, .02), (.34, -.05), (.335, -.065), (.22, -.015)][::-1], coat, seg=16).round(50)]
    hat[0].bend(lambda v: Vector((v.x, v.y * (1 + (.22 if v.y > 0 else -.08) * (v.z < .0)), v.z - (max(0, v.y) * .25 if v.z < 0 else 0))))
    hat.append(lathe([(.232, .015), (.247, .022), (.236, .06), (.222, .062)], "cream", seg=16))
    hat += [egg(.034, .016, .034, "white", 5, 3).move(math.cos(a) * .045, 0, math.sin(a) * .045).turn(z=24).move(.105, -.235, .075) for a in [2 * math.pi * k / 5 for k in range(5)]] + [egg(.026, .02, .026, "sun", 6, 4).move(.11, -.25, .075)]
    f.head.add([p.turn(x=-12).move(0, .025, .39) for p in hat])
    # ---- the watering can
    p = f.prop(.32, hold=(10, 0, -14))
    can = lathe([(0, -.31), (.12, -.31), (.13, -.295), (.115, -.12), (.10, -.105), (.0, -.105)], "leaf_light", seg=12)
    p.add(can, lathe([(.128, -.28), (.138, -.27), (.134, -.245), (.124, -.24)], "leaf_dark", seg=12), tube([(0, .08, -.12), (0, .07, -.02), (0, -.03, .01), (0, -.10, -.04), (0, -.095, -.12)], .016, "leaf_dark", seg=6, smooth_path=1))
    p.add(tube([(0, -.10, -.26), (0, -.19, -.20), (0, -.27, -.08)], [.034, .026, .022], "leaf_light", seg=7), lathe([(.022, 0), (.062, .05), (.055, .062), (0, .065)], "sun", seg=10).turn(x=40).move(0, -.265, -.09))
    p.add([egg(.015, .015, .024, "sky", 5, 4, glow=.3).move(x, -.36 - abs(x), z) for x, z in ((0, -.10), (.035, -.16), (-.03, -.19))])
    return f.done()


def cat():
    """Duchess came for the sun. She has written a letter of complaint."""
    f = Folk(hip=.34, neck=.43, nod=(-5, -6, 14))
    fur, dark = "#fbeedd", "#6a4a4e"
    f.torso(blob([(-.06, 0, 0), (-.05, .14, .13), (.08, .19, .17), (.20, .17, .155), (.30, .185, .165, -.005), (.38, .13, .12), (.43, 0, 0)], fur, 14))
    towel = blob([(-.20, .16, .15), (-.215, .255, .24), (-.06, .235, .22), (.10, .22, .20), (.20, .20, .185), (.31, .218, .20, -.005), (.335, .205, .187, -.005), (.325, .15, .14, -.005)], "cream", 20).round(60)
    towel.paint("red", where=lambda c, n: int((math.degrees(math.atan2(c.x, c.y)) + 360 + .1) / 18) % 4 == 0)
    towel.paint("sun", where=lambda c, n: int((math.degrees(math.atan2(c.x, c.y)) + 360 + .1) / 18) % 4 == 2)
    f.body.add(towel, egg(.05, .03, .04, "red", 7, 4).move(.09, -.205, .31), [tube([(math.sin(a) * .25, -math.cos(a) * .235, -.205), (math.sin(a) * .26, -math.cos(a) * .245, -.255)], [.016, .008], "cream", seg=3, caps=False) for a in [2 * math.pi * k / 16 for k in range(16)]])
    f.legs(.085, .055, fur, lambda: [egg(.07, .105, .06, dark, 9, 6).bend(lambda v: Vector((v.x, v.y - .03, max(v.z, -.02) + .045))), box(.15, .26, .025, "teal", bevel=.01, steps=1).move(0, -.03, .0125), tube([(-.07, .0, .03), (-.03, -.07, .09), (.0, -.12, .04), (.03, -.07, .09), (.07, 0, .03)], .012, "sun", seg=4, caps=False)], turns=((0, 0, 0), (-10, 0, 0)), toes=10)
    f.arms(.165, .33, .25, .046, fur, dark, right=(-92, 34, 0), left=(26, -46, 0), bow=.05)
    t = f.m.node("tail", "body", at=(0, .15, -.02))
    curve = tube([(0, 0, 0), (-.02, .16, -.10), (-.12, .30, -.02), (-.24, .33, .18), (-.22, .30, .40), (-.30, .28, .56), (-.40, .27, .52)], [.036, .04, .044, .046, .046, .042, .022], fur, seg=7, smooth_path=1).round()
    t.add(stain(curve, dark, lambda v: v.z - .34))
    # ---- head
    h = trim(pull(egg(.29, .25, .245, fur, 16, 10).move(0, 0, .215), 0, .12, .10, .08, .09), lambda c: c.z > .43)
    f.skull(h)
    stain(h, "#c99f8c", lambda v: 1 - (v.x / .235) ** 2 - ((v.z - .19) / .155) ** 2 if v.y < -.04 else -1)
    stain(h, dark, lambda v: 1 - (v.x / .15) ** 2 - ((v.z - .14) / .125) ** 2 if v.y < -.04 else -1)
    f.eyes(.12, .275, .092, "#c99f8c", out=10, rest=-22, look=(.010, -.004), lash="black")
    f.head.add(egg(.024, .02, .018, "pink", 6, 4).move(0, f.face.front(0, .15)[0].y, .155))
    f.smile(.05, .095, .025, .008, "#2b1c20")
    for s in (-1, 1):
        f.head.add(ear(.10, .20, dark, "blush", .045, .8).turn(y=s * 26).move(s * .20, .02, .36))
        f.head.add([tube([(s * .08, -.31, .13), (s * .25, -.30, z)], [.005, .002], "white", seg=3, caps=False) for z in (.15, .10)])
        # sunglasses, worn to look over
        y = f.face.front(s * .115, .16)[0].y
        rim = plate(heart(.092, 14), .03, "#ff5d8f").turn(z=s * 14).move(s * .112, y - .045, .185)
        lens = sheet(heart(.070, 14), "#4b2c6e", .12).turn(z=s * 14).move(s * .112 + s * .004, y - .062, .187)
        f.head.add(rim, lens, tube([(s * .20, y - .01, .21), (s * .29, -.04, .25)], .012, "#ff5d8f", seg=4))
    f.head.add(tube([(-.03, -.345, .195), (.03, -.345, .195)], .012, "#ff5d8f", seg=4))
    # the other towel
    wrap = blob([(-.05, .18, .18), (-.03, .22, .215), (.05, .23, .225), (.11, .20, .20, .01), (.17, .155, .155, .03), (.22, .11, .11, .05), (.27, .075, .075, .075), (.31, 0, 0, .10)], "cream", 12)
    for k, c in ((0, "red"), (2, "sun")):
        wrap.paint(c, where=lambda p, n: int((math.degrees(math.atan2(p.x, p.y)) + 360.1) / 30) % 4 == k)
    wrap.bend(lambda v: Vector((v.x * math.cos(v.z * 5) - v.y * math.sin(v.z * 5), v.x * math.sin(v.z * 5) + v.y * math.cos(v.z * 5), v.z)))
    f.head.add(wrap.turn(x=-6).move(0, .03, .43))
    # ---- one iced tea, very iced
    p = f.prop(.34, hold=(0, 0, 0))
    p.add(lathe([(0, -.04), (.05, -.04), (.052, -.02), (.06, .15), (.055, .155), (.052, .13), (0, .13)], "#ffb45e", .12, seg=9).fade("red", 2, .08, -.04, .7))
    p.add(lathe([(.056, .10), (.063, .155), (.056, .16), (.052, .10)], "ice_light", .2, seg=10), tube([(-.015, 0, .10), (.02, 0, .24), (.06, 0, .27)], .009, "red", seg=5), lathe([(0, -.008), (.045, -.008), (.045, .008), (0, .008)], "sun", seg=10).turn(x=90).turn(y=10).move(-.055, 0, .165), box(.035, .035, .035, "ice_light", .3).turn(x=30, y=20).move(.015, -.01, .145))
    return f.done()


def ice_shell():
    """The block a neighbour is frozen in."""
    r = random.Random(8)
    m = Model("ice_shell", ao=0)
    pts = []
    for z, w, n in ((0, .70, 7), (.55, .80, 7), (1.5, .74, 7), (1.93, .46, 5)):
        for k in range(n):
            a = 2 * math.pi * (k + r.uniform(-.18, .18) + (.5 if z in (.55, 1.93) else 0)) / n
            pts.append((math.cos(a) * w, math.sin(a) * w * .94, z + (r.uniform(-.06, .06) if z else 0)))
    pts.append((.05, .03, 2.0))
    m.node("body").add(hull(pts, "#eefaff").flat().speckle(.05, 4))
    return m


MAKERS = {"badger": badger, "hen": hen, "goose": goose, "hedgehog": hedgehog, "fox": fox, "mole": mole, "frog": frog, "goat": goat, "rabbit": rabbit, "bear": bear, "mouse": mouse, "owl": owl, "pig": pig, "raccoon": raccoon, "duck": duck, "cat": cat, "ice_shell": ice_shell}

if __name__ == "__main__":
    run("neighbours", MAKERS)
