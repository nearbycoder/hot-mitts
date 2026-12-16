"""Dapplebrook and its countryside: everything that comes to light when the ice is gone.

Crooked houses, trees, flowers, rocks and the small animals of spring. Most things have a node "snow" (the game melts it away),
buildings have a node "lit" (windows with the lamp on), trees a node "crown" (the leaves, which grow when the place thaws).
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
from kit import *

SNOW, SNOW_LOW = "snow", "#c9dcf6"      # snow on top, and at its rim where the light gets bluer
PANE, LAMP = "#34466f", "#ffd873"       # a window with the lamp off and on
STONE = "#c6b7a8"                       # warmer than the stone in the palette
BASE = "#a8989a"                        # the plinths of the houses
LOOSE = ("snow", "lit", "crown")        # nodes that come and go
V = Vector


# ---- shadows and normals ----------------------------------------------------------------------------------------------

def bake_apart(model, bake=kit.finish):
    """Snow, lamplight and leaves come and go, so they must not leave their soft shadows on whatever stays behind."""
    kept = [n.shapes for n in model.nodes]
    out = []
    for show in (None, *LOOSE):
        mine = [i for i, n in enumerate(model.nodes) if (n.name if n.name in LOOSE else None) == show]
        if mine:
            for i, n in enumerate(model.nodes):
                n.shapes = kept[i] if n.name not in LOOSE or n.name == show else []
            baked = bake(model)
            out += [(i, baked[i]) for i in mine]
    for n, s in zip(model.nodes, kept):
        n.shapes = s
    return [part for _, part in sorted(out, key=lambda p: p[0])]


def soft_corners(shape, plain=kit.corners):
    """Normals of leaves and grass lean away from the middle of the plant, so all of it is lit as one soft thing."""
    tris = plain(shape)
    lean = getattr(shape, "lean", None)
    if not lean:
        return tris
    middle, k = lean
    away = lambda p: (p - middle).normalized() if middle else V((0, 0, 1))
    return [[(p, n.lerp(away(p), k).normalized(), c) for p, n, c in t] for t in tris]


kit.finish, kit.corners = bake_apart, soft_corners


def fluffy(shape, middle=None, k=.6):
    """middle=None: the normals point up, like those of the lawn below."""
    shape.lean = (V(middle) if middle else None, k)
    return shape.round()


class Bits:
    """Shapes sorted by node, so that a window can bring its glass, its lamplight and its snow along in one piece."""

    def __init__(self, **nodes):
        self.nodes = {}
        for k, s in nodes.items():
            self.add(k, s)

    def add(self, node, *shapes):
        for s in shapes:
            if isinstance(s, (list, tuple)):
                self.add(node, *s)
            elif s:
                self.nodes.setdefault(node, []).append(s)
        return self

    def put(self, other, x=0, y=0, z=0, turn=0, size=1, tip=0):
        """Takes in other bits: tipped over around X, turned around Z, then moved."""
        for node, shapes in other.nodes.items():
            self.add(node, [s.scale(size).turn(x=tip, z=turn).move(x, y, z) for s in shapes])
        return self

    def warp(self, fn):
        for shapes in self.nodes.values():
            for s in shapes:
                s.bend(fn)
        return self

    def model(self, *order, at=None, **opts):
        """order: node names. at: {node: pivot in the model's space}."""
        m = Model("", **opts)
        for name in order:
            p = V((at or {}).get(name, (0, 0, 0)))
            n = m.node(name, at=p)
            for s in self.nodes.get(name, []):
                s.move(*-p)
                if getattr(s, "lean", None) and s.lean[0]:
                    s.lean = (s.lean[0] - p, s.lean[1])
                n.add(s)
        return m


def crook(height, lean=.1, flare=.06, belly=.04, twist=2.0):
    """The storybook carpenter: walls lean, bulge and grow wider towards the top."""
    def fn(p):
        t = p.z / height
        k = 1 + flare * t + belly * math.sin(math.pi * max(0, min(1, t)))
        a = math.radians(twist) * t
        x, y = p.x * k, p.y * k
        return V((x * math.cos(a) - y * math.sin(a) + lean * math.sin(t * 2.4), x * math.sin(a) + y * math.cos(a), p.z))
    return fn


# ---- more shapes ------------------------------------------------------------------------------------------------------

def weave(rows, color="white", glow=0, wrap=False, flip=False, start=False, end=False):
    """Skin over rows of points. Its outside is (down the rows) x (along a row); flip turns it inside out. start and end close the first and last row."""
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rows]
    n = len(rows[0])
    for a, b in zip(vs, vs[1:]):
        for j in range(n if wrap else n - 1):
            k = (j + 1) % n
            f = (a[j], b[j], b[k], a[k])
            bm.faces.new(f[::-1] if flip else f)
    for on, r, back in ((start, vs[0], flip), (end, vs[-1], not flip)):
        if on:
            bm.faces.new(r[::-1] if back else r)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    return Shape(bm, color, glow)


def loft(rings, color="white", glow=0, start=False, end=True):
    """Skin over closed rings, each listed counter-clockwise when you look at it from the end."""
    return weave(rings, color, glow, wrap=True, flip=True, start=start, end=end)


def inset(outline, d):
    """Moves the border of a counter-clockwise outline inwards by d."""
    out, n = [], len(outline)
    for i in range(n):
        a, p, b = V(outline[i - 1]), V(outline[i]), V(outline[(i + 1) % n])
        e, g = (p - a).normalized(), (b - p).normalized()
        m, o = V((-e.y, e.x)), V((-g.y, g.x))
        out.append(tuple(p + (m + o) / max(.5, 1 + m.dot(o)) * d))
    return out


def at_y(outline, y):
    return [(x, y, z) for x, z in outline]


def face(points, color="white", glow=0, out=None):
    """One flat face; out: the direction its front should look in."""
    bm = bmesh.new()
    f = bm.faces.new([bm.verts.new(p) for p in points])
    f.normal_update()
    if out and f.normal.dot(V(out)) < 0:
        f.normal_flip()
    return Shape(bm, color, glow)


def sheet(outline, y=0, color="white", glow=0):
    """Only a front face."""
    return face(at_y(outline, y), color, glow)


def slab(outline, depth=.1, color="white", glow=0, edge=0.0, bed=.05):
    """Like plate, but made to sit on a wall: it stands out from y=0 towards -Y, reaches into the wall by bed and has no back. edge is the width of its bevel."""
    rings = [at_y(outline, bed), at_y(outline, edge - depth)]
    if edge:
        rings.append(at_y(inset(outline, edge), -depth))
    s = loft(rings, color, glow)
    s.smooth, s.ao = 50 if edge else 30, .6
    return s


def border(outer, inner, depth=.1, color="white", back=0.0, speckle=0, seed=1, bed=0.0):
    """A frame between two outlines with the same number of points. bed: how far it reaches into the wall, for walls that curve away."""
    s = loft([at_y(outer, bed), at_y(outer, -depth), at_y(inner, -depth), at_y(inner, -back)], color, end=False)
    s.smooth = 40
    return s.speckle(speckle, seed) if speckle else s


def rect(w, h):
    """Outlines start at the bottom: x from -w/2 to w/2, z from 0 to h."""
    return [(-w / 2, 0), (w / 2, 0), (w / 2, h), (-w / 2, h)]


def arch(w, h, rise=None, n=5):
    """A rectangle with a round top."""
    rise = w / 2 if rise is None else rise
    return [(-w / 2, 0), (w / 2, 0)] + [(w / 2 * math.cos(math.pi * i / n), h - rise + rise * math.sin(math.pi * i / n)) for i in range(n + 1)]


def disc(r, n=12, z=0.0):
    """A circle as an outline, with a flat side down."""
    return [(r * math.sin(2 * math.pi * (i + .5) / n), z - r * math.cos(2 * math.pi * (i + .5) / n)) for i in range(n)]


def soft_rect(w, d, r, n=2):
    """Corners of a rounded rectangle on the ground, seen from above."""
    out = []
    for k, (sx, sy) in enumerate(((1, -1), (1, 1), (-1, 1), (-1, -1))):
        for i in range(n + 1):
            a = math.radians(-90 + 90 * k + 90 * i / n)
            out.append((sx * (w / 2 - r) + r * math.cos(a), sy * (d / 2 - r) + r * math.sin(a)))
    return out


def circle(r, n=16, start=0.0):
    return [(r * math.sin(2 * math.pi * (i + start) / n), -r * math.cos(2 * math.pi * (i + start) / n)) for i in range(n)]


def walls(outline, levels, color, start=False, end=False):
    """Stacks an outline: levels are (z, size) or (z, size, shift x, shift y)."""
    s = loft([[(x * l[1] + (l[2] if len(l) > 2 else 0), y * l[1] + (l[3] if len(l) > 3 else 0), l[0]) for x, y in outline] for l in levels], color, start=start, end=end)
    s.smooth, s.ao = 50, .3     # few corners, all of them in some nook: full shadows would darken the whole wall
    return s


def block(x, y, z, color, bevel=.04, base=False):
    """A box with one soft bevel."""
    s = box(x, y, z, color, bevel=bevel, steps=1, base=base)
    s.smooth = 60
    return s


def beam(points, w, h, color, up=(0, 0, 1), caps=True):
    """A squared timber along a path: w wide, h high."""
    pts, up = [V(p) for p in points], V(up)
    rows = []
    for i, p in enumerate(pts):
        t = (pts[min(len(pts) - 1, i + 1)] - pts[max(0, i - 1)]).normalized()
        side = t.cross(up).normalized()
        o = side.cross(t)
        rows.append([p - side * w / 2 - o * h / 2, p + side * w / 2 - o * h / 2, p + side * w / 2 + o * h / 2, p - side * w / 2 + o * h / 2])
    return weave(rows, color, wrap=True, start=caps, end=caps)


def limb(points, start, end, color="wood_dark", seg=5, steps=1):
    """A branch that gets thinner. No caps."""
    n = len(points)
    return tube(points, [start + (end - start) * (i / (n - 1)) ** .8 for i in range(n)], color, seg=seg, caps=False, smooth_path=steps).round(80)


def blob(r, color, at=(0, 0, 0), squash=(1, 1, 1), detail=2, wild=.16, seed=0):
    """A lumpy ball."""
    return ball(r, color, detail=detail).rough(r * wild, 1.7 / r, seed).scale(*squash).move(*at)


def bulb(r, color, glow=0):
    """The cheapest ball there is: eight triangles."""
    return hull([(r, 0, 0), (0, r, 0), (-r, 0, 0), (0, -r, 0), (0, 0, r * 1.15), (0, 0, -r * 1.15)], color, glow).round()


def bloom(r, petal, core="sun", n=5, cup=.25, heart_size=.7):
    """A little flower that looks up: a star whose middle has another colour."""
    bm = bmesh.new()
    s = Shape(bm)
    mid = bm.verts.new((0, 0, 0))
    rim = [bm.verts.new(((r if i % 2 else r * heart_size) * math.sin(math.pi * i / n), -(r if i % 2 else r * heart_size) * math.cos(math.pi * i / n), r * cup * (1 if i % 2 else .35))) for i in range(n * 2)]
    for i in range(n * 2):
        for l in bm.faces.new((mid, rim[i], rim[(i + 1) % (n * 2)])).loops:
            l[s.col] = (*(rgb(core) if l.vert is mid else shade(petal, .12 if (l.vert.co.xy.length > r * .9) else -.2)), 0)
    return s.round()


# ---- roofs ------------------------------------------------------------------------------------------------------------
# A roof is a function f(u, v): u runs along the ridge (0 left, 1 right), v from the ridge (0) to the front eave (1) or the back eave (-1).

def gable(w, d, z, rise, sag=.2, flare=.45):
    """Ridge along X; it sags in the middle, and the slopes swing out at the bottom. z is the height of the eaves."""
    def f(u, v):
        t = 1 - abs(v)
        return V(((u - .5) * w, -v * d / 2, z + rise * ((1 - flare) * t + flare * t * abs(t)) - sag * (1 - (2 * u - 1) ** 2)))
    return f


def spun(profile):
    """A round roof from [(radius, z), ...], top first. u goes once around."""
    n = len(profile) - 1

    def f(u, v):
        i = max(0, min(n - 1, int(v * n)))
        p = [V(profile[max(0, min(n, i + k))]) for k in (-1, 0, 1, 2)]
        t = v * n - i
        r, z = .5 * (2 * p[1] + (p[2] - p[0]) * t + (2 * p[0] - 5 * p[1] + 4 * p[2] - p[3]) * t * t + (3 * p[1] - p[0] - 3 * p[2] + p[3]) * t ** 3)
        return V((r * math.sin(u * 2 * math.pi), -r * math.cos(u * 2 * math.pi), z))
    return f


def lift(f, u, v, h):
    """A point h above the roof."""
    e = .01
    n = (f(u, v + e) - f(u, v - e)).cross(f(u + e, v) - f(u - e, v))
    return f(u, v) + n.normalized() * h


def shingles(f, rows, cols, color, side=1, lip=.1, span=(0, 1), seed=0, mottle=.09, nibble=.28, wrap=False):
    """Rows of overlapping shingles. side=-1 covers the back slope. cols may be a function of the row. nibble rounds the corners (0: straight, cheaper)."""
    r = random.Random(seed)
    bm = bmesh.new()
    s = Shape(bm)
    P = lambda u, v, h: lift(f, u if side > 0 else 1 - u, side * v, h)
    step = (span[1] - span[0]) / rows
    for row in range(rows):
        n = cols(row) if callable(cols) else cols
        off = .5 * (row % 2)
        cuts = [(i + off) / n for i in range(n + 1)] if wrap else sorted({0, 1, *[(i + off) / n for i in range(n + 1) if 0 < (i + off) / n < 1]})
        v0, v1 = span[0] + step * (row - (.5 if row else 0)), span[0] + step * (row + 1)
        for a, b in zip(cuts, cuts[1:]):
            h, e = lip * r.uniform(.85, 1.35), v1 + step * r.uniform(-.07, .07)
            c = shade(color, r.uniform(-mottle * 1.6, mottle))
            q = min(nibble / n, (b - a) * .4)
            low = [(a, e), (b, e)] if not nibble else [(a, e - step * .22), (a + q, e), (b - q, e), (b, e - step * .22)]
            top = [bm.verts.new(P(a, v0, -.01)), bm.verts.new(P(b, v0, -.01))]
            rim = [bm.verts.new(P(u, v, h)) for u, v in low]
            foot = [bm.verts.new(P(u, v, h - lip * 1.1)) for u, v in low]
            faces = [(rim[0], *rim[1:-1], rim[-1])] if nibble else []
            faces += [(top[0], rim[0], rim[-1], top[1]), (top[0], foot[0], rim[0]), (top[1], rim[-1], foot[-1])]
            faces += [(rim[i], foot[i], foot[i + 1], rim[i + 1]) for i in range(len(rim) - 1)]
            for face in faces:
                for l in bm.faces.new(face).loops:
                    l[s.col] = (*shade(c, -.16 if l.vert in top else -.3 if l.vert in foot else .05), 0)
    s.smooth = 25
    return s


def soffit(f, color="wood_dark", nu=3, nv=6, h=-.1, v=(-1, 1)):
    """The underside of a roof, folded up at the eaves to meet the last shingles."""
    rows = [(v[0] * .93, .03)] + [((v[0] + (v[1] - v[0]) * j / nv) * .95, h) for j in range(nv + 1)] + [(v[1] * .93, .03)]
    return weave([[lift(f, i / nu, t, k) for i in range(nu + 1)] for t, k in rows], color, flip=True)


def bargeboard(f, u, color, n=3, w=.16, h=.28, up=.10):
    """The curved boards that close a gable, from eave to ridge to eave."""
    s = beam([lift(f, u, -1 + i / n, up - h / 2) for i in range(2 * n + 1)], w, h, color)
    s.smooth = 40
    return s


def ridge(f, n, color, r=.15, seed=3, h=.02):
    """Round tiles along the ridge."""
    s = tube([lift(f, -.01 + 1.02 * i / n, 0, h) for i in range(n + 1)], r, color, seg=6)
    rnd = random.Random(seed)
    tone = [rnd.uniform(-.14, .12) for _ in range(n)]
    x0, x1 = f(0, 0), f(1, 0)
    for face in s.bm.faces:
        i = int(max(0, min(n - 1, (face.calc_center_median() - x0).dot(x1 - x0) / (x1 - x0).length_squared * n)))
        for l in face.loops:
            l[s.col] = (*shade(color, tone[i]), 0)
    s.smooth = 40
    return s


# ---- snow -------------------------------------------------------------------------------------------------------------

def blanket(f, nu, nv, thick=.3, u=(0, 1), v=(-1, 1), drip=.05, over=.02, seed=0, wrap=False, lumps=.5):
    """Thick puffy snow on a roof. Its rim hangs over and droops in lobes. wrap: all around a spun roof, from its top down."""
    def steps(a, b, n):
        e = (b - a) / n * .35
        return [(a, -.12), (a - over, .5)] + [(a + e + (b - a - 2 * e) * i / (n - 1), 1) for i in range(n)] + [(b + over, .5), (b, -.12)]
    us = [(u[0] + (u[1] - u[0]) * i / nu, 1) for i in range(nu)] if wrap else steps(*u, nu)
    vs = [(v[0] + .001, 1)] + [(v[0] + (v[1] - v[0]) * .9 * (i + 1) / nv, 1) for i in range(nv)] + [(v[1] + over, .5), (v[1], -.12)] if wrap else steps(*v, nv)
    r = random.Random(seed)
    lobe = {(side, j): (drip if (j + side) % 2 else -drip * .4) * r.uniform(.4, 1.3) for side in (0, 1) for j in range(len(us))}
    bm = bmesh.new()
    s = Shape(bm)
    rows, tone = [], {}
    for i, (b, hb) in enumerate(vs):
        row = []
        for j, (a, ha) in enumerate(us):
            k = min(ha, hb)
            wide = wrap or 1 < j < len(us) - 2
            sag = lobe[int(b > 0), j] if abs(b) > .85 * v[1] and wide else 0
            puff = r.uniform(-.7, 1) if k == 1 and not (wrap and i == 0) else 0
            vert = bm.verts.new(lift(f, a, b + math.copysign(sag, b), thick * k * (1 + lumps * puff)))
            tone[vert] = mix(SNOW_LOW, SNOW, k * (.72 + .28 * puff) if k > 0 else 0)
            row.append(vert)
        rows.append(row)
    for a, b in zip(rows, rows[1:]):
        for j in range(nu if wrap else len(us) - 1):
            k = (j + 1) % len(us)
            for l in bm.faces.new((a[j], b[j], b[k], a[k])).loops:
                l[s.col] = (*tone[l.vert], 0)
    if wrap:
        for l in bm.faces.new(rows[0]).loops:
            l[s.col] = (*rgb(SNOW), 0)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges, dist=1e-4)
    return s.round(120)


def drift(w, d, h=.15, n=8, seed=0, color=SNOW, low=SNOW_LOW):
    """A pillow of snow for ledges and lids, lying on z=0."""
    rows = [[(0, 0, h)] * n]
    for k, z in ((.74, .84), (1.0, .36), (.93, -.1)):
        row = []
        for i in range(n):
            a = 2 * math.pi * (i + .5) / n
            c, s = math.cos(a), math.sin(a)
            q = (abs(c) ** 3 + abs(s) ** 3) ** (-1 / 3) * (1 + .16 * noise.noise(V((c * 1.7 + seed * 5.3, s * 1.7, seed * 2.9))))
            row.append((c * q * k * w / 2, s * q * k * d / 2, z * h))
        rows.append(row)
    s = weave(rows, color, wrap=True)
    return s.fade(low, 2, h * .5, -h * .1).round(120)


def snow_on(points, r, seed=0, seg=5):
    """Snow along a branch, a rail or a rope."""
    n = len(points)
    return tube([V(p) for p in points], [r * (.25 if i in (0, n - 1) else 1) for i in range(n)], SNOW, seg=seg, caps=False).rough(r * .3, 2, seed).round()


def icicles(points, size=.3, seed=0):
    r = random.Random(seed)
    out = []
    for p in points:
        k = size * r.uniform(.6, 1.3)
        s = rod(.0, k, "ice_light", .1, seg=4, top=.16 * k + .012, base=False).move(p[0], p[1], p[2] - k / 2)
        bmesh.ops.delete(s.bm, geom=[f for f in s.bm.faces if f.normal.z > .9 or len(f.verts) > 4], context="FACES_ONLY")
        out.append(s.fade("ice", 2, p[2] - k * .3, p[2] - k))
    return out


# ---- parts of houses --------------------------------------------------------------------------------------------------

def window(w, h, top="arch", trim="cream", bars=(1, 1), sill=True, shutters=None, flowers=None, depth=.12, seed=0, snow=True, n=5, bed=.08):
    """Stands on z=0 of a wall at y=0. flowers: colours for a flower box."""
    b = Bits()
    line = {"arch": lambda w, h: arch(w, h, n=n), "low": lambda w, h: arch(w, h, h * .22, n=3), "rect": rect, "round": lambda w, h: disc(w / 2, 10, h / 2)}[top]
    t = min(w, h) * .11 + .03
    inner, outer = line(w, h), inset(line(w, h), -t)
    b.add("body", sheet(inner, -.03, PANE).fade("#6d8fc0", 2, h * .2, h), border(outer, inner, depth, trim, back=.02, bed=bed))
    b.add("lit", sheet(inner, -.045, LAMP, 1).fade("#ff9d3c", 2, h * .45, h * 1.05))
    for i in range(bars[0]):
        x = w * ((i + 1) / (bars[0] + 1) - .5)
        b.add("body", slab([(x + p, z) for p, z in rect(t * .62, h)], depth * .72, trim))
    for i in range(bars[1]):
        z = h * (i + 1) / (bars[1] + 1) * (.92 if top == "arch" else 1)
        b.add("body", slab([(x, p + z - t * .31) for x, p in rect(w, t * .62)], depth * .68, trim))
    if shutters:
        sw, sh = w * .46, h * (.94 if top != "arch" else .82)
        for s in (-1, 1):
            x = s * (w / 2 + t + sw / 2 + .03)
            b.add("body", slab([(x + p, z + .02 * s) for p, z in rect(sw, sh)], .07, shutters, edge=.03).speckle(.04, seed))
            b.add("body", sheet([(x + p, z + sh * .62) for p, z in heart(sw * .26, 8)], -.075, shade(shutters, .45)))
    if sill and not flowers:
        b.add("body", slab([(x, p - t - .07) for x, p in rect(w + t * 3.2, .12)], .25, trim, edge=.03))
        if snow:
            b.add("snow", drift(w + t * 2.8, .26, .15, 6, seed).move(0, -.11, -t + .03))
    if flowers:
        b.put(flower_box(w + t * 2, flowers, seed), 0, -.06, -t - .02)
    return b


def flower_box(w, colors, seed=0):
    r = random.Random(seed)
    b = Bits()
    b.add("body", slab([(x, z - .24) for x, z in rect(w, .28)], .36, "wood", edge=.035).fade("wood_light", 2, -.25, .05))
    b.add("body", drift(w * .98, .36, .22, 8, seed, "leaf", "leaf_dark").move(0, -.18, .02))
    n = max(3, int(w / .23))
    for i in range(n):
        s = bloom(r.uniform(.10, .14), colors[i % len(colors)], "sun" if colors[i % len(colors)] != "sun" else "orange", 4, .3, .6)
        b.add("body", s.turn(x=r.uniform(20, 60), z=r.uniform(-30, 30)).move((i + .5) / n * w * .92 - w * .46, -.18 - r.uniform(.02, .14), .16 + r.uniform(0, .1)))
    b.add("snow", drift(w * 1.08, .46, .24, 8, seed + 3).move(0, -.19, .12))
    return b


def planks(w, h, n, color, lo=lambda x: 0, hi=None, depth=.08, seed=0):
    """A door of upright planks between two curves."""
    r = random.Random(seed)
    hi = hi or (lambda x: h)
    out = []
    for i in range(n):
        a, b = -w / 2 + w * i / n + .008, -w / 2 + w * (i + 1) / n - .008
        mid = (a + b) / 2
        out.append(slab([(a, lo(a)), (mid, lo(mid)), (b, lo(b)), (b, hi(b)), (mid, hi(mid)), (a, hi(a))], depth * r.uniform(.8, 1.2), shade(color, r.uniform(-.12, .1))))
    return out


def round_door(d, color, seed=0, stones="#cbbdb0", bed=0.0):
    """A round door in a ring of stones."""
    b = Bits()
    r = d / 2
    y = lambda x: math.sqrt(max(0, r * r - x * x))
    b.add("body", planks(d * .985, d, 5, color, lambda x: r - y(x), lambda x: r + y(x), .10, seed))
    n = 14
    b.add("body", border(disc(r * 1.24, n, r), disc(r * .985, n, r), .2, stones, speckle=.12, seed=seed, bed=bed))
    for z in (.62, 1.36):
        b.add("body", slab([(x - r * .12, p + r * z) for x, p in rect(r * 1.35, .09)], .125, "iron_dark"))
    b.add("body", ball(.075, "brass", detail=1).move(r * .62, -.17, r))
    b.add("body", sheet(disc(r * .2, 8, r * 1.42), -.135, PANE), border(disc(r * .28, 8, r * 1.42), disc(r * .2, 8, r * 1.42), .15, "brass"))
    b.add("lit", sheet(disc(r * .2, 8, r * 1.42), -.142, LAMP, 1))
    return b


def lantern(color="iron_dark"):
    """Hangs from a bracket on a wall."""
    b = Bits()
    b.add("body", beam([(0, .0, .25), (0, -.18, .30), (0, -.32, .24)], .04, .04, color), rod(.10, .10, color, seg=6, top=.02).move(0, -.32, .10))
    b.add("body", rod(.085, .2, "#8fa0bd", seg=6, top=.1).move(0, -.32, -.10), rod(.05, .04, color, seg=6, top=.09).move(0, -.32, -.14))
    b.add("lit", rod(.092, .19, LAMP, 1, seg=6, top=.107).move(0, -.32, -.095))
    return b


def cobbles(spots, w=.5, h=.3, color="stone", seed=0):
    """Stones that stick out of a wall: spots are (x, y, z, turn)."""
    r = random.Random(seed)
    out = []
    for x, y, z, a in spots:
        p = [(q[0] * r.uniform(.85, 1.15), q[1] * r.uniform(.8, 1.15) - h / 2) for q in rect(w * r.uniform(.75, 1.2), h)]
        out.append(slab(p, .13, shade(color, r.uniform(-.14, .22)), edge=.05).turn(z=a).move(x, y, z))
        out[-1].smooth = 60
    return out


def bricks(x, z, n, color="brick", seed=0):
    """A spot where the plaster came off."""
    r = random.Random(seed)
    return [slab([(x + p + (i % 2) * .16 + (i // 2 % 2) * .12 - .1, z + q + (i // 2) * .155) for p, q in rect(.28, .13)], .035, shade(color, r.uniform(-.1, .15))) for i in range(n)]


def ivy(spots, seed=0):
    """Evergreen leaves that climb a wall: spots are (x, z, size)."""
    out = []
    for i, (x, z, r) in enumerate(spots):
        s = blob(r, "leaf_dark", (x, 0, z), (1, .42, 1), 1, .25, seed + i)
        bmesh.ops.delete(s.bm, geom=[f for f in s.bm.faces if all(v.co.y > .02 for v in f.verts)], context="FACES")
        out.append(dapple(s.fade("leaf", 2, z - r, z + r), .12, 3, i).round())
    return out


def chimney(w, d, levels, color="stone", rows=8, pots=1, seed=0):
    """levels as in walls(). Comes with a slab, clay pots and a cap of snow."""
    b = Bits()
    z, k, x, y = levels[-1]
    b.add("body", masonry(square(w, d, 2), levels, color, rows, .16, seed, .05))
    b.add("body", block(w * k + .2, d * k + .2, .16, shade(color, .2), .04).move(x, y, z + .04))
    for i in range(pots):
        px = x + (i - (pots - 1) / 2) * w * k * .55
        b.add("body", lathe([(.12, .0), (.15, .03), (.12, .34), (.17, .36), (.17, .46), (.10, .46), (.08, .2)], "terracotta", seg=8).turn(y=5 - 9 * i).move(px, y, z + .1))
        b.add("snow", drift(.36, .36, .16, 6, seed + i).move(px + .03, y, z + .56))
    b.add("snow", drift(w * k + .26, d * k + .26, .22, 8, seed).move(x, y, z + .1))
    return b


# ---- houses -----------------------------------------------------------------------------------------------------------

def gable_wall(f, u, reach, color, n=5, low=None, gap=.05):
    """The triangle of wall between the two slopes of a gable(). reach: how far it goes, as a part of v. low: height of its lower edge."""
    line = [f(u, reach * (1 - 2 * i / (n - 1))) - V((0, 0, gap)) for i in range(n)]
    if low is not None:
        line = [V((p.x, p.y, low)) for p in (line[-1], line[0])] + line
    s = face(line, color, out=f(u, 0) - f(.5, 0))
    s.ao = .3
    return s


def quarter(f):
    """Turns a roof so that its ridge runs from the front (u=0) to the back."""
    def g(u, v):
        p = f(u, v)
        return V((-p.y, p.x, p.z))
    return g


def strut(x0, z0, x1, z1, w=.16, depth=.08, color="wood_dark"):
    """A timber on a wall, from one point to another."""
    d = V((x1 - x0, z1 - z0)).normalized() * w / 2
    return slab([(x0 + d.y, z0 - d.x), (x1 + d.y, z1 - d.x), (x1 - d.y, z1 + d.x), (x0 - d.y, z0 + d.x)], depth, color).speckle(.06, int(x0 * 10 + z1 * 7))


def square(w, d, m=2):
    """The four sides of a rectangle, each cut into m pieces. Seen from above."""
    c = [(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)]
    return [(c[k][0] + (c[(k + 1) % 4][0] - c[k][0]) * i / m, c[k][1] + (c[(k + 1) % 4][1] - c[k][1]) * i / m) for k in range(4) for i in range(m)]


def along(outline, u):
    """The point at u (0..1) of the way around an outline on the ground."""
    n = len(outline)
    i = math.floor(u * n + 1e-6)
    a, b = outline[i % n], outline[(i + 1) % n]
    return V((*a, 0)).lerp(V((*b, 0)), max(0, u * n - i))


def masonry(outline, levels, color, rows=None, mottle=.11, seed=0, wild=.03, end=False):
    """Walls of staggered stones: every stone is two pieces of the outline wide. levels as in walls(), from the ground up."""
    r = random.Random(seed)
    if rows:
        z0, z1 = levels[0][0], levels[-1][0]
        full = [(*l, 0, 0)[:4] for l in levels]
        steps = []
        for i in range(rows + 1):
            z = z0 + (z1 - z0) * i / rows
            a, b = next((p, q) for p, q in zip(full, full[1:]) if z <= q[0] + 1e-6)
            t = (z - a[0]) / (b[0] - a[0])
            steps.append(tuple(p + (q - p) * t for p, q in zip(a, b)))
        levels = steps
    s = walls(outline, levels, color, end=end)
    n = len(outline)
    for i, f in enumerate(s.bm.faces):
        row, j = i // n, i % n
        if i < n * (len(levels) - 1):
            c = shade(color, random.Random(row * 1000 + (j + row % 2) % n // 2 + seed * 77).uniform(-mottle * 1.4, mottle))
            lo = min(l.vert.co.z for l in f.loops)
            for l in f.loops:
                l[s.col] = (*shade(c, .07 if l.vert.co.z > lo + .01 else -.1), 0)
    s.rough(wild, 2.3, seed)
    s.smooth, s.ao = 22, .8
    return s


def cottage_a():
    """Butter-yellow, with a round door and a chimney that has had a long day."""
    b = Bits()
    f = gable(6.3, 5.2, 2.85, 2.6, .3)
    plan = soft_rect(5.2, 4.0, .3, 2)
    b.add("body", walls(plan, [(.4, 1), (1.6, 1.03), (2.8, 1)], "#ffdc8f", end=True).fade("#ffc566", 2, 1.6, .3))
    b.add("body", masonry(square(5.5, 4.3, 5), [(0, 1.03), (.26, 1.02), (.52, 1)], BASE, seed=2, wild=.07, end=True))
    b.add("body", gable_wall(f, .09, .74, "#ffdc8f", low=2.75), gable_wall(f, .91, .74, "#ffdc8f", low=2.75))
    b.add("body", shingles(f, 5, 6, "terracotta", seed=1), shingles(f, 5, 6, "terracotta", -1, seed=2), soffit(f), ridge(f, 6, "terracotta_dark", .17))
    b.add("body", bargeboard(f, .0, "wood"), bargeboard(f, 1., "wood"))
    b.add("snow", blanket(f, 6, 7, .38, u=(.01, .99), v=(-.97, .97), seed=2))
    b.add("snow", icicles([f(u, 1.0) + V((0, -.02, -.02)) for u in (.08, .2, .26, .55, .72, .93)], .42, 4))
    # front
    b.put(round_door(1.75, "teal", 3), -1.2, -2.02, .4)
    b.add("body", block(1.7, .8, .2, STONE, .06, base=True).move(-1.2, -2.5, 0))
    b.put(window(1.35, 1.25, "low", "cream", (2, 1), shutters="teal", flowers=("red", "cream", "pink"), seed=4), 1.25, -2.06, 1.2)
    b.put(lantern(), -.02, -2.05, 1.85)
    b.add("body", [s.move(0, -2.04, 0) for s in bricks(-2.15, 2.15, 4, "salmon", 4)])
    # sides and back
    b.put(window(.8, 1.0, "arch", "cream", (1, 1), seed=5), -2.65, .1, 1.2, -90)
    b.put(window(.62, .62, "round", "cream", (1, 1), sill=False, seed=6), -2.6, 0, 3.45, -90)
    b.put(window(1.0, 1.0, "low", "cream", (1, 1), shutters="teal", seed=7), .9, 2.06, 1.25, 180)
    b.add("body", [s.turn(z=180).move(0, 2.03, 0) for s in ivy(((1.95, .75, .5), (2.15, 1.35, .42), (1.75, 1.75, .36), (2.2, 2.1, .34), (1.25, .6, .34)), 3)])
    b.put(chimney(1.25, 1.0, [(0, 1.1, 0, 0), (1.9, 1, 0, 0), (2.5, .64, -.1, 0), (4.5, .56, .10, .05), (6.6, .54, -.14, -.04), (8.5, .64, .06, 0)], "#b3a49e", 14, 1, 3), 2.95, .3, 0)
    return b.warp(crook(5, .12, .05, .03, 2)).model("body", "snow", "lit", "smoke", at={"snow": (0, 0, 3), "lit": (0, 0, 1.6), "smoke": (3.2, .4, 9.2)}, ao=.45, ao_reach=.8)


def rail(points, color, h=.8, posts=3, w=.07, top="wood_light"):
    """A railing with upright bars between two or more points."""
    out = []
    up = V((0, 0, h))
    for a, c in zip(points, points[1:]):
        a, c = V(a), V(c)
        out.append(beam([a + up, c + up], w * 1.6, w * 1.2, top))
        low = beam([a + up * .16, c + up * .16], w, w, color, caps=False)
        low.ao = .3         # its ends are hidden in dark corners
        out.append(low)
        for i in range(posts):
            p = a + (c - a) * (i + .5) / posts
            out.append(beam([p + up * .16, p + up], w * 1.5, w * .6, color, up=(c - a).cross(V((0, 0, 1))), caps=False))
    return out


def cottage_b():
    """A tall thin salmon-coloured house. Every floor wanted to be a bit bigger than the one below."""
    b = Bits()
    f = quarter(gable(5.0, 4.9, 5.75, 3.1, .18, .4))
    b.add("body", masonry(square(3.6, 4.0, 3), [(0, 1.03), (.3, 1.0), (.6, .99)], BASE, seed=4, wild=.06, end=True))
    b.add("body", walls(soft_rect(3.35, 3.8, .2, 1), [(.5, 1), (2.95, 1.0)], "#ffa58d").fade("#f5846a", 2, 2.0, .4))
    b.add("body", walls(soft_rect(3.75, 4.1, .2, 1), [(3.1, 1), (5.75, 1.03)], "#ffa58d", end=True).fade("#ffc0a8", 2, 3.2, 6.2))
    b.add("body", walls(soft_rect(3.95, 4.3, .1, 1), [(2.92, 1), (3.14, 1)], "wood", start=True, end=True))
    for x in (-1.5, -.5, .5, 1.5):
        b.add("body", slab([(x + p, 2.76 + q) for p, q in rect(.2, .2)], .2, "wood_dark").move(0, -1.9, 0))
    for u in (.085, .915):
        b.add("body", gable_wall(f, u, .78, "#ffc0a8", low=5.7))
    b.add("body", shingles(f, 5, 4, "teal", seed=1), shingles(f, 5, 4, "teal", -1, seed=2), soffit(f), ridge(f, 5, "teal_dark", .15), bargeboard(f, 0, "cream", 3), bargeboard(f, 1, "cream", 3))
    b.add("snow", blanket(f, 5, 7, .36, u=(.01, .99), v=(-.96, .96), seed=5), icicles([f(u, s) for u, s in ((.1, 1), (.3, 1), (.6, 1), (.12, -1), (.5, -1), (.8, -1))], .45, 7))
    # gable timbers
    y = -2.1
    b.add("body", [s.move(0, y, 0) for s in (strut(-1.75, 6.05, 1.75, 6.05), strut(-1.1, 6.1, -.55, 7.4), strut(1.1, 6.1, .55, 7.4), strut(-.8, 7.35, .8, 7.35))])
    b.put(window(.72, .72, "round", "cream", (1, 1), sill=False), 0, y, 6.38)
    # ground floor
    b.add("body", [s.move(-.75, -1.9, .42) for s in planks(.95, 1.9, 4, "#ffb03a", hi=lambda x: 1.45 + math.sqrt(max(0, .475 ** 2 - x * x)), seed=2)])
    b.add("body", border(inset(arch(.97, 1.9), -.14), arch(.97, 1.9), .18, "cream").move(-.75, -1.9, .42), ball(.06, "brass", detail=1).move(-.45, -2.04, 1.3))
    b.add("body", block(1.3, .6, .22, STONE, .05, base=True).move(-.75, -2.3, 0), block(1.1, .35, .2, STONE, .05, base=True).move(-.75, -2.1, .2))
    b.put(window(.85, 1.1, "low", "cream", (1, 1), flowers=("sun", "cream", "lilac"), seed=8), .8, -1.9, 1.35)
    b.put(lantern(), .12, -1.9, 2.1)
    # balcony
    b.add("body", block(2.7, 1.0, .14, "wood_light", .03).move(0, -2.5, 3.2))
    for x in (-1.1, 1.1):
        b.add("body", beam([(x, -1.95, 2.5), (x, -2.35, 2.75), (x, -2.85, 3.12)], .12, .14, "wood_dark"))
    b.add("body", rail([(-1.28, -2.02, 3.26), (-1.28, -2.94, 3.26)], "cream", .85, 2), rail([(-1.28, -2.94, 3.26), (1.28, -2.94, 3.26)], "cream", .85, 6), rail([(1.28, -2.94, 3.26), (1.28, -2.02, 3.26)], "cream", .85, 2))
    b.put(window(1.0, 1.75, "arch", "cream", (1, 2), sill=False), 0, -2.06, 3.3)
    b.add("snow", drift(2.75, 1.05, .22, 10, 3).move(0, -2.5, 3.26), snow_on([(-1.35, -2.94, 4.17), (-.5, -2.94, 4.2), (.4, -2.94, 4.17), (1.35, -2.94, 4.2)], .1, 2, 5))
    b.put(flower_box(1.5, ("pink", "sun", "red"), 5), .2, -2.98, 4.02, size=.85)
    # sides and back
    for s, zs in ((1, (1.3, 4.0)), (-1, (4.0,))):
        for z in zs:
            b.put(window(.8, 1.05, "low", "cream", (1, 1), shutters="teal" if z > 3 else None, seed=int(z * 3)), s * (1.68 if z < 3 else 1.9), -.1, z, 90 * s)
    b.put(window(.9, 1.1, "low", "cream", (1, 1), shutters="teal", seed=12), 0, 2.07, 4.0, 180)
    b.add("body", [s.turn(z=180).move(0, 1.92, 0) for s in ivy(((1.2, .9, .55), (1.35, 1.6, .45), (.85, 2.1, .4), (1.2, 2.55, .34), (.5, .75, .4)), 5)], [bloom(.15, "red", "sun", 5).turn(x=80, z=180).move(x, 2.2, z) for x, z in ((-1.1, 1.2), (-1.3, 1.9), (-.75, 2.0))])
    # a tin chimney with a little hat, of the same make as Coalby's
    b.add("body", tube([(1.1, 1.2, 6.6), (1.1, 1.2, 7.9), (1.36, 1.05, 8.4), (1.30, 1.1, 9.3), (1.08, 1.2, 9.7), (1.14, 1.15, 10.6)], .18, "iron", seg=8), lathe([(.17, 8.98), (.40, 9.04), (.36, 9.14), (.0, 9.40)], "brass", seg=8).move(1.14, 1.15, 1.70), lathe([(.2, 7.75), (.24, 7.8), (.2, 7.85)], "brass", seg=8).move(1.1, 1.2, 0))
    b.add("snow", drift(.72, .72, .24, 7, 2).move(1.14, 1.15, 10.86))
    return b.warp(crook(8, -.2, .06, .02, -2)).model("body", "snow", "lit", "smoke", at={"snow": (0, 0, 6), "lit": (0, 0, 3), "smoke": (1.2, 1.2, 11.1)}, ao=.45, ao_reach=.8)


def thatch(f, spans, n, color="#e0b358", seed=0, lip=.2):
    """Layers of straw around a spun roof; every layer ends in a ragged fringe. spans: [(v0, v1), ...]."""
    r = random.Random(seed)
    out = []
    for v0, v1 in spans:
        bm = bmesh.new()
        s = Shape(bm)
        rows, tone = [], [shade(color, r.uniform(-.2, .16)) for _ in range(n)]
        rag = [r.uniform(-.035, .035) + (.02 if j % 2 else -.02) for j in range(n)]
        for k, (v, h) in enumerate(((v0, .02), (v0 + (v1 - v0) * .55, lip * .8), (v1, lip), (v1 - .012, -.02))):
            rows.append([bm.verts.new(lift(f, j / n, max(.002, v + (rag[j] if k > 1 else 0)), h)) for j in range(n)])
        dark = (-.12, .04, .0, -.35)
        for i, (a, b) in enumerate(zip(rows, rows[1:])):
            for j in range(n):
                for l in bm.faces.new((a[j], b[j], b[(j + 1) % n], a[(j + 1) % n])).loops:
                    l[s.col] = (*shade(tone[j], dark[next(q for q, row in enumerate(rows) if l.vert in row)]), 0)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
        s.smooth = 45
        out.append(s)
    return out


def cottage_c():
    """Round and mint green. The architect was having tea."""
    b = Bits()
    body = lathe([(2.2, .3), (2.5, .9), (2.62, 1.6), (2.5, 2.4), (2.25, 2.95)], "wall_mint", seg=20).fade(shade("wall_mint", .4), 2, 1.0, 2.9).round(60)
    b.add("body", body, masonry(circle(2.45, 20), [(0, 1.04), (.28, 1.0), (.5, .97)], BASE, seed=3, wild=.06, end=True))
    b.add("body", lathe([(2.46, 2.50), (2.54, 2.52), (2.50, 2.66), (2.38, 2.68)], "teal", seg=20))
    f = spun([(.02, 4.75), (1.0, 4.5), (1.9, 3.85), (2.6, 3.1), (3.15, 2.6)])
    b.add("body", thatch(f, [(.62, 1.0), (.34, .74), (.06, .46)], 22, seed=4), lathe([(2.2, 2.7), (3.1, 2.66)], "wood_dark", seg=20))
    # the lid and its knob
    b.add("body", lathe([(.95, 4.42), (1.02, 4.52), (.9, 4.66), (.4, 4.84), (.24, 4.95), (.22, 5.02), (.38, 5.18), (.40, 5.34), (.27, 5.5), (0, 5.55)], "teal", seg=14).round(50))
    b.add("snow", blanket(f, 16, 4, .34, v=(0, .97), wrap=True, seed=3, lumps=.35))
    b.add("snow", drift(.82, .82, .26, 8, 4).move(0, 0, 5.44))
    # a stovepipe through the lid: tea wants a fire
    b.add("body", tube([(-1.1, .9, 3.6), (-1.15, .95, 5.6), (-.92, .85, 6.1), (-.98, .88, 7.3)], .19, "iron", seg=8), lathe([(.2, -.12), (.42, -.04), (.38, .06), (0, .34)], "brass", seg=8).move(-.98, .88, 7.46), lathe([(.22, -.05), (.27, 0), (.22, .05)], "brass", seg=8).move(-1.14, .94, 5.4))
    b.add("snow", drift(.76, .76, .24, 7, 6).move(-.98, .88, 7.64))
    # the spout and the handle are for nobody
    spout = [(2.3, .1, .95), (3.0, .1, 1.15), (3.45, .1, 1.9), (3.6, .1, 2.9), (4.0, .1, 3.75)]
    b.add("body", tube(spout, [.55, .46, .36, .28, .3], "wall_mint", seg=9, caps=False, smooth_path=1).fade(shade("wall_mint", .4), 2, 1.0, 2.9).round())
    b.add("body", lathe([(.26, -.06), (.36, -.06), (.38, .06), (.26, .08), (.22, -.12), (0, -.12)], "teal", seg=9).paint("black", where=lambda c, n: c.z < -.08 and n.z > 0).turn(y=24).move(4.0, .1, 3.75))
    b.add("snow", drift(.7, .6, .2, 7, 8).turn(y=10).move(3.98, .1, 3.78))
    handle = [(-2.35, .1, 2.35), (-3.1, .1, 2.6), (-3.6, .1, 2.2), (-3.6, .1, 1.45), (-3.1, .1, .95), (-2.4, .1, .9)]
    b.add("body", tube(handle, [.24, .22, .22, .22, .22, .26], "teal", seg=7, caps=False, smooth_path=1).round())
    b.add("snow", snow_on([(-2.6, .1, 2.68), (-3.0, .1, 2.82), (-3.4, .1, 2.68), (-3.66, .1, 2.36)], .2, 5, 6))
    # front
    b.put(round_door(1.75, "salmon", 5, "cream", .5), 0, -2.6, .42)
    b.add("body", block(1.6, .8, .2, STONE, .06, base=True).move(0, -2.95, 0))
    for a, c in ((-48, ("red", "sun")), (48, ("sun", "pink")), (150, None), (-140, None)):
        w = Bits().put(window(.95, .95, "round", "cream", (1, 1), flowers=c, seed=a, bed=.2), 0, -2.58, 1.2)
        b.put(w, turn=a)
    return b.warp(crook(5, .0, .0, .0, 0)).model("body", "snow", "lit", "smoke", at={"snow": (0, 0, 3), "lit": (0, 0, 1.6), "smoke": (-.98, .88, 7.9)}, ao=.45, ao_reach=.8)


def awning(w, d, z0, z1, stripes, a="red", c="cream", scallop=.22):
    """A striped cloth roof on a wall at y=0, from height z0 down to z1, with a scalloped hem."""
    bm = bmesh.new()
    s = Shape(bm)
    n = stripes * 2
    rows = []
    for t, hem in ((0, 0), (.5, 0), (1, 0), (1.02, 1)):
        row = []
        for i in range(n + 1):
            drop = (scallop * (1.0 if i % 2 else .45)) if hem else 0
            row.append(bm.verts.new(((i / n - .5) * w, -d * t, z0 + (z1 - z0) * (1.25 * t - .25 * t * t) - drop)))
        rows.append(row)
    for r, (p, q) in enumerate(zip(rows, rows[1:])):
        for i in range(n):
            c_ = rgb(a if i // 2 % 2 == 0 else c)
            for l in bm.faces.new((p[i], q[i], q[i + 1], p[i + 1])).loops:
                l[s.col] = (*(shade(c_, -.12) if r == 2 else c_), 0)
    under = weave([[(x * w / 2, -d * t, z0 + (z1 - z0) * (1.25 * t - .25 * t * t) - .012 - h) for x in (-1, 1)] for t, h in ((0, 0), (.5, 0), (1, 0), (1.005, scallop * .42))], shade(a, -.45), flip=True)
    s.smooth = 40
    return [s, under]


def pretzel(size, color="#c9772f"):
    """Stands upright, looks towards -Y."""
    half = [(-.45, .05, -.66), (-.15, .09, -.26), (.13, .05, .06), (.22, .0, .40), (.48, .0, .68), (.82, .0, .58), (.98, .0, .20), (.84, .0, -.28), (.48, .0, -.68)]
    pts = half + [(0, .0, -.82)] + [(-x, -y, z) for x, y, z in reversed(half)]
    n = len(pts)
    s = tube([V(p) * size for p in pts], [size * (.11 + .075 * math.sin(math.pi * i / (n - 1)) ** .7) for i in range(n)], color, seg=7).round(75)
    s.fade("#f0a94c", 1, .05 * size, -.16 * size, .8)
    r = random.Random(4)
    salt = []
    for i in (2, 4, 5, 6, 8, 9, 10, 12, 13, 14, 16):
        p = V(pts[i]) * size
        salt.append(box(.09 * size, .06 * size, .09 * size, "white", .15).turn(y=r.uniform(0, 90), x=r.uniform(-20, 20)).move(p.x + r.uniform(-.04, .04), p.y - size * .17, p.z))
    return [s, *salt]


def bakery():
    """The bakery: a window full of bread, a striped awning, an oven that outgrew the kitchen and a pretzel nobody can overlook."""
    b = Bits()
    w, d = 7.4, 4.4
    f = gable(8.3, 5.5, 3.45, 2.5, .24)
    wall = "#b9dcf4"
    b.add("body", walls(soft_rect(w, d, .3, 2), [(.4, 1), (2.0, 1.02), (3.4, 1)], wall, end=True).fade(shade(wall, .45), 2, 1.5, 3.6))
    b.add("body", masonry(square(w + .3, d + .3, 6), [(0, 1.02), (.28, 1.01), (.55, 1)], BASE, seed=6, wild=.06, end=True))
    b.add("body", gable_wall(f, .06, .77, shade(wall, .45), low=3.35), gable_wall(f, .94, .77, shade(wall, .45), low=3.35))
    b.add("body", shingles(f, 5, 7, "plum", seed=11, nibble=0), shingles(f, 5, 7, "plum", -1, seed=12, nibble=0), soffit(f), ridge(f, 6, "#5d2f66", .17), bargeboard(f, 0, "cream"), bargeboard(f, 1, "cream"))
    b.add("snow", blanket(f, 7, 7, .38, u=(.01, .99), v=(-.97, .97), seed=8), icicles([f(u, 1) for u in (.05, .12, .33, .61, .9)], .4, 9))
    # shop window: three shelves of things to eat
    b.put(window(3.6, 1.75, "low", "cream", (0, 0), sill=False, depth=.3), 1.2, -2.2, .95)
    r = random.Random(8)
    for z, goods in ((.98, "bcbrb"), (1.72, "rbcb")):
        if z > 1:
            b.add("body", slab([(1.2 + x, z - .1 + q) for x, q in rect(3.5, .07)], .24, "wood_light").move(0, -2.2, 0))
        for i, g in enumerate(goods):
            x = 1.2 + 3.3 * ((i + .5) / len(goods) - .5)
            if g == "b":    # a loaf
                b.add("body", ball(1, "#e39a48", .12, detail=1).scale(.30, .14, .17).fade("#ffd07a", 2, .0, .17).move(x, -2.34, z + .13))
            elif g == "r":  # a ring cake with icing
                b.add("body", rod(.27, .22, "#8a4b2a", seg=8, top=.2).move(x, -2.36, z), rod(.22, .1, "pink", seg=8, top=.1).move(x, -2.36, z + .2))
            else:           # baguettes in a pot
                b.add("body", rod(.13, .25, "teal", seg=6, top=.16).move(x, -2.36, z), [rod(.055, .45, "#e8a552", seg=5, top=.04).turn(y=a).move(x + a * .004, -2.36, z + .12) for a in (-14, 12)])
    b.add("body", [slab([(1.2 + x * 1.2 + p, .95 + q) for p, q in rect(.09, 1.7)], .31, "cream").move(0, -2.2, 0) for x in (-.5, .5)])
    b.add("body", slab([(1.2 + p, .55 + q) for p, q in rect(3.9, .36)], .12, "cream", edge=.04).move(0, -2.2, 0), slab([(1.2 + p, .86 + q) for p, q in rect(4.2, .12)], .42, "wood_light", edge=.03).move(0, -2.2, 0))
    # door, sign, awning
    b.add("body", [s.move(-2.2, -2.2, .42) for s in planks(1.2, 2.05, 4, "red", hi=lambda x: 1.75 + .3 * math.sqrt(max(0, 1 - (x / .62) ** 2)), seed=3)])
    b.add("body", border(inset(arch(1.22, 2.05, .3), -.14), arch(1.22, 2.05, .3), .18, "cream").move(-2.2, -2.2, .42), ball(.065, "brass", detail=1).move(-1.8, -2.36, 1.35))
    b.put(Bits(body=[sheet(disc(.27, 10, 0), -.12, PANE), border(disc(.35, 10), disc(.27, 10), .16, "brass")], lit=[sheet(disc(.27, 10), -.13, LAMP, 1)]), -2.2, -2.2, 1.85)
    b.add("body", block(1.7, .8, .24, STONE, .06, base=True).move(-2.2, -2.6, 0))
    b.add("body", [s.move(-.2, -2.2, 0) for s in awning(6.6, 1.25, 3.45, 2.85, 11)])
    b.add("snow", drift(6.5, 1.0, .26, 12, 5).turn(x=24).move(-.2, -2.75, 3.22))
    # the pretzel
    b.add("body", [s.move(.2, -2.1, 5.0) for s in pretzel(1.12)], [beam([(x, -2.0, 3.6), (x, -2.0, 4.4)], .12, .12, "iron_dark") for x in (-.45, .85)])
    b.add("snow", drift(.8, .46, .24, 7, 2).turn(y=-8).move(-.42, -2.1, 5.88), drift(.8, .46, .24, 7, 3).turn(y=8).move(.84, -2.1, 5.88))
    # the oven: a brick dome with its own chimney
    o = Bits()
    o.add("body", masonry(circle(1.45, 18), [(0, 1), (.9, 1.03), (1.5, .9), (1.95, .62), (2.2, .3)], "brick", 7, .15, 5, .05, end=True))
    o.put(chimney(.95, .95, [(1.6, 1, 0, 0), (3.6, .85, .1, 0), (6.2, .78, -.12, .05), (8.7, .95, .06, 0)], "brick", 14, 2, 7))
    o.add("body", border(inset(arch(.8, .75), -.15), arch(.8, .75), .22, "stone_light", speckle=.1).move(0, -1.35, .5), sheet(arch(.8, .75), -1.42, "#3a2430").move(0, 0, .5))
    o.add("lit", sheet([(x * .8, z * .72) for x, z in arch(.8, .75)], -1.44, "ember", 1).fade("flame", 2, .5, 0).move(0, 0, .5))
    o.add("snow", drift(2.3, 2.3, .3, 10, 4).move(0, 0, 1.75))
    b.put(o, -4.35, .5, 0)
    # sides and back
    b.put(window(1.0, 1.1, "arch", "cream", (1, 1), shutters="red", seed=3), 3.75, 0, 1.4, 90)
    b.put(window(.8, .8, "round", "cream", (1, 1), sill=False), 3.72, 0, 3.85, 90)
    b.put(window(1.1, 1.1, "low", "cream", (1, 1), shutters="red", seed=4), 1.7, 2.24, 1.4, 180)
    return b.warp(crook(6, .08, .04, .02, 1.5)).model("body", "snow", "lit", "smoke", at={"snow": (0, 0, 3.6), "lit": (0, 0, 1.6), "smoke": (-4.5, .5, 9.4)}, ao=.45, ao_reach=.8)


def clock_tower():
    """Stone below, timber above, a face in front and a bell on top. It has been ten past ten for a while."""
    UP = 5.0        # so much of it is stone, that the face looks out of the deepest snow
    low, b = Bits(), Bits()
    wall = lambda h: 2.13 - .042 * h       # how far the wall is from the middle
    low.add("body", masonry(square(4.2, 4.2, 4), [(0, 1.06), (.8, 1.0), (6.5 + UP, .80)], STONE, 13, .16, 3, .07))
    for k, (x, h, a) in enumerate(((-1.2, 1.6, 0), (1.5, 3.0, 0), (-1.4, 4.6, 0), (1.2, 6.2, 0), (.9, 8.2, 0), (-.8, 10.2, 0), (-.6, 2.2, 90), (.8, 4.0, 90), (-.9, 7.2, 90), (.7, 9.8, 90), (.5, 2.6, -90), (-.7, 4.4, -90), (.9, 7.9, -90), (.4, 2.0, 180), (-.8, 3.9, 180), (.7, 6.8, 180))):
        low.add("body", [s.turn(z=a) for s in cobbles([(x, -wall(h) + .03, h, 0)], .62, .36, shade(STONE, .15), 5 + k)])
    low.add("body", block(4.9, 4.9, .5, BASE, .14, base=True))
    # the room with the clock
    b.add("body", block(4.3, 4.3, .3, "wood", .07).move(0, 0, 6.55))
    b.add("body", walls(square(3.9, 3.9, 1), [(6.7, 1), (9.4, 1.03)], "#ffe6bd").fade("#fff3da", 2, 7, 9.4))
    for a in range(4):
        y = -1.93
        side = [strut(-1.85, 6.7, -1.9, 9.4, .24, .12), strut(1.85, 6.7, 1.9, 9.4, .24, .12), strut(-1.8, 9.25, 1.8, 9.25, .22, .10)]
        if a:
            side += [strut(-1.7, 6.8, -.5, 9.2, .18), strut(1.7, 6.8, .5, 9.2, .18)]
            b.put(Bits().put(window(.85, 1.1, "arch", "cream", (1, 1), seed=a), 0, -1.96, 7.35), turn=90 * a)
        b.add("body", [s.move(0, y, 0).turn(z=90 * a) for s in side])
    b.add("body", block(4.6, 4.6, .26, "wood", .07).move(0, 0, 9.5))
    # the face
    y, z = -2.02, 8.0
    b.add("body", sheet(disc(1.22, 24), -.10, "enamel").fade("cream_dark", 2, .4, -1.2, .6).move(0, y, z), border(disc(1.5, 24), disc(1.2, 24), .24, "brass").move(0, y, z))
    b.add("lit", sheet(disc(1.2, 24), -.108, "#ffe39a", .75).move(0, y, z))
    for i in range(12):
        big = i % 3 == 0
        b.add("body", slab([(x, p + (.82 if big else .93)) for x, p in rect(.14 if big else .08, .28 if big else .16)], .14, "red" if big else "navy").turn(y=30 * i).move(0, y, z))
    b.add("hand_h", slab([(-.07, -.18), (.07, -.18), (.09, .35), (.2, .38), (0, .72), (-.2, .38), (-.09, .35)], .05, "navy").move(0, y - .15, z))
    b.add("hand_m", slab([(-.05, -.26), (.05, -.26), (.06, .70), (.15, .74), (0, 1.08), (-.15, .74), (-.06, .70)], .05, "red").move(0, y - .21, z), slab(disc(.13, 8), .12, "brass", edge=.03).move(0, y - .20, z))
    # the belfry
    for x in (-1.75, 1.75):
        for yy in (-1.75, 1.75):
            b.add("body", beam([(x, yy, 9.6), (x, yy, 11.3)], .32, .32, "wood", up=(0, 1, 0), caps=False))
    for a in range(4):
        b.add("body", [s.turn(z=90 * a) for s in rail([(-1.6, -1.75, 9.6), (1.6, -1.75, 9.6)], "cream", .6, 5)])
        b.add("body", [beam([(s * 1.65, -1.75, 10.6), (s * 1.1, -1.75, 11.2)], .16, .16, "wood_dark", caps=False).turn(z=90 * a) for s in (-1, 1)])
    b.add("body", beam([(-1.8, 0, 11.15), (1.8, 0, 11.15)], .26, .26, "wood_dark"))
    b.add("bell", lathe([(.66, -1.15), (.62, -1.02), (.46, -.8), (.40, -.45), (.28, -.22), (.0, -.14)], "brass", seg=12).fade("brass_dark", 2, -.5, -1.15).round(60).move(0, 0, 11.1), lathe([(.0, -.5), (.42, -.7), (.58, -1.10), (.66, -1.15)], "brass_dark", seg=12).move(0, 0, 11.1), tube([(0, 0, -.1), (0, 0, -1.0)], .04, "iron_dark", seg=4, caps=False).move(0, 0, 11.1), ball(.14, "iron_dark", detail=1).move(0, 0, 10.0), beam([(0, 0, .02), (0, 0, -.2)], .16, .2, "iron_dark", up=(0, 1, 0)).move(0, 0, 11.1))
    # the roof: four slopes
    slope = lambda u, v: V(((u - .5) * 2 * (2.75 * (.04 + .96 * v)), -2.75 * (.04 + .96 * v), 13.3 - 2.15 * (1.35 * v - .35 * v * v)))
    for a in range(4):
        b.add("body", shingles(slope, 5, lambda row: row + 2, "#e2603a", seed=a, nibble=0, lip=.09).turn(z=90 * a))
        b.add("body", beam([slope(1, t) + V((0, 0, .05)) for t in (0, .5, 1.02)], .22, .16, "#a83f2c").turn(z=90 * a))
        b.add("body", weave([[slope(i, v) - V((0, 0, h)) for i in (0, 1)] for v, h in ((0, .14), (.5, .14), (1, .14), (.99, -.02))], "wood_dark", flip=True).turn(z=90 * a))
    b.add("body", lathe([(.2, 13.15), (.26, 13.3), (.10, 13.45), (.06, 13.8), (.0, 13.82)], "brass", seg=8))
    # a rooster that always knows where the wind was
    b.add("body", plate([(-.42, .05), (-.15, -.08), (.12, -.06), (.26, .12), (.42, .14), (.32, .22), (.34, .36), (.18, .36), (.05, .14), (-.18, .16), (-.36, .42), (-.5, .3)], .05, "brass").move(0, 0, 13.86), tube([(-.4, 0, 13.6), (.4, 0, 13.6)], .03, "iron_dark", seg=4))
    tent = lambda u, v: along(square(2, 2, 3), u) * 2.75 * (.04 + .96 * v) + V((0, 0, slope(.5, v).z))
    b.add("snow", blanket(tent, 12, 4, .36, v=(.02, .96), wrap=True, seed=3, lumps=.4))
    for a in range(4):
        b.add("snow", drift(4.4, .4, .2, 6, a).move(0, -2.17, 9.6).turn(z=90 * a), drift(3.9, .34, .16, 6, a + 5).move(0, -2.08, 6.68).turn(z=90 * a))
    b.add("snow", drift(2.0, .3, .2, 8, 3).move(0, y - .14, z + 1.42), icicles([(x, -2.7, 11.15) for x in (-2.2, -1.1, .4, 1.9)], .45, 5))
    b = low.put(b, 0, 0, UP)
    # the door and the windows of the stairs
    b.add("body", [s.move(0, -2.16, .45) for s in planks(1.3, 2.3, 4, "teal", hi=lambda x: 1.65 + math.sqrt(max(0, .65 ** 2 - x * x)), seed=3)])
    b.add("body", border(inset(arch(1.32, 2.3), -.22), arch(1.32, 2.3), .24, BASE, speckle=.14, bed=.2).move(0, -2.16, .45), ball(.08, "brass", detail=1).move(.42, -2.34, 1.5))
    b.add("body", block(2.0, 1.0, .25, STONE, .06, base=True).move(0, -2.8, 0), block(1.7, .6, .22, STONE, .06, base=True).move(0, -2.6, .24))
    b.put(window(.55, .95, "arch", "cream", (0, 1), bed=.2), 0, -wall(4.9) + .02, 4.5)
    b.put(window(.55, .95, "arch", "cream", (0, 1), bed=.2), .1, -wall(7.9) + .02, 7.4)
    for a, zz in ((90, 1.7), (90, 5.2), (180, 3.0), (180, 7.0), (270, 3.4)):
        b.put(Bits().put(window(.55, .95, "arch", "cream", (0, 1), bed=.2), 0, -wall(zz + .4) + .02, zz), turn=a)
    lean = lambda p: V((p.x + .26 * math.sin(p.z * .22), p.y, p.z)) * .94
    at = {"hand_h": (0, y - .15, z + UP), "hand_m": (0, y - .21, z + UP), "bell": (0, 0, 11.1 + UP), "snow": (0, 0, 10 + UP), "lit": (0, 0, 8)}
    return b.warp(lean).model("body", "hand_h", "hand_m", "bell", "snow", "lit", at={k: lean(V(p)) for k, p in at.items()}, ao=.45, ao_reach=.9)


def railing_ring(r, z, spans, color="cream", h=.75, posts=3, top="wood_light"):
    """Railings along a circle. spans: [(from, to) in degrees from the front]."""
    at = lambda a: V((r * math.sin(math.radians(a)), -r * math.cos(math.radians(a)), z))
    return [rail([at(a), at(b)], color, h, posts, .06, top) for a, b in spans]


def windmill():
    """Plump, whitewashed, with patchwork sails."""
    b = Bits()
    UP = 3.0        # tall enough for the sails to turn above the deepest snow
    hub = V((0, -2.45, 8.9 + UP))
    b.add("body", masonry(circle(2.45, 18), [(0, 1.06), (.5, 1.0), (1.9, .95)], STONE, 4, .16, 3, .06))
    shell = [(1.88, 2.36), (3.0, 2.2), (5.0, 1.9), (7.4, 1.72), (8.8 + UP, 1.5), (9.3 + UP, 1.45)]
    r_at = lambda z: next(a[1] + (c[1] - a[1]) * (z - a[0]) / (c[0] - a[0]) for a, c in zip(shell, shell[1:]) if z <= c[0])
    b.add("body", walls(circle(1, 18), shell, "#fff3df").fade("#f7d9ae", 2, 5.5, 1.9))
    for z in (5.6, 9.1 + UP):
        b.add("body", lathe([(r_at(z - .12) - .02, z - .12), (r_at(z) + .07, z - .08), (r_at(z) + .05, z + .08), (r_at(z + .1) - .02, z + .12)], "wood", seg=18))
    spots = [(a, z) for a, z in ((-38, 4.3), (62, 6.9), (-120, 7.4), (24, 7.6), (-70, 10.2), (50, 10.6))]
    for i, (a, z) in enumerate(spots):
        b.add("body", [s.move(0, -r_at(z) + .03, 0).turn(z=a) for s in bricks(0, z, 4, "terracotta", i)])
    # the gallery
    z = 3.15
    b.add("body", lathe([(2.1, z - .12), (3.05, z - .12), (3.12, z - .06), (3.12, z + .04), (3.05, z + .06), (2.1, z + .06)], "wood_light", seg=18).speckle(.07, 2))
    for i in range(6):
        b.add("body", beam([(0, -2.2, z - 1.1), (0, -2.95, z - .14)], .14, .16, "wood_dark").turn(z=30 + 60 * i))
    b.add("body", railing_ring(3.0, z + .05, [(45 * i + 22.5, 45 * i + 67.5) for i in range(8)], "cream", .7, 2))
    b.add("snow", lathe([(3.12, z + .02), (3.1, z + .17), (2.7, z + .25), (2.1, z + .27)], SNOW, seg=14).fade(SNOW_LOW, 2, z + .2, z + .05).rough(.07, 1.5, 4).round())
    # the cap: an upturned boat with shingles
    cap = spun([(.02, 11.35 + UP), (.75, 11.2 + UP), (1.4, 10.65 + UP), (1.75, 9.9 + UP), (1.85, 9.25 + UP)])
    b.add("body", shingles(cap, 5, lambda row: (6, 8, 10, 11, 12)[row], "teal", wrap=True, seed=4, lip=.1), lathe([(1.4, 9.3), (1.8, 9.2), (1.84, 9.36)], "teal_dark", seg=16).move(0, 0, UP), lathe([(.16, 11.3), (.2, 11.42), (.07, 11.52), (.13, 11.66), (.0, 11.8)], "brass", seg=8).move(0, 0, UP))
    b.add("snow", blanket(cap, 14, 4, .34, v=(0, .94), wrap=True, seed=6, lumps=.35), icicles([cap(u, 1) for u in (.06, .2, .32, .55, .8, .93)], .4, 2))
    b.add("body", block(1.0, 1.0, .9, "wood", .1).move(0, -1.55, hub.z + .05), rod(.2, 1.9, "wood_dark", seg=8).turn(x=90).move(0, -.5, hub.z))
    # sails, each with its own cloth
    cloth = (("red", "cream", "sun"), ("cream", "teal", "orange"), ("sun", "red", "cream"), ("teal", "cream", "pink"))
    for k in range(4):
        s = [beam([(0, 0, .1), (0, 0, 3.95)], .18, .16, "wood", up=(0, 1, 0)), beam([(1.16, .06, .85), (1.16, .06, 3.75)], .09, .08, "wood_light", up=(0, 1, 0))]
        s += [beam([(0, .05, h), (1.16, .05, h)], .08, .08, "wood_light", caps=False) for h in (.9, 1.85, 2.8, 3.72)]
        for i, c in enumerate(cloth[k]):
            # the wind fills the cloth
            rows = [[(x, .06 + (.16 if j == 1 else 0), .93 + .95 * i + .88 * t) for x in (.08, 1.14)] for j, t in enumerate((1, .5, 0))]
            s += [weave(rows, c).round(), weave([[(x, y + .012, h) for x, y, h in row] for row in rows], shade(c, -.12), flip=True).round()]
            if (i + k) % 2:
                s.append(sheet([(x + .6, h + 1.38 + .95 * i) for x, h in star(5, .27, .13)], .035, shade(c, .55) if c != "cream" else "red"))
        for x in s:
            x.ao = .5
        b.add("sails", [x.scale(1.24, 1, 1.24).turn(y=90 * k + 12).move(*hub) for x in s])
    b.add("sails", lathe([(.34, -.15), (.36, .05), (.28, .2), (.12, .3), (0, .32)], "brass", seg=10).turn(x=90).move(*hub))
    # door and windows
    b.add("body", [s.move(0, -2.36, .3) for s in planks(1.15, 2.0, 4, "red", hi=lambda x: 1.42 + math.sqrt(max(0, .575 ** 2 - x * x)), seed=3, depth=.16)])
    b.add("body", border(inset(arch(1.17, 2.0), -.2), arch(1.17, 2.0), .3, "#cbbdb0", speckle=.14, bed=.35).move(0, -2.36, .3), ball(.07, "brass", detail=1).move(.36, -2.58, 1.2), block(1.7, .8, .28, STONE, .06, base=True).move(0, -2.9, 0))
    for a, z_, w_ in ((0, 4.1, .75), (80, 6.2, .7), (180, 4.0, .8), (-60, 6.6, .7), (-85, 2.0, .7), (-42, 10.1, .7), (48, 9.0, .7), (150, 9.6, .7)):
        b.put(Bits().put(window(w_, w_ * 1.3, "arch", "cream", (1, 1), bed=.3, seed=a), 0, -r_at(z_ + .3) - .03, z_), turn=a)
    return b.model("body", "sails", "snow", "lit", at={"sails": hub, "snow": (0, 0, 6), "lit": (0, 0, 5)}, ao=.45, ao_reach=.8)


def bandstand():
    """The round pavilion in the park. The bass drum was too heavy to take home."""
    b = Bits()
    n, r, floor = 8, 2.8, .5
    at = lambda a, r_, z: V((r_ * math.sin(math.radians(a)), -r_ * math.cos(math.radians(a)), z))
    b.add("body", masonry(circle(2.95, 24), [(0, 1.03), (.38, 1)], STONE, 2, .15, 3, .04), lathe([(2.92, .36), (3.06, .38), (3.06, .48), (2.98, floor), (2.2, floor - .004)], "wood_light", seg=24))
    edge = 2.72
    for i in range(8):      # floorboards
        y0, y1 = -edge + 2 * edge * i / 8, -edge + 2 * edge * (i + 1) / 8
        x0, x1 = (max(.6, math.sqrt(max(0, edge ** 2 - y ** 2))) for y in (y0, y1))
        b.add("body", face(((-x0, y0, floor), (x0, y0, floor), (x1, y1, floor), (-x1, y1, floor)), shade("wood_light", (-.08, .1, -.02, .16)[i % 4])))
    for i, (y, h) in enumerate(((-3.2, .34), (-3.55, .17))):
        b.add("body", block(1.9 + .3 * i, .5, h, STONE, .05, base=True).move(0, y, 0))
    angles = [22.5 + 45 * i for i in range(n)]
    for a in angles:
        b.add("body", lathe([(.17, 0), (.17, .3), (.1, .42), (.085, 2.2), (.17, 2.4), (.17, 2.55)], "cream", seg=6).paint("red", where=lambda c, _: c.z < .3).move(*at(a, r - .12, floor)))
        for s in (-1, 1):
            b.add("body", beam([at(a, r - .12, 2.55), at(a + s * 6, r - .1, 2.85), at(a + s * 12, r - .14, 3.0)], .07, .08, "cream", caps=False))
    b.add("body", railing_ring(r - .12, floor, [(a, a + 45) for a in angles[:-1]], "cream", .75, 4, "red"))
    # the roof: striped like a sweet
    dome = spun([(.12, 5.15), (.75, 4.9), (1.75, 4.4), (2.6, 3.65), (3.25, 2.95)])
    rows = [[dome(j / 32, v) for j in range(32)] for v in (0, .25, .5, .75, 1)]
    roof = weave(rows, "red", wrap=True)
    roof.paint("cream", where=lambda c, _: int(((math.degrees(math.atan2(c.x, -c.y)) + 360) % 360) / 22.5) % 2)
    roof.fade(shade("red", -.1), 2, 3.4, 2.9, .25)
    b.add("body", roof.round(40))
    hem = [[dome(j / 32, 1) * k + V((0, 0, h if j % 2 else h * .35)) for j in range(32)] for k, h in ((1, .02), (1, -.34), (.97, .02))]
    b.add("body", weave(hem, "teal", wrap=True).fade(shade("teal", .25), 2, 2.95, 2.6))
    b.add("body", weave([[dome(j / 16, v) - V((0, 0, .06)) for j in range(16)] for v in (0, .5, 1)], "#f2c98f", wrap=True, flip=True).fade("wood", 2, 3.6, 5), lathe([(2.55, 2.88), (2.75, 2.88), (2.75, 3.08), (2.55, 3.08)], "wood_light", seg=16))
    b.add("body", lathe([(.3, 5.0), (.34, 5.12), (.14, 5.22), (.1, 5.34), (.22, 5.5), (.2, 5.66), (.05, 5.8), (.0, 6.1)], "brass", seg=10))
    # a pennant on a tall pole: the one thing here that no winter can bury
    b.add("body", tube([(0, 0, 5.7), (0, 0, 9.1)], .06, "cream", seg=6), ball(.16, "brass", detail=1).move(0, 0, 9.15), weave([[(.04 + 1.9 * t, .10 * math.sin(t * 6), 8.95 - .42 * t - (1 - t) * .9 * k) for t in (0, .25, .5, .75, 1)] for k in (0, 1)], "red").round(), weave([[(.04 + 1.9 * t, .10 * math.sin(t * 6) + .01, 8.95 - .42 * t - (1 - t) * .9 * k) for t in (0, .25, .5, .75, 1)] for k in (0, 1)], "red_dark", flip=True).round())
    b.add("snow", blanket(dome, 18, 4, .32, v=(.03, .95), wrap=True, seed=4, lumps=.35), icicles([dome(u, 1) - V((0, 0, .1)) for u in (.05, .17, .31, .48, .66, .82, .93)], .4, 4))
    for a, b_ in [(a, a + 45) for a in angles[:-1]]:
        b.add("snow", snow_on([at(a + 3, r - .12, 1.31).lerp(at(b_ - 3, r - .12, 1.31), t) for t in (0, .5, 1)], .09, int(a), 4))
    b.add("snow", drift(1.8, .42, .14, 7, 3).move(0, -3.22, .32), drift(2.1, .4, .14, 7, 4).move(0, -3.58, .15))
    # a string of lamps
    for i in range(n):
        for k in (.33, .67):
            p = at(angles[i], 2.62, 2.8).lerp(at(angles[i] + 45, 2.62, 2.8), k) - V((0, 0, .3 * math.sin(math.pi * k)))
            c = ("sun", "red", "teal")[(i * 2 + int(k * 2)) % 3]
            b.add("body", bulb(.08, shade(c, -.25)).move(*p))
            b.add("lit", bulb(.1, shade(c, .35), .9).move(*p))
    # the drum
    d = Bits(body=[rod(.62, .55, "teal", seg=12), lathe([(.6, .0), (.68, -.02), (.68, .08), (.6, .1)], "brass", seg=12), lathe([(.6, .45), (.68, .47), (.68, .57), (.6, .55)], "brass", seg=12), sheet(disc(.58, 12), 0, "enamel").turn(x=-90).move(0, 0, .56), sheet(star(5, .3, .15), 0, "red").turn(x=-90).move(0, 0, .57)])
    b.put(Bits().put(d, tip=90), .9, .9, floor + .66, -20)
    b.add("body", block(.5, .16, .16, "wood_dark", .03).turn(z=-20).move(1.0, .65, floor + .08), tube([(.35, .25, floor + .05), (.95, .1, floor + .08)], .035, "wood", seg=5), ball(.11, "cream", detail=1).move(.3, .26, floor + .12))
    return b.model("body", "snow", "lit", at={"snow": (0, 0, 2.9), "lit": (0, 0, 2.7)}, ao=.45, ao_reach=.7)


def vault(profile, length):
    """A roof from a curve [(half width, height), ...], top first, with its ridge along X."""
    curve = spun(profile)

    def f(u, v):
        p = curve(0, abs(v))
        return V(((u - .5) * length, math.copysign(p.y, -v), p.z))
    return f


def leaf(length, width, color, droop=.5):
    """A long leaf that bows over towards -Y. Two-sided."""
    rows = [[(-width * w, -length * y, length * z) for w in (-1, 1)] for w, y, z in ((.14, 0, 0), (.5, .28, .55), (.30, .62, .68 + .25 * (1 - droop)), (.0, 1, .5 - .5 * droop + .25 * (1 - droop)))]
    return [weave(rows, color, flip=f).fade(shade(color, -.3), 1, -.1 * length, 0).move(z=.006 * f).round() for f in (False, True)]


def tuft(n, size, width, colors, seed=0, spread=360, tilt=(5, 40)):
    """A bunch of long leaves."""
    r = random.Random(seed)
    out = []
    for i in range(n):
        a, t, l = (i + r.uniform(-.3, .3)) / n * spread - spread / 2, r.uniform(*tilt), size * r.uniform(.75, 1.15)
        out += [x.turn(x=-t * .4).turn(z=a) for x in leaf(l, width * size, colors[i % len(colors)])]
    return out


def greenhouse():
    """Curved iron and glass. The plants took over long ago and have opened two of the windows themselves."""
    b = Bits()
    r = random.Random(4)
    base, length, bays, iron, glass = .75, 6.0, 5, "#eefcf5", "#c8f4e6"
    half = [(0, 3.72), (.84, 3.5), (1.55, 3.06), (2.02, 2.35), (2.16, 1.63), (2.1, base)]
    line = [(-x, z) for x, z in half[::-1]] + half[1:]      # over the top, from left to right
    y0 = -length / 2

    def pane(points):
        s = face(points, shade(glass, r.uniform(-.05, .4)), .12).fade(mix("#6fc7a0", "leaf", r.uniform(0, .5)), 2, base + 1.7, base - .2)
        s.ao = .3
        return s
    for k in range(bays):
        a, c = y0 + length * k / bays, y0 + length * (k + 1) / bays
        for j, (p, q) in enumerate(zip(line, line[1:])):
            if (k, j) not in ((1, 2), (3, 7)):
                b.add("body", pane([(p[0], a, p[1]), (q[0], a, q[1]), (q[0], c, q[1]), (p[0], c, p[1])]))
                continue
            # this one is open: a flap that swings up around its upper edge
            s = 1 if p[0] > 0 else -1
            hi = max(p, q, key=lambda t: t[1])
            rows = [[(s * x, y, z) for y in (a + .07, c - .07)] for x, z in ((abs(hi[0]) + .78, hi[1] - .12), (abs(hi[0]), hi[1] + .04))]
            b.add("body", [weave(rows, glass, .12, flip=f) for f in (False, True)], beam([rows[0][0], rows[0][1]], .09, .09, iron))
            b.add("body", [x.turn(z=90 * s).move(s * 1.62, (a + c) / 2, 2.5) for x in tuft(9, 1.2, .15, ("leaf", "leaf_light", "leaf_dark"), k, 190, (0, 70))])
            b.add("body", [bloom(.24, "red" if s < 0 else "sun", "orange", 6, .35).turn(x=55, z=90 * s + 25 * i).move(s * (2.35 + .12 * i), (a + c) / 2 + .35 * i, 3.0 - .12 * abs(i)) for i in (-1, 0, 1)])
    b.add("body", weave([[(x * .97, y, z - .04) for x, z in line] for y in (y0, -y0)], "#3f8a63", flip=True).fade("#a9e0c8", 2, 1.5, 3.5))
    # iron ribs and rails
    for k in range(bays + 1):
        y, w, h = y0 + length * k / bays, *((.10, .12) if k in (0, bays) else (.05, .07))
        out = inset([(x, -z) for x, z in line] + [(0, -base)], -h)[:-1]
        b.add("body", weave([[(x, y - w, z), (X, y - w, -Z), (X, y + w, -Z), (x, y + w, z)] for (x, z), (X, Z) in zip(line, out)], iron))
    for x, z in (line[1], line[3], line[7], line[9]):
        b.add("body", beam([(x * 1.01, y0, z + .01), (x * 1.01, -y0, z + .01)], .09, .09, iron, caps=False))
    b.add("body", beam([(0, y0 - .12, 3.80), (0, -y0 + .12, 3.80)], .2, .18, iron))
    for k in range(9):
        b.add("body", [sheet([(-.2, 0), (.2, 0), (.06, .15), (0, .42), (-.06, .15)], -.01, "teal").turn(z=t).move(0, y0 + length * (k + .5) / 9, 3.88) for t in (90, -90)])
    for s in (-1, 1):
        b.add("body", ball(.17, "teal", detail=1).move(0, s * (length / 2 + .02), 4.0))
    # the brick base
    b.add("body", masonry(square(4.5, length + .3, 6), [(0, 1.02), (.62, 1)], "brick", 3, .16, 4, .04), walls(square(4.65, length + .45, 1), [(.6, 1), (.78, 1)], STONE, end=True))
    # front and back: a fan of glass
    for turn in (0, 180):
        e = Bits()
        for p, q in zip(line, line[1:]):
            e.add("body", pane([(p[0], 0, p[1]), (0, 0, 2.3), (q[0], 0, q[1])]))
        e.add("body", pane([(-2.1, 0, base), (2.1, 0, base), (0, 0, 2.3)]))
        e.add("body", strut(-2.1, 2.3, 2.1, 2.3, .12, .1, iron), [strut(0, 2.3, x, z, .07, .08, iron) for x, z in (line[3], line[4], line[6], line[7])], [strut(x, base, x, 2.3, .08, .09, iron) for x in (-1.45, 1.45)], slab(disc(.2, 8, 2.3), .14, "teal", edge=.04))
        b.put(e, 0, (y0 - .09) * (1 if turn == 0 else -1), 0, turn)
    # leaves press against the glass from inside
    for s in (-1, 1):
        for i in range(9):
            q = [(x * r.uniform(.8, 1.3), z * r.uniform(.7, 1.3)) for x, z in ((0, 0), (.22, .35), (.16, .7), (0, 1.0), (-.18, .6), (-.2, .3))]
            b.add("body", sheet(q, 0, mix("leaf_dark" if i % 2 else "leaf", glass, .3)).turn(y=r.uniform(-25, 25), x=4).turn(z=90 * s).move(s * 2.135, y0 + .4 + .65 * i, base + .05))
    # the door stands open
    b.add("body", border(inset(rect(1.45, 2.2), -.14), rect(1.45, 2.2), .24, iron).move(0, y0 - .09, .1), sheet(rect(1.45, 2.2), -.09, "#2f6b4d").fade("#17443a", 2, .9, 0).move(0, y0 - .18, .1))
    hole = [(x * .74, .62 + z * .64) for x, z in rect(1.4, 2.1)]
    door = Bits(body=[border(rect(1.4, 2.1), hole, .08, "teal"), sheet(hole, -.03, glass, .12), sheet(rect(1.4, 2.1), 0, "teal_dark").turn(z=180), slab([(x, .1 + z) for x, z in rect(1.0, .4)], .1, "teal_dark"), ball(.06, "brass", detail=1).move(-.55, -.12, 1.0)])
    b.put(Bits().put(door, -.7), .75, y0 - .26, .1, 105)
    b.add("body", block(2.0, .9, .12, STONE, .04, base=True).move(0, y0 - .65, 0))
    b.add("body", [x.move(-.25, y0 - .1, .1) for x in tuft(6, 1.1, .16, ("leaf_light", "leaf", "leaf_dark"), 5, 120, (0, 50))])
    b.add("body", [bloom(.17, c, "sun", 5).turn(x=60, z=a).move(x, y0 - .62, z) for x, z, a, c in ((-.5, .95, -20, "orange"), (-.1, 1.15, 5, "pink"), (.25, .8, 20, "orange"))])
    for x, k in ((1.65, 1), (-1.6, .85)):
        b.add("body", lathe([(.2, 0), (.28, .38), (.33, .4), (.33, .5), (.2, .48)], "terracotta", seg=8).scale(k).move(x, y0 - .7, 0), blob(.4 * k, "leaf", (x, y0 - .7, .78 * k), (1, 1, 1.05), 2, .2, 3).fade("leaf_light", 2, .6, 1.1))
        b.add("body", [bloom(.14, "pink", "sun", 5).turn(x=40 + 15 * i, z=-50 + i * 50).move(x + (i - 1) * .22, y0 - .98, .88 * k) for i in range(3)])
        b.add("snow", drift(.7 * k, .7 * k, .2, 7, 3).move(x, y0 - .7, 1.05 * k))
    b.add("snow", blanket(quarter(vault(half, length + .2)), 5, 7, .3, v=(-.62, .62), seed=4), drift(2.2, .3, .16, 7, 2).move(0, y0 - .18, 2.42))
    b.add("lit", [bulb(.13, LAMP, 1).move(x, y0 - .22, 2.62) for x in (-.6, 0, .6)])
    return b.model("body", "snow", "lit", at={"snow": (0, 0, 1.6), "lit": (0, 0, 2)}, ao=.4, ao_reach=.6)


def barn():
    """Red, round-shouldered and full of hay."""
    b = Bits()
    w, d = 6.6, 7.6
    f = quarter(vault([(0, 6.75), (1.15, 6.4), (2.3, 5.5), (3.15, 4.2), (4.0, 3.2)], d + 1.2))
    red, trim = "#e04a35", "cream"
    sides = walls(square(w, d, 8), [(.35, 1), (4.0, 1.0)], red)
    for i, face in enumerate(sides.bm.faces):
        for l in face.loops:
            l[sides.col] = (*shade(red, random.Random(i).uniform(-.16, .1) - (.16 if l.vert.co.z < 1 else 0)), 0)
    b.add("body", sides, masonry(square(w + .3, d + .3, 6), [(0, 1.02), (.45, 1)], STONE, 2, .16, 4, .07, end=True))
    n = 10
    for s in (-1, 1):       # the boards of both gables go up to the roof
        top = [next(f(.5, v / 100).z for v in range(0, 101) if f(.5, v / 100).x >= abs(x)) - .07 for x in [w * (i / n - .5) * .995 for i in range(n + 1)]]
        for i in range(n):
            x0, x1 = w * (i / n - .5), w * ((i + 1) / n - .5)
            b.add("body", sheet([(x0, 3.95), (x1, 3.95), (x1, max(3.97, top[i + 1])), (x0, max(3.97, top[i]))], 0, shade(red, random.Random(i + 40 * s).uniform(-.14, .12))).move(0, -d / 2, 0).turn(z=0 if s < 0 else 180))
    for x in b.nodes["body"]:
        x.ao = min(x.ao, .35)
    roof = "#6474a3"
    b.add("body", shingles(f, 6, 6, roof, seed=1, nibble=0, lip=.1), shingles(f, 6, 6, roof, -1, seed=2, nibble=0, lip=.1), soffit(f, nv=8), ridge(f, 6, shade(roof, -.25), .17), bargeboard(f, 0, trim, 4, .18, .32), bargeboard(f, 1, trim, 4, .18, .32))
    b.add("snow", blanket(f, 6, 9, .36, u=(.01, .99), v=(-.97, .97), seed=3), icicles([f(u, s) for u, s in ((.06, 1), (.22, 1), (.5, 1), (.9, 1), (.1, -1), (.4, -1), (.7, -1))], .4, 6))
    # trim
    y = -d / 2
    b.add("body", [slab([(x + p, .4 + z) for p, z in rect(.26, 3.7)], .10, trim).move(0, y, 0).turn(z=t) for t in (0, 180) for x in (-w / 2 + .1, w / 2 - .1)], strut(-w / 2, 4.0, w / 2, 4.0, .24, .12, trim).move(0, y, 0), strut(-w / 2, 4.0, w / 2, 4.0, .24, .12, trim).move(0, y, 0).turn(z=180))
    # big doors; one is a little open
    def leaf_door():
        q = Bits(body=planks(1.55, 2.75, 4, "#c93a2c", depth=.08, seed=5))
        q.add("body", border(rect(1.55, 2.75), inset(rect(1.55, 2.75), .17), .14, trim), strut(-.62, .25, .62, 2.5, .17, .13, trim), strut(-.62, 2.5, .62, .25, .17, .13, trim), sheet(rect(1.55, 2.75), 0, "red_dark").turn(z=180))
        return q
    b.add("body", border(inset(rect(3.3, 2.95), -.2), rect(3.3, 2.95), .16, trim).move(0, y, .35), sheet(rect(3.3, 2.95), -.02, "#4a2330").move(0, y, .35))
    b.put(Bits().put(leaf_door(), .78), -1.62, y - .08, .42, 0).put(Bits().put(leaf_door(), -.78), 1.62, y - .1, .42, 32)
    b.add("lit", sheet(rect(1.4, 2.6), -.03, "#ffb84a", 1).fade("#e8632c", 2, 3, .5).move(.85, y, .45))
    # the hayloft
    b.add("body", border(inset(arch(1.5, 1.45, .5), -.15), arch(1.5, 1.45, .5), .18, trim).move(0, y, 4.35), sheet(arch(1.5, 1.45, .5), -.03, "#5a2f2c").move(0, y, 4.35))
    b.add("lit", sheet(arch(1.5, 1.45, .5), -.04, LAMP, 1).move(0, y, 4.35))
    straw = "#f0c04d"
    b.add("body", [blob(.46, straw, (x, y - .1, 4.55 + h), (1.1, .7, .8), 1, .3, i).speckle(.12, i).flat() for i, (x, h) in enumerate(((-.42, .02), (.38, .0), (0, .28)))])
    b.add("body", [rod(.035, .5, shade(straw, .2), seg=3, top=0).turn(x=x, y=a).move(a * .012, y - .3, 4.5) for a, x in ((-50, 70), (-20, 95), (15, 80), (45, 100))])
    b.add("body", beam([(0, y + .2, 6.0), (0, y - 1.35, 6.06)], .2, .22, "wood_dark"), tube([(0, y - 1.2, 5.98), (0, y - 1.2, 4.1)], .03, "cream_dark", seg=4, caps=False), rod(.16, .12, "iron_dark", seg=8, base=False).turn(y=90).move(0, y - 1.2, 5.8), tube([(0, y - 1.2, 4.1), (.16, y - 1.2, 3.95), (.1, y - 1.2, 3.78), (-.1, y - 1.2, 3.8)], .045, "iron", seg=5))
    # sides and back
    for t, xs in ((90, (-2.1, 0, 2.1)), (-90, (-1.6, 1.6))):
        for x in xs:
            b.put(Bits().put(window(.85, .85, "rect", trim, (1, 1), seed=int(x * 5 + t)), x, -w / 2, 1.6), turn=t)
    b.put(Bits().put(window(1.0, 1.0, "round", trim, (1, 1), sill=False), 0, y, 4.5), turn=180)
    b.put(Bits().put(window(1.0, 1.0, "rect", trim, (1, 1), seed=2), 0, y, 1.7), turn=180)
    # hay and a pitchfork by the door
    b.add("body", [x.move(-2.65, y - .55, 0) for x in hay_bale()], tube([(-2.2, y - .75, 0), (-2.35, y - .12, 1.7)], .035, "wood_light", seg=5))
    b.add("snow", drift(1.15, .8, .18, 8, 4).move(-2.65, y - .55, .66))
    # a small turret with a tiny roof of its own
    b.add("body", walls(square(1.05, 1.05, 1), [(6.3, 1), (7.35, 1)], trim), [x.turn(z=t) for t in (0, 90, 180, 270) for x in (slab([(p, 6.85 + z) for p, z in rect(.55, .42)], .04, PANE).move(0, -.525, 0),)])
    b.add("body", lathe([(1.0, 7.28), (1.02, 7.36), (.45, 7.85), (.1, 8.3), (.0, 8.35)], roof, seg=4, smooth=20).turn(z=45), ball(.11, "brass", detail=1).move(0, 0, 8.4))
    b.add("snow", lathe([(.98, 7.36), (1.0, 7.5), (.55, 7.98), (.14, 8.42), (0, 8.5)], SNOW, seg=8).turn(z=22).round().fade(SNOW_LOW, 2, 7.6, 7.35))
    return b.warp(crook(7, .1, .04, .03, 1)).model("body", "snow", "lit", at={"snow": (0, 0, 4), "lit": (0, 0, 2)}, ao=.45, ao_reach=.8)


def hay_bale(x=1.1, y=.7, z=.65):
    s = block(x, y, z, "#eebd4c", .08, base=True).rough(.04, 4, 2).speckle(.08, 3)
    return [s] + [box(.07, y + .04, z + .03, "red", base=True).move(p, 0, 0) for p in (-x * .25, x * .25)]


# ---- trees and bushes -------------------------------------------------------------------------------------------------

def dapple(shape, amount=.08, size=1.5, seed=0):
    """Soft lighter and darker spots, corner by corner, where speckle() would show the facets."""
    for f in shape.bm.faces:
        for l in f.loops:
            k = 1 + amount * 2 * noise.noise(l.vert.co * size + V((seed, 0, 0)))
            o = l[shape.col]
            l[shape.col] = (*(min(1, v * k) for v in o[:3]), o[3])
    return shape


def stick_on(shape, p, n, turn=0):
    """Lays a flat thing (drawn to be seen from the front) on a surface at p with the outward direction n."""
    shape.turn(y=turn)
    q = (-V(n)).to_track_quat("Y", "Z").to_matrix()
    bmesh.ops.rotate(shape.bm, matrix=q, verts=shape.bm.verts, cent=(0, 0, 0))
    return shape.move(*p)


def clump(balls, color, seed=0, detail=2, low=-.34, high=.3, wild=.16, middle=None, soft=.45, dabs=16, dab=None):
    """Leaves: balls [(x, y, z, r), ...] that melt together. What is hidden inside another ball is left out. Dark below, light above, with a few single leaves (dabs) on top."""
    r_ = random.Random(seed)
    z0, z1 = min(b[2] - b[3] for b in balls), max(b[2] + b[3] for b in balls)
    middle = V(middle or tuple(sum(b[k] for b in balls) / len(balls) for k in range(3))) - V((0, 0, .3 * (z1 - z0)))
    out, skins = [], []
    for i, (x, y, z, r) in enumerate(balls):
        s = blob(r, color, (x, y, z), (1, 1, .92), detail, wild, seed + i)
        s.fade(shade(color, high), 2, z - r * .1, z + r * .9, .7).fade(shade(color, low), 2, z + r * .1, z - r, .8)
        s.fade(shade(color, low), 2, z0 + (z1 - z0) * .5, z0, .5)
        inside = [f for f in s.bm.faces if any(j != i and all((v.co - V(q[:3])).length < q[3] * .86 for v in f.verts) for j, q in enumerate(balls))]
        bmesh.ops.delete(s.bm, geom=inside, context="FACES")
        skins.append(BVHTree.FromBMesh(s.bm))
        out.append(fluffy(dapple(s, .10, 1.6, seed + i), middle, soft))
    for i in range(dabs):
        z, a = 1 - 1.5 * (i + .5) / dabs, i * 2.39996
        d = V((math.cos(a) * math.sqrt(1 - z * z), math.sin(a) * math.sqrt(1 - z * z), z))
        o, far = middle + V((0, 0, .3 * (z1 - z0))), None
        for skin in skins:
            hit = skin.ray_cast(o + d * 20, -d)
            if hit[0] is not None and (far is None or hit[3] < far[3]):
                far = hit
        if far:
            k = balls[0][3] * r_.uniform(.09, .15)
            s = sheet([(0, 0), (k * .6, k * .9), (0, k * 2.1), (-k * .6, k * .9)], 0, dab or shade(color, r_.uniform(.12, .34) if z > -.1 else r_.uniform(-.1, .12)))
            out.append(fluffy(stick_on(s, far[0] + far[1] * .02 * balls[0][3], far[1], r_.uniform(150, 210)), middle, soft))
    return out


def boughs(trunk, radii, arms, color="wood_dark", bark="wood", seg=6, roots=4, seed=0):
    """A bare tree: the trunk, its roots, and arms [(start on the trunk 0..1, angle, reach, rise, twigs), ...]. Returns shapes, tips and the lines of the arms."""
    r = random.Random(seed)
    path = [V(p) for p in trunk]
    h = path[-1].z
    body = tube([*path, path[-1] + V((0, 0, radii[-1]))], [*radii, .01], bark, seg=seg, caps=False).round(80)
    body.fade(color, 2, h * .5, 0, .7).rough(.05, 1.5, seed)
    out, tips, lines = [body], [], []
    for i in range(roots):
        a = 2 * math.pi * (i + r.uniform(-.2, .2)) / roots
        d = V((math.cos(a), math.sin(a), 0))
        out.append(limb([d * radii[0] * .25 + V((0, 0, radii[0] * 1.25)), d * radii[0] * 1.35 + V((0, 0, .1)), d * radii[0] * 2.1 + V((0, 0, -.08))], radii[0] * .55, .04, color, 3, 0))
    for t, a, reach, rise, twigs in arms:
        k = t * (len(path) - 1)
        i = min(len(path) - 2, int(k))
        p, thick = path[i].lerp(path[i + 1], k - i), radii[i] + (radii[i + 1] - radii[i]) * (k - i)
        d = V((math.sin(math.radians(a)), -math.cos(math.radians(a)), 0))
        line = [p, p + d * reach * .45 + V((0, 0, rise * .32)), p + d * reach * .85 + V((0, 0, rise * .72)), p + d * reach + V((0, 0, rise))]
        out.append(limb(line, thick * .66, .015, bark, 4, 0).fade(color, 2, p.z + rise, p.z, .6))
        lines.append(line)
        tips.append(line[-1])
        for j in range(twigs):
            q = line[1 + j % 2].lerp(line[2 + j % 2], r.uniform(.2, .7))
            s = 1 if j % 2 else -1
            e = q + (d.cross(V((0, 0, 1))) * s * .55 + d * .35 + V((0, 0, .75))) * reach * r.uniform(.32, .5)
            out.append(tube([q, e], [thick * .28, .012], bark, seg=3, caps=False))
            tips.append(e)
    return out, tips, lines


def on_arms(lines, r=.12, seed=0):
    """Snow that sits on the boughs, thickest where they leave the trunk."""
    up = V((0, 0, r * .9))
    return [snow_on([l[0].lerp(l[1], .25) + up * 1.2, l[0].lerp(l[1], .8) + up * 1.2, l[1].lerp(l[2], .5) + up, l[2].lerp(l[3], .5) + up * .5], r * 1.1, seed + i, 4) for i, l in enumerate(lines)]


def tree(bones, crown, extras, base, snow_r=.14, saddle=True):
    shapes, tips, lines = bones
    b = Bits(trunk=shapes, crown=crown, snow=on_arms(lines, snow_r))
    b.add("crown", extras)
    if saddle:
        b.add("snow", drift(.66, .66, .24, 6, 2).move(*((lines[0][0] + lines[1][0] + lines[2][0]) / 3 + V((0, 0, .3)))))
    return b.model("trunk", "crown", "snow", at={"crown": base, "snow": base}, ao=.5, ao_reach=.8)


def tree_a():
    """The round one you would draw."""
    bones = boughs([(0, 0, -.1), (.08, 0, .9), (-.05, .05, 1.9), (.02, 0, 3.2)], [.40, .25, .22, .13],
                   [(.62, 20, 1.5, 1.5, 2), (.70, 110, 1.4, 1.4, 2), (.66, 200, 1.5, 1.3, 2), (.76, 290, 1.4, 1.5, 2), (.98, 60, .5, 1.5, 1)], seed=2)
    crown = clump([(0, 0, 4.3, 1.5), (.98, -.75, 3.65, 1.12), (-1.05, -.6, 3.75, 1.1), (.75, .95, 3.85, 1.1), (-.65, .95, 3.6, 1.05), (.1, -.15, 5.15, .92)], "leaf", 3, middle=(0, 0, 4.1))
    return tree(bones, crown, [], (0, 0, 2.4))


def apple(r=.17, color="red"):
    return ball(r, color, detail=1, squash=.92).fade("#ffb04d", 2, r * .2, r, .6)


def tree_b():
    """The apple tree."""
    bones = boughs([(0, 0, -.1), (-.12, 0, .6), (.10, .04, 1.3), (0, 0, 2.1)], [.38, .26, .24, .16],
                   [(.64, -25, 1.45, 1.15, 2), (.72, 65, 1.45, 1.2, 2), (.68, 155, 1.35, 1.0, 2), (.74, 245, 1.4, 1.25, 2), (.98, 10, .4, 1.5, 0)], "#6d4a34", "#8d6142", seed=5)
    crown = clump([(0, 0, 3.35, 1.4), (1.05, -.65, 3.0, 1.0), (-1.1, -.5, 2.95, 1.05), (.7, .95, 3.05, 1.0), (-.6, .95, 3.15, .95)], "#77bf3f", 8, middle=(0, 0, 3.1))
    fruit = [apple().move(x, y, z) for x, y, z in ((.5, -1.45, 3.15), (-.55, -1.33, 2.85), (1.55, -1.2, 2.65), (-1.75, -1.05, 3.1), (1.7, .2, 3.35), (-.2, -1.15, 3.95))] + [apple().move(.8, 1.75, 3.0)]
    return tree(bones, crown, fruit, (0, 0, 1.8))


def tree_c():
    """The cherry: one week a year it is the star of the valley."""
    bones = boughs([(0, 0, -.1), (.16, .02, .8), (-.10, 0, 1.6), (.12, .02, 2.5)], [.36, .24, .21, .13],
                   [(.60, 75, 1.9, 1.5, 2), (.64, -80, 1.9, 1.7, 2), (.74, 10, 1.5, 1.6, 2), (.78, 180, 1.5, 1.5, 2), (.98, -30, .6, 1.8, 1)], "#5e3f48", "#83595c", seed=9)
    pink = "#ffa3c4"
    crown = clump([(-.05, 0, 4.35, 1.25), (1.45, -.2, 3.75, 1.0), (-1.5, -.15, 3.9, 1.02), (.25, -1.1, 3.8, .95), (-.2, 1.15, 3.85, .95), (.45, .1, 5.1, .85)], pink, 14, low=-.16, high=.6, middle=(0, 0, 3.9), dabs=18, dab="#ffd9e6")
    petals = [bloom(.16, "#fff0f5", "#ff6f9f", 5, .25).turn(x=x, z=a).move(*p) for p, x, a in (((.3, -2.0, 4.1), 70, 10), ((-1.6, -1.1, 4.2), 60, -40), ((1.7, -1.1, 4.1), 60, 50), ((-.4, -1.1, 4.95), 45, -15), ((-.3, 2.05, 4.1), 70, 185))]
    return tree(bones, crown, petals, (0, 0, 2.2))


def willow():
    """Weeps, but only for effect."""
    bones = boughs([(0, 0, -.1), (.22, 0, 1.0), (.10, .1, 2.2), (.35, 0, 3.4)], [.50, .34, .30, .20],
                   [(.70, 40, 1.9, 1.9, 1), (.76, 130, 1.8, 1.8, 1), (.72, 220, 1.9, 1.7, 1), (.82, 310, 2.0, 1.9, 1)], "#5d4c3a", "#857052", seed=12)
    c = "#a5cf4a"
    crown = clump([(.2, 0, 5.2, 1.7), (1.2, -.6, 5.0, 1.15), (-1.0, .5, 5.1, 1.2)], c, 21, low=-.25, middle=(.2, 0, 4.4), dabs=8)
    r = random.Random(7)
    for i in range(17):
        a, R = 2 * math.pi * i / 17 + r.uniform(-.08, .08), r.uniform(2.0, 2.4) if i % 2 else r.uniform(1.5, 1.8)
        d = V((math.cos(a), math.sin(a), 0))
        z, low = 5.1 + r.uniform(-.2, .2), r.uniform(.9, 1.9)
        pts = [V((.2, 0, z)) + d * R * .62, V((.2, 0, z - .55)) + d * R * 1.02, V((.2, 0, z * .5 + low * .5 - .2)) + d * R * 1.18, V((.2, 0, low)) + d * R * 1.12]
        s = tube(pts, [.34, .36, .25, .02], shade(c, (-.12, .1, 0)[i % 3]), seg=4, caps=False).fade(shade(c, .35), 2, 3.4, 1.2, .8).fade(shade(c, -.3), 2, 3.8, 5.0, .25)
        crown.append(fluffy(s, (.2, 0, 4.2), .5))
    return tree(bones, crown, [], (.2, 0, 2.6), .17)


def pine(height, tiers, width, trunk_r, seed, color="pine", points=7, lean=.0):
    """Tiers of drooping boughs with ragged hems. The crown holds the cones, because the green never goes away."""
    r = random.Random(seed)
    b = Bits()
    b.add("trunk", tube([(0, 0, -.1), (0, 0, height * .25), (lean * .4, 0, height * .6)], [trunk_r, trunk_r * .8, trunk_r * .4], "wood_dark", seg=6, caps=False).round().fade("wood", 2, height * .2, 0))
    z0, n = height * .18, points * 2
    for k in range(tiers):
        t = k / tiers
        rad, z = width * (1 - t * .80) * r.uniform(.94, 1.06), z0 + (height - z0) * (1 - (1 - t) ** 1.12) * .93
        top = min(height, z + (height - z0) * .40) if k < tiers - 1 else height
        off, dx = r.uniform(-.06, .06), lean * (z / height) ** 1.5

        def ring(q, h, rag=0.0):
            out = []
            for j in range(n):
                a, e = 2 * math.pi * j / n, q * (1 + (rag if j % 2 else -rag))
                out.append((dx + e * math.sin(a), off - e * math.cos(a), h - (q * .10 if rag and j % 2 else 0)))
            return out
        s = weave([[(dx + lean * .05, off, top)] * n, ring(rad * .62, z + (top - z) * .34), ring(rad, z, .14), ring(rad * .45, z + rad * .16)], color, wrap=True)
        s.paint(shade(color, .03 + .12 * t)).fade(shade(color, .30 + .1 * t), 2, z + (top - z) * .3, z - .05 * rad, .75)
        s.paint(shade(color, -.42), where=lambda c, n_: n_.z < -.2)
        s.smooth = 70
        b.add("trunk", s)
        # the snow on this tier
        h = .10 * rad + .05
        cap = weave([[(dx + lean * .05, off, top + h * 1.8)] * n, ring(rad * .86, z + (top - z) * .13 + h * .6, .12), ring(rad * .84, z + (top - z) * .10 - h * .3, .12)], SNOW, wrap=True)
        b.add("snow", cap.fade(SNOW_LOW, 2, z + (top - z) * .2 + h, z + (top - z) * .1).round(100))
        if k < tiers - 1:
            for j in range(2 if k < 2 else 1):
                a = r.uniform(0, 2 * math.pi) if k else (-1.2 + 2.1 * j)
                b.add("crown", bulb(.12, "#b8743c").scale(1, 1, 1.7).fade("#e0a55c", 2, 0, -.2).scale(.75 + height * .04).move(dx + math.sin(a) * rad * .97, off - math.cos(a) * rad * .97, z - .03))
    return b.model("trunk", "crown", "snow", at={"crown": (0, 0, height * .3), "snow": (0, 0, height * .3)}, ao=.5, ao_reach=.7)


def bush(radius, color, seed, berries=None):
    b = Bits()
    r = random.Random(seed)
    for i in range(5):
        a = 2 * math.pi * i / 5 + r.uniform(-.3, .3)
        d = V((math.cos(a), math.sin(a), 0)) * radius
        b.add("body", tube([d * .12, d * .42 + V((0, 0, radius * .6)), d * .62 + V((0, 0, radius * 1.0))], [.05, .035, .01], "wood", seg=3, caps=False))
    b.add("crown", clump([(0, 0, radius * .72, radius * .8), (radius * .62, -radius * .2, radius * .5, radius * .58), (-radius * .55, radius * .12, radius * .48, radius * .56)], color, seed, 2, middle=(0, 0, 0), soft=.5, dabs=6))
    if berries:
        for i in range(6):
            a, h = i * 2.4, (.35, .75, 1.1)[i % 3]
            q = math.sqrt(max(0, 1 - (h - .6) ** 2)) * .88
            b.add("crown", ball(.075, berries, detail=1).move(math.cos(a) * radius * q * 1.1, math.sin(a) * radius * q * .85, radius * h))
    b.add("snow", drift(radius * 2.1, radius * 1.8, radius * 1.15, 8, seed).move(0, 0, radius * .09))
    return b.model("body", "crown", "snow", at={"crown": (0, 0, 0), "snow": (0, 0, radius * .5)}, ao=.45, ao_reach=.4)


# ---- plants, scattered by the thousand --------------------------------------------------------------------------------
# One node, single-sided faces, normals that point up like the lawn's: the game draws them with culling off.

def plant(*shapes):
    b = Bits(body=shapes)
    for s in b.nodes["body"]:
        if not getattr(s, "lean", None):
            fluffy(s, None, .75)
    return b.model("body", ao=0, ground=False)


def blade(h, w, lean, turn, low="#3f8f35", high="#b4e35c", at=(0, 0), bits=3):
    """A blade of grass: three triangles, or two."""
    y = lambda t: -lean * h * t * t
    pts = [(-w / 2, 0, 0), (w / 2, 0, 0), (w * .42, y(.5), h * .55), (-w * .42, y(.5), h * .55), (w * .1, y(1), h * (1 - .25 * lean))] if bits == 3 else [(-w / 2, 0, 0), (w / 2, 0, 0), (w * .5, y(.5), h * .5), (-w * .2, y(1), h * (1 - .25 * lean))]
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in pts]
    for f in ((0, 1, 2, 3), (3, 2, 4)) if bits == 3 else ((0, 1, 2), (0, 2, 3)):
        bm.faces.new([vs[i] for i in f])
    return Shape(bm, low).fade(high, 2, h * .1, h * .95).turn(z=turn).move(*at)


def grass(n, size, width, seed, high, bits=3, low="#3f8f35"):
    r = random.Random(seed)
    out = []
    for i in range(n):
        a = 360 * i / n + r.uniform(-25, 25)
        at = r.uniform(.03, .08)
        out.append(blade(size * r.uniform(.7, 1.1), width * r.uniform(.85, 1.15), r.uniform(.2, .6), a, low, shade(high, r.uniform(-.1, .15)), (math.sin(math.radians(a)) * at, -math.cos(math.radians(a)) * at), bits))
    return plant(out)


def stem(h, lean=(0, 0), color="#58a53c", r=.016):
    return tube([(0, 0, 0), (lean[0], lean[1], h)], [r * 1.3, r], color, seg=3, caps=False).fade("#3f8f35", 2, h * .5, 0)


def cup(profile, n, colors, ragged=.0):
    """A flower from rings [(radius, z), ...]; colors: one per ring. The last ring is ragged."""
    rows = []
    for i, (r, z) in enumerate(profile):
        last = i == len(profile) - 1
        rows.append([(r * math.sin(2 * math.pi * j / n), -r * math.cos(2 * math.pi * j / n), z - (ragged if last and j % 2 else 0)) for j in range(n)])
    s = weave(rows, colors[0], wrap=True, flip=True)
    for f in s.bm.faces:
        for l in f.loops:
            k = min(range(len(profile)), key=lambda i: abs(l.vert.co.z - profile[i][1]) + abs(l.vert.co.xy.length - profile[i][0]))
            l[s.col] = (*rgb(colors[k]), 0)
    return s


def flower(kind):
    """0 tulip, 1 daisy, 2 poppy, 3 bluebell, 4 buttercup, 5 crocus, 6 cornflower, 7 peony."""
    up = lambda s, x, y, z, tilt=18, turn=0: s.turn(x=tilt, z=turn).move(x, y, z)
    g = lambda h, w, l, t: blade(h, w, l, t, high="#86c94a")
    if kind == 0:
        return plant(stem(.40), g(.36, .10, .5, 70), g(.30, .09, .6, -100), cup([(.0, .37), (.115, .44), (.12, .55), (.085, .66)], 6, ["#c9283c", "#ff4b4b", "#ff6a55", "#ffc24d"], .07))
    if kind == 1:
        petals = [sheet([(0, 0), (.045, .10), (.03, .19), (-.03, .19), (-.045, .10)], 0, "#ffffff").fade("#ffe9b8", 2, .08, 0).turn(x=-74).turn(z=i * 360 / 7) for i in range(7)]
        return plant(stem(.42), g(.24, .09, .7, 40), [up(p, 0, 0, .42, 22) for p in petals], up(cup([(.07, .0), (.0, .055)], 6, ["#f59a1f", "#ffd23f"]), 0, 0, .425, 22))
    if kind == 2:
        return plant(stem(.46, (.03, 0)), g(.24, .08, .8, 100), up(cup([(.0, .0), (.10, .02), (.18, .11)], 8, ["#b3202c", "#f03a30", "#ff6f42"], .035), .03, 0, .45, 24), up(cup([(.05, .025), (.0, .07)], 5, ["#2b1b2c", "#4a3550"]), .03, 0, .45, 24))
    if kind == 3:
        bells = [weave([[(0, 0, 0)] * 5, [(.062 * math.sin(a), -.062 * math.cos(a), -.13) for a in [math.radians(72 * j) for j in range(5)]]], "#4456d8", wrap=True).fade("#9fb0ff", 2, -.02, -.13).scale(k).turn(x=t).move(0, y, z) for y, z, k, t in ((-.25, .50, .9, -25), (-.15, .54, 1.05, -12), (-.05, .50, 1.1, 14), (-.02, .39, 1.0, 34))]
        return plant(tube([(0, 0, 0), (0, 0, .40), (0, -.24, .53)], [.018, .015, .008], "#4f9a3c", seg=3, caps=False), g(.3, .08, .6, 120), bells)
    if kind == 4:
        return plant([stem(h, (x, y), r=.012) for x, y, h in ((.06, .02, .40), (-.09, .0, .31))], g(.2, .1, .8, 160), [up(bloom(r, "#ffd21f", "#ff9d1f", 5, .45, .8), x, y, z, 22, t) for x, y, z, r, t in ((.06, .02, .412, .12, 10), (-.09, .0, .322, .10, -30))])
    if kind == 5:
        return plant([blade(.28, .035, .5, a, "#3f8f35", "#8fd060") for a in (30, 150, 270)], cup([(.0, .10), (.085, .22), (.10, .40)], 6, ["#e9dcff", "#9a63e0", "#c79bff"], .09), cup([(.03, .22), (.0, .37)], 3, ["#ff8a2b", "#ffb52e"]))
    if kind == 6:
        return plant(stem(.50, (-.02, 0)), g(.28, .05, .7, 80), up(bloom(.17, "#2f6bea", "#3b3fb8", 7, .3, .62), -.02, 0, .51, 24), up(bloom(.09, "#7f6bf0", "#4b2fa0", 5, .9, .6), -.02, 0, .525, 24))
    return plant(stem(.40, r=.02), g(.26, .13, .7, 60), up(bloom(.19, "#ff8fb5", "#e8558c", 6, .25, .8), 0, 0, .40, 14), up(ball(.12, "#ff9dc0", detail=1, squash=.85).speckle(.07, 4).fade("#ffd3e2", 2, .0, .1), 0, 0, .46, 14))


def mushroom():
    cap = weave([[(0, 0, .40)] * 8, [(.15 * math.sin(a), -.15 * math.cos(a), .34) for a in [math.pi / 4 * j for j in range(8)]], [(.21 * math.sin(a), -.21 * math.cos(a), .21) for a in [math.pi / 4 * j for j in range(8)]], [(.07 * math.sin(a), -.07 * math.cos(a), .23) for a in [math.pi / 4 * j for j in range(8)]]], "red", wrap=True)
    cap.paint("#ffe6c4", where=lambda c, n: n.z < -.3).round(70)
    cap.bm.normal_update()
    cap.bm.faces.ensure_lookup_table()
    dots = [stick_on(sheet(disc(q, 5), 0, "white"), f.calc_center_median() + f.normal * .006, f.normal) for f, q in ((cap.bm.faces[i], q) for i, q in ((8, .04), (11, .035), (14, .045), (1, .025)))]
    b = Bits(body=[rod(.065, .26, "#fff0d2", seg=5, top=.05).fade("#e6cfa6", 2, .1, 0).round(60), cap, dots])
    bmesh.ops.delete(b.nodes["body"][0].bm, geom=[f for f in b.nodes["body"][0].bm.faces if abs(f.normal.z) > .9], context="FACES")
    return b.model("body", ao=.35, ao_reach=.2, ground=False)


def fern():
    r = random.Random(3)
    out = []
    for i in range(8):
        l, a, z = r.uniform(.42, .6), 45 * i + r.uniform(-12, 12), r.uniform(.6, .95)
        rows = [((0, 0), .02), ((.28, .55), .075), ((.66, .82), .065), ((1, .55), .0)]
        s = weave([[(-w, -l * y, l * h * z), (w, -l * y, l * h * z)] for (y, h), w in rows], "#2f7f3a")
        out.append(s.fade("#9ad653", 1, -l * .15, -l).turn(z=a))
    return plant(out)


def reed():
    out = [blade(h, .05, l, a, "#4d8a3a", "#c3d860") for h, l, a in ((.9, .4, 20), (.8, .5, 150), (.95, .3, 260), (.7, .6, 320))]
    for x, y, h in ((.03, .0, 1.15), (-.07, .05, .95)):
        out.append(rod(.012, h - .2, "#7fae4c", seg=3, base=True).move(x, y, 0))
        out.append(rod(.04, .24, "#8a5230", seg=4, top=.035).fade("#b5763f", 2, 0, .24).move(x, y, h - .24))
    for s in out[4:]:
        bmesh.ops.delete(s.bm, geom=[f for f in s.bm.faces if f.normal.z < -.5 or (len(f.verts) == 3 and f.normal.z > .5)], context="FACES")
    return plant(out)


def lily():
    n = 11
    bm = bmesh.new()
    pad = Shape(bm)
    mid = bm.verts.new((0, 0, .02))
    rim = [bm.verts.new((.42 * math.sin(a), -.42 * math.cos(a), .045)) for a in [math.radians(20 + 320 * i / n) for i in range(n + 1)]]
    for p, q in zip(rim, rim[1:]):
        bm.faces.new((mid, p, q))
    pad.paint("#4da04a").fade("#8fd067", 2, .02, .045)
    f = [bloom(.21, "#ffd9ea", "#ff9cc4", 7, .35, .55), bloom(.14, "#fff4fa", "#ffd23f", 6, .9, .6).turn(z=20).move(0, 0, .02), bulb(.045, "#ffc22e").move(0, 0, .07)]
    return plant(pad, [s.turn(x=8).move(.06, .12, .05) for s in f])


def clover():
    out = []
    for x, y, z, k in ((-.06, -.04, .14, 1.1), (.10, .06, .09, .95)):
        for i in range(3):
            s = weave([[(0, 0, 0)] * 2, [(-.055, -.07, .02), (.055, -.07, .02)], [(-.035, -.12, .005), (.035, -.12, .005)]], "#3f9a44").fade("#a5e072", 1, -.04, -.12)
            out.append(s.scale(k).turn(z=i * 120 + x * 300).move(x, y, z))
        out.append(blade(z, .02, 0, 30, "#3f9a44", "#5fb54c", (x, y), 2))
    return plant(out)


# ---- rocks ------------------------------------------------------------------------------------------------------------

def boulder(w, d, h, n, seed, color=STONE, at=(0, 0)):
    """A chiselled stone that sits a little in the ground."""
    r = random.Random(seed)
    pts = []
    for i in range(n):
        z = 1 - 2 * (i + .5) / n
        a = i * 2.39996 + r.uniform(-.3, .3)
        q = (1 - abs(z) ** 2.6) ** (1 / 2.6) if z > 0 else .97
        k = r.uniform(.8, 1.12)
        pts.append((math.cos(a) * q * w / 2 * k, math.sin(a) * q * d / 2 * k, max(-.08 * h, (z * .5 * k + .42) * h)))
    s = hull(pts, color).flat()
    s.bm.normal_update()
    for f in s.bm.faces:
        k = .38 * max(0, f.normal.z) ** 1.5 - .20 * max(0, -f.normal.z) + r.uniform(-.12, .05)
        for l in f.loops:
            l[s.col] = (*mix(shade(color, k), "#6b6187", .5 * max(0, 1 - l.vert.co.z / (h * .6))), 0)
    return s.move(*at)


def rock(size, seed):
    k = [(1, .85, .62), (1, .8, .72), (1, .78, .74), (1, .75, .8)][seed % 4]
    b = Bits(body=[boulder(size * k[0], size * k[1], size * k[2], 17, seed + 3)])
    if seed:
        b.add("body", boulder(size * .42, size * .36, size * .30, 9, seed + 20, shade(STONE, -.08), at=(size * .42 * (1 if seed % 2 else -1), -size * .28)))
    return b.model("body", ao=.45, ao_reach=.5 * size)


CRAG = "#8c98cc"       # the rock of the valley's rim is as blue as the mountains behind it. Snow and grass come from its shader


def tor(w, d, h, seed, at=(0, 0), lean=(0, 0), sides=6, tip=(0, 0), soft=.055, step=0):
    """One big stone that stands on end: broad chiselled faces, a sloping top, and every edge rounded by the weather. tip: how much the top slopes along x and y. step: where its wall steps back, 0 to 1."""
    r = random.Random(seed)
    cols = [(2 * math.pi * (k + r.uniform(-.27, .27)) / sides + .7 * seed, r.uniform(.84, 1.12)) for k in range(sides)]

    def part(rings, seed):
        q_ = random.Random(seed)
        pts = []
        for t, q in rings:
            for a, k in cols:
                k *= q * q_.uniform(.96, 1.04)
                x, y = math.sin(a) * k * w / 2, -math.cos(a) * k * d / 2
                pts.append((x + lean[0] * t * h, y + lean[1] * t * h, h * t * (1 + (tip[0] * x / w + tip[1] * y / d) * 2 * t)))
        s = hull(pts, CRAG)
        bmesh.ops.dissolve_limit(s.bm, angle_limit=math.radians(13), verts=s.bm.verts, edges=s.bm.edges)
        s.bm.normal_update()
        planes = [(f.normal.copy(), f.verts[0].co + V((at[0], at[1], 0))) for f in s.bm.faces]
        bmesh.ops.delete(s.bm, geom=[f for f in s.bm.faces if f.normal.z < -.8], context="FACES")
        if soft:
            s.bevel(soft * min(w, d), 1, 16)
        s.bm.normal_update()
        for f in s.bm.faces:
            n = f.normal
            k = .20 * max(0, n.z) ** 1.5 + .15 * n.x - .04 * max(0, n.y) + q_.uniform(-.07, .05)
            for l in f.loops:
                l[s.col] = (*mix(shade(CRAG, k), "#54568f", .60 * max(0, 1 - l.vert.co.z / (h * .6)) ** 1.2), 0)
        s.smooth, s.planes = 48, planes
        return s.move(*at)
    if not step:
        return [part(((0, 1.14), (.5, 1.0), (.88, .84), (1, .62)), seed)]
    return [part(((0, 1.18), (step * .8, 1.08), (step, .96)), seed), part(((step * .5, .92), (.5 + step * .5, .84), (.93, .72), (1, .52)), seed + 100)]


def crag(kind, far=False):
    """Rock for the rim of the valley. The game sets them in clusters, deep in the hillside: a wall, a tor, a ledge, a whale's back and a pair of needles. far: for those that nobody comes close to, with a fifth of the corners."""
    tor = (lambda *a, **k: globals()["tor"](*a, **{**k, "soft": 0})) if far else globals()["tor"]
    body = {
        "wall": [tor(7.0, 5.2, 7.2, 3, (-.3, .5), (.03, .07), tip=(.20, -.08), step=.55), tor(5.4, 4.4, 5.0, 8, (4.4, .2), (.06, .05), tip=(-.26, 0)), tor(5.2, 4.2, 5.4, 5, (-4.7, .4), (-.04, .05), tip=(.28, 0)), tor(3.4, 2.8, 2.2, 14, (1.9, -2.5), tip=(.25, .2), sides=5)],
        "tor": [tor(6.2, 5.4, 9.8, 21, (0, .4), (.06, .05), tip=(-.20, -.1), step=.48), tor(4.8, 4.2, 6.0, 23, (3.4, -.3), (.05, 0), tip=(-.36, 0), sides=5), tor(4.2, 3.6, 3.6, 26, (-3.2, -.7), (-.06, 0), tip=(.34, 0), sides=5)],
        "ledge": [tor(9.0, 5.6, 4.2, 31, (-1.2, .8), (0, .08), tip=(.26, 0), sides=7), tor(5.8, 4.8, 6.4, 35, (3.4, 1.2), (.05, .06), tip=(.24, -.1), step=.6), tor(5.6, 3.6, 2.1, 33, (-2.6, -1.9), (0, .05), tip=(-.22, 0))],
        "whale": [tor(10.0, 7.0, 3.8, 41, (0, 0), (0, .05), sides=8, tip=(-.22, -.1), soft=.07), tor(5.2, 4.4, 2.9, 43, (-4.8, -.8), tip=(.3, 0), sides=5), tor(3.6, 3.0, 1.9, 46, (3.6, -2.7), tip=(-.2, .2), sides=5)],
        "needles": [tor(4.8, 4.2, 8.6, 51, (-2.1, .1), (-.08, .03), tip=(.30, 0), sides=5, step=.5), tor(4.2, 3.8, 6.4, 57, (2.0, .4), (.10, .03), tip=(-.32, 0), sides=5), tor(5.6, 4.2, 2.9, 54, (.2, -1.1), tip=(.1, .2))],
    }[kind]
    stones = [s for group in body for s in (group if isinstance(group, list) else [group])]     # what is inside another stone goes
    for s in stones:
        bmesh.ops.delete(s.bm, geom=[f for f in s.bm.faces if any(all((v.co - co).dot(n) < -.02 for v in f.verts for n, co in o.planes) for o in stones if o is not s)], context="FACES")
    return Bits(body=body).model("body", ao=.62, ao_reach=2.6)


def fir(seed, far=False):
    """A pine for far slopes: three hats on a stick, and not a needle more."""
    r = random.Random(seed)
    b = Bits(body=[tube([(0, 0, -.6), (0, 0, 1.6)], [.22, .18], "wood_dark", seg=3 if far else 4, caps=False).round()])
    for k, (w, z0, z1) in enumerate(((1.75, 1.0, 3.9), (1.36, 2.7, 5.5), (.92, 4.4, 7.2))):
        n, rim, off = 8 if far else 10, [], r.uniform(0, .6)
        for j in range(n):
            a, q = 2 * math.pi * j / n + off, w * (1.12 if j % 2 else .84) * r.uniform(.94, 1.06)
            rim.append(V((math.sin(a) * q, -math.cos(a) * q, z0 - (.18 if j % 2 else 0))))
        s = weave([[V((0, 0, z1))] * n, rim] + ([] if far and k else [[V((0, 0, z0 + .35))] * n]), "#3a8568", wrap=True)
        s.fade("#6fb48c", 2, z0 + (z1 - z0) * .45, z0 - .1, .75).paint("#215648", where=lambda c, q: q.z < -.2)
        s.round(60).lean = (None, .38)
        b.add("body", s)
    return b.model("body", ao=.35, ao_reach=1)


# ---- things that stand around -----------------------------------------------------------------------------------------

def small(b, at=.3, *more, **opts):
    """A prop with a body and, if there is any, snow."""
    names = ["body", *more] + (["snow"] if "snow" in b.nodes else [])
    return b.model(*names, at={"snow": (0, 0, at), **opts.pop("pivots", {})}, ao=opts.pop("ao", .5), ao_reach=opts.pop("ao_reach", .4), **opts)


def well():
    """The wishing well. Somebody wished for a bucket."""
    b = Bits()
    b.add("body", masonry(circle(.95, 16), [(0, 1.06), (.3, 1.0), (.85, .97)], STONE, 3, .18, 4, .05), masonry(circle(.72, 16)[::-1], [(.1, 1), (.9, 1)], shade(STONE, -.35), 2, .1, 5, .0))
    b.add("body", lathe([(.98, .80), (1.06, .84), (1.06, .96), (1.0, 1.0), (.74, 1.0), (.70, .92), (.70, .8)], shade(STONE, .2), seg=16).speckle(.1, 3).rough(.03, 3, 1))
    b.add("body", sheet(disc(.74, 12), 0, "#2d5f9e", .15).turn(x=-90).move(0, 0, .55))
    for s in (-1, 1):
        b.add("body", beam([(s * .86, 0, .9), (s * .9, 0, 2.2)], .17, .17, "wood", up=(0, 1, 0), caps=False), beam([(s * .88, -.5, 2.06), (s * .88, 0, 1.62), (s * .88, .5, 2.06)], .1, .1, "wood_dark", caps=False))
    f = gable(2.5, 1.9, 2.0, .95, .08)
    b.add("body", shingles(f, 3, 4, "#e2603a", seed=3, nibble=0, lip=.07), shingles(f, 3, 4, "#e2603a", -1, seed=4, nibble=0, lip=.07), soffit(f, "wood_dark", 1, 4, -.08), ridge(f, 4, "#a83f2c", .10), bargeboard(f, 0, "wood", 1, .1, .2), bargeboard(f, 1, "wood", 1, .1, .2))
    b.add("body", rod(.11, 1.9, "wood_light", seg=8, base=False).turn(y=90).move(0, 0, 1.6), rod(.16, .5, "cream_dark", seg=8, base=False).turn(y=90).move(0, 0, 1.6), tube([(.95, 0, 1.6), (1.12, 0, 1.6), (1.12, 0, 1.36), (1.28, 0, 1.36)], .035, "iron_dark", seg=5))
    b.add("body", tube([(0, -.16, 1.6), (0, -.16, 1.28)], .025, "cream_dark", seg=4, caps=False), lathe([(0, -.02), (.16, 0), (.21, .3), (.19, .3), (.15, .06), (0, .06)], "wood_light", seg=9).speckle(.12, 2).move(0, -.16, .86), lathe([(.185, .18), (.215, .19), (.215, .24), (.195, .25)], "iron", seg=9).move(0, -.16, .86), tube([(-.19, -.16, 1.15), (0, -.16, 1.32), (.19, -.16, 1.15)], .018, "iron_dark", seg=4, caps=False))
    b.add("snow", blanket(f, 3, 5, .2, u=(.02, .98), v=(-.96, .96), seed=2), [drift(.62, .34, .16, 6, i).move(0, -.88, 1.0).turn(z=a) for i, a in enumerate((35, 130, 215, 310))])
    return small(b, 1.4)


def bench():
    b = Bits()
    for i, y in enumerate((-.24, -.04, .16)):
        b.add("body", block(1.8, .17, .07, shade("wood_light", (.05, -.08, .1)[i]), .02).turn(y=(.6, -.5, .3)[i]).move(0, y, .48))
    for i, z in enumerate((.72, .93)):
        b.add("body", block(1.8, .06, .16, shade("wood_light", (-.04, .12)[i]), .02).turn(x=-10).move(0, .32 + .05 * i, z))
    for s in (-1, 1):
        x = s * .72
        b.add("body", tube([(x, -.36, 0), (x, -.30, .30), (x, -.26, .42), (x, .22, .42), (x, .30, .62), (x, .42, 1.02)], .045, "teal_dark", seg=5), tube([(x, .24, .42), (x, .30, .2), (x, .42, 0)], .045, "teal_dark", seg=5, caps=False))
        b.add("body", tube([(x, .34, .74), (x, -.1, .78), (x, -.34, .72), (x, -.38, .62), (x, -.3, .46)], .035, "teal", seg=5))
    b.add("snow", drift(1.7, .56, .2, 9, 4).move(0, -.06, .51), drift(1.75, .16, .13, 7, 5).move(0, .40, 1.0))
    return small(b)


def fence():
    """Three metres from post to post, along X."""
    b = Bits()
    r = random.Random(5)
    for x in (-1.5, 1.5):
        b.add("body", block(.17, .17, 1.12, "cream", .03, base=True), ball(.115, "red", detail=1).move(0, 0, 1.18))
        b.nodes["body"][-2].move(x), b.nodes["body"][-1].move(x)
    for z in (.36, .78):
        bar = beam([(-1.5, .03, z), (1.5, .03, z - .02)], .05, .09, shade("cream", -.08), caps=False)
        bar.ao = .15       # its only corners are inside the posts, where it is darkest
        b.add("body", bar)
    for i in range(8):
        w, h, x = .10, r.uniform(.92, 1.06), -1.5 + 3 * (i + 1) / 9
        picket = plate([(-w, .1), (w, .1), (w, h - .12), (0, h), (-w, h - .12)], .05, shade("cream", r.uniform(-.06, .05))).fade(shade("cream", -.25), 2, .45, 0).turn(y=r.uniform(-3, 3) if i != 5 else 9).move(x, -.02, 0)
        picket.ao = .3
        b.add("body", picket)
    b.add("snow", [drift(.26, .16, .10, 4, i).move(-1.5 + 3 * (i + 1) / 9, -.02, .93) for i in range(0, 8, 2)], [drift(.28, .28, .14, 5, i).move(x, 0, 1.24) for i, x in enumerate((-1.5, 1.5))])
    return small(b)


def gate():
    """A garden gate between two stone posts, with a heart to look through."""
    b = Bits()
    for s in (-1, 1):
        b.add("body", masonry(square(.62, .62, 2), [(0, 1.08), (.3, 1.0), (1.7, .92)], STONE, 5, .18, 3 + s, .035).move(s * 1.5), block(.8, .8, .16, shade(STONE, .2), .05).move(s * 1.5, 0, 1.76))
        b.add("body", ball(.24, shade(STONE, .25), detail=1).move(s * 1.5, 0, 2.02))
        # a wing of the gate: boards under a curved top
        n = 4
        for i in range(n):
            x0, x1 = .03 + 1.14 * i / n, .03 + 1.14 * (i + 1) / n - .03
            top = lambda x: .98 + .42 * (x / 1.17) ** 1.6
            p = [(s * x0, .14), (s * x1, .14), (s * x1, top(x1)), (s * x0, top(x0))]
            b.add("body", plate(p if s > 0 else p[::-1], .06, shade("teal", (-.08, .06, -.02, .1)[i])))
        b.add("body", [beam([(s * .03, -.05, z), (s * 1.2, -.05, z)], .05, .1, "teal_dark") for z in (.32, .86)], beam([(s * .06, -.05, .36), (s * 1.16, -.05, .82)], .045, .09, "teal_dark", caps=False))
        b.add("snow", drift(.84, .84, .24, 7, 3 + s).move(s * 1.5, 0, 1.83), drift(.36, .36, .16, 6, 5 + s).move(s * 1.5, 0, 2.17), snow_on([(s * .04, 0, 1.02), (s * .5, 0, 1.13), (s * 1.16, 0, 1.42)], .08, s, 4))
    b.add("body", plate(heart(.24, 12), .11, "red", bevel=.02).move(0, -.05, .9), tube([(-1.35, 0, 1.8), (-.9, 0, 2.5), (0, 0, 2.78), (.9, 0, 2.5), (1.35, 0, 1.8)], .06, "iron_dark", seg=5, smooth_path=1))
    b.add("body", tube([(0, 0, 2.75), (0, 0, 2.5)], .02, "iron_dark", seg=4, caps=False), rod(.12, .10, "brass", seg=6, top=.03).move(0, 0, 2.42), rod(.09, .2, "#ffd873", .9, seg=6, top=.11).move(0, 0, 2.22), rod(.06, .05, "brass", seg=6, top=.1).move(0, 0, 2.18))
    b.add("snow", snow_on([(-.75, 0, 2.62), (-.3, 0, 2.8), (.3, 0, 2.82), (.75, 0, 2.62)], .1, 3, 5))
    return small(b, 1)


def bridge():
    """Seven metres along Y, 2.4 m between the walls. Its road rises like one wave to 1.1 m."""
    b = Bits()
    r = random.Random(3)
    L, W, n = 7.0, 1.25, 12
    road = lambda y: 1.1 * (.5 + .5 * math.cos(2 * math.pi * max(-.5, min(.5, y / L)))) + .01
    under = lambda y: .80 * math.sqrt(max(0, 1 - (y / 1.7) ** 2))
    ys = [-L / 2 + L * i / n for i in range(n + 1)]
    for i, (y0, y1) in enumerate(zip(ys, ys[1:])):      # the paving
        cuts = [-W, *((-.75, .1, .75) if i % 2 else (-.4, .45)), W]
        for x0, x1 in zip(cuts, cuts[1:]):
            b.add("body", face(((x0, y0, road(y0)), (x1, y0, road(y0)), (x1, y1, road(y1)), (x0, y1, road(y1))), shade("#dcc8a6", r.uniform(-.18, .1))))
    arc = [1.7 * math.cos(math.pi * (1 - i / 8)) for i in range(9)]
    for s in (-1, 1):
        # outside, from the ground or the vault up to the coping; then the low wall on the inside
        zs = [-L / 2, -2.9, -2.3, *arc, 2.3, 2.9, L / 2]
        top = lambda y: road(y) + .5
        outer = weave([[V((s * (W + .3), y, under(y) + (top(y) - under(y)) * k / 3)) for y in zs] for k in (0, 1, 2, 3)], STONE, flip=s > 0)
        inner = weave([[V((s * W, y, h(y))) for y in ys] for h in (lambda y: road(y) - .03, top)], STONE, flip=s < 0)
        for wall in (outer, inner):
            for f in wall.bm.faces:
                c = shade(STONE, r.uniform(-.2, .06))
                for l in f.loops:
                    l[wall.col] = (*c, 0)
            wall.smooth, wall.ao = 20, .6
            b.add("body", wall)
        b.add("body", beam([(s * (W + .15), y, top(y) + .05) for y in ys], .46, .16, shade(STONE, .25)).speckle(.07, 2))
        for i in range(7):      # the stones of the arch
            a = math.pi * (i + .5) / 7
            wedge = [(1.0, -.5), (1.28, -.46), (1.28, .46), (1.0, .5)]
            q = [(1.7 * k * math.cos(a + e * .44), .80 * (k * 1.04) * math.sin(a + e * .44)) for k, e in wedge]
            b.add("body", slab([(y * s, z) for y, z in q][::s], .09, shade(STONE, .12 if i % 2 else .3)).turn(z=90 * s).move(s * (W + .29), 0, 0))
        b.add("snow", snow_on([(s * (W + .15), y, top(y) + .17) for y in ys[::2]], .2, 4 + s, 5))
        for e in (-1, 1):
            at = (s * (W + .15), e * (L / 2 - .05))
            b.add("body", block(.6, .6, 1.0, STONE, .07, base=True).move(*at), ball(.26, shade(STONE, .25), detail=1).move(*at, 1.16))
            b.add("snow", drift(.5, .5, .2, 6, 4).move(*at, 1.3))
    b.add("body", weave([[(x, y, under(y)) for x in (-W - .3, W + .3)] for y in arc], shade(STONE, -.3)))
    path = lambda u, v: V(((u - .5) * 2.1, -v * 2.6, road(v * 2.6)))
    b.add("snow", blanket(path, 2, 5, .12, seed=4, drip=.1))
    return small(b, .5, ao_reach=.6)


def jetty():
    """Six metres along Y, over the water at z=0: the deck is at .5, the posts go down to -1."""
    b = Bits()
    r = random.Random(6)
    n = 12
    for i in range(n):
        y = -3 + 6 * (i + .5) / n
        b.add("body", box(1.7 + r.uniform(-.12, .12), 6 / n - .05, .10, shade("wood_light", r.uniform(-.18, .1))).turn(z=r.uniform(-2, 2), y=r.uniform(-1.2, 1.2)).move(r.uniform(-.04, .04), y, .45))
    b.add("body", [box(.14, 5.9, .16, "wood_dark").move(x, 0, .33) for x in (-.55, .55)])
    for x in (-.86, .86):
        for y, h in ((-2.75, 1.15), (0, .62), (2.6, .62)):
            b.add("body", rod(.13, 1.0 + h, "wood", seg=7, top=.12).fade("wood_dark", 2, .9, .2).turn(x=r.uniform(-3, 3)).move(x, y, -1))
            b.add("body", rod(.135, .07, "cream", seg=7).move(x, y, h - .12) if h > 1 else None)
            b.add("snow", drift(.32, .32, .14, 6, int(y * 2 + x * 9)).move(x, y, h - .01))
    b.add("body", tube([(-.86, -2.75, .98), (-.45, -2.78, .80), (0, -2.79, .74), (.45, -2.78, .80), (.86, -2.75, .98)], .035, "cream_dark", seg=5, caps=False))
    b.add("body", lathe([(.15, .05), (.21, .0), (.28, .05), (.21, .11), (.15, .05)], "red", seg=12).paint("cream", where=lambda c, n: int((math.degrees(math.atan2(c.x, c.y)) + 360) / 30) % 3 == 0).round(80).move(.45, 2.2, .5), tube([(.45, 2.2, .52), (.1, 2.0, .53), (-.2, 2.3, .53)], .03, "cream_dark", seg=4))
    b.add("snow", [drift(1.5, w, .16, 8, i).move(x, y, .49) for i, (x, y, w) in enumerate(((.05, -1.9, 1.3), (-.1, -.2, 1.7), (.1, 1.5, 1.2)))])
    return small(b, .4)


def rowboat():
    """Bow towards -Y. It floats with the water at z=.2."""
    b = Bits()
    stations = [(-1.58, .0, .64, .40), (-1.2, .38, .52, .14), (-.5, .62, .46, .02), (.3, .66, .45, .0), (1.0, .56, .48, .05), (1.35, .46, .52, .12)]
    def hull_rows(k, dz, tops):
        return [[(-w * k, y * (1 - (1 - k) * .6), top), (-w * .86 * k, y * (1 - (1 - k) * .6), keel + (top - keel) * .42 + dz), (0, y * (1 - (1 - k) * .6), keel + dz), (w * .86 * k, y * (1 - (1 - k) * .6), keel + (top - keel) * .42 + dz), (w * k, y * (1 - (1 - k) * .6), top)] for y, w, top, keel in stations]
    out = weave(hull_rows(1, 0, 0), "red", flip=False).round(50)
    out.fade("cream", 2, .30, .36)
    out = [out, weave(hull_rows(.9, .06, 0), "wood_light", flip=True).speckle(.08, 2)]
    stern = [V(p) for p in hull_rows(1, 0, 0)[-1]]
    out += [face([p + V((0, y, 0)) for p in stern], c, out=(0, k, 0)) for y, c, k in ((0, "wood", 1), (-.06, "wood_light", -1))]
    b.add("body", out)
    for s in (-1, 1):
        b.add("body", beam([(s * w, y, top + .02) for y, w, top, _ in stations], .10, .07, "teal"))
        # the oars trail in the water
        b.add("body", tube([(s * .50, .40, .56), (s * 1.35, -.30, .28)], .032, "wood_light", seg=5), plate([(-.04, 0), (.04, 0), (.10, .18), (.09, .48), (-.09, .48), (-.10, .18)], .03, "sun").turn(x=-90 - 14).turn(z=180 + s * 50).move(s * 1.33, -.28, .285), ball(.05, "brass", detail=1).move(s * .66, .27, .53))
    for y, w in ((-.75, .50), (.25, .60), (.95, .52)):
        b.add("body", box(w * 2, .26, .06, "wood").move(0, y, .40))
        b.add("snow", drift(w * 1.8, .34, .15, 7, int(y * 9)).move(0, y, .43))
    b.add("body", ball(.06, "brass", detail=1).move(0, -1.58, .64))
    b.add("snow", drift(.4, .5, .12, 6, 3).move(0, -1.28, .52))
    return small(b)


def mailbox():
    """There is always one more letter than fits."""
    b = Bits()
    b.add("body", beam([(0, 0, -.1), (.02, 0, .55), (-.02, 0, .98)], .13, .13, "wood", up=(0, 1, 0), caps=False), beam([(0, .02, .62), (0, -.22, .94)], .07, .08, "wood_dark", up=(1, 0, 0), caps=False))
    top = lambda w, h: arch(w, h, n=6)
    b.add("body", plate(top(.40, .42), .66, "red").round(40).turn(x=-4).move(0, -.02, 1.0))
    b.add("body", border(inset(top(.40, .42), -.025), inset(top(.40, .42), .03), .05, "red_dark").turn(x=-4).move(0, -.34, 1.0), sheet(heart(.09, 8), -.005, "cream").turn(x=-4).move(0, -.355, 1.22))
    b.add("body", box(.26, .02, .17, "cream").turn(y=14, x=-30).move(.05, -.42, 1.04), sheet([(.05, .0), (.11, .0), (.11, .065), (.05, .065)], -.013, "red").turn(y=14, x=-30).move(.05, -.42, 1.04))
    b.add("body", beam([(.215, .1, 1.14), (.215, .1, 1.52)], .03, .04, "brass", up=(0, 1, 0)), box(.03, .20, .13, "sun").move(.215, .02, 1.47))
    b.add("snow", drift(.50, .76, .2, 8, 4).move(0, -.02, 1.36))
    return small(b, 1.2)


def haystack():
    b = Bits()
    f = spun([(.05, 1.75), (.45, 1.5), (.80, .95), (.95, .45), (.86, .02)])
    b.add("body", thatch(f, [(.60, 1.0), (.28, .72), (0, .42)], 11, "#f0c04d", 5, .12))
    b.add("body", rod(.04, .5, "wood_dark", seg=5, top=.02).move(0, 0, 1.65), lathe([(.3, 0), (.18, .03), (.15, .16), (0, .18)], "#c9863f", seg=8).round(50).turn(y=14).move(.02, 0, 2.02), lathe([(.175, .03), (.17, .08)], "red", seg=8).turn(y=14).move(.02, 0, 2.02))
    b.add("snow", lathe([(.88, .98), (.98, 1.16), (.78, 1.58), (.34, 1.90), (.05, 1.96)], SNOW, seg=9).fade(SNOW_LOW, 2, 1.2, .95).rough(.09, 2, 3).round())
    return small(b, .8)


def wheelbarrow():
    """Half full of flowers, because earth is dull."""
    b = Bits()
    tray = [((-.30, -.42), (.30, -.42), (.30, .34), (-.30, .34)), ((-.44, -.66), (.44, -.66), (.42, .48), (-.42, .48))]
    rows = [[(x, y, z) for x, y in q] for q, z in zip(tray, (.36, .72))]
    inner = [[(x * .92, y * .94, z) for x, y, z in row] for row in rows]
    b.add("body", loft(rows, "teal", start=True, end=False), weave(inner[::-1], "teal_dark", wrap=True, flip=True), [beam([rows[1][i], rows[1][(i + 1) % 4]], .06, .05, "cream") for i in range(4)])
    for s in (-1, 1):
        b.add("body", beam([(s * .10, -.86, .22), (s * .26, -.1, .34), (s * .34, .5, .46), (s * .34, 1.0, .62)], .07, .07, "wood"), beam([(s * .30, .40, .42), (s * .36, .46, 0)], .07, .07, "wood_dark"), rod(.045, .18, "red", seg=6, base=False).turn(x=75).move(s * .34, 1.03, .63))
    b.add("body", rod(.23, .10, "wood_light", seg=12, base=False).turn(y=90).move(0, -.86, .23), lathe([(.22, -.06), (.25, -.04), (.25, .04), (.22, .06)], "iron_dark", seg=12).turn(y=90).move(0, -.86, .23), rod(.06, .26, "brass", seg=6, base=False).turn(y=90).move(0, -.86, .23))
    b.add("body", drift(.78, .98, .26, 8, 3, "#6b4630", "#4e3222").move(0, -.08, .62))
    for i, (x, y, c) in enumerate(((-.2, -.35, "red"), (.15, -.42, "sun"), (.22, -.05, "pink"), (-.12, .0, "lilac"), (-.24, .25, "orange"), (.12, .28, "cream"))):
        b.add("body", blade(.34, .12, .5, i * 70, "leaf_dark", "leaf_light", (x, y, .74)[:2], 2).move(z=.72), bloom(.15, c, "orange" if c == "sun" else "sun", 5, .3, .7).turn(x=25, z=i * 50 - 60).move(x, y, 1.0 + .03 * (i % 3)))
    b.add("snow", drift(.82, 1.06, .34, 9, 2).move(0, -.08, .80))
    return small(b, .5)


def barrel():
    b = Bits()
    s = lathe([(0, 0), (.30, 0), (.38, .22), (.41, .48), (.38, .74), (.31, .95)], "wood", seg=12).round(40)
    for f in s.bm.faces:
        a = math.atan2(f.calc_center_median().x, f.calc_center_median().y)
        for l in f.loops:
            l[s.col] = (*shade("wood", (.16, -.14, .04)[round(a / math.pi * 6 + 5.5) % 3]), 0)
    b.add("body", s, lathe([(.31, .95), (.27, .95), (.27, .88), (0, .88)], "wood_light", seg=12))
    b.add("body", [lathe([(.33, z - .045), (q + .02, z - .04), (q + .02, z + .04), (.33, z + .045)], "iron", seg=12) for q, z in ((.375, .18), (.385, .78))])
    b.add("snow", drift(.66, .66, .2, 8, 3).move(0, 0, .92))
    return small(b)


def beehive():
    """A straw skep on a stool. The tenants are asleep."""
    b = Bits()
    prof = []
    for i in range(5):
        z, q = .50 + .17 * i, (.40, .44, .42, .34, .20)[i]
        prof += [(q * .90, z), (q, z + .06), (q, z + .12)]
    s = lathe([*prof, (0, 1.38)], "#eeb94a", seg=10).round(60)
    s.paint("#d4933a", where=lambda c, n: n.z < -.2)
    b.add("body", s, ball(.07, "#d4933a", detail=1).move(0, 0, 1.40))
    b.add("body", border(disc(.135, 8), disc(.09, 8), .07, "#c07f2f", bed=.1).move(0, -.40, .66), sheet(disc(.1, 8), -.02, "black").move(0, -.40, .66))
    b.add("body", block(1.0, .9, .09, "wood_light", .03).move(0, -.03, .46), [beam([(x * .8, y * .8, .44), (x, y, 0)], .09, .09, "wood_dark", up=(0, 1, 0), caps=False) for x in (-.4, .4) for y in (-.35, .32)])
    b.add("snow", lathe([(.40, .98), (.42, 1.10), (.30, 1.34), (.10, 1.50), (0, 1.52)], SNOW, seg=9).fade(SNOW_LOW, 2, 1.15, .98).rough(.05, 3, 2).round(), drift(.5, .16, .08, 6, 2).move(-.1, -.42, .5))
    return small(b, .7)


def scarecrow():
    """Scares nobody: two birds have moved in with him already."""
    b = Bits()
    straw = "#f0c04d"
    b.add("body", beam([(0, .05, -.1), (.03, .05, 1.9)], .12, .12, "wood_dark", up=(0, 1, 0), caps=False), beam([(-1.0, .05, 1.42), (1.0, .05, 1.50)], .10, .10, "wood_dark"))
    coat = loft([[(x * k, y * k, z) for x, y in circle(1, 10)] for z, k in ((.72, .40), (.95, .34), (1.35, .32), (1.58, .22))], "navy", start=False).bend(lambda p: V((p.x, p.y * .72, p.z))).round(60)
    b.add("body", coat.fade("#3d5596", 2, 1.0, 1.6), [slab([(x, z) for x, z in rect(.2, .2)], .02, c, edge=.0).turn(y=t).move(px, -.275, pz) for c, t, px, pz in (("sun", 8, .14, .78), ("red", -12, -.12, 1.0))], [ball(.035, "brass", detail=1).move(0, -.26, z) for z in (1.22, 1.40)])
    for s in (-1, 1):
        b.add("body", tube([(s * .15, .03, 1.45), (s * .5, .03, 1.44), (s * .80, .03, 1.42)], [.16, .15, .19], "navy", seg=7).round(60).fade("#3d5596", 2, 1.3, 1.6), [rod(.025, .34, shade(straw, .1 * k), seg=3, top=0).turn(y=s * (90 + 22 * k), x=8 * k).move(s * .76, .03, 1.43) for k in (-1, 0, 1)])
    b.add("body", [rod(.03, .34, shade(straw, .08 * (k % 3)), seg=3, top=0).turn(x=180 + 14 * math.cos(k * 2), y=14 * math.sin(k * 2)).move(.26 * math.sin(k * 1.26), -.18 * math.cos(k * 1.26), .80) for k in range(5)])
    b.add("body", ball(.27, "#f2d9a6", detail=2, squash=.95).move(0, -.02, 1.82).speckle(.03, 1), lathe([(.2, 0), (.34, .03), (.3, .12), (.18, .14)], "red", seg=9).round(50).move(0, -.02, 1.56), plate([(-.08, 0), (.06, 0), (.12, -.34), (-.06, -.38)], .04, "red").move(.12, -.28, 1.62))
    for s in (-1, 1):
        b.add("body", sheet(disc(.05, 7), 0, "black").turn(z=s * 22).move(s * .10, -.268, 1.88), sheet(disc(.055, 7), 0, "blush").turn(z=s * 38).move(s * .17, -.228, 1.76))
    b.add("body", rod(.05, .24, "orange", seg=5, top=.0).turn(x=96).move(0, -.26, 1.80), tube([(-.10, -.262, 1.725), (-.04, -.28, 1.69), (.04, -.28, 1.69), (.10, -.262, 1.725)], .012, "black", seg=3, caps=False))
    hat = Bits(body=[lathe([(0, -.02), (.50, -.05), (.48, .0), (.25, .04), (.20, .26), (.10, .34), (.0, .30)], "#b9793a", seg=10).round(50), lathe([(.255, .03), (.24, .11)], "teal", seg=10), bloom(.12, "red", "sun", 5).turn(x=80).move(.08, -.26, .10)], snow=[drift(.9, .9, .2, 8, 3).move(0, 0, .02), drift(.4, .4, .14, 6, 2).move(0, 0, .30)])
    b.put(hat.put(Bits()), 0, -.01, 2.0)
    for x, z, t in ((.62, 1.58, 25), (-.66, 1.56, -20)):
        b.add("body", [s.scale(.75).turn(z=t).move(x, .05, z) for s in (ball(.12, "sky" if x > 0 else "red", detail=1).scale(.9, 1.25, .95).move(0, 0, .11), ball(.075, "#ffe3b8", detail=1).move(0, -.09, .07), rod(.025, .07, "orange", seg=4, top=0).turn(x=90).move(0, -.14, .14), box(.06, .16, .02, "navy").turn(x=-25).move(0, .17, .10))])
    b.add("snow", snow_on([(-.95, .05, 1.56), (-.7, .05, 1.60), (-.4, .05, 1.60), (-.2, .04, 1.62)], .10, 2, 5))
    return small(b, 1.2)


def snowman():
    """One happy node: the only one in Dapplebrook who likes this weather."""
    b = Bits()
    for r, z, sq in ((.56, .44, .88), (.42, 1.14, .92), (.31, 1.70, .96)):
        b.add("body", blob(r, SNOW, (0, 0, z), (1, 1, sq), 2 if r > .5 else 2, .05, int(r * 10)).fade(SNOW_LOW, 2, z, z - r, .9).round())
    for s in (-1, 1):
        b.add("body", ball(.045, "black", detail=1).move(s * .11, -.285, 1.78), ball(.05, "blush", detail=1).scale(1.1, .4, .8).turn(z=s * 35).move(s * .19, -.245, 1.665))
        b.add("body", tube([(s * .36, 0, 1.2), (s * .62, -.04, 1.38), (s * .86, -.06, 1.62)], [.035, .03, .02], "wood_dark", seg=4, caps=False), tube([(s * .72, -.05, 1.48), (s * .92, -.1, 1.50)], [.02, .012], "wood_dark", seg=3, caps=False))
    b.add("body", [bulb(.034, "black").move(math.sin(a) * .16, -.295 + abs(a) * .03, 1.66 - .055 * math.cos(a * 1.5)) for a in (-.8, -.4, 0, .4, .8)])
    b.add("body", rod(.06, .36, "orange", seg=6, top=.005).turn(x=94).move(0, -.27, 1.72).fade("#ffb04d", 1, -.3, -.6), [bulb(.062, c).move(0, -y, z) for c, y, z in (("red", .40, 1.28), ("teal", .425, 1.12), ("sun", .40, .97))])
    b.add("body", lathe([(.24, 1.40), (.34, 1.42), (.36, 1.50), (.31, 1.56), (.22, 1.56)], "red", seg=12).round(60).paint("cream", where=lambda c, n: int((math.degrees(math.atan2(c.x, c.y)) + 360) / 30) % 3 == 0), beam([(.18, -.30, 1.47), (.22, -.44, 1.25), (.20, -.44, 1.04)], .16, .05, "red", up=(0, -1, 0)), beam([(.20, -.44, 1.04), (.20, -.43, .96)], .16, .05, "cream", up=(0, -1, 0)))
    # his hat is a cooking pot
    pot = [lathe([(.27, 0), (.29, .02), (.30, .26), (.33, .28), (.33, .31), (.0, .33)], "teal", seg=12).round(50), tube([(-.30, 0, .18), (-.42, 0, .20), (-.42, 0, .10), (-.30, 0, .08)], .022, "iron_dark", seg=4), tube([(.30, 0, .18), (.42, 0, .20), (.42, 0, .10), (.30, 0, .08)], .022, "iron_dark", seg=4), drift(.56, .56, .14, 7, 5).move(0, 0, .31)]
    b.add("body", [s.turn(y=12, x=-6).move(.02, .02, 1.90) for s in pot])
    return b.model("body", ao=.45, ao_reach=.4)


def stall():
    """The market stall."""
    b = Bits()
    r = random.Random(4)
    for x in (-1.35, 1.35):
        b.add("body", beam([(x, -.62, 0), (x, -.62, 2.1)], .12, .12, "wood", up=(0, 1, 0), caps=False), beam([(x, .62, 0), (x, .62, 2.6)], .12, .12, "wood", up=(0, 1, 0), caps=False), beam([(x, .66, 2.50), (x, -.2, 2.16), (x, -.95, 1.93)], .09, .09, "wood_dark"))
    b.add("body", [x.move(0, .75, 0) for x in awning(3.2, 1.85, 2.68, 2.0, 8, "teal", "cream", .24)], weave([[(x, .76, z) for x in (1.6, -1.6)] for z in (2.69, 2.4)], "teal_dark"))
    for i in range(6):
        b.add("body", box(2.8 / 6 - .03, .06, .74, shade("wood_light", r.uniform(-.14, .08)), base=True).move(-1.4 + 2.8 * (i + .5) / 6, -.55, .05))
    b.add("body", box(3.0, 1.3, .09, "wood").move(0, 0, .82), [box(.06, 1.1, .74, "wood_light", base=True).move(x, 0, .05) for x in (-1.38, 1.38)])
    b.add("body", sheet(heart(.2, 10), -.585, "red").move(0, 0, .46))
    goods = (("red", .105), ("orange", .115), ("#8fd04a", .11), ("sun", .10))
    for i, (c, q) in enumerate(goods):
        x = -1.02 + .68 * i
        crate = [box(.62, .05, .2, "wood_light").move(0, -.28, .1), box(.62, .05, .3, "wood_light").move(0, .28, .15), box(.05, .56, .22, "wood").move(-.29, 0, .11), box(.05, .56, .22, "wood").move(.29, 0, .11), sheet(rect(.58, .56), 0, shade(c, -.4)).turn(x=-90).move(0, .28, .12)]
        b.add("body", [s.turn(x=16).move(x, -.24, .95) for s in crate])
        for k in range(8):
            px, py = (-.18, 0, .18)[k % 3] if k < 6 else (-.09, .09)[k - 6], (-.15, .12)[k // 3] if k < 6 else 0
            f = ball(q, shade(c, r.uniform(-.1, .12)), detail=1).move(px, py, .17 + (.13 if k > 5 else 0)) if k > 2 else ball(q, c, detail=1).move(px, py, .17)
            if k % 2 and k < 6:
                bmesh.ops.delete(f.bm, geom=[p for p in f.bm.faces if p.normal.z < -.5], context="FACES")
            b.add("body", f.turn(x=16).move(x, -.24, .95))
    # scales, a pumpkin below and a price board
    b.add("body", lathe([(.12, 0), (.03, .06), (.03, .3), (.0, .3)], "brass", seg=7).move(1.2, .36, .87), rod(.15, .03, "brass", seg=8, top=.18).move(1.2, .36, 1.16))
    b.add("body", ball(.27, "orange", detail=2).bend(lambda p: V((p.x, p.y, p.z * .8)) * (1 + .07 * math.cos(6 * math.atan2(p.x, p.y)))).move(-1.75, -.55, .2), rod(.035, .12, "leaf_dark", seg=5, top=.025).move(-1.75, -.55, .4))
    b.add("body", plate([(-.22, 0), (.22, 0), (.18, .52), (-.18, .52)], .04, "wood_dark").turn(x=-14).move(1.72, -.68, 0), sheet(rect(.3, .36), -.03, "#2f4a44").turn(x=-14).move(1.72, -.69, .1), sheet(disc(.07, 7), -.035, "red").turn(x=-14).move(1.72, -.70, .30))
    f = lambda u, v: V(((u - .5) * 3.3, .80 - 1.95 * v, 2.74 - .72 * (1.2 * v - .2 * v * v)))
    b.add("snow", blanket(f, 6, 3, .24, u=(0, 1), v=(0, .97), seed=5), icicles([f(u, 1) - V((0, 0, .12)) for u in (.08, .35, .5, .85)], .3, 3))
    return small(b, 1.6, ao_reach=.5)


def birdbath():
    b = Bits()
    b.add("body", lathe([(.34, 0), (.36, .08), (.26, .14), (.13, .24), (.10, .5), (.15, .70), (.42, .84), (.50, .93), (.48, .97), (.42, .95), (.36, .88)], STONE, seg=12).round(45).speckle(.05, 3))
    b.add("body", sheet(disc(.40, 12), 0, "#62bfe6", .15).turn(x=-90).move(0, 0, .92))
    bird = [ball(.11, "red", detail=1).scale(.9, 1.2, .95), ball(.075, "cream", detail=1).move(0, -.075, -.03), ball(.08, "red", detail=1).move(0, -.08, .10), rod(.025, .08, "sun", seg=4, top=0).turn(x=90).move(0, -.14, .10), box(.07, .16, .02, "red_dark").turn(x=-30).move(0, .16, .04)]
    b.add("body", [s.turn(z=-50).move(.40, .16, 1.07) for s in bird], [bulb(.018, "black").move(.31, .08, 1.19), bulb(.018, "black").move(.38, .02, 1.19)])
    b.add("snow", drift(.98, .98, .24, 10, 3).move(0, 0, .93))
    return small(b, .7)


def swing():
    """The frame of a swing made of two crooked trees; "seat" hangs from the beam and swings around X."""
    b = Bits()
    top = 2.75
    for s in (-1, 1):
        b.add("body", tube([(s * 1.35, .55, -.05), (s * 1.28, .25, 1.4), (s * 1.18, 0, top + .1)], [.12, .10, .09], "wood", seg=6).round(60), tube([(s * 1.35, -.55, -.05), (s * 1.26, -.28, 1.3), (s * 1.14, 0, top + .04)], [.11, .09, .08], "wood_dark", seg=6).round(60))
        b.add("body", beam([(s * 1.3, .4, .8), (s * 1.3, -.4, .8)], .08, .08, "wood_light", caps=False))
        b.add("body", lathe([(.11, -.06), (.135, -.05), (.135, .05), (.11, .06)], "cream_dark", seg=6).turn(y=90).move(s * .52, 0, top))
    b.add("body", tube([(-1.6, 0, top - .03), (-.6, 0, top + .03), (.5, 0, top + .04), (1.65, 0, top - .02)], [.09, .105, .105, .08], "wood", seg=7).round(60), [x.move(1.5, 0, top + .03) for x in tuft(4, .34, .5, ("leaf", "leaf_light"), 3)])
    seat = Bits()
    for s in (-1, 1):
        seat.add("seat", tube([(s * .52, 0, top), (s * .50, 0, .62)], .028, "cream_dark", seg=5, caps=False), ball(.06, "cream_dark", detail=1).move(s * .50, 0, .58))
    seat.add("seat", block(1.2, .36, .08, "red", .025).move(0, 0, .65))
    b.put(seat)
    b.add("snow", snow_on([(-1.5, 0, top + .08), (-.6, 0, top + .16), (.4, 0, top + .17), (1.3, 0, top + .1)], .15, 3, 5))
    return small(b, 2.6, "seat", pivots={"seat": (0, 0, top)})


def garden_arch():
    """Covered in roses; wide enough for a stove with mitts."""
    b = Bits()
    r = random.Random(9)
    path = lambda t, y: V((-1.35 * math.cos(math.pi * t) * (1 if .0 < t < 1 else 1), y, 1.5 + 1.25 * math.sin(math.pi * t)))
    for y in (-.38, .38):
        b.add("body", beam([(-1.35, y, 0), *[path(t / 8, y) for t in range(9)], (1.35, y, 0)], .10, .10, "cream", up=(0, 1, 0), caps=False))
    for t in (0, .125, .25, .375, .5, .625, .75, .875, 1):
        b.add("body", beam([path(t, -.5), path(t, .5)], .07, .06, "cream"))
    b.add("body", [beam([(s * 1.35, -.38, z), (s * 1.35, .38, z)], .07, .06, "cream", caps=False) for s in (-1, 1) for z in (.4, .9)])
    for i in range(15):     # leaves along the bow, flowers on the leaves
        t = i / 14
        p = path(t * 1.3 - .15, 0) if 0 < t * 1.3 - .15 < 1 else V((-1.35 if t < .5 else 1.35, 0, .35 + r.uniform(0, .8)))
        b.add("body", dapple(blob(r.uniform(.28, .38), "leaf_dark" if i % 3 else "leaf", (p.x, p.y + r.uniform(-.12, .12), p.z), (1, 1.35, 1), 1, .1, i).fade("leaf", 2, p.z, p.z + .35, .8), .1, 3, i))
        for k in range(3):
            a = r.uniform(-60, 60) + (180 if k == 2 else 0)
            out = V((math.sin(math.radians(a)) * .25, -math.cos(math.radians(a)), r.uniform(-.1, .5))).normalized()
            c = ("#ff5c7d", "#ff8fb0", "cream")[(i + k) % 3]
            b.add("body", stick_on(bloom(.15, c, "sun" if c == "cream" else "#ffd7e2", 5, .35, .75).turn(x=90), p + V((r.uniform(-.1, .1), 0, r.uniform(-.05, .1))) + V((out.x * .30, out.y * .40, out.z * .30)), out, r.uniform(0, 72)))
    b.add("snow", tube([path(t, 0) * 1.0 + V((0, 0, .30)) + V((path(t, 0).x * .10, 0, 0)) for t in (.16, .28, .42, .58, .72, .84)], [.08, .24, .30, .30, .24, .08], SNOW, seg=7).scale(1, 1.6, 1).rough(.08, 2, 4).round().fade(SNOW_LOW, 2, 2.9, 2.5, .8))
    return small(b, 2.2)


def stones():
    """Four stepping stones along Y."""
    b = Bits()
    r = random.Random(2)
    for i, (x, y, q) in enumerate(((.15, -1.2, .42), (-.2, -.4, .46), (.18, .42, .40), (-.1, 1.2, .45))):
        turns = [2 * math.pi * (k + r.uniform(-.2, .2)) / 7 for k in range(7)]
        rows = [[(x + math.sin(a) * q * k, y - math.cos(a) * q * k * .86, z) for a in turns] for k, z in ((1.05, -.03), (1, .07), (.84, .11))]
        s = loft(rows, shade(STONE, r.uniform(-.1, .12)))
        s.smooth = 30
        b.add("body", s.paint(shade(STONE, .18 + r.uniform(-.08, .1)), where=lambda c, n: n.z > .95))
    return b.model("body", ao=.4, ao_reach=.2)


# ---- the small animals of spring --------------------------------------------------------------------------------------

def both(outline_points, colors, thick=.004):
    """A wing lying flat (x outwards, y back): a fan around its first point, painted corner by corner, seen from above and below."""
    out = []
    for up in (True, False):
        bm = bmesh.new()
        s = Shape(bm)
        vs = [bm.verts.new((x, y, thick if up else -thick)) for x, y in outline_points]
        for i in range(1, len(vs) - 1):
            f = bm.faces.new((vs[0], vs[i], vs[i + 1]))
            f.normal_update()
            if (f.normal.z > 0) != up:
                f.normal_flip()
            for l in f.loops:
                l[s.col] = (*rgb(colors[vs.index(l.vert)]), 0)
        out.append(s)
    return out


def mirror(shapes):
    return [s.copy().scale(-1, 1, 1) for s in shapes]


def butterfly():
    """Flat wings; the game folds wing_l and wing_r up around Y."""
    b = Bits()
    b.add("body", tube([(0, -.10, .0), (0, -.02, .012), (0, .12, -.01)], [.012, .02, .005], "#3a2a44", seg=4).round(), [tube([(s * .008, -.10, .01), (s * .04, -.18, .04)], .004, "#3a2a44", seg=3, caps=False) for s in (-1, 1)])
    front = both([(.01, -.03), (.05, -.16), (.17, -.20), (.21, -.12), (.14, .0)], ["#ffd23f", "#ff8a2b", "#4a2b50", "#ff6f3c", "#ff8a2b"])
    back = both([(.01, -.01), (.14, .01), (.16, .09), (.09, .15), (.02, .08)], ["#ffd23f", "#ff9d2f", "#4a2b50", "#ff6f9c", "#ff9d2f"], .002)
    b.add("wing_l", front, back).add("wing_r", mirror(front + back))
    return b.model("body", "wing_l", "wing_r", ao=0, ground=False)


def eyes(x, y, z, r=.02, turn=30):
    return [bulb(r, "pupil").scale(1, .6, 1.15).turn(z=s * turn).move(s * x, y, z) for s in (-1, 1)]


def bird():
    """A round blue songbird, wings spread; they turn around Y."""
    b = Bits()
    s = ball(.12, "sky", detail=2).bend(lambda p: V((p.x * .95, p.y * 1.25 + (.02 if p.z > .04 else 0), p.z + (.05 * max(0, p.y / .12) ** 2))))
    b.add("body", s.paint("#ffe9c9", where=lambda c, n: c.z < -.005 and c.y < .08).round(), ball(.085, "sky", detail=1).move(0, -.12, .09).round(), rod(.026, .08, "sun", seg=4, top=0).turn(x=90).move(0, -.19, .085), eyes(.056, -.175, .115, .016))
    b.add("body", both([(0, .10), (.05, .30), (0, .27), (-.05, .30)], ["sky", "#2d6fc4", "#4a94e0", "#2d6fc4"], .006)[0].move(0, 0, .05), both([(0, .10), (.05, .30), (0, .27), (-.05, .30)], ["sky", "#2d6fc4", "#4a94e0", "#2d6fc4"], .006)[1].move(0, 0, .05))
    wing = both([(0, -.02), (.03, -.09), (.17, -.10), (.27, -.02), (.20, .03), (.12, .07), (0, .07)], ["sky", "sky", "#3f8fe0", "#26489a", "#2d6fc4", "#3f8fe0", "sky"])
    b.add("wing_l", [x.move(.085, 0, .04) for x in wing]).add("wing_r", mirror(wing))
    return b.model("body", "wing_l", "wing_r", at={"wing_l": (.085, 0, .04), "wing_r": (-.085, 0, .04)}, ao=.25, ao_reach=.1, ground=False)


def duck():
    """Swims with the water at z=.07."""
    b = Bits()
    s = ball(.26, "#cfc4b4", detail=2).bend(lambda p: V((p.x * .82, p.y * 1.28, p.z * .68 + .16 + .16 * max(0, p.y / .26) ** 2.2)))
    s.paint("#8a5436", where=lambda c, n: c.y < -.14).paint("#f4efe6", where=lambda c, n: c.y > .22 and c.z > .16)
    b.add("body", s.round())
    for k in (-1, 1):
        w = ball(.17, "#a08f7c", detail=1).scale(.32, 1.2, .62).turn(x=8, z=-k * 6).move(k * .19, .06, .24).fade("#3f5fb8", 1, .06, .24, .9)
        b.add("body", w)
    b.add("body", rod(.045, .12, "#3a3440", seg=4, top=0).turn(x=-30).move(0, .28, .30))
    b.add("head", lathe([(.12, -.12), (.094, -.02), (.083, .05)], "#1f8a5b", seg=8).round().move(0, -.24, .33), lathe([(.098, -.032), (.112, -.018), (.11, .006), (.09, .018)], "white", seg=8).round(50).turn(x=8).move(0, -.24, .33), ball(.125, "#1f8a5b", detail=2).scale(.95, 1.02, 1.05).move(0, -.26, .46).fade("#36c07c", 2, .44, .58).round())
    b.add("head", ball(.075, "#ffb52e", detail=1).scale(.95, 1.5, .42).move(0, -.41, .43).fade("#f08a1c", 2, .43, .40), eyes(.092, -.335, .50, .022, 50), eyes(.099, -.345, .508, .008, 50))
    b.nodes["head"][-1].paint("white"), b.nodes["head"][-2].paint("white")
    return b.model("body", "head", at={"head": (0, -.22, .32)}, ao=.3, ao_reach=.15, ground=False)


def ducklet():
    b = Bits()
    s = lathe([(0, 0), (.085, .02), (.12, .08), (.10, .15), (0, .18)], "#ffd84a", seg=8).scale(.9, 1.25, 1).bend(lambda p: V((p.x, p.y, p.z + (.06 if p.y > .1 else 0)))).round()
    b.add("body", s.fade("#ffb83a", 2, .08, 0), ball(.085, "#ffe169", detail=1).move(0, -.085, .235).round(), rod(.035, .075, "#ff8a2b", seg=4, top=.012).scale(1, .55, 1).turn(x=90).move(0, -.155, .225), eyes(.052, -.145, .255, .016, 40))
    b.add("body", [bulb(.05, "#ffcb3d").scale(.5, 1.3, .8).move(k * .105, .02, .11) for k in (-1, 1)], sheet([(-.015, 0), (.015, 0), (.02, .06)], 0, "#ffcb3d").move(0, -.08, .30))
    return b.model("body", ao=.3, ao_reach=.1, ground=False)


def bee():
    """As round as a bee can be."""
    b = Bits()
    s = lathe([(0, -.085), (.05, -.06), (.07, -.02), (.07, .02), (.05, .06), (0, .09)], "sun", seg=7).turn(x=-90).round()
    s.paint("#33272b", where=lambda c, n: .0 < c.y < .03 or c.y > .065)
    b.add("body", s, eyes(.032, -.075, .02, .014, 30), [tube([(k * .015, -.07, .04), (k * .035, -.11, .08)], .005, "#33272b", seg=3, caps=False) for k in (-1, 1)])
    wing = both([(0, .0), (.04, -.04), (.11, -.035), (.12, .01), (.05, .03)], ["#ffffff", "#e6f6ff", "#cfeeff", "#e6f6ff", "#ffffff"])
    b.add("wing_l", [x.turn(y=-20) for x in wing]).add("wing_r", [x for x in mirror(wing)])
    b.nodes["wing_l"], b.nodes["wing_r"] = [x.move(.015, 0, .062) for x in b.nodes["wing_l"]], [x.move(-.015, 0, .062) for x in b.nodes["wing_r"]]
    return b.model("body", "wing_l", "wing_r", at={"wing_l": (.015, 0, .062), "wing_r": (-.015, 0, .062)}, ao=0, ground=False)


def bunny():
    """Sits up and listens."""
    b = Bits()
    fur, light = "#d9a878", "#fff0dc"
    s = ball(.17, fur, detail=2).bend(lambda p: V((p.x * .92, p.y * 1.12 + .02, p.z * 1.08 + .17)))
    b.add("body", s.paint(light, where=lambda c, n: n.y < -.45 and c.z > .05).round(), ball(.125, fur, detail=2).scale(1.02, 1, .95).move(0, -.10, .40).fade(light, 1, -.16, -.25, .9).round())
    b.add("body", ball(.065, "white", detail=1).move(0, .205, .11), eyes(.07, -.195, .42, .02, 35), bulb(.018, "#ff7f98").move(0, -.226, .388), [ball(.045, "blush", detail=1).scale(1, .35, .7).turn(z=k * 40).move(k * .08, -.185, .365) for k in (-1, 1)])
    for k in (-1, 1):
        b.add("body", ball(.065, shade(fur, .12), detail=1).scale(.8, 1.5, .6).move(k * .10, -.10, .035), ball(.04, light, detail=1).scale(.8, .8, 1.3).move(k * .055, -.185, .20))
        ear = [plate([(-.035, 0), (.035, 0), (.052, .13), (.0, .27), (-.052, .13)], .035, fur).round(60), sheet([(-.018, .03), (.018, .03), (.03, .13), (0, .22), (-.03, .13)], -.02, "#ffb3b8")]
        b.add("ear_l" if k > 0 else "ear_r", [x.turn(y=k * 12, x=-8).move(k * .055, -.07, .49) for x in ear])
    return b.model("body", "ear_l", "ear_r", at={"ear_l": (.055, -.07, .49), "ear_r": (-.055, -.07, .49)}, ao=.35, ao_reach=.2)


MODELS = {
    "cottage_a": cottage_a, "cottage_b": cottage_b, "cottage_c": cottage_c, "bakery": bakery, "clock_tower": clock_tower, "windmill": windmill, "bandstand": bandstand, "greenhouse": greenhouse, "barn": barn,
    "pine_a": lambda: pine(7, 4, 1.9, .26, 3), "pine_b": lambda: pine(4.5, 3, 1.45, .2, 8, "#3a8f63", 6), "pine_c": lambda: pine(10, 5, 2.4, .34, 5, "#2b6f58", 7, .25),
    "tree_a": tree_a, "tree_b": tree_b, "tree_c": tree_c, "willow": willow,
    "bush_a": lambda: bush(.75, "#5aae45", 2), "bush_b": lambda: bush(.7, "#3f9450", 7, "red"),
    "grass_a": lambda: grass(5, .42, .075, 1, "#a9dd58"), "grass_b": lambda: grass(5, .56, .065, 2, "#c4e468"), "grass_c": lambda: grass(8, .38, .085, 3, "#93d352", 2),
    **{f"flower_{i}": (lambda i=i: flower(i)) for i in range(8)},
    "mushroom": mushroom, "fern": fern, "reed": reed, "lily": lily, "clover": clover,
    **{f"rock_{i}": (lambda i=i, s=s: rock(s, i)) for i, s in enumerate((.8, 1.6, 2.6, 4.0))}, **{f"crag_{i}{f}": (lambda k=k, f=f: crag(k, bool(f))) for i, k in enumerate(("wall", "tor", "ledge", "whale", "needles")) for f in ("", "_far")}, "fir": lambda: fir(2), "fir_far": lambda: fir(2, True),
    "well": well, "bench": bench, "fence": fence, "gate": gate, "bridge": bridge, "jetty": jetty, "rowboat": rowboat, "mailbox": mailbox, "haystack": haystack, "wheelbarrow": wheelbarrow, "barrel": barrel, "beehive": beehive,
    "scarecrow": scarecrow, "snowman": snowman, "stall": stall, "birdbath": birdbath, "swing": swing, "arch": garden_arch, "stones": stones,
    "butterfly": butterfly, "bird": bird, "duck": duck, "ducklet": ducklet, "bee": bee, "bunny": bunny,
}
PLANTS = ["grass_a", "grass_b", "grass_c", *(f"flower_{i}" for i in range(8)), "fern", "reed", "lily", "clover", "mushroom"]

if __name__ == "__main__":
    run("valley", MODELS)
