"""What stands in the village square: the hearth, the machines, the things you earn and a few bits of furniture."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *


# ---- small parts that many models share ------------------------------------------------------------------------------

def stick(shape, at, out):
    """Turns a shape so that its Z looks along out, and puts it there. Its own Y ends up as high as it can."""
    q = Vector(out).normalized().to_track_quat("Z", "Y")
    bmesh.ops.rotate(shape.bm, matrix=q.to_matrix(), verts=shape.bm.verts, cent=(0, 0, 0))
    return shape.move(*at)


def stud(r=.05, h=.04, color="brass", seg=5, glow=0):
    """A round-headed rivet, sitting on z = 0 and pointing up."""
    return lathe([(r, -.3 * h), (r * .72, h * .7), (0, h)], color, glow, seg=seg).round(80)


def spot(r=.1, color="cream", seg=10, lift=.014, glow=0):
    """A painted dot, slightly domed so that it can lie on round things."""
    return lathe([(r, lift * .35), (0, lift)], color, glow, seg=seg).round()


def decal(outline, color="white", glow=0):
    """A flat painted shape in the XZ plane that faces -Y. It has no thickness and no back."""
    bm = bmesh.new()
    f = bm.faces.new([bm.verts.new((x, 0, z)) for x, z in outline])
    f.normal_update()
    if f.normal.y > 0:
        f.normal_flip()
    bmesh.ops.triangulate(bm, faces=[f])
    return Shape(bm, color, glow)


def whole(shape):
    """Sweeps up the slivers that a bevel can leave in tight corners."""
    bmesh.ops.dissolve_degenerate(shape.bm, dist=.0005, edges=shape.bm.edges)
    return shape


def crescent(r, thick, sweep=130, n=7, middle=-90):
    """The outline of a smile: an arc that is fattest in the middle."""
    arc = [(middle - sweep / 2 + sweep * i / (n - 1), math.sin(math.pi * i / (n - 1)) * thick / 2) for i in range(n)]
    at = lambda a, d: (math.cos(math.radians(a)) * (r + d), math.sin(math.radians(a)) * (r + d))
    return [at(a, d) for a, d in arc] + [at(a, -d) for a, d in reversed(arc[1:-1])]


def stitch(a, b, out=(0, 0, 1), width=.012, color="cream", glow=0):
    """One fat stitch from a to b: four triangles."""
    a, b, out = Vector(a), Vector(b), Vector(out).normalized()
    side = (b - a).cross(out).normalized() * width
    mid = (a + b) / 2
    bm = bmesh.new()
    v = [bm.verts.new(p) for p in (a, mid + side, b, mid - side, mid + out * width * 1.2)]
    for i in range(4):
        bm.faces.new((v[i], v[(i + 1) % 4], v[4]))
    return Shape(bm, color, glow).round()


def seam(points, out=(0, 0, 1), step=.1, color="cream", width=.012, lift=0.0):
    """A row of stitches along a path. out is a direction, or a function that gives one for a point."""
    made, pts = [], [Vector(p) for p in points]
    for p, q in zip(pts, pts[1:]):
        n = max(1, round((q - p).length / step))
        for i in range(n):
            a, b = p.lerp(q, (i + .18) / n), p.lerp(q, (i + .82) / n)
            o = Vector(out(p.lerp(q, (i + .5) / n)) if callable(out) else out)
            made.append(stitch(a + o * lift, b + o * lift, o, width, color))
    return made


def plank(x, y, z, color="wood", seed=1, bevel=.02, wobble=.012):
    """A hand-sawn piece of wood, a little uneven, darker at the ends."""
    s = box(x, y, z, color, bevel=bevel, steps=1).rough(wobble, 3, seed)
    axis = max(range(3), key=lambda i: (x, y, z)[i])
    long = (x, y, z)[axis]
    s.paint(mix(color, "wood_light", .45), where=lambda c, n: abs(n[axis]) > .8)
    return s.speckle(.05, seed).round(50)


def tile(w, h, d, color, seed=0, edge=.035):
    """A stone in a wall, without its back: ten triangles. It stands in the XZ plane, centred, and sticks out towards -Y."""
    r = random.Random(seed)
    j = lambda: r.uniform(-.25, .25) * edge
    back = [(-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, 0, h / 2), (-w / 2, 0, h / 2)]
    front = [(x - math.copysign(edge, x) + j(), -d + j() * .6, z - math.copysign(edge, z) + j()) for x, _, z in back]
    bm = bmesh.new()
    b, f = [bm.verts.new(p) for p in back], [bm.verts.new(p) for p in front]
    bm.faces.new(f)
    for i in range(4):
        k = (i + 1) % 4
        bm.faces.new((b[i], b[k], f[k], f[i]))
    s = Shape(bm, color).flat()
    s.paint(shade(color, .16), where=lambda c, n: n.z > .5)
    s.paint(shade(color, -.22), where=lambda c, n: n.z < -.5)
    return s


def boulder(r=.3, color="stone", seed=1, detail=2, squash=.8, rough=.25):
    return ball(r, color, detail=detail, squash=squash).rough(r * rough, 1.6 / r, seed).round(60)


def log(a, b, r=.1, color="wood_dark", seg=7, seed=1):
    """A log with pale ends."""
    a, b = Vector(a), Vector(b)
    h = (b - a).length
    s = lathe([(0, 0), (r * .86, 0), (r, r * .22), (r * .98, h - r * .22), (r * .84, h), (0, h)], color, seg=seg).round(50)
    s.rough(r * .22, 1.2 / r, seed).speckle(.07, seed)
    s.paint("wood_light", where=lambda c, n: abs(n.z) > .85)
    return stick(s, a, b - a)


def wicker(w, h, nx, nz, light="wood_light", dark="wood_dark", over=.70):
    """A woven panel in the XZ plane, its lower left corner at the origin, facing -Y. Fat pale strands run across dark stakes; nx strands per row, every other row shifted."""
    bm = bmesh.new()
    s = Shape(bm)
    r = random.Random(nx * 31 + nz)
    low, high = mix(light, dark, .50), shade(light, .10)
    for j in range(nz):
        edges = [0.0]
        for i in range(-1, nx + 1):
            for x in (i + (j % 2) * .5, i + (j % 2) * .5 + over):
                if 0 < x < nx:
                    edges.append(x)
        edges.append(nx)
        for a, b in zip(edges, edges[1:]):
            if b - a < .001:
                continue
            over_it = ((a + b) / 2 - (j % 2) * .5) % 1 < over
            v = [bm.verts.new((x * w / nx, 0, h * z / nz)) for x, z in ((a, j), (b, j), (b, j + 1), (a, j + 1))]
            k = 1 + r.uniform(-.07, .07)
            for n, l in enumerate(bm.faces.new(v).loops):
                c = (low if n < 2 else high) if over_it else rgb(dark)
                l[s.col] = (*(min(1, q * k) for q in c), 0)
    return s.round(30)


def band(path, width=.15, thick=.03, color="red_dark", out=None):
    """A strap: it follows a path in the YZ plane and is wide along X. Its upper side is on the left when you walk along the path towards -Y."""
    pts = [Vector(p) for p in path]
    bm = bmesh.new()
    rows = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        n = Vector((0, -d.z, d.y)) * -1 if out is None else Vector(out)
        rows.append([bm.verts.new(p + Vector((x, 0, 0)) + n * k) for x, k in ((-width / 2, -.02), (-width * .42, thick), (width * .42, thick), (width / 2, -.02))])
    for a, b in zip(rows, rows[1:]):
        for k in range(3):
            bm.faces.new((a[k], b[k], b[k + 1], a[k + 1]))
    s = Shape(bm, color).round(40)
    s.bm.normal_update()
    i = len(pts) // 2
    d = (pts[i] - pts[i - 1]).normalized()
    up = Vector((0, d.z, -d.y)) if out is None else Vector(out)
    middle = list(bm.faces)[(i - 1) * 3 + 1]
    if middle.normal.dot(up) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    return s


def poles(w, d, z, r, color="wood_dark", seg=6):
    """Four sticks around a rectangle, lying flat."""
    e = r * .85
    long = [tube([(-w / 2 - e, s * d / 2, z), (w / 2 + e, s * d / 2, z)], r, color, seg=seg) for s in (-1, 1)]
    return long + [tube([(s * w / 2, -d / 2, z), (s * w / 2, d / 2, z)], r, color, seg=seg, caps=False) for s in (-1, 1)]


def ring_of(r, z, thick, color, seg=20, side=6, rz=None):
    """A hoop lying flat."""
    ry = r if rz is None else rz
    return tube([(math.cos(a) * r, math.sin(a) * ry, z) for a in [2 * math.pi * k / seg for k in range(seg)]], thick, color, seg=side, closed=True)


def flame(h=.5, r=.14, color="ember", glow=1, seg=6, lean=0.0, seed=0):
    s = lathe([(0, 0), (r, h * .2), (r * .72, h * .55), (r * .22, h * .85), (0, h)], color, glow, seg=seg).round()
    return s.bend(lambda v: Vector((v.x + math.sin(v.z / h * 4 + seed) * r * .25 + lean * (v.z / h) ** 2, v.y, v.z)))


# ---- the hearth ------------------------------------------------------------------------------------------------------

def hearth():
    m = Model("hearth", ao=.45, ao_reach=.5)
    body = m.node("body")
    # the ring: twelve fat stones, every second one with a heart carved right into it, warm inside
    tones = ["#b39c8d", "#9d97a3", "#c2ad98", "#8f93a6", "#a78f88", "#b8b4b8"]
    r = random.Random(7)
    for k in range(12):
        s = box(.84, .52, .50 + r.uniform(-.02, .10), tones[k % 6], bevel=.12, steps=1, base=True)
        s.bend(lambda v: Vector((v.x * (1 - .36 * (v.y + .26)), v.y - .09 * math.cos(v.x * 3.0), v.z))).rough(.06, 2, k)
        s.fade("#5d5a70", 2, .22, .0, .75)
        if k % 2 == 0:
            s = cut(s, plate([(x, z + .28) for x, z in heart(.20, 14)], .20, "ember", .6).move(0, -.36, 0))
        body.add(s.round(50).move(0, -1.40, 0).turn(z=k * 30 + r.uniform(-2, 2)))
    # the fire bowl
    bowl = lathe([(.80, .28), (1.10, .56), (1.17, .80), (1.31, .86), (1.34, .95), (1.25, 1.0), (1.10, .95), (1.02, .78)], "iron", seg=22).round(60)
    bowl.fade("iron_light", 2, .55, .95, .7)
    body.add(bowl)
    for k in range(9):
        body.add(stick(stud(.06, .055), (0, -1.15, .70), (0, -1, .1)).turn(z=k * 40 + 20))
    for a in (90, 270):
        body.add(tube([(-.2, -1.30, .90), (-.24, -1.50, .76), (0, -1.56, .64), (.24, -1.50, .76), (.2, -1.30, .90)], .05, "brass", seg=5, smooth_path=1).turn(z=a).round(80))
    # the glowing bed
    e = m.node("embers", at=(0, 0, .84))
    bed = lathe([(1.07, -.04), (.80, .06), (.45, .14), (0, .18)], "ember", 1, seg=14).round().rough(.07, 4, 3)
    bed.paint("#d93a1c", .9, where=lambda c, n: math.hypot(c.x, c.y) > .85).paint("flame", 1, where=lambda c, n: math.hypot(c.x, c.y) < .4)
    e.add(bed)
    for k in range(11):
        a, d = k * 2.4 + .4, .42 + .52 * math.sqrt((k + .5) / 11)
        c, g = (("iron_dark", 0), ("flame", 1), ("red", .9), ("iron", 0))[k % 4]
        e.add(ball(r.uniform(.12, .18), c, g, 1, .8).rough(.05, 8, k).turn(z=k * 50).move(math.cos(a) * d, math.sin(a) * d, .13 - .12 * d).flat())
    # logs leaning together
    l = m.node("logs", at=(0, 0, .84))
    for k, (a, h, rad, d) in enumerate(((12, .40, .125, .80), (88, .30, .11, .72), (160, .42, .13, .74), (236, .34, .115, .80), (300, .36, .12, .70))):
        c = math.radians(a)
        l.add(log((math.cos(c) * d, math.sin(c) * d, .10), (-math.cos(c) * .12, -math.sin(c) * .12, h), rad, "wood", 7, k).fade("#3a2633", 2, .10, .40, .75))
    # someone left a marshmallow on a fork, and it is nearly done
    fork = [(1.62, -.55, .56), (1.22, -.42, 1.04), (.70, -.28, 1.16)]
    body.add(tube(fork, .028, "wood_light", seg=4).round())
    body.add(stick(lathe([(0, -.12), (.09, -.12), (.115, -.08), (.115, .08), (.09, .12), (0, .12)], "cream", seg=6).round(70).fade("wood", 2, -.10, .14, .75), fork[2], (-1, .27, .2)))
    return m


# ---- the Kettle ------------------------------------------------------------------------------------------------------

def kettle():
    m = Model("kettle", ao=.45, ao_reach=.7)
    body = m.node("body")
    # the stove: three bow legs with ball feet, a ring, and a pan for the fire
    for k in range(3):
        leg = tube([(0, -.92, 1.34), (0, -1.12, 1.10), (0, -1.12, .70), (0, -1.20, .36), (0, -1.42, .14)], [.16, .18, .135, .115, .13], "iron", seg=6, smooth_path=1).round()
        leg.fade("iron_dark", 2, .7, .1, .6)
        foot = lathe([(.17, 0), (.23, .10), (.16, .23), (0, .28)], "brass", seg=8).round().scale(1, 1.15, 1).move(0, -1.46, 0).fade("brass_dark", 2, .12, 0)
        knee = stick(stud(.10, .08, seg=6), (0, -1.28, 1.08), (0, -1, .1))
        for s in (leg, foot, knee):
            body.add(s.turn(z=60 + k * 120))
    body.add(lathe([(.80, 1.28), (1.04, 1.23), (1.12, 1.32), (1.04, 1.43), (.80, 1.43)], "iron_dark", seg=24).round(70))
    body.add(lathe([(0, .24), (.55, .24), (.86, .50), (.90, .58), (.78, .56), (.62, .38), (0, .36)], "iron", seg=16).round(50).fade("iron_light", 2, .3, .6, .5))
    for k in range(3):
        body.add(log((.5 * math.sin(k * 2.1 + .5), -.5 * math.cos(k * 2.1 + .5), .46), (-.5 * math.sin(k * 2.1 + .9), .5 * math.cos(k * 2.1 + .9), .58), .10, "wood", 6, k))
    fire = m.node("fire", at=(0, 0, .44))
    for k, (x, y, h, r) in enumerate(((0, -.05, .86, .27), (-.34, -.10, .62, .20), (.33, -.16, .66, .21), (.14, .30, .60, .20), (-.22, .28, .54, .19))):
        fire.add(flame(h, r, "ember", 1, 6, lean=x * .25, seed=k).move(x, y, 0))
        if y < 0:
            fire.add(flame(h * .62, r * .62, "flame", 1, 5, lean=x * .2, seed=k).move(x * 1.02, y - r * .55, 0))
    # the belly: copper below, red enamel above, a brass belt between them
    belly = lathe([(.92, 1.38), (1.10, 1.46), (1.24, 1.64), (1.31, 1.90), (1.30, 2.16), (1.24, 2.40), (1.13, 2.64), (.97, 2.86), (.84, 2.98)], "red", seg=30).round(70)
    belly.paint("#e88a52", where=lambda c, n: c.z < 1.89).fade("#b4552f", 2, 1.75, 1.42, .8).fade("#ff6a50", 2, 2.4, 3.0, .6)
    body.add(belly)
    body.add(lathe([(1.28, 1.80), (1.35, 1.83), (1.35, 1.98), (1.28, 2.01)], "brass", seg=30))
    for k in range(12):
        body.add(stick(stud(.05, .045, "brass_dark"), (0, -1.345, 1.905), (0, -1, 0)).turn(z=k * 30 + 15))
    body.add(lathe([(.84, 2.95), (.92, 2.98), (.92, 3.07), (.78, 3.09)], "brass", seg=26))
    skin = BVHTree.FromBMesh(belly.bm)

    def on_belly(a, z):
        """Where a ray from outside meets the belly, at an angle (0 = front, 90 = +X) and a height."""
        d = Vector((math.sin(math.radians(a)), -math.cos(math.radians(a)), 0))
        p, n, _, _ = skin.ray_cast(Vector((0, 0, z)) + d * 3, -d)
        return p, n
    for a, z, r in ((62, 2.55, .14), (112, 2.62, .14), (140, 2.30, .16), (170, 2.62, .14), (200, 2.26, .16), (228, 2.60, .14), (-58, 2.62, .12), (-66, 2.20, .13), (262, 2.74, .11), (90, 2.78, .11), (47, 2.17, .11)):
        p, n = on_belly(a, z)
        body.add(stick(spot(r, "cream"), p, n))
    # the face: two big bolts for eyes, blushing cheeks, and the gauge as a round whistling mouth
    for s in (-1, 1):
        p, n = on_belly(s * 24, 2.66)
        body.add(stick(lathe([(.21, -.04), (.215, .03), (.15, .05)], "brass", seg=14), p, n))
        body.add(stick(lathe([(.17, .0), (.13, .10), (0, .15)], "pupil", seg=12).round(), p, n))
        for x, z, r, g in ((.045, .05, .05, 1), (-.05, -.045, .024, .8)):
            body.add(stick(lathe([(r, -.02), (0, .02)], "white", g, seg=7), p + n * .13 + Vector((x, -.01, z)), n))
        body.add(tube([p + n * .06 + Vector(v) for v in ((s * -.17, 0, .22), (s * -.02, -.01, .295), (s * .15, .03, .24))], [.02, .042, .02], "iron_dark", seg=5, smooth_path=1).round())
        p, n = on_belly(s * 33, 2.26)
        body.add(stick(spot(.15, "#ff9f8f", 12, .016, .1).scale(1.1, .8, 1), p, n))
    gy, gz = -1.33, 2.17
    body.add(lathe([(.46, -.16), (.49, .05), (.43, .09), (.39, .045)], "brass", seg=24).turn(x=90).move(0, gy, gz))
    face = lathe([(.40, .035), (0, .035)], "enamel", .15, seg=24).turn(x=90).move(0, gy, gz)
    face.ao = 0
    body.add(face)
    for k in range(9):
        a = math.radians(-120 + 30 * k)
        w = .020 + .010 * (k % 4 == 0)
        tick = decal([(-w, .26), (w, .26), (w * 1.3, .355), (-w * 1.3, .355)], "leaf" if k < 4 else "orange" if k < 7 else "red", .1).turn(y=math.degrees(a))
        tick.ao = 0
        body.add(tick.move(0, gy - .042, gz))
    smile = decal(crescent(.20, .07, 130, 8), "red_dark")
    smile.ao = 0
    body.add(smile.move(0, gy - .042, gz))
    needle = m.node("needle", at=(0, gy - .065, gz))
    needle.add(plate([(-.032, -.09), (.032, -.09), (.036, 0), (0, .30), (-.036, 0)], .02, "iron_dark"))
    needle.add(lathe([(.06, 0), (.045, .03), (0, .04)], "brass", seg=8).turn(x=90))
    # the handle goes from spout to hopper, right over the lid
    for s in (-1, 1):
        body.add(tube([(s * .88, 0, 2.90), (s * 1.02, 0, 3.22), (s * .86, 0, 3.74), (s * .46, 0, 4.04)], [.09, .08, .075, .075], "iron", seg=7, smooth_path=1).round())
    body.add(tube([(-.50, 0, 4.02), (-.40, 0, 4.07), (0, 0, 4.11), (.40, 0, 4.07), (.50, 0, 4.02)], [.09, .12, .11, .12, .09], "wood", seg=8))
    # lid
    lid = m.node("lid", at=(0, 0, 3.06))
    lid.add(lathe([(0, -.01), (.80, .0), (.86, .03), (.83, .09), (.70, .20), (.48, .31), (.20, .38), (0, .39)], "cream", seg=24).round(60).paint("red", where=lambda c, n: c.z < .07).paint("red", where=lambda c, n: .22 < c.z < .33))
    lid.add(lathe([(.10, .36), (.07, .44), (.15, .51), (.165, .60), (.10, .69), (0, .72)], "brass", seg=10).round())
    # spout: fat, curvy, pursed
    sp = m.node("spout", at=(-1.12, 0, 2.02))
    sp.add(tube([(.16, 0, -.10), (-.24, 0, .0), (-.56, 0, .30), (-.70, 0, .74), (-.92, 0, 1.08)], [.42, .38, .30, .235, .21], "#e88a52", seg=12, smooth_path=1, caps=False).round().fade("#b4552f", 2, .3, -.4, .9))
    tip, way = Vector((-.92, 0, 1.08)), Vector((-.55, 0, .84)).normalized()
    sp.add(stick(lathe([(.20, -.10), (.26, -.06), (.27, .02), (.34, .12), (.31, .17), (.20, .02)], "brass", seg=14).round(60), tip, way))
    sp.add(stick(lathe([(.21, .03), (0, .0)], "black", seg=14), tip, way))
    sp.add(stick(lathe([(.37, -.06), (.43, -.01), (.37, .06)], "brass", seg=14), (-.10, 0, -.02), (-1, 0, .25)))
    m.node("out", "spout", at=tip + way * .17)
    # hopper: in go the chips
    hop = m.node("hopper", at=(1.18, 0, 2.02))
    hop.add(tube([(-.12, 0, -.02), (.34, 0, .0), (.62, 0, .16), (.70, 0, .46)], .20, "#e88a52", seg=9, smooth_path=1, caps=False).round().fade("#b4552f", 2, .15, -.25, .9))
    hop.add(stick(lathe([(.19, -.05), (.28, .0), (.19, .06)], "brass", seg=10), (.12, 0, .0), (1, 0, 0)))
    cup = lathe([(.21, .38), (.29, .44), (.34, .52), (.70, 1.02), (.78, 1.07), (.74, 1.15), (.66, 1.10), (.28, .58), (0, .54)], "teal", seg=20).round(45)
    cup.paint("brass", where=lambda c, n: (c.z > 1.02 and math.hypot(c.x, c.y) > .66) or c.z < .50)
    cup.paint("teal_dark", where=lambda c, n: n.z > .2 and c.z < 1.1 and math.hypot(c.x, c.y) < .62)
    hop.add(cup.move(.70, 0, 0))
    # a big ice chip on the hopper says what belongs in it
    gem = hull([(0, -.03, .17), (.12, -.03, .05), (.08, -.03, -.13), (-.08, -.03, -.13), (-.12, -.03, .05), (0, .005, 0), (.04, -.075, .07), (-.05, -.075, .04), (.0, -.075, -.06)], "ice", .35).flat()
    gem.paint("ice_light", .5, where=lambda c, n: n.z > .2)
    hop.add(gem.scale(1.35).turn(x=-34).move(.70, -.53, .80))
    m.node("in", "hopper", at=(.70, 0, 1.10))
    return m


# ---- the quilt stand -------------------------------------------------------------------------------------------------

MOTIFS = [
    star(5, .23, .115), heart(.22, 16), star(8, .24, .15),
    [(0, .25), (-.13, .06), (-.14, -.08), (-.07, -.19), (.07, -.19), (.14, -.08), (.13, .06)],                          # a flame
    [(math.cos(a) * (.19 + .055 * math.cos(5 * a)), math.sin(a) * (.19 + .055 * math.cos(5 * a))) for a in [math.radians(12 * k) for k in range(30)]],  # a flower
    [(-.16, -.20), (.16, -.20), (.16, .02), (.22, .02), (.10, .13), (.10, .22), (.03, .22), (.03, .19), (0, .22), (-.22, .02), (-.16, .02)],  # a house
    crescent(.16, .16, 250, 8, 200),
    [(-.19, -.20), (-.04, -.18), (.12, -.10), (.19, .05), (.18, .22), (.02, .19), (-.12, .09), (-.19, -.06)],              # a leaf
    [(-.10, -.22), (.12, -.22), (.12, -.08), (.15, .06), (.12, .18), (.03, .23), (-.07, .18), (-.10, .04), (-.16, .10), (-.22, .06), (-.19, -.03), (-.10, -.10)],  # a mitten
]


def quilt(side=.78):
    """Three by three puffy patches with a picture on each, hanging down from z = 0 in the XZ plane."""
    out = []
    cloths = ["red", "cream", "teal", "sun", "pink", "sky", "orange", "mint", "butter"]
    pictures = ["cream", "red", "sun", "red", "cream", "navy", "cream", "leaf_dark", "red"]
    half = side * 1.5
    n = 4
    # the cloth falls in soft waves
    hang = lambda v: Vector((v.x, v.y - .055 * math.sin(v.x * 4.2 + .6) * min(1, -v.z * .7) - .03 * math.sin(v.z * 3), v.z))
    puff = lambda u, v: math.sin(math.pi * u) ** .6 * math.sin(math.pi * v) ** .6 * .075 if 0 < u < 1 and 0 < v < 1 else 0
    for k in range(9):
        x0, z0 = -half + (k % 3) * side, -.16 - (k // 3 + 1) * side
        bm = bmesh.new()
        v = [[bm.verts.new((x0 + side * i / n, -puff(i / n, j / n), z0 + side * j / n)) for i in range(n + 1)] for j in range(n + 1)]
        for j in range(n):
            for i in range(n):
                bm.faces.new((v[j][i], v[j][i + 1], v[j + 1][i + 1], v[j + 1][i]))
        patch = Shape(bm, cloths[k]).round()
        patch.fade(shade(cloths[k], -.14), 2, z0 + side * .6, z0)
        out.append(patch)
        pic = decal([(x * 1.12, z * 1.12) for x, z in MOTIFS[k]], pictures[k]).bend(lambda q: Vector((q.x, -puff(q.x / side + .5, q.z / side + .5) - .012, q.z)))
        out.append(pic.move(x0 + side / 2, 0, z0 + side / 2).round())
    # a border all round, and the plain back
    w, top, low = half + .10, -.06, -.16 - side * 3 - .10
    frame = [(-w, low), (w, low), (w, top), (-w, top)]
    inner = [(-half, -.16 - side * 3), (half, -.16 - side * 3), (half, -.16), (-half, -.16)]
    bm = bmesh.new()
    m = 8
    for i in range(4):
        (a, b), (c, d) = (frame[i], frame[(i + 1) % 4]), (inner[i], inner[(i + 1) % 4])
        along = lambda p, q, f: (p[0] + (q[0] - p[0]) * f, p[1] + (q[1] - p[1]) * f)
        rows = [[bm.verts.new((x, y, z)) for x, z in [along(p, q, f / m) for f in range(m + 1)]] for p, q, y in ((a, b, .03), (a, b, -.025), (c, d, .0))]
        for r0, r1 in zip(rows, rows[1:]):
            for f in range(m):
                bm.faces.new((r0[f], r0[f + 1], r1[f + 1], r1[f]))
    out.append(Shape(bm, "red_dark").round(50))
    bm = bmesh.new()
    v = [[bm.verts.new((w - 2 * w * i / 6, .03, low + (top - low) * j / 4)) for i in range(7)] for j in range(5)]
    for j in range(4):
        for i in range(6):
            bm.faces.new((v[j][i], v[j][i + 1], v[j + 1][i + 1], v[j + 1][i]))
    out.append(Shape(bm, "lilac").round().speckle(.03, 3))
    for i in (1, 2):
        out += seam([(-half + side * i, -.012, -.16), (-half + side * i, -.012, -.16 - 3 * side)], (0, -1, 0), .18, "cream", .021)
        out += seam([(-half, -.012, -.16 - side * i), (half, -.012, -.16 - side * i)], (0, -1, 0), .18, "cream", .021)
    for s in (-1, 1):
        out += seam([(s * (half + .05), -.02, -.10), (s * (half + .05), -.02, low + .05)], (0, -1, 0), .22, "sun", .018)
    out += seam([(-half, -.02, low + .05), (half, -.02, low + .05)], (0, -1, 0), .22, "sun", .018)
    for s in out:
        s.bend(hang)
    for k in range(5):
        x = (k - 2) * half * .48
        out.append(tube([(x, -.02, -.10), (x, -.12, .07), (x, 0, .16), (x, .12, .07), (x, .02, -.10)], .022, "red_dark", seg=4, caps=False).bend(lambda v: Vector((x + (v.x - x) * 3.2, v.y, v.z))))
    return out


def quilt_stand():
    m = Model("quilt_stand", ao=.5, ao_reach=.5)
    body = m.node("body")
    # two turned posts on sledge feet, a rail above and one below
    for s in (-1, 1):
        post = lathe([(.085, .10), (.085, .50), (.12, .53), (.12, .60), (.085, .63), (.085, 2.06), (.12, 2.09), (.12, 2.16), (.085, 2.19), (.08, 2.36)], "wood", seg=8).round(60)
        post.paint("red", where=lambda c, n: 2.06 < c.z < 2.19 or .50 < c.z < .63)
        body.add(post.move(s * 1.45, .30, 0))
        body.add(lathe([(.08, 2.34), (.135, 2.41), (.14, 2.49), (.09, 2.58), (0, 2.61)], "brass", seg=10).round().move(s * 1.45, .30, 0))
        body.add(plate([(-.62, .0), (-.46, .0), (-.36, .05), (.36, .05), (.46, .0), (.62, .0), (.58, .11), (.30, .17), (.10, .27), (-.10, .27), (-.30, .17), (-.58, .11)], .15, "wood_dark").turn(z=90).move(s * 1.45, .30, 0).round(50))
    body.add(log((-1.58, .30, 2.30), (1.58, .30, 2.30), .062, "wood_light", 8, 2))
    body.add(plank(2.8, .08, .13, "wood", 4).move(0, .42, .40))
    cloth = m.node("cloth", at=(0, .30, 2.30))
    cloth.add([s.scale(.848, .80, .80) for s in quilt()])
    # the little table with its cast-iron legs
    tx, ty, tz = .90, -.66, .72
    for k in range(3):
        body.add(plank(1.30, .205, .06, ("wood_light", "#c98d54", "wood_light")[k], k + 5, bevel=.015, wobble=.008).move(tx, ty + (k - 1) * .207, tz - .03))
    for s in (-1, 1):
        for q in (-1, 1):
            body.add(tube([(tx + s * .50, ty + q * .24, tz - .05), (tx + s * .40, ty + q * .12, tz - .30), (tx + s * .46, ty + q * .20, .18), (tx + s * .52, ty + q * .30, .03)], [.04, .032, .032, .045], "iron_dark", seg=5, smooth_path=1).round())
    body.add(box(.62, .30, .035, "iron", bevel=.012, steps=1).turn(x=10).move(tx, ty, .20))
    body.add(tube([(tx - .44, ty, .22), (tx + .44, ty, .22)], .022, "iron_dark", seg=5))
    # the sewing machine: black iron with a gold heart, a red thread and a wheel
    base = box(.86, .30, .07, "iron_dark", bevel=.02, steps=1, base=True).move(tx + .02, ty, tz)
    arm = plate([(.36, .05), (.385, .30), (.37, .46), (.30, .53), (.05, .51), (-.18, .54), (-.31, .50), (-.345, .42), (-.34, .24), (-.22, .24), (-.20, .35), (.02, .38), (.12, .34), (.16, .24), (.17, .05)], .18, "iron", bevel=.035, steps=1).round(60)
    body.add(base, arm.fade("iron_light", 2, .25, .55, .6).move(tx, ty, tz))
    for x, z, r in ((.265, .25, .085), (-.27, .43, .05)):
        body.add(decal(heart(r, 12), "brass").move(tx + x, ty - .094, tz + z))
    body.add(decal([(-.16, .435), (.14, .42), (.14, .445), (-.16, .46)], "brass").move(tx, ty - .094, tz))
    body.add(lathe([(.0, .53), (.02, .53), (.02, .56), (.065, .56), (.065, .58), (.05, .59), (.05, .67), (.065, .68), (.065, .70), (0, .70)], "red", seg=7).paint("wood_light", where=lambda c, n: c.z < .585 or c.z > .675).move(tx + .16, ty, tz))
    body.add(tube([(tx + .16, ty - .04, tz + .64), (tx - .10, ty - .02, tz + .60), (tx - .28, ty - .09, tz + .50), (tx - .28, ty - .05, tz + .26)], .008, "red", seg=3))
    wheel = m.node("wheel", at=(tx + .42, ty, tz + .40))
    wheel.add(lathe([(0, -.02), (.16, -.03), (.16, .03), (.12, .02), (.05, .015), (.04, .045), (0, .05)], "iron_dark", seg=14).paint("brass", where=lambda c, n: math.hypot(c.x, c.y) > .13 or math.hypot(c.x, c.y) < .05).turn(y=90))
    wheel.add(lathe([(.018, .0), (.028, .04), (.03, .09), (0, .105)], "red", seg=6).turn(y=90).move(.015, 0, .115))
    needle = m.node("needlebar", at=(tx - .28, ty, tz + .30))
    needle.add(rod(.022, .12, "steel", seg=6, base=False), rod(.006, .12, "steel", seg=4, top=.012, base=False).move(0, 0, -.11), box(.07, .10, .015, "steel").move(0, -.02, -.195))
    # cloth under the needle, half sewn
    body.add(box(.46, .34, .02, "sky").bend(lambda v: Vector((v.x, v.y, v.z - .12 * max(0, -v.y - .10)))).move(tx - .26, ty - .05, tz + .085))
    body.add(seam([(tx - .28, ty - .20, tz + .085), (tx - .28, ty + .10, tz + .098)], (0, 0, 1), .06, "red", .010))
    # pincushion: a tomato, what else
    tom = lathe([(0, .0), (.085, .01), (.115, .06), (.095, .11), (.03, .115), (0, .10)], "red", seg=10).round().move(tx + .46, ty - .20, tz)
    body.add(tom, decal(star(5, .07, .03), "leaf_dark").turn(x=-90).move(tx + .46, ty - .20, tz + .118))
    for k, c in enumerate(("sun", "sky")):
        a = k * 2.6 + .4
        d = Vector((math.cos(a) * .5, math.sin(a) * .5, .8))
        o = Vector((tx + .46, ty - .20, tz + .07))
        body.add(tube([o, o + d * .16], .005, "steel", seg=3), ball(.020, c, .1, 1).move(*(o + d * .17)))
    # the scrap basket
    bx, by = -.95, -.60
    bask = lathe([(.24, 0), (.30, .04), (.34, .17), (.37, .33), (.33, .34), (.30, .22)], "wood_light", seg=14).round(40)
    bask.paint("wood", where=lambda c, n: (int(c.z / .12) + int((math.degrees(math.atan2(c.x, -c.y)) + 360) / 25.72)) % 2 == 0)
    body.add(bask.move(bx, by, 0))
    body.add(ring_of(.355, .34, .030, "wood_dark", 14, 4).move(bx, by, 0).round())
    for k, (c, x, y, z, a) in enumerate((("teal", -.12, -.10, .34, 10), ("pink", .14, -.06, .36, 60), ("sun", .0, .14, .40, 30), ("red", .04, -.20, .33, 80))):
        rag = ball(.19, c, detail=2, squash=.55).rough(.10, 6, k + 2).turn(x=12 * (k % 3 - 1), z=a)
        body.add(rag.move(bx + x, by + y, z))
    body.add(decal([(-.10, -.16), (.10, -.18), (.12, .06), (-.09, .05)], "sun").turn(x=-14).move(bx + .06, by - .385, .25))
    body.add(seam([(bx - .02, by - .41, .12), (bx + .14, by - .41, .11)], (0, -1, .2), .05, "red", .010))
    return m


# ---- the Great Bellows -----------------------------------------------------------------------------------------------

def clip(outline, lo, hi):
    """The part of a flat shape between x = lo and x = hi."""
    for edge, keep in ((lo, 1), (hi, -1)):
        out = []
        for i, p in enumerate(outline):
            q = outline[(i + 1) % len(outline)]
            a, b = (p[0] - edge) * keep, (q[0] - edge) * keep
            if a >= 0:
                out.append(p)
            if a * b < 0:
                t = a / (a - b)
                out.append((edge, p[1] + (q[1] - p[1]) * t))
        outline = out
    return outline


def wagon_wheel(r=.55, width=.14, spokes=6, seg=16):
    """Stands in the YZ plane, axle along X, centred. The hub is on the +X side."""
    out = []
    rim = lathe([(r * .74, -width / 2), (r, -width * .44), (r, width * .44), (r * .74, width / 2), (r * .74, -width / 2)], "wood", seg=seg).round(30)
    out.append(rim.paint("iron_dark", where=lambda c, n: math.hypot(c.x, c.y) > r * .95))
    for k in range(spokes):
        out.append(box(r * .085, r * .72, width * .45, "wood_light").move(0, -r * .42, 0).turn(z=k * 360 / spokes))
    hub = lathe([(0, -width * .5), (r * .24, -width * .5), (r * .23, width * .55), (r * .13, width * .75), (0, width * .8)], "red", seg=8).round(50)
    out.append(hub.paint("brass", where=lambda c, n: c.z > width * .6))
    return [s.turn(y=90) for s in out]


# the outline of a board: the handle at the back, the neck in front
HALF = [(.13, .60), (.17, .46), (.10, .28), (.16, .08), (.36, -.12), (.66, -.50), (.90, -1.02), (1.0, -1.60), (.92, -2.12), (.68, -2.55), (.44, -2.82), (.34, -3.02)]
BOARD = [(0, .62)] + [(-x, y) for x, y in HALF] + HALF[::-1]
# how far the bellows gape, in degrees
OPEN = 15.0


def bellows():
    """Aims up and forward. The boards are hinged at the back, where the two handles cross over like a nutcracker's."""
    tilt = -24
    m = Model("bellows", ao=.5, ao_reach=.6)
    body = m.node("body")
    hinge = Vector((0, 1.62, 1.02))
    rot = Matrix.Rotation(math.radians(tilt), 3, "X")
    aim = lambda p: hinge + rot @ Vector(p)

    def board(thick, colors, bevel):
        """Flat on z = 0, made of planks that run the long way. Its outline is BOARD."""
        out = []
        cuts = [-1.01, -.60, -.21, .21, .60, 1.01]
        for k in range(5):
            part = plate(clip(BOARD, cuts[k] + .006, cuts[k + 1] - .006), thick, colors[k % len(colors)], bevel=bevel).turn(x=-90)
            out.append(part.speckle(.04, k).round(50))
        return out
    for s in board(.11, ["wood", "#b5733f"], 0):
        bmesh.ops.transform(s.bm, matrix=Matrix.Translation(hinge) @ rot.to_4x4() @ Matrix.Translation((0, 0, -.06)), verts=s.bm.verts)
        body.add(s)
    body.add(tube([aim((-.30, 0, .02)), aim((.30, 0, .02))], .10, "brass", seg=8))
    # leather: two wedge-shaped folds that bulge between the boards
    rim = [p for p in BOARD if p[1] < .0]
    for f in (0, 1):
        n = m.node(f"leather_{f}", at=hinge, turn=(tilt, 0, 0))
        rings = []
        bm = bmesh.new()
        for t, fat in ((0, -.05), (.22, .07), (.5, .12), (.78, .07), (1, -.05)):
            ring = []
            a = math.radians(OPEN) * (f + t) / 2
            for x, y in rim:
                cx, cy = x * (1 + fat * .9 * min(1, -y)), -1.5 + (y + 1.5) * (1 + fat * .55 * min(1, -y))
                ring.append(bm.verts.new((cx, cy * math.cos(a), -cy * math.sin(a))))
            rings.append(ring)
        for a, b in zip(rings, rings[1:]):
            for i in range(len(rim)):
                j = (i + 1) % len(rim)
                bm.faces.new((a[i], a[j], b[j], b[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        skin = Shape(bm, "red").round(70)
        for face in skin.bm.faces:
            for l in face.loops:
                k = math.degrees(math.atan2(l.vert.co.z, -l.vert.co.y)) / OPEN * 2 - f
                if k < .1 or k > .9:
                    l[skin.col] = (*rgb("#8e2230"), 0)
        n.add(skin)
    # the upper board with its brass studs and a wind face that puffs its cheeks
    top = m.node("top", at=hinge, turn=(tilt - OPEN, 0, 0))
    top.add([s.move(0, 0, .06) for s in board(.11, ["#c07a45", "wood_light"], .02)])
    edge = [Vector((x, y, 0)) for x, y in BOARD[4:22]]
    for k, p in enumerate(edge):
        a = p * .985 + Vector((0, -.02, 0))
        q = Vector((a.x * .90, -1.5 + (a.y + 1.5) * .94, .115))
        top.add(stud(.055, .05, "brass", 5).move(*q))
        if 2 <= k <= 14 and k != 8:
            side = aim((p.x * 1.0, p.y, -.06))
            body.add(stick(stud(.05, .05, "brass", 5), side, rot @ Vector((p.x, (p.y + 1.5) * .6, 0))))
    # (the board leans back, so the face looks at whoever stands behind the machine)
    face = [lathe([(.56, -.01), (.60, .05), (.52, .085), (.48, .06), (0, .07)], "brass", seg=20).round(50).paint("sky", where=lambda c, n: math.hypot(c.x, c.y) < .48)]
    flat = lambda s, x, y, z=.074: face.append(s.turn(x=-90).move(x, y, z))
    for s in (-1, 1):
        flat(decal(crescent(.115, .065, 180, 7), "navy"), s * .20, .16)
        flat(decal([(-.08, -.03), (.08, .0), (.075, .04), (-.08, .02)], "navy").scale(s, 1, 1), s * .21, .23)
        face.append(ball(.15, "pink", .05, 2).scale(1, 1, .55).move(s * .24, -.09, .07))
        flat(decal(crescent(.09, .045, 230, 8, 90 + s * 40), "cream"), s * .13, .33)
    flat(decal(crescent(.09, .045, 230, 8, 90), "cream"), 0, .38)
    face.append(lathe([(.095, 0), (.10, .08), (.06, .10), (.05, .03), (0, .03)], "red", seg=10).round(60).paint("navy", where=lambda c, n: math.hypot(c.x, c.y) < .05).move(0, -.14, .07))
    top.add([s.turn(z=180).move(0, -1.52, .11) for s in face])
    # nozzle: brass and iron, with a flared lip
    noz = m.node("nozzle", at=aim((0, -2.95, .26)), turn=(tilt, 0, 0))
    horn = lathe([(0, -.14), (.36, -.14), (.40, .02), (.35, .12), (.31, .30), (.20, .95), (.185, 1.25), (.27, 1.42), (.27, 1.50), (.21, 1.51), (.15, 1.30), (0, 1.2)], "iron", seg=15).round(50)
    horn.paint("brass", where=lambda c, n: c.z < .13 or (c.z > 1.28 and n.z > -.9 and math.hypot(c.x, c.y) > .17)).paint("black", where=lambda c, n: c.z < 1.45 and c.z > 1.15 and math.hypot(c.x, c.y) < .20 and n.z > .1)
    noz.add(horn.turn(x=90))
    noz.add(lathe([(.265, .48), (.30, .52), (.30, .58), (.25, .62)], "brass", seg=16).turn(x=90))
    m.node("mouth", "nozzle", at=(0, -1.52, 0))
    # the wagon
    for s in (-1, 1):
        body.add(plank(.17, 3.3, .20, "wood_dark", 3 + s, wobble=.02).move(s * .52, .10, .60))
        body.add(plank(.15, .17, 1.42, "wood", 6 + s, wobble=.015).turn(x=-8).move(s * .52, -.92, 1.30))
        body.add(plank(.11, .13, 1.75, "wood_dark", 9 + s, wobble=.015).turn(x=48).move(s * .52, -.28, 1.10))
        body.add(plank(.14, .17, .62, "wood", 12 + s, wobble=.015).move(s * .40, 1.42, .84))
        for y, r in ((-.95, .60), (1.22, .46)):
            body.add([w.turn(x=13 * s + y * 20, z=90 - 90 * s).move(s * .90, y, r) for w in wagon_wheel(r, .16, 6, 15)])
    for y, r in ((-.95, .60), (1.22, .46)):
        body.add(tube([(-.95, y, r), (.95, y, r)], .06, "iron_dark", seg=6))
    body.add(plank(1.3, .16, .16, "wood", 20).move(0, -.94, 2.02))
    return m


# ---- the geyser ------------------------------------------------------------------------------------------------------

def geyser():
    m = Model("geyser", ao=.45, ao_reach=.4)
    body = m.node("body")
    r = random.Random(11)
    rocks = []
    for k in range(7):
        size = r.uniform(.43, .52)
        rock = boulder(size, ("#7f8fae", "#93a0b8", "#6f7c9c")[k % 3], k + 3, 2, r.uniform(.72, .90), .34).scale(1.20, .86, 1)
        rock.fade("#46557a", 2, .02, -size * .7, .8).fade("#d4ecfa", 2, size * .30, size * .85, .85)
        rocks.append(rock.turn(z=r.uniform(-25, 25)).move(0, -1.21 - r.uniform(-.04, .06), size * .42).turn(z=k * 360 / 7 + r.uniform(-4, 4)))
    for k in range(4):
        s = r.uniform(.13, .19)
        rocks.append(boulder(s, "#8796b2", k + 20, 1, .8, .3).fade("#d4ecfa", 2, 0, s, .5).move(0, -1.50, s * .4).turn(z=k * 102 + 25))
    body.add(rocks)
    # the pipe it sits on
    body.add(lathe([(.98, .0), (.98, .44), (1.03, .50), (.97, .57), (.86, .54), (0, .40)], "copper", seg=18).round(50).paint("#25314f", where=lambda c, n: math.hypot(c.x, c.y) < .84))
    lid = m.node("lid", at=(0, 0, .56))
    slab = lathe([(.90, .0), (.97, .04), (.96, .11), (.88, .15), (.80, .12), (0, .13)], "iron", seg=22).round(50)
    lid.add(slab.paint("iron_dark", where=lambda c, n: math.hypot(c.x, c.y) < .78))
    for k in range(6):
        lid.add(stud(.065, .05, "brass").move(0, -.885, .145).turn(z=k * 60))
    # the sign: a wave that curls over to the right, and a ripple below it
    wave = [(-.72, -.28), (.72, -.28), (.72, -.17), (.50, -.13), (.28, -.16), (.10, -.11), (.02, .02), (.05, .15), (.16, .22), (.30, .20), (.40, .10), (.46, -.04), (.57, .12), (.54, .28), (.40, .42), (.18, .48), (-.08, .44), (-.32, .30), (-.50, .10), (-.62, -.07), (-.72, -.17)]
    ripple = [(x, -.44 + .035 * math.sin(x * 12)) for x in [-.51 + .17 * i for i in range(7)]]
    for shape in (wave, ripple + [(x, z + .09) for x, z in reversed(ripple)]):
        sign = plate([(x * 1.02, z * 1.02 + .04) for x, z in shape], .06, "ice_light", .10).turn(x=-90).move(0, 0, .15)
        sign.paint("ice_deep", where=lambda c, n: n.z < .5)
        bmesh.ops.delete(sign.bm, geom=[f for f in sign.bm.faces if f.normal.z < -.5], context="FACES")
        lid.add(sign)
    # the grip stands up at the back
    lid.add(tube([(-.26, .68, .10), (-.28, .68, .34), (-.14, .68, .48), (.14, .68, .48), (.28, .68, .34), (.26, .68, .10)], .055, "brass", seg=6, caps=False).round())
    # four short chains hold it down, pinned to the rocks
    ch = m.node("chain", at=(0, 0, .70))
    ground = [BVHTree.FromBMesh(s.bm) for s in rocks]
    for a in (36, 138, 222, 318):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        hits = [h[0].z for h in (g.ray_cast(Vector((c * 1.30, s * 1.30, 3)), Vector((0, 0, -1))) for g in ground) if h[0]]
        pin = Vector((1.30, 0, max(hits, default=.3) - .70))
        start = Vector((.84, 0, .05))
        over = Vector((.99, 0, .04))
        part = [lathe([(.085, -.10), (.085, .06), (0, .12)], "brass", seg=6).round(40).move(*pin)]
        for k, p in enumerate((start, over.lerp(pin, .22), over.lerp(pin, .78) + Vector((0, 0, .02)))):
            link = tube([(.08, .045, 0), (0, .078, 0), (-.08, .045, 0), (-.08, -.045, 0), (0, -.078, 0), (.08, -.045, 0)], .033, "steel", seg=3, closed=True).scale(1.45, 1.1, 1).round()
            part.append(link.turn(x=80 if k % 2 else 0).turn(y=0 if k == 0 else math.degrees(math.atan2(over.z - pin.z, pin.x - over.x))).move(*p))
        ch.add([q.turn(z=a) for q in part])
    return m


# ---- the hamper ------------------------------------------------------------------------------------------------------

def hamper():
    m = Model("hamper", ao=.5, ao_reach=.35)
    body = m.node("body")
    w, d, h = 1.36, .84, .62
    for a, x, y, width, n in ((0, -w / 2, -d / 2, w, 7), (180, w / 2, d / 2, w, 5), (90, w / 2, -d / 2, d, 3), (-90, -w / 2, d / 2, d, 3)):
        body.add(wicker(width, h, n, 5).turn(z=a).move(x, y, .05))
    body.add(poles(w, d, .07, .06), poles(w, d, .66, .055))
    # lined with red cloth
    body.add(decal([(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)], "red").turn(x=-90).move(0, 0, .40))
    for a, off, width in ((0, d, w), (180, d, w), (90, w, d), (270, w, d)):
        body.add(decal([(-width / 2, .40), (width / 2, .40), (width / 2, .68), (-width / 2, .68)], "red_dark").move(0, off / 2 - .015, 0).turn(z=a))
    for sx in (-1, 1):
        for sy in (-1, 1):
            body.add(lathe([(.065, 0), (.07, .03), (.065, .70), (0, .74)], "wood_dark", seg=6).round(50).move(sx * w / 2, sy * d / 2, 0))
        body.add(tube([(sx * .68, -.17, .46), (sx * .81, -.13, .36), (sx * .81, .13, .36), (sx * .68, .17, .46)], .038, "red_dark", seg=5, smooth_path=1, caps=False).round())
        body.add(band([(sx * .42, -.48, .66), (sx * .42, -.48, .03)], out=(0, -1, 0)))
        body.add(tube([(sx * .42 + x * .11, -.515, .47 + z * .08) for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1))], .022, "brass", seg=4, closed=True))
        body.add(stitch((sx * .42, -.52, .39), (sx * .42, -.52, .57), (0, -1, 0), .018, "brass"))
    # the lid: a low woven vault, hinged at the back
    lid = m.node("lid", at=(0, .45, .68))
    vault = lambda f: (-.90 * (.5 - math.cos(math.pi * f) / 2), .03 + .30 * math.sin(math.pi * f) ** .7)
    weave = wicker(w + .06, 1.0, 7, 6)
    weave.bend(lambda v: Vector((v.x - (w + .06) / 2, *vault(1 - v.z))))
    lid.add(weave.round(60))
    lining = wicker(w + .04, 1.0, 1, 5, "red_dark", "red_dark", 1).bend(lambda v: Vector(((w + .04) / 2 - v.x, *vault(1 - v.z))) - Vector((0, 0, .02)))
    lid.add(lining.paint("red_dark").round())
    for s in (-1, 1):
        arc = [vault(i / 6) for i in range(7)]
        for way, x, c in ((s, .02, "wood"), (-s, .005, "red")):
            end = decal(arc, c).turn(z=90 * way)
            lid.add(end.scale(1, way, 1).move(s * (w / 2 + x), 0, 0))
        lid.add(tube([(s * (w / 2 + .03), y, z + .01) for y, z in arc], .045, "wood_dark", seg=5, caps=False).round())
        lid.add(band([(s * .42, y - (.03 if i == 6 else 0), z + .012) for i, (y, z) in enumerate(arc)]))
        lid.add(band([(s * .42, -.935, .06), (s * .42, -.945, -.09)], out=(0, -1, 0)))
    lid.add([s.move(0, -.45, .03) for s in poles(w + .08, .90, 0, .05)])
    # the lock: a brass button as big as a plate, sewn on with red thread
    lock = m.node("lock", at=(0, -.50, .60))
    lock.add(lathe([(.17, -.03), (.205, .0), (.205, .05), (.17, .075), (.145, .05), (0, .05)], "brass", seg=14).round(50).turn(x=90))
    for x in (-1, 1):
        for z in (-1, 1):
            lock.add(decal(oval(.030, n=5), "black").move(x * .052, -.053, z * .052))
    for s in (-1, 1):
        lock.add(stitch((-.065, -.056, s * .065), (.065, -.056, -s * .065), (0, -1, 0), .024, "red"))
    return m


# ---- the mantelpiece for keepsakes -------------------------------------------------------------------------------------

def firewood(x, z, r, long, seed):
    """The end of a log in a stack: rings, bark and no back."""
    rnd = random.Random(seed)
    s = lathe([(0, -.014), (r * .46, -.004), (r * .93, .012), (r, long)], "wood_dark", seg=7).turn(x=-90).rough(r * .16, 1.6 / r, seed)
    s.paint(shade("wood_light", rnd.uniform(-.06, .26)), where=lambda c, n: n.y < -.8).paint(shade("wood", rnd.uniform(0, .25)), where=lambda c, n: n.y < -.8 and math.hypot(c.x, c.z) < r * .42)
    s.ao = .5
    return s.round(40).turn(y=rnd.uniform(0, 45)).move(x, -long + rnd.uniform(-.05, .05), z)


def woodstore(course):
    """What the neighbours keep behind the mantelpiece: wood for the hearth under a little roof, a spare pair of mitts, and a drawing in chalk. It faces -Y, the wall is at y = 0."""
    rnd, out = random.Random(12), []
    for k, (z, h) in enumerate(((.03, .48), (.51, .36), (.87, .52), (1.39, .38), (1.77, .50), (2.27, .46))):
        course(-3.2, 3.2, z, h, 5 + (k * 2) % 3, -.34, 180, .07)
    # the stack: rows that lie in the dips of the row below, with two short logs thrown on top
    x0, x1, deep = -2.72, .42, .62
    out.append(decal([(x0, .05), (x1, .05), (x1, 1.85), (x0, 1.85)], "#4a3140").move(0, -.10, 0))
    for row in range(6):
        n = 10 - row % 2
        for k in range(n):
            x = x0 + .20 + (k + (row % 2) * .5) * .304
            if row == 5 and 3 < k < 8:      # somebody has been here already
                continue
            out.append(firewood(x, .24 + row * .262, rnd.uniform(.132, .158), deep, row * 20 + k))
    for s in (-1, 1):
        x = (x0 + x1) / 2 + s * (x1 - x0) / 2
        out += [box(.13, .13, 2.02, "wood", bevel=.02, steps=1, base=True).rough(.02, 2, 5 + s).round(50).move(x + s * .03, -.66, 0), box(.10, .60, .10, "wood_dark").turn(x=-14).move(x + s * .03, -.36, 1.94)]
    for y in (-.18, -.56):
        out.append(plank(x1 - x0 + .1, .12, .10, "wood_dark", int(-y * 30), bevel=.0).move((x0 + x1) / 2, y, .05))
    for k in range(3):      # the roof: three long boards, each on top of the next
        out.append(plank(x1 - x0 + .62 - .06 * (k % 2), .36, .07, ("teal", "#3fb0a4", "teal_dark")[k], 40 + k, bevel=.02, wobble=.02).turn(x=15).move((x0 + x1) / 2 + .03 * (k - 1), -.16 - k * .27, 2.14 - k * .075))
    # a lantern under the corner of the roof
    out.append(tube([(.98, -.04, 2.28), (.98, -.34, 2.36), (.98, -.44, 2.24)], .022, "iron", seg=5, smooth_path=1))
    out += [s.move(.98, -.44, 1.86) for s in (lathe([(0, .02), (.12, .02), (.14, .07), (.10, .08)], "iron_dark", seg=8).round(50), lathe([(.085, .08), (.115, .17), (.08, .27)], "#ffc355", .75, seg=8).round(), lathe([(.13, .26), (.09, .32), (.03, .36), (0, .37)], "red", seg=8).round(50))]
    # a spare pair of mitts on pegs, for whoever wants to help
    out.append(plank(1.5, .07, .15, "wood_light", 61, bevel=.02).move(2.06, -.10, 2.18))
    mitt = [(-.11, 0), (-.13, -.16), (-.19, -.12), (-.25, -.17), (-.24, -.27), (-.15, -.36), (-.11, -.47), (.0, -.53), (.11, -.47), (.15, -.33), (.11, 0)]
    for k, x in enumerate((1.62, 2.06, 2.50)):
        out.append(lathe([(.030, 0), (.024, .10), (.042, .13), (0, .15)], "red", seg=6).round(50).turn(x=90).move(x, -.12, 2.18))
        if k < 2:
            flip = 1 if k else -1
            pts = [(q * flip, z) for q, z in mitt][::flip]
            m = [plate(pts, .13, "red", bevel=.035).rough(.015, 5, k).round(60), box(.29, .17, .13, "cream", bevel=.04, steps=1).round(60).move(0, 0, -.01), decal(star(5, .085, .04), "sun", .1).move(.0, -.073, -.30), tube([(0, 0, .04), (-.04, 0, .12), (.0, 0, .17), (.04, 0, .12), (0, 0, .04)], .012, "sun", seg=4, caps=False)]
            out += [s.turn(y=(6, -5)[k]).move(x, -.23, 2.03) for s in m]
    # the Sun in chalk, wide awake: it was drawn by somebody who cannot wait
    chalk, mid = "#f4ead8", (2.08, .98)
    ring = lambda r, w, a0, a1, n: [(math.cos(math.radians(a0 + (a1 - a0) * i / n)) * q, math.sin(math.radians(a0 + (a1 - a0) * i / n)) * q) for q, order in ((r, range(n + 1)), (r - w, range(n, -1, -1))) for i in order]
    marks = [(ring(.30, .045, 8, 350, 18), chalk), (ring(.17, .036, 205, 335, 8), chalk)] + [([(-.024, 0), (.022, 0), (.018, .17 + .05 * (k % 2)), (-.020, .16 + .05 * (k % 2))], ("#ffd66b", chalk)[k % 2]) for k in range(10)] + [(oval(.028, .042, 8), chalk), (oval(.028, .042, 8), chalk), (heart(.085, 12), "#ff9a8a")]
    for k, (pts, c) in enumerate(marks):
        s = decal(pts, c, .06)
        if 2 <= k < 12:
            s.move(0, 0, .37).turn(y=(k - 2) * 36 + 5)
        elif k >= 12:
            s.move((-.10, .10, .68)[k - 12], 0, (.07, .08, -.22)[k - 12])
        s.ao = 0
        out.append(s.move(mid[0], -.125, mid[1]))
    # the chopping block and the axe that is always blunt
    out += [lathe([(.30, 0), (.25, .10), (.235, .40), (.215, .42), (0, .42)], "wood_dark", seg=10).rough(.03, 3, 3).paint("wood_light", where=lambda c, n: n.z > .8).round(50).move(1.28, -.62, 0)]
    axe = [plate([(-.03, 0), (.03, 0), (.028, .62), (-.028, .62)], .05, "wood", bevel=.01), plate([(-.20, .52), (-.23, .72), (-.06, .68), (.07, .68), (.07, .56), (-.06, .56)], .06, "iron_light", bevel=.015).paint("red", where=lambda c, n: c.x > -.06)]
    out += [s.move(0, 0, -.62).turn(y=152).move(1.26, -.62, .46 - .06) for s in axe]
    # ivy has found the sunny corner, and looks over the top
    def climb(path, wide, n, seed):
        rnd = random.Random(seed)
        out.append(tube([(x, -.10, z) for x, z in path], .028, "wood_dark", seg=4, smooth_path=1, caps=False).round())
        for k in range(n):
            t = k / n * (len(path) - 1)
            i, f = int(t), t - int(t)
            x, z = (path[i][q] + (path[i + 1][q] - path[i][q]) * f for q in (0, 1))
            w = wide * (1.15 - .6 * k / n)
            x, z, big, up = x + rnd.uniform(-w, w), max(.10, z + rnd.uniform(-.12, .12)), rnd.uniform(.12, .20), rnd.uniform(0, 1)
            leaf = decal([(0, -1.0), (.50, -.45), (.95, .05), (.50, .30), (0, .75), (-.50, .30), (-.95, .05), (-.50, -.45)], mix("leaf_dark", "leaf_light" if up > .75 else "leaf", up)).scale(big).bend(lambda v: Vector((v.x, v.y - .25 * abs(v.x) + .18 * abs(v.z), v.z)))
            leaf.ao = .4
            out.append(leaf.round().turn(x=rnd.uniform(-30, 5), y=rnd.uniform(-50, 50), z=rnd.uniform(-35, 35)).move(x, -.17 - up * .15, z))
    climb([(3.0, .0), (3.12, .7), (2.96, 1.3), (3.14, 1.9), (3.02, 2.5), (2.80, 2.94)], .30, 78, 1)
    climb([(3.1, 1.6), (2.9, 2.2), (2.5, 2.62), (1.9, 2.72), (1.2, 2.66)], .16, 34, 2)
    climb([(-3.26, .0), (-3.30, 1.1), (-3.22, 1.9), (-3.05, 2.5), (-2.4, 2.70)], .15, 40, 3)
    return out


def mantel():
    m = Model("mantel", ao=.5, ao_reach=.45)
    body = m.node("body")
    r = random.Random(3)
    tones = ["#b39c8d", "#9d97a3", "#c2ad98", "#a78f88", "#b8b4b8", "#c9a68c"]
    low, high, crown = 1.22, 2.06, 2.82
    # the wall: dark mortar with warm stones set into it, front and back
    body.add(box(6.5, .36, 2.80, "#8b7580", base=True).move(0, .16, 0))

    def course(x0, x1, z, h, n, y=-.02, turn=0, depth=.07):
        edges = [0.0] + sorted((i + r.uniform(-.22, .22)) / n for i in range(1, n)) + [1.0]
        for a, b in zip(edges, edges[1:]):
            w = (b - a) * (x1 - x0) - .05
            s = tile(w, h - .05, depth + r.uniform(0, .04), r.choice(tones), r.random())
            s.ao = .35
            body.add(s.move(x0 + (a + b) / 2 * (x1 - x0), y, z + h / 2).turn(z=turn))
    # behind the shelves it is papered, so that the keepsakes stand out
    for z0, z1 in ((low, high), (high, crown)):
        for k in range(18):
            x0, x1 = -3.06 + k * .34, -3.06 + (k + 1) * .34
            strip = decal([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], "butter" if k % 2 else "#ffc98a").fade("#d9845c", 2, z0 + .35, z0, .45).move(0, -.05, 0)
            strip.ao = .12
            body.add(strip)
    for k, z in enumerate((.02, .42, .80)):
        course(-3.2, -1.02, z, .38, 3 + k % 2)
        course(1.02, 3.2, z, .38, 3 + (k + 1) % 2)
    for s in woodstore(course):
        body.add(s.turn(z=180).move(0, .34, 0))
    # stout corner pillars
    for s in (-1, 1):
        for k in range(4):
            body.add(box(.46, .72, .66, tones[(k * 2 + (s > 0)) % 6], bevel=.06, steps=1).rough(.03, 2, k + 5 * s).round(50).speckle(.04, k).move(s * 3.26, .02, .34 + k * .69))
    # the shelves: thick planks on carved brackets
    for z, d in ((low, .74), (high, .68)):
        body.add(plank(6.16, d, .12, "wood", int(z * 10), bevel=.03).move(0, .02 - (d - .36) / 2 - .06, z))
        body.add(plank(6.16, .07, .10, "wood_dark", int(z * 9), bevel=.0).move(0, -.36 - (d - .68), z - .09))
        for x in (-2.2, -1.12, 1.12, 2.2) if z == low else (-2.4, -.8, .8, 2.4):
            body.add(plate([(-.40, .0), (-.40, -.07), (-.24, -.12), (-.14, -.26), (0, -.34), (0, 0)], .13, "wood_dark").turn(z=90).move(x, .0, z - .06))
    # the crown: one mighty beam with hearts and stars cut into it
    body.add(plank(7.0, .84, .24, "wood_light", 31, bevel=.05).move(0, .04, crown + .02))
    body.add(plank(6.7, .74, .10, "wood_dark", 32, bevel=.0).move(0, .04, crown - .12))
    for k in range(7):
        x = (k - 3) * .92
        shape = heart(.10, 14) if k % 2 else star(5, .115, .055)
        body.add(decal(shape, "red" if k % 2 else "sun", .1).move(x, -.392, crown + .03))
    # the fireplace: a round arch with a fire that never goes out
    n = 9
    for k in range(n):
        a0, a1 = math.pi * k / n, math.pi * (k + 1) / n
        ri, ro = .70, 1.00 + (.06 if k == n // 2 else 0)
        pts = [(math.cos(a) * q, math.sin(a) * q * .62 + .46) for q, a in ((ri, a0 + .02), (ro, a0 + .02), (ro, a1 - .02), (ri, a1 - .02))]
        stone = plate(pts, .26, "terracotta" if k % 2 else "#e08a5c")
        body.add(stone.speckle(.05, k).move(0, -.10, 0))
    for s in (-1, 1):
        body.add(box(.30, .30, .46, "#e08a5c", bevel=.03, steps=1, base=True).round(50).move(s * .85, -.10, 0))
    hole = [(.70, 0), (.70, .46)] + [(math.cos(a) * .70, math.sin(a) * .70 * .62 + .46) for a in [math.pi * k / 8 for k in range(1, 8)]] + [(-.70, .46), (-.70, 0)]
    back = decal(hole, "#3a2230").fade("ember", 2, .75, .0, .85)
    back.ao = .3
    body.add(back.move(0, -.03, 0))
    body.add(plank(2.1, .40, .07, "stone_light", 8, bevel=.02).move(0, -.28, .035))
    for k, (x, h, w) in enumerate(((-.30, .42, .13), (-.04, .62, .17), (.26, .46, .14))):
        body.add(flame(h, w, "ember", 1, 6, seed=k).move(x, -.10, .10), flame(h * .6, w * .6, "flame", 1, 5, seed=k).move(x, -.19, .10))
    for k in (-1, 1):
        body.add(log((-.42, -.16 - .03 * k, .13 + .03 * k), (.42, -.20 + .05 * k, .15 - .03 * k), .065, "wood", 6, k + 2))
    # two socks hang out to dry, and there is wood for the night
    sock = [(-.09, .0), (-.09, -.22), (-.12, -.30), (-.06, -.38), (.10, -.38), (.19, -.35), (.20, -.27), (.12, -.22), (.09, -.18), (.09, .0)]
    for x, c, q in ((-1.36, "red", "cream"), (1.40, "teal", "sun")):
        s = plate(sock, .10, c).paint(q, where=lambda v, n: v.x > .12)
        body.add(s.round(50).move(x, -.43, low - .17), box(.22, .13, .08, q, bevel=.02, steps=1).move(x, -.43, low - .18))
    for k, (x, z) in enumerate(((-2.62, .11), (-2.38, .11), (-2.14, .11), (-2.50, .31), (-2.26, .31), (-2.38, .51))):
        body.add(log((x, -.50 - .03 * (k % 2), z), (x, -.04, z), .115, "wood_dark", 7, k))
    # a brass plate below every place, waiting for a name
    for row, (z, d) in enumerate(((low, .74), (high, .68))):
        for k in range(9):
            x = (k - 4) * .67
            y = .02 - (d - .36) / 2 - .06
            tag = decal([(-.09, -.028), (.09, -.028), (.09, .028), (-.09, .028)], "brass", .12)
            body.add(tag.move(x, y - d / 2 - .012, z))
            m.node(f"slot_{row * 9 + k}", at=(x, y - .02, z + .06))
    return m


# ---- village furniture -----------------------------------------------------------------------------------------------

def signpost():
    m = Model("signpost", ao=.5, ao_reach=.35)
    body = m.node("body")
    lean = lambda v: Vector((v.x + .07 * math.sin(v.z * 2.1), v.y + .04 * math.sin(v.z * 1.6 + 1), v.z))
    body.add(lathe([(.13, 0), (.11, .25), (.095, 1.1), (.088, 2.1), (.06, 2.16), (0, 2.17)], "wood_dark", seg=8).rough(.02, 4, 2).bend(lean).round(50))
    for k in range(5):
        body.add(boulder(.15 + .03 * (k % 2), ("#b39c8d", "#9d97a3", "#c2ad98")[k % 3], k, 1, .75, .3).move(0, -.19, .06).turn(z=k * 72 + 20))
    # three arms: home (a heart), the sunny side (a sun), the far ice (a diamond)
    arms = ((1, 1.80, 8, "red", heart(.11, 14), "cream"), (-1, 1.42, -6, "sun", star(8, .12, .075), "red"), (1, 1.05, -10, "teal", star(4, .13, .065), "ice_light"))
    for k, (s, z, tip, c, sign, ink) in enumerate(arms):
        shape = [(-.24, -.13), (.56, -.14), (.80, .01), (.55, .15), (-.23, .13), (-.18, .01)]
        arm = whole(plate(shape, .075, c, bevel=.018)).rough(.015, 5, k).round(50)
        arm.paint(shade(c, -.28), where=lambda v, n: abs(n.y) < .5)
        parts = [arm, decal(sign, ink).move(.40, -.044, .005), decal(sign, ink).turn(z=180).move(.40, .044, .005)]
        for x in (-.05, .07):
            parts.append(stick(stud(.024, .02, "brass"), (x, -.038, .05 * (1 if x > 0 else -1)), (0, -1, 0)))
        parts += seam([(-.15, -.040, -.095), (.52, -.040, -.10)], (0, -1, 0), .12, shade(c, .45), .010)
        parts += seam([(-.15, -.040, .10), (.52, -.040, .11)], (0, -1, 0), .12, shade(c, .45), .010)
        for q in parts:
            if s < 0:
                q.scale(-1, 1, 1)
            body.add(q.turn(y=-tip * s, z=(8, -10, -14)[k]).move(*lean(Vector((0, -.125, z)))))
    # somebody lost a mitten; somebody else put it where it can be found
    mit = [(-.09, .0), (.09, .0), (.11, .16), (.09, .29), (.0, .34), (-.08, .29), (-.11, .17), (-.18, .22), (-.23, .18), (-.19, .09), (-.10, .04)]
    top = lean(Vector((0, 0, 2.06)))
    body.add(whole(plate([(x * 1.1, z) for x, z in mit], .13, "orange", bevel=.035)).round(60).turn(y=10).move(*top))
    body.add(lathe([(.11, -.05), (.135, -.03), (.135, .04), (.11, .06), (.0, .05)], "cream", seg=10).round().turn(y=10).move(*top))
    return m


def bunting():
    m = Model("bunting", ao=.25, ao_reach=.2, ground=False)
    body = m.node("body")
    rope = lambda x: Vector((x, 0, -.8 * (1 - (x / 3) ** 2)))
    body.add(tube([rope(-3 + 6 * k / 18) for k in range(19)], .024, "cream_dark", seg=4).round())
    colors = ["red", "sun", "teal", "cream", "orange", "pink", "sky"]
    inks = ["cream", "red", "sun", "red", "cream", "red", "cream"]
    long = .54
    for k in range(11):
        x = -2.60 + .52 * k
        a, b = rope(x - .215), rope(x + .215)
        mid, down = (a + b) / 2, Vector((b.z - a.z, 0, -(b.x - a.x))).normalized()
        swing = .05 * (-1) ** k
        # each flag bellies a little, forwards or backwards
        bulge = lambda p: swing * (1 - abs((p - mid).dot(down) / long * 2 - 1))
        flag = lambda: [a, b, (b + mid + down * long) / 2 + Vector((.02, 0, 0)), mid + down * long, (a + mid + down * long) / 2 - Vector((.02, 0, 0))]
        c = colors[k % 7]
        for y, way in ((0, 1), (.014, -1)):
            bm = bmesh.new()
            v = [bm.verts.new((p.x, bulge(p) + y, p.z)) for p in flag()]
            for f in ((0, 4, 2, 1), (4, 3, 2)):
                bm.faces.new([v[i] for i in f[::way]])
            s = Shape(bm, c if way > 0 else shade(c, -.12)).round(60).fade(shade(c, -.22), 2, mid.z - .15, mid.z - long)
            s.bm.normal_update()
            if (next(iter(s.bm.faces)).normal.y > 0) == (way > 0):
                bmesh.ops.reverse_faces(s.bm, faces=s.bm.faces)
            body.add(s)
        pic = decal((heart(.10, 14), star(5, .115, .055), oval(.085, n=9))[k % 3], inks[k % 7]).turn(y=-math.degrees(math.atan2(b.z - a.z, b.x - a.x)))
        body.add(pic.move(*(mid + down * .19)).bend(lambda p: Vector((p.x, bulge(p) - .010, p.z))))
        body.add(stitch(a + down * .01, b + down * .01, (0, -1, 0), .026, shade(c, -.25)))
    for s in (-1, 1):
        body.add(ball(.06, "red", detail=1).move(s * 3, 0, 0).round())
        body.add(tube([(s * 3, 0, 0), (s * 2.99, -.01, -.14), (s * 3.02, 0, -.26)], [.02, .03, .045], "cream", seg=5))
    return m


def bundle():
    m = Model("bundle", ao=.5, ao_reach=.25)
    body = m.node("body")
    sack = lathe([(0, .0), (.17, .01), (.27, .09), (.30, .21), (.26, .33), (.15, .42), (.07, .46), (.06, .49)], "red", seg=16).round()
    sack.bend(lambda v: Vector((v.x * (1 + .06 * math.sin(math.atan2(v.y, v.x) * 3)), v.y, v.z)))
    sack.fade(shade("red", -.22), 2, .16, 0)
    skin = BVHTree.FromBMesh(sack.bm)
    body.add(sack.move(-.05, 0, 0))
    for a, z, r in ((0, .20, .058), (50, .31, .048), (-48, .30, .050), (34, .11, .046), (-30, .09, .042), (95, .20, .058), (-96, .18, .058), (145, .29, .052), (-150, .27, .052), (180, .14, .058), (120, .08, .042), (4, .36, .036), (-120, .38, .036)):
        d = Vector((math.sin(math.radians(a)), -math.cos(math.radians(a)), 0))
        p, n, _, _ = skin.ray_cast(Vector((0, 0, z)) + d, -d)
        body.add(stick(spot(r, "cream", 10, .010), p + Vector((-.05, 0, 0)), n))
    # the knot and its four ears
    top = Vector((-.05, 0, .48))
    body.add(ball(.085, "red", detail=2, squash=.8).fade(shade("red", -.2), 2, .0, -.07).move(*top))
    for a, h in ((20, .15), (110, .11), (200, .16), (290, .12)):
        ear = tube([(.03, 0, 0), (.13, 0, .07), (.22, 0, h * .8)], [.035, .062, .008], "red", seg=6).scale(1, 1.5, .7).round()
        body.add(ear.turn(z=a).move(*top))
    # the stick it hung from still stands by it
    body.add(log((.42, .06, .0), (-.24, -.02, .94), .034, "wood", 7, 3))
    body.add(tube([(.01 + .075 * math.sin(a), .01 + .075 * math.cos(a), .53 + .03 * math.sin(a)) for a in [2 * math.pi * k / 8 for k in range(8)]], .022, "red_dark", seg=4, closed=True))
    # a coal peeps out, to say whose it is
    body.add(ball(.07, "iron_dark", detail=1).rough(.02, 9).flat().move(.22, -.20, .05), ball(.055, "ember", .9, 1).rough(.02, 9, 2).flat().move(.31, -.12, .04))
    return m


# ---- what you earn ---------------------------------------------------------------------------------------------------

def seed():
    m = Model("seed", ao=.2, ao_reach=.1, ground=False)
    body = m.node("body")
    grain = lathe([(0, .0), (.100, .022), (.153, .09), (.150, .165), (.105, .25), (.042, .325), (0, .355)], "sun", .35, seg=18).round()
    grain.fade("#ffe88c", 2, .04, .20).fade("sun", 2, .20, .34)
    grain.paint("#f5891f", .35, where=lambda c, n: (math.degrees(math.atan2(c.x, -c.y)) + 360) % 60 < 20)
    body.add(grain.turn(z=-10).scale(1.08, .88, 1))
    body.add(tube([(0, 0, .33), (.005, 0, .385)], [.018, .013], "stem", .3, seg=4).round())
    for s in (-1, 1):
        leaf = hull([(0, 0, .38), (s * .05, -.028, .405), (s * .05, .028, .405), (s * .125, 0, .45), (s * .05, 0, .375), (s * .06, 0, .425)], "leaf_light", .3).round()
        body.add(leaf)
    return m


def spool():
    m = Model("spool", ao=.35, ao_reach=.12)
    body = m.node("body")
    body.add(lathe([(0, 0), (.19, 0), (.205, .065), (.14, .088)], "wood_light", seg=12).round(50), lathe([(.14, .412), (.205, .435), (.19, .50), (0, .50)], "wood_light", seg=12).round(50))
    body.add(decal(oval(.055, n=8), "wood_dark").turn(x=-90).move(0, 0, .502))
    # seven turns of thread, one for every colour
    hues = ["red", "orange", "sun", "leaf", "teal", "#4f7fe0", "#a05ad0"]
    step = .33 / 7
    profile = [(.140, .085)]
    for k in range(7):
        profile += [(.174, .085 + (k + .5) * step), (.148, .085 + (k + 1) * step)]
    thread = lathe(profile, "red", .10, seg=10).round(80)
    for k, h in enumerate(hues):
        thread.paint(h, .10, where=lambda c, n: int((.415 - c.z) / step) == k)
    body.add(thread)
    # the needle leans on it, with a tail of thread
    a, b = Vector((.20, -.185, .02)), Vector((-.17, -.185, .60))
    body.add(tube([a, a.lerp(b, .12), b], [.002, .015, .016], "ice_light", .15, seg=5).round())
    eye = tube([(math.cos(q) * .022, 0, math.sin(q) * .045) for q in [2 * math.pi * k / 6 for k in range(6)]], .010, "ice_light", .15, seg=3, closed=True)
    body.add(eye.turn(y=-32.5).move(*(b + (b - a).normalized() * .038)))
    body.add(tube([(-.185, -.19, .64), (-.27, -.15, .58), (-.26, -.11, .45), (-.15, -.06, .40)], .013, "red", .1, seg=3, caps=False).round())
    return m


def button():
    m = Model("button", ao=.45, ao_reach=.10, ground=False)
    body = m.node("body")
    disc = lathe([(0, -.035), (.21, -.035), (.25, .0), (.232, .046), (.196, .046), (.172, .016), (0, .020)], "teal", .08, seg=20).round(50)
    disc.paint("#3fd0c4", .12, where=lambda c, n: math.hypot(c.x, c.y) > .18 and c.z > .01).paint("teal_dark", .05, where=lambda c, n: c.z < -.02)
    body.add(disc.turn(x=90).move(0, 0, .25))
    for x in (-1, 1):
        for z in (-1, 1):
            rim = lathe([(.052, -.002), (.030, .007)], "#3fd0c4", .1, seg=7).round()
            body.add(rim.turn(x=90).move(x * .062, -.020, .25 + z * .062))
            body.add(decal(oval(.034, n=7), "#0b2f3a").move(x * .062, -.0265, .25 + z * .062))
    for s in (-1, 1):
        body.add(stitch((-.075, -.027, .25 - s * .075), (.075, -.027, .25 + s * .075), (0, -1, 0), .026, "sun", .15))
    return m


# a puff is a heap of balls: (middle, radius)
PUFF = [((0, -.03, -.03), .275), ((.205, .02, -.11), .160), ((-.205, .02, -.11), .160), ((.135, .02, .155), .165), ((-.145, .02, .125), .160), ((-.01, .05, .215), .150), ((.115, .145, -.005), .205), ((-.115, .150, -.01), .200)]
FLUFF, BLUSH = "#fbfdff", "#f7b7bd"


def heap(balls, up):
    """Balls that melt into each other: (middle, radius, detail). What lies inside another ball is left out, the folds are blushed."""
    out = []
    for k, (c, r, detail) in enumerate(balls):
        s = ball(r, FLUFF, .25, detail).turn(z=k * 20, x=k * 33).move(*c)
        others = [(Vector(q), w) for q, w, _ in balls if q != c]
        deep = {v: max(1 - (v.co - q).length / w for q, w in others) for v in s.bm.verts}
        for f in s.bm.faces:
            for l in f.loops:
                low = max(0, min(1, (-.02 - l.vert.co.z) / .30)) * .55
                l[s.col] = (*mix(FLUFF, BLUSH, max(low, min(1, max(0, 1 + deep[l.vert] / .16)) * .75)), .25)
        bmesh.ops.delete(s.bm, geom=[f for f in s.bm.faces if min(deep[v] for v in f.verts) > .02], context="FACES")
        out.append(s.move(0, 0, up))
    return out


def puff():
    m = Model("puff", ao=.12, ao_reach=.12, ground=False)
    body = m.node("body")
    up = .345
    body.add(heap([(c, r, 2) for c, r in PUFF], up))
    c, r = Vector(PUFF[0][0]) + Vector((0, 0, up)), PUFF[0][1]

    def face(x, z, d=.004):
        """A point on the front of the biggest ball."""
        return c + Vector((x, 0, z)) + Vector((0, -math.sqrt(r * r - x * x - z * z) - d, 0))
    for s in (-1, 1):
        # asleep: two soft arcs
        arc = [(s * .105 + math.cos(a) * .052, .048 - math.sin(a) * .038) for a in [math.pi * k / 4 for k in range(5)]]
        bm = bmesh.new()
        rows = [[bm.verts.new(face(x, z - h)) for x, z in arc] for h in (0, .024)]
        for i in range(4):
            bm.faces.new((rows[0][i], rows[0][i + 1], rows[1][i + 1], rows[1][i]))
        body.add(Shape(bm, "#5a3d63"))
        body.add(decal(oval(.046, .030, 6), "#ff9499", .2).turn(z=s * 38).move(*face(s * .170, -.045, .006)))
        body.add(ball(.075, "#ffab9c", .12, 1).scale(1, 1.25, .75).round().move(s * .11, -.06, .055))
    body.add(decal(oval(.018, .023, 5), "#5a3d63").move(*face(0, -.030)))
    return m


def puff_lite():
    """The same, seen from far away, or by the hundred: the outline of the heap seen from the front, blown up like a cushion."""
    m = Model("puff_lite", ao=.12, ao_reach=.12, ground=False)
    body = m.node("body")

    def reach(a):
        """How far the outline is from the middle, in direction a."""
        d, far = Vector((math.sin(a), 0, math.cos(a))), 0
        for c, r in PUFF[:6]:
            c = Vector((c[0], 0, c[2]))
            h = d.dot(c) ** 2 - c.length_squared + r * r
            if h > 0:
                far = max(far, d.dot(c) + math.sqrt(h))
        return far
    n = 360
    far = [reach(2 * math.pi * i / n) for i in range(n)]
    folds = [i for i in range(n) if far[i] <= far[i - 1] and far[i] < far[(i + 1) % n] and far[i] < max(far[(i + q) % n] for q in range(-20, 21)) - .004]
    rim = []
    for i, j in zip(folds, folds[1:] + [folds[0] + n]):
        rim += [(i, 1)] + [(i + (j - i) * f, 0) for f in (.2, .5, .8)]
    bm = bmesh.new()
    s = Shape(bm)
    tint = {}

    def corner(i, k, y, fold=0):
        a = 2 * math.pi * i / n
        v = bm.verts.new((math.sin(a) * far[int(i) % n] * k, y, math.cos(a) * far[int(i) % n] * k))
        tint[v] = mix(FLUFF, BLUSH, max(fold * .8, max(0, min(1, (-.02 - v.co.z) / .30)) * .55))
        return v
    edge = [corner(i, 1, .03, fold) for i, fold in rim]
    for y, way in ((-.30, 1), (.33, -1)):
        middle = corner(0, 0, y)
        ring = [corner(rim[q][0], .66, y * .72 + .01) for q in range(2, len(rim), 4)]
        for q, v in enumerate(ring):
            w = ring[(q + 1) % len(ring)]
            e = [edge[(q * 4 + d) % len(edge)] for d in range(5)]
            for f in ((middle, v, w), (v, e[0], e[1]), (v, e[1], e[2]), (v, e[2], e[3]), (v, e[3], e[4]), (v, e[4], w)):
                bm.faces.new(f[::way])
    for f in bm.faces:
        for l in f.loops:
            l[s.col] = (*tint[l.vert], .25)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    body.add(s.round().move(0, 0, .345))
    for s in (-1, 1):
        body.add(decal([(-.052, .016), (.0, -.028), (.052, .016), (0, -.002)], "#5a3d63").turn(z=s * 22).move(s * .105, -.288, .365))
        body.add(lathe([(.08, 0), (0, .10)], "#ffab9c", .12, seg=4).round().scale(1, 1.2, 1).move(s * .11, -.06, 0))
    return m


def lantern_post():
    m = Model("lantern_post", ao=.5, ao_reach=.35)
    body = m.node("body")
    body.add(lathe([(.30, 0), (.30, .08), (.22, .13), (.20, .34), (.12, .42), (.10, .48)], "iron_dark", seg=10).round(50))
    body.add(lathe([(.085, .46), (.07, 1.4), (.06, 2.42)], "iron", seg=9).fade("iron_light", 2, 1.0, 2.5, .5).round())
    for z, r in ((.50, .115), (1.50, .095), (2.40, .10)):
        body.add(lathe([(r * .6, z - .04), (r, z - .015), (r, z + .015), (r * .6, z + .04)], "brass", seg=9).round(60))
    # a bar for a ladder, or for a bird
    body.add(tube([(-.27, 0, 2.22), (.27, 0, 2.22)], .025, "iron", seg=5))
    for s in (-1, 1):
        body.add(ball(.045, "brass", detail=1).round().move(s * .28, 0, 2.22))
        body.add(tube([(s * .05, 0, 2.02), (s * .17, 0, 2.06), (s * .20, 0, 2.20)], .02, "iron", seg=4, smooth_path=1, caps=False).round())
    # the lantern: a fat glass pear with a hat
    body.add(lathe([(.05, 2.42), (.17, 2.48), (.21, 2.54), (.19, 2.58), (0, 2.58)], "iron_dark", seg=10).round(50))
    lit = m.node("lit", at=(0, 0, 2.58))
    glass = lathe([(.15, -.02), (.235, .12), (.265, .27), (.235, .42), (.19, .50)], "flame", 1, seg=10).round()
    lit.add(glass.fade("#ffe9a8", 2, .0, .34, .9).fade("ember", 2, .38, .52, .5))
    for k in range(5):
        rib = tube([(0, -.17, 2.56), (0, -.255, 2.70), (0, -.285, 2.85), (0, -.255, 3.0), (0, -.20, 3.09)], .018, "iron_dark", seg=4, caps=False).round()
        body.add(rib.turn(z=k * 72 + 36))
    body.add(lathe([(.20, 3.04), (.33, 3.03), (.35, 3.07), (.24, 3.17), (.10, 3.28), (.0, 3.31)], "red", seg=12).round(60).fade("#ff7a5a", 2, 3.08, 3.3, .7))
    body.add(ball(.06, "brass", detail=2).move(0, 0, 3.34))
    return m


def stool():
    m = Model("stool", ao=.5, ao_reach=.25)
    body = m.node("body")
    seat = lathe([(0, .41), (.19, .41), (.235, .435), (.24, .475), (.21, .50), (0, .492)], "wood_light", seg=14).round(50)
    body.add(seat.paint("wood", where=lambda c, n: n.z < .3 and c.z < .44))
    # a cushion with a button in the middle
    body.add(lathe([(.20, .485), (.225, .52), (.19, .56), (.05, .565), (0, .545)], "red", seg=14).round().paint("red_dark", where=lambda c, n: c.z < .50))
    body.add(stud(.03, .025, "sun", 6).move(0, 0, .55))
    for k in range(3):
        leg = tube([(0, -.13, .43), (0, -.17, .24), (0, -.215, .0)], [.042, .036, .046], "wood", seg=7).round(60)
        body.add(leg.paint("wood_dark", where=lambda c, n: c.z < .05).turn(z=k * 120 + 15))
    ends = [Vector((math.sin(math.radians(a)) * .172, -math.cos(math.radians(a)) * .172, .20 + .02 * k)) for k, a in enumerate((15, 135, 255))]
    for k in range(3):
        body.add(tube([ends[k], ends[(k + 1) % 3]], .018, "wood_dark", seg=5, caps=False))
    return m


def crate():
    m = Model("crate", ao=.5, ao_reach=.3)
    body = m.node("body")
    w = .90
    body.add(box(w - .10, w - .10, w - .06, "#5d3a2c", base=True).move(0, 0, .03))
    for side in range(4):
        for k in range(3):
            c = ("wood_light", "#c08a52", "#cf9a62")[(k + side) % 3]
            board = tile(w - .16, .245, .035, c, side * 7 + k, .018)
            board.ao = .4
            body.add(board.move(0, -(w / 2 - .05), .20 + k * .25).turn(z=side * 90))
    for k in range(4):
        body.add(tile(.20, w - .04, .04, ("wood_light", "#c08a52")[k % 2], k + 40, .018).turn(x=-90).move(-.315 + k * .21, 0, w - .04))
    for sx in (-1, 1):
        for sy in (-1, 1):
            body.add(plank(.13, .13, w, "wood", sx + 2 * sy + 5, bevel=.02, wobble=.008).move(sx * (w / 2 - .065), sy * (w / 2 - .065), w / 2))
    for side in range(4):
        for z in (.065, w - .065):
            body.add(box(w - .24, .07, .12, "wood").move(0, -(w / 2 - .035), z).turn(z=side * 90))
            for x in (-1, 1):
                body.add(stick(lathe([(.024, -.006), (0, .02)], "brass", seg=6).round(), (x * (w / 2 - .065), -(w / 2), z), (0, -1, 0)).turn(z=side * 90))
        if side % 2 == 0:
            body.add(decal(heart(.15, 16), "red").move(0, -(w / 2 - .05) - .042, .45).turn(z=side * 90))
    return m


MODELS = {
    "hearth": hearth, "kettle": kettle, "quilt_stand": quilt_stand, "bellows": bellows, "geyser": geyser, "hamper": hamper, "mantel": mantel,
    "signpost": signpost, "bunting": bunting, "bundle": bundle, "lantern_post": lantern_post, "stool": stool, "crate": crate,
    "seed": seed, "spool": spool, "button": button, "puff": puff, "puff_lite": puff_lite,
}

if __name__ == "__main__":
    run("works", MODELS)
