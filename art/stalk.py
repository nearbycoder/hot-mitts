"""The Sunstalk: a giant friendly beanstalk in a pot with a face, put together by the game from pieces. And the dandelion Coalby floats home with."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *


def sheet(rows, color, glow=0.0, smooth=180.0):
    """A skin over rows of points, each row as long as the others. Its front is the side from which the rows run upwards and the points run to the right."""
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rows]
    for a, b in zip(vs, vs[1:]):
        for k in range(len(a) - 1):
            bm.faces.new((a[k], a[k + 1], b[k + 1], b[k]))
    return Shape(bm, color, glow).round(smooth)


def tint(shape, fn):
    """fn(position, old colour) -> colour, corner by corner. Glow stays."""
    for f in shape.bm.faces:
        for l in f.loops:
            o = l[shape.col]
            l[shape.col] = (*rgb(fn(l.vert.co, tuple(o[:3]))), o[3])
    return shape


# ---- the pot ---------------------------------------------------------------------------------------------------------

POT = [(0, 0), (.96, 0), (1.06, .06), (1.24, .38), (1.38, .78), (1.45, 1.14), (1.57, 1.17), (1.61, 1.25), (1.59, 1.44), (1.52, 1.50), (1.41, 1.50), (1.35, 1.24)]


def on_pot(shapes, a, z, out=0.0):
    """Puts something that was drawn around the origin, facing -Y, onto the side of the pot: a degrees around, z metres up."""
    for (r0, z0), (r1, z1) in zip(POT[2:5], POT[3:6]):
        if z0 <= z <= z1:
            r, lean = r0 + (r1 - r0) * (z - z0) / (z1 - z0), math.degrees(math.atan2(r1 - r0, z1 - z0))
    for s in shapes if isinstance(shapes, list) else [shapes]:
        s.turn(x=lean).move(0, -r - out, z).turn(z=a)
    return shapes


def planter():
    m = Model("planter", ao=.5, ao_reach=.5)
    body = m.node("body")
    pot = lathe(POT, "terracotta", seg=26, smooth=42)
    pot.fade("terracotta_dark", 2, .55, .0, .9).fade(shade("terracotta", .20), 2, .9, 1.5, .8)
    body.add(pot.rough(.025, 1.6, 2))
    # carved diamonds around the rim, and an iron hoop with rivets
    for k in range(2, 17):
        body.add(lathe([(.125, 0), (0, .045)], "sun" if k % 2 else "cream", seg=4, smooth=0).scale(1.15, .85, 1).turn(x=90).move(0, -1.585, 1.335).turn(z=19 * k + 8.5))
    body.add(lathe([(1.13, .17), (1.215, .20), (1.235, .28), (1.19, .31)], "iron", seg=26, smooth=40))
    for k in range(9):
        body.add(lathe([(.036, 0), (0, .03)], "brass", seg=6).turn(x=90 + 14).move(0, -1.215, .24).turn(z=40 * k + 20))
    # ears: two handles with a brass ring
    for s in (1, -1):
        body.add(tube([(s * 1.36, 0, 1.0), (s * 1.72, 0, 1.08), (s * 1.87, 0, .86), (s * 1.72, 0, .62), (s * 1.28, 0, .58)], [.12, .115, .11, .105, .12], "terracotta", seg=6, smooth_path=1).round().fade("terracotta_dark", 2, 1.0, .5, .7))
        body.add(tube([(s * 1.83, math.sin(a) * .14, .63 - math.cos(a) * .16) for a in [2 * math.pi * k / 7 for k in range(7)]], .034, "brass", seg=4, closed=True))
    # the face: big carved eyes that look at whoever brings dinner, brows, a nose and curly cheeks
    dark = "#54241f"
    for s in (1, -1):
        socket = lathe([(.265, -.04), (.31, .03), (.255, .075), (.225, .03)], shade("terracotta", .22), seg=13, smooth=70).scale(1, 1.1, 1).turn(x=90)
        white = lathe([(.24, .02), (0, .07)], "eye", .12, seg=13).round().scale(1, 1.1, 1).turn(x=90)
        pupil = lathe([(.145, .0), (.115, .03), (0, .04)], dark, seg=10).round().scale(1, 1.18, 1).turn(x=90).move(-s * .04, -.055, .015)
        spark = lathe([(.048, 0), (0, .014)], "white", .7, seg=6).turn(x=90).move(-s * .04 + .045, -.094, .08)
        white.ao = pupil.ao = 0
        body.add(on_pot([socket, white, pupil, spark], s * 22, .82))
        brow = tube([(s * .24, .05, -.07), (s * .10, -.02, .045), (-s * .08, -.02, .085), (-s * .22, .03, .045)], [.04, .068, .068, .042], "terracotta_dark", seg=5, smooth_path=1).round()
        body.add(brow.move(0, -1.63, 1.31).turn(z=s * 21))
        curl = [(math.cos(a) * (.035 + .024 * a) * -s, -.01, math.sin(a) * (.035 + .024 * a)) for a in [k * 1.1 for k in range(6)]]
        body.add(on_pot(tube(curl, [.024 + .0035 * k for k in range(6)], "salmon", seg=4), s * 39, .50, .02))
    body.add(on_pot(lathe([(.16, -.02), (.145, .08), (.08, .15), (0, .17)], shade("terracotta", .15), seg=9).round().turn(x=90), 0, .90, .0))
    # a crack that somebody mended
    crack = [(-.10, .28), (.03, .16), (-.05, .02), (.07, -.10), (.0, -.26)]
    body.add(on_pot([tube([(x, -.004, z) for x, z in crack], .018, dark, seg=3)] + [box(.18, .025, .055, "brass").turn(y=a).move(x, -.022, z) for x, z, a in ((-.03, .21, 10), (-.01, .06, -12), (.02, -.13, 8))], 66, .74))
    # moss
    r = random.Random(4)
    tuft = lambda w, h, a: lathe([(w, -.05), (w * .8, h * .65), (0, h)], "leaf", seg=8).round().rough(.07, 5, a).fade("leaf_dark", 2, h * .6, -.05).fade("leaf_light", 2, h * .6, h * 1.1, .6)
    for a, w in ((58, .32), (-112, .34), (-134, .24), (158, .28)):
        body.add(tuft(w, .13, a).turn(x=6).move(0, -1.47, 1.48).turn(z=a))
    for a, w in ((-40, .25), (-54, .17), (105, .27), (-165, .25)):
        body.add(tuft(w, .21, a).move(0, -1.06, .02).turn(z=a))
    # ---- the mouth: a brass funnel that swallows puffs. It points forward and a little up.
    mouth = m.node("mouth", at=(0, -1.28, .42), turn=(-20, 0, 0))
    lip = lathe([(.19, -.04), (.21, .12), (.31, .235), (.365, .25), (.375, .29), (.335, .31), (.22, .22), (.16, .135), (0, .12)], "brass", seg=18, smooth=50).turn(x=90)
    lip.paint("#3a1c22", where=lambda c, n: n.y < -.1 and math.hypot(c.x, c.z) < .20)
    lip.paint("brass_dark", where=lambda c, n: n.y < -.1 and .20 < math.hypot(c.x, c.z) < .30)
    mouth.add(lip)
    mouth.add(lathe([(.222, .13), (.275, .165), (.27, .21)], "red", seg=18).turn(x=90))
    # ---- soil, with somebody who lives there
    soil = m.node("soil", at=(0, 0, 1.28))
    earth = lathe([(1.38, -.02), (1.15, .07), (.70, .14), (0, .18)], "earth", seg=15).round().rough(.11, 3.1, 5)
    soil.add(earth.speckle(.07, 3))
    for a, d, w in ((-70, 1.05, .09), (-86, .95, .06), (75, 1.1, .08), (190, 1.0, .10)):
        soil.add(ball(w, "stone_light" if w > .07 else "stone", detail=1).scale(1.2, 1, .7).move(0, -d, .09).turn(z=a))
    worm = [tube([(0, 0, -.06), (0, .05, .15), (0, -.12, .30)], [.065, .062, .058], "blossom", seg=6, smooth_path=1).round(), ball(.072, "blossom", detail=1).round().move(0, -.12, .30)]
    eyes = [lathe([(.022, 0), (0, .014)], "pupil", seg=5).turn(x=90).move(s * .034, -.178, .325) for s in (1, -1)]
    soil.add([x.turn(z=8).move(.62, -.90, .08) for x in worm + eyes])
    return m


# ---- the stalk -------------------------------------------------------------------------------------------------------

LOBES, TURN, HIGH = 5, 72.0, 2.0


def stem():
    """Two metres of stalk. Five ribs wind around it and make exactly one fifth of a turn, so the next piece fits on top without turning it."""
    m = Model("stem", ao=.35, ao_reach=.25, ground=False)
    n = m.node("body")
    seg, rows = LOBES * 3, 9
    bm = bmesh.new()
    rings = []
    for i in range(rows):
        t = i / (rows - 1)
        ring = []
        for k in range(seg):
            a = math.radians(360 * k / seg + TURN * t)
            r = .55 * (1.0 + .10 * math.cos(math.radians(360 * k / 3)) - .05) * (1 + .05 * math.sin(math.pi * t) ** 2)
            ring.append(bm.verts.new((math.sin(a) * r, -math.cos(a) * r, HIGH * t)))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for k in range(seg):
            bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    s = Shape(bm, "stem").round()
    tint(s, lambda p, c: mix(mix("leaf", "leaf_dark", .25), "leaf_light", max(0, min(1, (math.hypot(p.x, p.y) / (1 + .05 * math.sin(math.pi * p.z / HIGH) ** 2) - .49) / .08))))
    n.add(s)
    # knobs along the ribs
    for rib, z, w in ((0, .42, .12), (2, 1.05, .10), (3, 1.62, .12)):
        n.add(lathe([(w, -.03), (w * .7, .05), (0, .085)], "leaf_light", seg=5).round().turn(x=90).move(0, -.57, z).turn(z=72 * rib + 36 * z))
    # curled tendrils
    for rib, z, s, k in ((1, .45, 1, 1.7), (4, 1.20, -1, 1.4)):
        curl = [(s * (.15 + math.cos(a) * (.115 - .011 * j)), -.25 - .008 * j, .19 + math.sin(a) * (.115 - .011 * j)) for j, a in enumerate([3.3 - .85 * j for j in range(9)])]
        n.add(tube([(0, .05, 0), (s * .015, -.12, .05)] + curl, [.040, .032] + [.028 - .0015 * j for j in range(9)], "leaf_light", seg=3, caps=False).round().scale(k).move(0, -.50, z).turn(z=72 * rib + 36 * z))
    return m


def leaf():
    """A step of the stairs to the sky. The top lies on z=0; the tip points along -Y."""
    m = Model("leaf", ao=.18, ao_reach=.3, ground=False)
    n = m.node("body")
    spine = [(.25, .17), (-.25, .16), (-.40, .60), (-.72, 1.02), (-1.15, 1.20), (-1.65, 1.12), (-2.15, .86), (-2.62, .48), (-3.0, .03)]
    droop = lambda y: -.24 * max(0, (-y - 1.8) / 1.2) ** 2
    across = (-1, -.80, 0, .80, 1)
    top, low = [], []
    for i, (y, w) in enumerate(spine):
        rim = (.10 + (.025 if i % 2 else -.015)) * min(1, w / .5)
        back = .16 * max(0, w - .5) if 1 < i < 4 else 0          # the two round lobes next to the stem
        top.append([(w * f, y + back * abs(f) - (.05 * abs(f) if i == 7 else 0), droop(y) + (rim if abs(f) == 1 else 0)) for f in across])
        low.append([(x, yy, z - (.05 if abs(f) == 1 or not 0 < i < 8 else .12 if f == 0 else .075)) for f, (x, yy, z) in zip(across, top[-1])])
    blade = sheet(top[::-1], "leaf", smooth=60)
    tint(blade, lambda p, c: mix(mix("leaf", "leaf_light", .42), mix("leaf", "leaf_dark", .18), min(1, abs(p.x) / 1.0)) if p.z < .05 + droop(p.y) else mix("leaf", "leaf_light", .75))
    n.add(blade)
    n.add(tint(sheet([r[::-1] for r in low[::-1]], "leaf_dark", smooth=60), lambda p, c: mix(mix("leaf", "leaf_light", .3), "leaf_dark", min(1, abs(p.x) / .6 + .15))))
    for side in (0, 4):
        a, b = [r[side] for r in top], [r[side] for r in low]
        n.add(sheet([a, b] if side == 4 else [b, a], mix("leaf", "leaf_light", .55), smooth=60))
    for a, b in ((top[0], low[0]), (top[-1][::-1], low[-1][::-1])):
        bm = bmesh.new()
        bm.faces.new([bm.verts.new(p) for p in a + b[::-1]])
        n.add(Shape(bm, mix("leaf", "leaf_light", .55)).flat())
    # midrib and veins stand out a little
    rib = [[(-k, y, droop(y) - .005), (0, y, droop(y) + .045), (k, y, droop(y) - .005)] for (y, w), k in zip(spine, (.16, .15, .13, .115, .10, .085, .07, .05, .02))]
    n.add(sheet(rib[::-1], "leaf_light", smooth=80))
    for y, l, reach in ((-.42, .74, .34), (-.88, .94, .52), (-1.38, .90, .55), (-1.88, .66, .46)):
        for s in (1, -1):
            row = []
            for t, w in ((0, .045), (1, .012)):
                p = Vector((s * l * t, y - reach * t, 0))
                d = Vector((reach, s * l, 0)).normalized() * w * s
                row.append([(p.x + d.x * q, p.y + d.y * q, droop(p.y) + (.026 * (1 - t * .5) if q == 0 else -.002)) for q in (-1, 0, 1)])
            n.add(sheet(row[::-s], "leaf_light", smooth=80))
    return m


def leaf_small():
    """Trimming for the stalk: a young leaf that has not quite unrolled."""
    m = Model("leaf_small", ao=.2, ao_reach=.2, ground=False)
    n = m.node("body")
    line = [(.05, -.03, .035, 0), (-.12, .05, .06, .0), (-.24, .10, .27, .02), (-.46, .13, .33, .055), (-.68, .05, .24, .01), (-.80, -.13, .032, .0)]
    up = [[(-w, y, z + c), (-.02, y, z), (.02, y, z), (w, y, z + c)] for y, z, w, c in line]
    down = [[(w, y, z + c), (0, y, z - (.035 if w > .04 else .004)), (-w, y, z + c)] for y, z, w, c in line]
    blade = tint(sheet(up[::-1], "leaf", smooth=80), lambda p, c: mix(mix("leaf", "leaf_light", .25), mix("leaf", "leaf_dark", .25), min(1, abs(p.x) / .3)))
    n.add(blade.paint("leaf_light", where=lambda c, nn: abs(c.x) < .01))
    n.add(sheet(down[::-1], "leaf_dark", smooth=80))
    return m


# ---- the flower ------------------------------------------------------------------------------------------------------

BASE, LIFT = .42, .24        # petals are hinged this far from the middle and this high up


def shell(h):
    """Outline of the closed bud: distance from the middle at height h (0 at the hinge, 1 at the tip)."""
    pts = [(0, .42), (.10, .60), (.25, .76), (.42, .80), (.58, .70), (.74, .47), (.88, .20), (.95, .08), (1, .13)]
    for (a, ra), (b, rb) in zip(pts, pts[1:]):
        if h <= b:
            return ra + (rb - ra) * (h - a) / (b - a)
    return pts[-1][1]


def petal(color, rows, wide, high=1.92, inset=0.0, thick=.035, swirl=10.0, outside=2, inside=4):
    """A slice of the closed bud, drawn around the hinge of the petal at the front. wide gives half the width in degrees for every row."""
    skins = []
    for strips, deep in ((outside, 0), (inside, thick)):
        grid = []
        for h, w in zip(rows, wide):
            line = []
            for k in range(strips + 1):
                f = 2 * k / strips - 1
                phi = math.radians(f * w + swirl * h ** 2)
                keel = 1 - abs(f)
                # one edge lies over the next petal, the other one under the petal before
                r = max(.012, shell(h) - inset + (.045 * f + .03 * keel) * min(1, (1 - h) * 5) - deep * keel)
                line.append((math.sin(phi) * r, -math.cos(phi) * r + BASE, h * high - .05 * h * f * f))
            grid.append(line[::-1] if deep or strips == inside else line)
        skins.append(sheet(grid, color))
    return skins


def bud():
    """Closed until the stalk is done. Turn every petal around its own X axis and it opens into a sunflower."""
    m = Model("bud", ao=.3, ao_reach=.3, ground=False)
    root = m.node("root")
    root.add(lathe([(.54, -.06), (.57, .03), (.49, .12), (.46, .25), (0, .27)], "leaf", seg=13).round(70).fade("leaf_light", 2, .05, .25, .7))
    for k in range(8):
        row = [[(x, -.48 - .42 * t, .10 + .10 * math.sin(t * 2.4) - .16 * t * t - (.03 if x else 0)) for x in (.17 * p, 0, -.17 * p)] for t, p in ((0, 1), (.55, .95), (1, .04))]
        root.add(sheet(row[::-1], "leaf_light", smooth=80).fade("leaf", 1, -.9, -.5).turn(z=45 * k + 22.5))
        root.add(sheet([[(r[2][0], r[2][1], r[2][2]), (r[0][0], r[0][1], r[0][2])] for r in row[::-1]], "leaf_dark", smooth=80).turn(z=45 * k + 22.5))
    rows = (0, .14, .34, .54, .74, .92, 1)
    for k in range(8):
        a = math.radians(45 * k)
        p = m.node(f"petal_{k}", "root", at=(math.sin(a) * BASE, -math.cos(a) * BASE, LIFT), turn=(0, 0, 45 * k))
        out, back = petal("petal", rows, (25, 34, 41, 44, 46, 44, 1))
        out.fade("petal_dark", 2, .75, .1, .6).fade(shade("petal", .35), 2, 1.2, 1.9, .7)
        back.fade("petal_dark", 2, .9, .1, 1).fade(shade("petal", .3), 2, 1.2, 1.9, .7)
        p.add(out, back)
        # a green sepal hugs the outside
        green = petal("leaf", rows[:4] + (.68,), (25, 26, 23, 15, .5), inset=-.045, thick=0)[0]
        p.add(tint(green, lambda v, c: mix("leaf_dark", "leaf_light", min(1, max(0, v.z / 1.25)))))
        # a short orange petal waits inside. It leans sideways, so it fills the gap to the next petal once everything is open.
        lean = math.radians(22.5)
        front, rear = [], []
        for t, w in ((0, .07), (.32, .19), (.68, .20), (1, .012)):
            c = Vector((math.sin(lean) * t * 1.18 + .11, .20 + .10 * t * t, math.cos(lean) * t * 1.18))
            side = Vector((math.cos(lean), 0, -math.sin(lean))) * w
            front.append([c + side, c + Vector((0, .05, 0)), c - side])
            rear.append([c - side, c + Vector((0, .02, 0)), c + side])
        short = [sheet(front, "petal_dark").fade("orange", 2, .7, .1), sheet(rear, "petal_dark")]
        p.add(short)
        # no baked shadows on what is hidden now and shines later
        back.ao = short[0].ao = short[1].ao = 0
        out.ao = .6
    heart = m.node("heart", "root", at=(0, 0, .36))
    heart.add(lathe([(.36, -.06), (.57, .02), (.50, .15), (.27, .23), (0, .25)], "flame", .85, seg=14).round(70).fade("ember", 2, .16, .0))
    for k in range(38):
        r = .0835 * math.sqrt(k + .6)
        q = r / .56
        heart.add(lathe([(.058, 0), (0, .07)], mix("wood", "orange", max(0, 1.1 - q * 1.5)), max(0, .9 - q), seg=4, smooth=0).turn(x=q * 48).move(0, -r, .25 - .155 * q ** 2.2 - .006).turn(z=k * 137.5))
    return m


# ---- the dandelion ---------------------------------------------------------------------------------------------------

def dandelion():
    """Coalby's way home. He holds it at the origin; the cloth is there so that it does not get singed."""
    m = Model("dandelion", ao=.25, ao_reach=.2, ground=False)
    st = m.node("stem")
    st.add(tube([(.05, 0, -.30), (0, 0, 0), (-.06, .0, .45), (.04, 0, 1.0), (0, 0, 1.62)], [.052, .048, .042, .036, .032], "stem", seg=7, smooth_path=1).fade("leaf_light", 2, .2, 1.5))
    st.add(tube([(.018, 0, -.11), (0, 0, 0), (-.018, 0, .11)], .068, "red", seg=6))
    st.add([tube([(x - .003, 0, z), (x + .003, 0, z + .025)], .074, "cream", seg=6) for x, z in ((.018, -.12), (-.012, .09))])
    for s in (1, -1):
        st.add(plate([(0, .018), (0, -.018), (s * .13, -.075), (s * .15, .05)], .03, "red").turn(z=14 * s).move(-.018, -.075, .105))
    st.add(ball(.034, "red_dark", detail=1).move(-.018, -.085, .105))
    st.add(lathe([(.034, -.03), (.10, .02), (.085, .05), (.0, .06)], "leaf", seg=8).move(0, 0, 1.55))
    # ---- the clock: every seed has its own parasol
    head = m.node("head", at=(0, 0, 1.62))
    head.add(ball(.105, "wood_light", .1, 1).round())
    r = random.Random(8)
    count = 39
    for i in range(count):
        z = 1 - 2 * (i + .5) / count
        a = i * 137.508
        tilt = math.degrees(math.acos(z))
        if tilt > 160:
            continue
        far = .50 + r.uniform(-.025, .03)
        spin = r.uniform(0, 72)
        pts = []
        for k in range(10):
            t = math.radians(36 * k + spin)
            w, up = (.235, .115) if k % 2 == 0 else (.125, .045)
            pts.append((math.cos(t) * w, math.sin(t) * w, far + up))
        bm = bmesh.new()
        mid = bm.verts.new((0, 0, far))
        rim = [bm.verts.new(p) for p in pts]
        for k in range(10):
            bm.faces.new((mid, rim[k], rim[(k + 1) % 10]))
        fluff = Shape(bm, "white", .30).round(80)
        tint(fluff, lambda p, c: mix("#cfe6ff", "white", min(1, math.hypot(p.x, p.y) / .13)))
        under = fluff.copy()
        bmesh.ops.reverse_faces(under.bm, faces=under.bm.faces)
        under.paint("#eaf4ff", .45)
        stalk = tube([(0, 0, .09), (0, 0, far + .01)], [.014, .009], "cream", .25, seg=3, caps=False)
        for s in (fluff, under, stalk):
            head.add(s.turn(x=tilt).turn(z=a))
    return m


if __name__ == "__main__":
    run("stalk", {"planter": planter, "stem": stem, "leaf": leaf, "leaf_small": leaf_small, "bud": bud, "dandelion": dandelion})
