"""The sky: the Sun, who has overslept, and the clouds, mountains and stars around him."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *


def tint(shape, fn):
    """fn(position, old colour) -> colour, corner by corner. Glow stays."""
    for f in shape.bm.faces:
        for l in f.loops:
            o = l[shape.col]
            l[shape.col] = (*rgb(fn(l.vert.co, tuple(o[:3]))), o[3])
    return shape


def ramp(stops, t):
    """Colour at t from [(t, colour), ...]."""
    for (a, ca), (b, cb) in zip(stops, stops[1:]):
        if t <= b:
            return mix(ca, cb, max(0, (t - a) / (b - a)))
    return rgb(stops[-1][1])


# ---- the sun ---------------------------------------------------------------------------------------------------------

DEEP = .35          # the sun is a thick pancake: this is half its depth
SKIN = [(0, "#ffe892"), (.35, "#ffdc66"), (.70, "#ffc63c"), (.92, "#ffae2c"), (1, "#ff9a22")]
LINE = "#a8421c"    # everything that is drawn on his face


def front(x, z, out=0.0):
    """The spot on the sun's face at (x, z), moved out of it a little."""
    return Vector((x, -DEEP * math.sqrt(max(0, 1 - x * x - z * z)) - out, z))


def skin(x, z):
    """His colour at (x, z): light in the middle, a little above the nose."""
    return ramp(SKIN, math.hypot(x, z - .06))


def hoops(line, seg=16):
    """Rings around a line of (x, y, z, radius, depth), all in one plane seen from the front. depth is how deep a ring is compared to its width."""
    out = []
    for i, (x, y, z, r, d) in enumerate(line):
        a, b = line[max(0, i - 1)], line[min(len(line) - 1, i + 1)]
        side = Vector((b[2] - a[2], 0, a[0] - b[0])).normalized()
        out.append([Vector((x, y, z)) + side * math.cos(q) * r - Vector((0, 1, 0)) * math.sin(q) * r * d for q in [2 * math.pi * k / seg for k in range(seg)]])
    return out


def curve(points, steps=5):
    """Points on a smooth line through points (any number of values each)."""
    out = []
    n = len(points)
    for i in range(n - 1):
        p1, p2 = points[i], points[i + 1]
        p0 = points[i - 1] if i else [2 * a - b for a, b in zip(p1, p2)]
        p3 = points[i + 2] if i + 2 < n else [2 * b - a for a, b in zip(p1, p2)]
        for k in range(steps):
            t = k / steps
            out.append([.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3) for a, b, c, d in zip(p0, p1, p2, p3)])
    return out + [list(points[-1])]


def sun():
    m = Model("sun", ao=.25, ao_reach=.25, ground=False)
    # ---- rays: sixteen chunky flames, long and short in turn
    rays = m.node("rays")
    for k in range(16):
        long = 1.60 if k % 2 == 0 else 1.40
        fat = .185 if k % 2 == 0 else .155
        ring = []
        for t, w in ((0, .95), (.30, 1.0), (.56, .80), (.80, .46), (1, .04)):
            z = .90 + (long - .90) * t
            x = math.sin(t * 5.2) * .075 * (.3 + t)
            ring.append([(x - fat * w, .15, z), (x, .15 - .13 * (.35 + .65 * w), z), (x + fat * w, .15, z), (x, .15 + .10 * w, z)])
        bm = bmesh.new()
        vs = [[bm.verts.new(p) for p in r] for r in ring]
        for a, b in zip(vs, vs[1:]):
            for q in range(4):
                bm.faces.new((a[q], a[(q + 1) % 4], b[(q + 1) % 4], b[q]))
        bm.faces.new(vs[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        edge, mid = ("#ff7f1a", "#ffc53a") if k % 2 == 0 else ("#ff9a22", "#ffdb62")
        ray = tint(Shape(bm, "sun", 1).round(50), lambda p, c: mix(mix(edge, mid, .9 if p.y < .14 else 0), "#ff6a1c", max(0, (p.z - 1.15) / .75)))
        rays.add(ray.turn(y=22.5 * k))
    # ---- face
    face = m.node("face")
    rim = [(math.sin(math.radians(a)), DEEP * math.cos(math.radians(a))) for a in (0, 16, 31, 45, 58, 70, 81, 90)]
    pancake = lathe([(0, -DEEP * .7), (.80, -DEEP * .42)] + [(r, z) for r, z in reversed(rim)], "sun", 1, seg=42).round().turn(x=90)
    face.add(tint(pancake, lambda p, c: skin(p.x, p.z)))
    for s, side in ((1, "l"), (-1, "r")):
        # rosy cheeks, soft at the edge
        cx, cz, r = s * .60, -.17, .185
        cheek = tint(lathe([(r, 0), (r * .72, .012), (r * .4, .02), (0, .022)], "sun", 1, seg=16).scale(1, .82, 1).turn(x=90), lambda p, c: mix("#ff7458", skin(cx + p.x, cz + p.z), ramp([(0, "black"), (.45, "#202020"), (1, "white")], math.hypot(p.x, p.z / .82) / r)[0]))
        face.add(cheek.bend(lambda v: Vector((0, v.y - .004, 0)) + front(cx + v.x, cz + v.z)))
        at = front(s * .335, .515, .012)                        # the brows are parts of their own: raised in the middle they make him look sleepy and kind
        m.node("brow_" + side, at=at).add(tube([front(s * x, z, .012) - at for x, z in ((.17, .475), (.27, .535), (.40, .535), (.50, .475))], [.018, .034, .034, .018], "#e8822a", 1, seg=5, smooth_path=1))
    nose = ball(.092, "#ff9d33", 1, 2).scale(1.12, .9, .95).move(*front(0, -.07, .035))
    face.add(tint(nose, lambda p, c: ramp([(-.16, "#f0701c"), (-.06, "#ff9430"), (.02, "#ffbe55")], p.z)))
    # ---- eyes: big, and looking slightly down, because that is where the valley is
    ex, ez, ew, eh, ed = .335, .165, .20, .235, .085
    for s, n in ((1, "eye_l"), (-1, "eye_r")):
        at = front(s * ex, ez)
        e = m.node(n, at=at)
        e.add(lathe([(1, -.5), (1.10, 0), (1.0, .18)], "#e8822a", 1, seg=22).turn(x=90).scale(ew, ed, eh))
        e.add(tint(lathe([(1, 0), (.90, .44), (.66, .75), (.35, .94), (0, 1)], "eye", 1, seg=22).turn(x=90).scale(ew, ed, eh), lambda p, c: mix("white", "#ffe3b0", max(0, p.z / eh * .9 - .1))))
        p = m.node(n.replace("eye", "pupil"), n, at=(-s * .022, -.062, -.015))
        p.add(tint(lathe([(.128, -.012), (.120, .012), (.09, .022), (0, .030)], "#8a4a1e", 1, seg=18).turn(x=90).scale(1, 1, 1.14), lambda q, c: mix("#c9701f", "#6e2f16", max(0, min(1, (q.z + .13) / .24)))))
        p.add(lathe([(.076, .020), (0, .036)], "pupil", .3, seg=14).turn(x=90).scale(1, 1, 1.16))
        p.add(lathe([(.037, .034), (0, .042)], "white", 1, seg=10).turn(x=90).move(.040, 0, .058), lathe([(.018, .034), (0, .040)], "white", 1, seg=7).turn(x=90).move(-.042, 0, -.052))
    # ---- eyelids: each one hangs from the top edge of its eye and covers all of it
    lw, lh, ld = ew * 1.17, eh * 1.15, .155
    for s, n in ((1, "lid_l"), (-1, "lid_r")):
        l = m.node(n, at=front(s * ex, ez) + Vector((0, .01, eh + .02)))
        mid = -(eh + .02)
        dome = lathe([(1, -.25), (1, 0), (.90, .44), (.66, .75), (.35, .94), (0, 1)], "sun", 1, seg=22).round().turn(x=90).scale(lw, ld, lh).move(0, 0, mid)
        l.add(tint(dome, lambda p, c: ramp([(-1, "#f58a26"), (-.45, "#ff9f33"), (.2, "#ffb845"), (1, "#ff9c30")], (p.z - mid) / lh)))
        on = lambda x, z, out=0: Vector((x, -ld * math.sqrt(max(0, 1 - (x / lw) ** 2 - ((z - mid) / lh) ** 2)) - out, z))
        low = lambda x: mid - .085 + (x / lw) ** 2 * .10 - .10 * math.sqrt(max(0, 1 - (x / lw) ** 2 * 1.05))
        xs = [lw * q for q in (-.90, -.70, -.45, -.16, .16, .45, .70, .90)]
        l.add(tube([on(x, low(x), .004) for x in xs], [.012, .020, .024, .026, .026, .024, .020, .012], LINE, 1, seg=5))
        for q, dx, dz in ((-.70, -.050, -.045), (-.25, -.020, -.062), (.25, .020, -.062), (.70, .050, -.045)):
            a = on(lw * q, low(lw * q), .004)
            l.add(tube([a, a + Vector((dx * .5, -.012, dz * .65)), a + Vector((dx * 1.15, -.016, dz))], [.017, .014, .004], LINE, 1, seg=4))
        # a fold near the top makes them heavy
        l.add(tube([on(lw * q, mid + lh * (.50 - .22 * q * q), .0) for q in (-.72, -.4, 0, .4, .72)], [.004, .010, .012, .010, .004], "#ee8424", 1, seg=4))
    # ---- the lower lids: a cheek that smiles pushes them up from below
    for s, n in ((1, "under_l"), (-1, "under_r")):
        u, mid = m.node(n, at=front(s * ex, ez) + Vector((0, .01, -eh - .02))), eh + .02
        dome = lathe([(1, -.25), (1, 0), (.90, .44), (.66, .75), (.35, .94), (0, 1)], "sun", 1, seg=22).round().turn(x=90).scale(lw, ld, lh).move(0, 0, mid)
        u.add(tint(dome, lambda p, c: ramp([(-1, "#ffc449"), (.1, "#ffbe45"), (.7, "#ffab38"), (1, "#f58a26")], (p.z - mid) / lh)))
    # ---- mouth one: snoring
    o = m.node("mouth_sleep", at=front(.0, -.40))
    o.add(tube([(math.cos(a) * .082, -.016 + abs(math.cos(a)) * .006, math.sin(a) * .068) for a in [2 * math.pi * k / 16 for k in range(16)]], .022, "#e8702a", 1, seg=5, closed=True))
    o.add(lathe([(.078, .0), (0, .010)], "#7a1f22", 1, seg=16).turn(x=90).scale(1, 1, .84), lathe([(.05, .0), (0, .012)], "#e2544e", 1, seg=12).turn(x=90).scale(1, 1, .5).move(0, -.004, -.034))
    b = m.node("bubble", "mouth_sleep", at=(.055, -.030, -.020))
    soap = lathe([(math.cos(math.radians(a)) * .125, math.sin(math.radians(a)) * .125) for a in (-25, 5, 30, 55, 76)] + [(0, .125)], "#bfe9ff", .85, seg=18).round().turn(x=90).move(.075, -.06, -.085)
    b.add(tint(soap, lambda p, c: ramp([(-.22, "#7cc4f2"), (-.08, "#bfe9ff"), (.04, "#f4fcff")], p.z + (p.x - .075) * .35)))
    b.add(lathe([(.030, 0), (0, .010)], "white", 1, seg=10).turn(x=90).scale(1.2, 1, .8).turn(y=-35, x=-28, z=-24).move(.038, -.152, -.025))
    # ---- mouth in between: half asleep and content
    d = m.node("mouth_doze", at=front(0, -.37))
    d0 = front(0, -.37)
    on_face = lambda x, z, out=.014: front(x, z - .37, out) - d0
    d.add(tube([on_face(x, .085 * (x / .19) ** 2 - .03) for x in (-.19, -.14, -.07, 0, .07, .14, .19)], [.015, .022, .026, .027, .026, .022, .015], LINE, 1, seg=6, smooth_path=1))
    for s in (1, -1):
        d.add(tube([on_face(s * x, z) for x, z in ((.168, .098), (.212, .062), (.222, .012))], [.008, .019, .008], "#e0661f", 1, seg=5, smooth_path=2))
    d.add(tube([on_face(x, -.085 + .25 * x * x) for x in (-.06, 0, .06)], [.006, .014, .006], "#ee8424", 1, seg=5, smooth_path=1))
    # ---- mouth two: awake and happy
    g = m.node("mouth_smile", at=front(0, -.34))
    c0 = front(0, -.34)
    place = lambda v: Vector((v.x, front(v.x, v.z - .34).y - c0.y + v.y, v.z))
    w, n = .40, 15
    top = [(w * (2 * k / (n - 1) - 1), .10 * (2 * k / (n - 1) - 1) ** 2 + .015) for k in range(n)]
    bottom = [(w * (1 - 2 * k / (n - 1)), .10 + .015 - .335 * max(0, 1 - (1 - 2 * k / (n - 1)) ** 2) ** .62) for k in range(1, n - 1)]
    lips = bottom + top                                         # counter-clockwise from the right corner
    grid = bmesh.new()
    rows = []
    for j in range(4):                                          # the mouth is a curved sheet, so it needs corners in the middle as well
        rows.append([grid.verts.new((x, -.012, zt + ((bottom[n - 2 - k][1] if 0 < k < n - 1 else zt) - zt) * j / 3)) for k, (x, zt) in enumerate(top)])
    for a, b in zip(rows, rows[1:]):
        for k in range(n - 1):
            grid.faces.new((b[k], b[k + 1], a[k + 1], a[k]))
    bmesh.ops.remove_doubles(grid, verts=grid.verts, dist=1e-4)
    hole = Shape(grid, "#7a1f22", 1).fade("#4a1020", 2, -.05, .05, .8).bend(place)
    g.add(hole)
    tongue = [Vector((x * .20, -.024, -.135 + z * .075 + .02 * abs(x))) for x, z in oval(1, 1, 18)]
    g.add(tint(plate([(v.x, v.z) for v in tongue], .012, "#ff6f6a", 1).move(0, -.024, 0).bend(place), lambda p, c: mix("#e8484e", "#ff8d80", min(1, max(0, (p.z + .21) / .15)))))
    teeth = [(x * .93, z - .012) for x, z in top[1:-1]] + [(x * .88, z - .075 + .05 * (x / w) ** 2) for x, z in reversed(top[1:-1])]
    bm = bmesh.new()
    vs = [bm.verts.new((x, -.030, z)) for x, z in teeth]
    k = len(vs) // 2
    for i in range(k - 1):
        bm.faces.new((vs[2 * k - 1 - i], vs[2 * k - 2 - i], vs[i + 1], vs[i]))
    g.add(Shape(bm, "enamel", 1).bend(place))
    g.add(tube([place(Vector((x, -.018, z))) for x, z in lips], .023, "#e0661f", 1, seg=5, closed=True))
    for s in (1, -1):
        g.add(tube([place(Vector((s * (w + dx), -.016, .115 + dz))) for dx, dz in ((-.030, .075), (.035, .045), (.052, -.030))], [.010, .024, .010], "#e0661f", 1, seg=5, smooth_path=2))
    # ---- the nightcap. (x, y, z, radius, how deep it is compared to its width)
    knit, pale, shine = "#6d57cf", "cream", .45
    line = [(.02, .02, .60, .78, .50), (.02, .02, .90, .66, .52), (.06, .01, 1.20, .51, .56), (.20, -.02, 1.47, .375, .62), (.46, -.08, 1.63, .285, .70), (.76, -.14, 1.61, .225, .80), (1.0, -.19, 1.42, .18, .90), (1.14, -.22, 1.14, .145, 1), (1.18, -.24, .84, .115, 1)]
    fine = curve(line, 4)
    fine = [(x, y, z, r * (1.045 if i % 2 else .96), d) for i, (x, y, z, r, d) in enumerate(fine)]       # every stripe is a fat roll of wool
    rings = hoops(fine)
    pivot = Vector((.02, 0, .62))
    base = Vector((0, 0, 0))
    for name, parent, a, b in (("cap", None, 0, 12), ("cap_mid", "cap", 12, 22), ("cap_tip", "cap_mid", 22, 32)):
        if a:
            base, pivot = pivot, Vector(fine[a][:3])
        node = m.node(name, parent, at=pivot - base)
        mine = [[p - pivot for p in ring] for ring in rings[a:b + 1]]
        if a:                                                   # a plug that stays hidden inside the part before, so no gap opens when the cap sways
            mine.insert(0, [(p - Vector(fine[a - 1][:3])) * .86 + Vector(fine[a - 1][:3]) - pivot for p in rings[a - 1]])
        bm = bmesh.new()
        vs = [[bm.verts.new(p) for p in ring] for ring in mine]
        stripe = {}
        for i, (low, up) in enumerate(zip(vs, vs[1:])):
            for k in range(len(low)):
                stripe[bm.faces.new((low[k], low[(k + 1) % len(low)], up[(k + 1) % len(low)], up[k]))] = (a + i - (1 if a else 0)) // 2
        bm.faces.new(vs[-1])
        bm.faces.new(list(reversed(vs[0])))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        wool = Shape(bm, pale, shine).round(75)
        for f, i in stripe.items():
            if i % 2 == 0:
                for l in f.loops:
                    l[wool.col] = (*rgb(knit), shine)
        node.add(wool)
    cap = next(x for x in m.nodes if x.name == "cap")
    # a thick ribbed hem
    hem = []
    for k in range(32):
        a = 2 * math.pi * k / 32
        hem.append((math.cos(a) * .80, math.sin(a) * .40, -.02 + math.cos(a) * .02 - .05 * (1 - abs(math.cos(a))) * (1 if math.sin(a) < 0 else 0)))
    cap.add(tint(tube(hem, [.128 if k % 2 else .102 for k in range(32)], "cream", shine, seg=6, closed=True).round(70), lambda p, c: mix("cream_dark", "#fff8e6", min(1, max(0, (p.z + .13) / .16)))))
    # somebody sewed on a moon
    moon = [(math.cos(math.radians(a)) * .15, math.sin(math.radians(a)) * .15) for a in range(55, 306, 25)] + [(math.cos(math.radians(a)) * .122 + .074, math.sin(math.radians(a)) * .122) for a in range(262, 97, -27)]
    cap.add(plate(moon, .05, "sun", .9).turn(x=-20, y=-12).move(-.16, -.415, .30))
    pom = m.node("pompom", "cap_tip", at=Vector(fine[-1][:3]) - pivot)
    wool = ball(.19, "cream", shine, 3).rough(.07, 11, 3)
    pom.add(tint(wool.move(.0, 0, -.12), lambda p, c: mix("cream_dark", "#fffaf0", min(1, max(0, (p.z + .31) / .28)))).round(60))
    return m


# ---- weather ---------------------------------------------------------------------------------------------------------

def cloud(*puffs):
    """Fat puffs (x, y, height of the middle, radius) that melt into each other on one flat bottom at z=0."""
    m = Model("cloud", ao=0, ground=False)
    n = m.node("body")
    tall = max(h + r for _, _, h, r in puffs)
    for i, (x, y, h, r) in enumerate(puffs):
        low = math.degrees(math.asin(min(.95, h / r)))          # where the ball meets the bottom
        tilts = (-low * .45, 24, 56) if r > 1.2 else (0, 45)
        rows = [(math.cos(math.radians(low)) * r * .95, 0)] + [(math.cos(math.radians(a)) * r, h + math.sin(math.radians(a)) * r) for a in tilts] + [(0, h + r)]
        s = lathe(rows, "snow", .2, seg=11 if r > 2 else 8 if r > 1.2 else 7)
        under = [e for e in s.bm.edges if e.is_boundary]
        bmesh.ops.contextual_create(s.bm, geom=under)
        bmesh.ops.recalc_face_normals(s.bm, faces=s.bm.faces)
        s.paint("snow", .2).round(75).turn(z=i * 14).move(x, y, i * .006)
        hidden = lambda p: any(j != i and (p - Vector((a, b, c))).length < d * .985 for j, (a, b, c, d) in enumerate(puffs))
        bmesh.ops.delete(s.bm, geom=[f for f in s.bm.faces if f.calc_center_median().z > .05 and all(hidden(v.co) for v in f.verts)], context="FACES")
        n.add(tint(s, lambda p, c: ramp([(0, "#aebbe8"), (.10, "#c3cff3"), (.45, "#eef3ff"), (.8, "white")], p.z / tall)))
    return m


def cloud_0():
    return cloud((0, 0, 1.1, 2.1), (-2.5, .1, .6, 1.45), (2.4, -.2, .7, 1.6), (4.1, .1, .3, .9), (-4.0, 0, .25, .8))


def cloud_1():
    return cloud((-1.5, 0, 1.3, 2.4), (1.6, .2, 1.0, 2.0), (-4.6, .1, .7, 1.6), (4.6, -.1, .6, 1.5), (-6.3, 0, .25, .9))


def cloud_2():
    return cloud((0, 0, 1.0, 1.75), (1.85, -.1, .55, 1.3), (-1.9, .1, .5, 1.2))


def cloud_3():
    return cloud((-2.4, 0, .8, 1.7), (.4, -.1, 1.5, 2.5), (3.4, .1, .9, 1.9), (5.6, 0, .35, 1.05), (-4.5, .1, .35, 1.0))


def star_0():
    """A small star with four points."""
    m = Model("star", ao=0, ground=False)
    out = star(4, .5, .15)
    bm = bmesh.new()
    rim = [bm.verts.new((x, 0, z)) for x, z in out]
    for y in (-.11, .11):
        mid = bm.verts.new((0, y, 0))
        for k in range(8):
            bm.faces.new((mid, rim[k], rim[(k + 1) % 8]) if y < 0 else (mid, rim[(k + 1) % 8], rim[k]))
    m.node("body").add(tint(Shape(bm, "sun", 1).flat(), lambda p, c: mix("white", "#ffd970", min(1, p.length / .5))))
    return m


# ---- the far mountains -----------------------------------------------------------------------------------------------

def mountain(seed, *peaks):
    """Peaks of (x, y, height, half width, half depth, ridges). Ridges and gullies take turns around every peak, and the snow ends in a zigzag."""
    m = Model("mountain", ao=0, ground=False)
    body = m.node("body")
    r = random.Random(seed)
    for x, y, h, w, d, ridges in peaks:
        n = ridges * 2
        off = r.uniform(0, 360 / n)
        rings = []
        for t, wide, jag in ((0, 1, 0), (.33, .62, .05), (.62, .34, .085), (.84, .15, .02)):
            ring = []
            for k in range(n):
                a = math.radians(360 * k / n + off + r.uniform(-.2, .2) * 360 / n)
                ridge = 1 if k % 2 == 0 else -1
                q = wide * (1 + .20 * ridge * (1 - t * .5)) * r.uniform(.92, 1.08)
                ring.append((x + math.sin(a) * w * q, y - math.cos(a) * d * q, h * (t - (jag * ridge if t else 0) + (r.uniform(-.02, .02) if t else 0))))
            rings.append(ring)
        bm = bmesh.new()
        vs = [[bm.verts.new(p) for p in ring] for ring in rings]
        top = bm.verts.new((x + r.uniform(-.03, .03) * w, y, h))
        for a, b in zip(vs, vs[1:]):
            for k in range(n):
                # split along the ridge, so that the facets fold in the right place
                i, j = k, (k + 1) % n
                if k % 2 == 0:
                    bm.faces.new((a[i], a[j], b[i])), bm.faces.new((a[j], b[j], b[i]))
                else:
                    bm.faces.new((a[i], a[j], b[j])), bm.faces.new((a[i], b[j], b[i]))
        for k in range(n):
            bm.faces.new((vs[-1][k], vs[-1][(k + 1) % n], top))
        s = Shape(bm, "#6a6cc0").flat()
        bm.normal_update()
        snow = {v for ring in vs[2:] for v in ring} | {top}
        for f in bm.faces:
            side = max(0, min(1, .5 + f.normal.x * .75 - f.normal.y * .15))      # one side is in the light
            white = all(v in snow for v in f.verts)
            base = mix("#b4c4f4", "white", side) if white else mix("#4f4c9c", "#8e83d6", side)
            k = r.uniform(-.06, .06)
            for l in f.loops:
                c = base if white else mix(base, "#8fa2e2", .55 * max(0, 1 - l.vert.co.z / (h * .45)))     # haze at the foot
                l[s.col] = (*shade(c, k), .12 if white else .06)
        body.add(s)
    return m


def mountain_0():
    return mountain(1, (0, 0, 62, 42, 24, 5), (-26, 6, 38, 25, 18, 4), (27, 4, 43, 25, 18, 4))


def mountain_1():
    return mountain(5, (-12, 0, 50, 34, 20, 5), (19, 3, 58, 33, 22, 5))


def mountain_2():
    return mountain(9, (0, 0, 70, 37, 24, 6), (24, 5, 36, 22, 16, 4))


def mountain_3():
    return mountain(14, (-21, 2, 33, 27, 18, 4), (6, 0, 41, 32, 20, 4), (31, 4, 29, 22, 16, 4))


def mountain_4():
    return mountain(23, (6, 0, 47, 36, 22, 5), (-24, 4, 34, 24, 17, 5))


if __name__ == "__main__":
    here = globals()
    names = ["sun"] + [f"cloud_{i}" for i in range(4)] + ["star_0"] + [f"mountain_{i}" for i in range(5)]
    run("sky", {n: here[n] for n in names})
