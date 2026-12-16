"""Coalby, a small potbelly stove with two very large oven mitts."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *


def mitt(side=1, main="red", trim="cream", patch="sun", patch_shape=None):
    """One quilted oven mitt. It points along -Y (forward), thumb on the inside and well away from the hand, palm down. Pivot in the middle of the hand. A patch on the back of the hand, a heart in the palm."""
    m = []
    # the hand: a soft cage, then subdivided. It starts inside the cuff.
    prof = [(-.46, .34, .27), (-.22, .45, .36), (.08, .56, .43), (.36, .57, .42), (.64, .49, .36), (.86, .29, .22)]
    bm = bmesh.new()
    rings = []
    for y, w, h in prof:
        rings.append([bm.verts.new((math.cos(a) * w, -y, math.sin(a) * h)) for a in [math.radians(22.5 + 45 * k) for k in range(8)]])
    for a, b in zip(rings, rings[1:]):
        for k in range(8):
            bm.faces.new((a[k], a[(k + 1) % 8], b[(k + 1) % 8], b[k]))
    bm.faces.new(rings[-1])
    bm.faces.new(list(reversed(rings[0])))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    hand = Shape(bm, main).soften(2).round()
    skin = BVHTree.FromBMesh(hand.bm)
    hand.fade(shade(main, -.17), 2, .05, -.42)
    hand.fade(shade(main, .16), 2, .18, .46)
    m.append(hand)
    # the thumb grows wide out of the side of the hand and is round at its end
    way = [Vector((-side * x, y, .02)) for x, y in ((.16, .20), (.41, .11), (.59, -.02), (.685, -.16), (.715, -.29))]
    path, girth = [], []
    for k in range(13):
        t = k / 12 * 3.999
        i, f = int(t), t - int(t)
        path.append(way[i].lerp(way[i + 1], f))
        girth.append(.255 - .070 * k / 12)
    for k in range(1, 5):
        a = math.radians(90 * k / 4.3)
        path.append(way[-1] + (way[-1] - way[-2]).normalized() * math.sin(a) * .185)
        girth.append(.185 * math.cos(a))
    for _ in range(2):
        path[1:12] = [(path[k - 1] + path[k] * 2 + path[k + 1]) / 4 for k in range(1, 12)]
    thumb = tube(path, girth, main, seg=16).round()
    thumb.fade(shade(main, -.17), 2, .02, -.22).fade(shade(main, .16), 2, .12, .30)
    thumb.ao = .45
    m.append(thumb)
    # quilting: stitched seams that lie on the cloth, across hand and thumb, on the back and in the palm
    cloth = [skin, BVHTree.FromBMesh(thumb.bm)]
    for up in (1, -1):
        for i in range(-8, 9):
            for s in (1, -1):
                run = []
                for k in range(34):
                    x = -1 + 2 * k / 32
                    y = -.16 + s * x + i * .235
                    hits = [h for h in (c.ray_cast(Vector((x, y, 2 * up)), Vector((0, 0, -up))) for c in cloth) if h[0] is not None]
                    hit = max(hits, key=lambda h: h[0].z * up) if hits and k < 33 else None
                    ok = hit is not None and hit[1].z * up > .30 and -.84 < y < .26
                    if run and (not ok or abs(hit[0].z - run[-1].z) > .075):
                        if len(run) > 2:
                            m.append(tube(run, .0150, shade(main, -.36 if up > 0 else -.46), seg=3))
                        run = []
                    if ok:
                        run.append(hit[0] + hit[1] * .002)
    # the piping where the two halves are sewn together
    edge = []
    for k in range(33):
        a = math.radians(-20 + 220 * k / 32)
        d = Vector((math.cos(a), -math.sin(a), 0))
        hit = skin.ray_cast(Vector((0, -.18, 0)) + d * 2, -d)
        if hit[0] is not None:
            edge.append(hit[0] + hit[1] * .006)
    m.append(tube(edge, .030, shade(main, -.30), seg=6).round())
    out, back = [], []
    for k in range(4, len(path)):
        d = (path[min(k + 1, len(path) - 1)] - path[k - 1]).normalized()
        n = Vector((d.y, -d.x, 0)) * -side
        out.append(path[k] + n * girth[k] * 1.02)
        if k > 9:
            back.append(path[k] - n * girth[k] * 1.02)
    m.append(tube(out + back[::-1], .027, shade(main, -.30), seg=6).round())
    # the cuff, with two ribbons, and a loop to hang it up
    m.append(lathe([(.385, -.06), (.40, -.125), (.425, -.142), (.460, -.134), (.50, -.08), (.515, .04), (.50, .17), (.44, .22), (.36, .21), (.33, .12), (.30, .0)], trim, seg=28).scale(1, .86, 1).turn(x=90).move(0, .40, 0).round(75))
    for z, c in ((-.03, shade(main, -.05)), (.09, patch)):
        m.append(lathe([(.500, z - .03), (.527, z - .012), (.527, z + .022), (.500, z + .04)], c, seg=28).scale(1, .86, 1).turn(x=90).move(0, .40, 0))
    # from behind the player looks at its end all the time: no dark hole but a cushion of the same cloth, quilted, with a ring of stitches
    flush = lambda shape: shape.scale(1, .86, 1).turn(x=90).move(0, .40, 0)
    end = flush(lathe([(.0, -.172), (.13, -.168), (.24, -.156), (.32, -.140), (.375, -.120), (.41, -.090)], main, seg=28)).round()
    pad = BVHTree.FromBMesh(end.bm)
    on = lambda x, z: (lambda h: h[0] + h[1] * .002)(pad.ray_cast(Vector((x, 2, z)), Vector((0, -1, 0))))
    end.fade(shade(main, -.17), 2, .02, -.34).fade(shade(main, .16), 2, .10, .34)
    m.append(end)
    for s in (1, -1):
        for i in range(-3, 3):
            run = [(x, s * x + (i + .5) * .235) for x in [-.4 + .8 * k / 40 for k in range(41)]]
            run = [on(x, z) for x, z in run if x ** 2 + (z / .86) ** 2 < .300 ** 2]
            if len(run) > 2:
                m.append(tube(run, .0150, shade(main, -.36), seg=3))
    for k in range(22):
        m.append(tube([on(math.cos(a) * .346, math.sin(a) * .346 * .86) for a in [2 * math.pi * (k + d) / 22 for d in (-.29, 0, .29)]], .0125, trim, seg=4))
    m.append(tube([(0, .56, .34), (0, .70, .42), (0, .79, .36), (0, .74, .25), (0, .58, .27)], .03, shade(patch, -.1), seg=7, smooth_path=2))
    # a patch on the back of the hand, its points bent down to the cloth, and a heart in the palm
    top = skin.ray_cast(Vector((0, -.16, 2)), Vector((0, 0, -1)))[0].z
    low = skin.ray_cast(Vector((0, -.22, -2)), Vector((0, 0, 1)))[0].z
    lie = lambda k: lambda v: Vector((v.x, v.y, v.z - k * (v.x ** 2 + .35 * (v.y + .16) ** 2)))
    shape = patch_shape or star(5, .27, .14)
    m.append(plate([(x * 1.17, z * 1.17) for x, z in shape], .03, shade(patch, -.35), bevel=.01).turn(x=-90).move(0, -.16, top + .012).bend(lie(.75)))
    m.append(plate(shape, .07, patch, bevel=.018, steps=2).turn(x=-90).move(0, -.16, top + .018).bend(lie(.75)))
    for k, d, c in ((.275, .03, shade(main, -.45)), (.235, .06, trim)):
        m.append(plate(heart(k, 24), d, c, bevel=.012).turn(x=90).move(0, -.22, low - .006).bend(lambda v: Vector((v.x, v.y, v.z + .55 * v.x ** 2 + .2 * (v.y + .22) ** 2))))
    return m


def coalby():
    m = Model("coalby", ao=.42, ao_reach=.45, ground=False)
    root = m.node("root")
    # ---- body
    body = m.node("body", "root", at=(0, 0, .30))
    belly = lathe([(.0, .0), (.34, .0), (.40, .03), (.43, .09), (.52, .17), (.625, .30), (.675, .46), (.665, .62), (.60, .77), (.52, .87), (.48, .93)], "iron", seg=44).round(60)
    belly.fade("iron_light", 2, .18, .95, .75)
    body.add(belly)
    # hoops
    for z, r in ((.10, .445), (.90, .515)):
        body.add(lathe([(r - .03, z - .035), (r + .02, z - .035), (r + .035, z), (r + .02, z + .035), (r - .03, z + .035)], "iron_dark", seg=44))
    # hot plate on top with a brass rail
    body.add(lathe([(.0, .93), (.54, .93), (.60, .95), (.61, .99), (.58, 1.03), (.33, 1.05), (.0, 1.05)], "iron", seg=44).fade("iron_dark", 2, 1.0, 1.05).round(40))
    body.add(lathe([(.595, .97), (.628, .982), (.628, 1.012), (.595, 1.024)], "brass", seg=44))
    body.add(lathe([(.20, 1.049), (.24, 1.06), (.28, 1.049)], "iron_light", seg=30))
    # rivets
    for k in range(16):
        a = 360 * k / 16
        if 46 < a < 314:
            body.add(ball(.026, "brass", detail=1).move(0, -.545, .90).turn(z=a))
    # ---- face: big eyes above a fire door that is his grin
    for s, n in ((-1, "eye_r"), (1, "eye_l")):
        e = m.node(n, "body", at=(s * .205, -.545, .705))
        e.add(ball(.172, "eye", .22, 4).scale(1, .62, 1.10))
        e.add(lathe([(.150, -.02), (.182, -.02), (.192, .0), (.182, .02), (.150, .02)], "iron_dark", seg=26).scale(1, 1.10, 1).turn(x=90).move(0, .022, 0))
        p = m.node(n.replace("eye", "pupil"), n, at=(s * -.022, -.082, -.004))
        p.add(ball(.088, "pupil", 0, 3).scale(1, .42, 1.18))
        p.add(ball(.031, "white", 1, 2).scale(1, .5, 1).move(.032, -.030, .046))
        p.add(ball(.014, "white", .8, 2).scale(1, .5, 1).move(-.03, -.032, -.04))
        # the lid is a half shell around the eye: at rest it is folded up and back, turning it forward closes the eye
        lid = m.node(n.replace("eye", "lid"), n, turn=(-62, 0, 0))
        lid.add(lathe([(.184, .0), (.180, .05), (.158, .105), (.115, .152), (.06, .178), (.0, .186)], "iron_light", seg=24).scale(1, .70, 1.04).round(80))
        brow = m.node(n.replace("eye", "brow"), "body", at=(s * .205, -.625, .925))
        brow.add(tube([(-.13, .035, -.012), (-.05, -.008, .014), (.05, -.008, .014), (.13, .035, -.012)], [.02, .038, .038, .02], "iron_dark", seg=8, smooth_path=2))
        body.add(ball(.085, "blush", .12, 3).scale(1, .24, .62).turn(x=-4, z=s * 37).move(s * .409, -.538, .475))
    # the fire inside, seen through the grate: a wide grin
    def grin(w, h, n=26, lift=0.0):
        out = []
        for i in range(n):
            t = 2 * math.pi * i / n
            x, z = math.cos(t), math.sin(t)
            out.append((x * w, (z * h if z < 0 else z * h * .42) + lift + abs(x) ** 2 * h * .38))
        return out
    wrap = lambda v: Vector((v.x, v.y + v.x ** 2 * .95, v.z))
    glow = m.node("fire", "body", at=(0, -.585, .34))
    glow.add(plate(grin(.295, .175), .05, "ember", 1).move(0, .012, 0).bend(wrap))
    glow.add(plate(grin(.20, .115, lift=-.03), .05, "flame", 1).move(0, -.004, 0).bend(wrap))
    body.add(tube([wrap(Vector((x, -.602, z + .34))) for x, z in grin(.315, .195)], .031, "brass", seg=9, closed=True))
    door = m.node("door", "body", at=(0, -.585, .34))
    for k in range(5):
        x = (k - 2) * .112
        q = math.sqrt(max(0, 1 - (x / .315) ** 2))
        lo, hi = -.175 * q + (x / .315) ** 2 * .07, .075 * q + (x / .315) ** 2 * .07
        door.add(tube([wrap(Vector((x, -.018, lo))), wrap(Vector((x, -.045, (lo + hi) / 2))), wrap(Vector((x, -.018, hi)))], .02, "iron_dark", seg=7))
    # ---- chimney: three joints, so it can wag
    c1 = m.node("pipe1", "body", at=(.22, .20, 1.03))
    c1.add(lathe([(.0, -.02), (.165, -.02), (.172, .03), (.14, .05), (.13, .30), (.0, .30)], "iron", seg=22).fade("iron_light", 2, .05, .3, .5).round(40))
    c2 = m.node("pipe2", "pipe1", at=(0, 0, .28))
    c2.add(lathe([(.0, -.02), (.148, -.02), (.156, .0), (.156, .04), (.148, .06), (.126, .07), (.121, .30), (.0, .30)], "iron", seg=22).fade("iron_light", 2, .05, .3, .5).round(40))
    c2.add(lathe([(.150, .0), (.163, .01), (.163, .03), (.150, .04)], "brass", seg=22))
    c3 = m.node("pipe3", "pipe2", at=(0, 0, .28))
    c3.add(lathe([(.0, -.02), (.143, -.02), (.15, .0), (.15, .04), (.143, .06), (.118, .07), (.116, .17), (.0, .17)], "iron", seg=22).fade("iron_light", 2, .05, .2, .5).round(40))
    hat = m.node("hat", "pipe3", at=(0, 0, .27))
    hat.add(lathe([(.0, .0), (.21, -.05), (.228, -.033), (.21, -.01), (.11, .065), (.035, .095), (.0, .098)], "brass", seg=26).round(45))
    hat.add(ball(.04, "brass", detail=2).move(0, 0, .112))
    for k in range(3):
        c3.add(rod(.014, .12, "iron_dark", seg=6).move(0, -.10, .15).turn(z=k * 120 + 20))
    # ---- legs: stubby, with brass feet
    for s, n in ((-1, "leg_r"), (1, "leg_l")):
        l = m.node(n, "root", at=(s * .245, 0, .34))
        l.add(tube([(0, 0, .04), (s * .02, 0, -.10), (s * .015, -.005, -.21)], [.11, .09, .082], "iron_dark", seg=12, smooth_path=2))
        f = m.node(n.replace("leg", "foot"), n, at=(s * .015, 0, -.24))
        f.add(ball(.17, "brass", detail=3).bend(lambda v: Vector((v.x * .95, v.y * 1.32 - .055, max(-.10, v.z * .8)))).fade("brass_dark", 2, .02, -.10).round(60))
    # ---- mitts hang in the air next to him, held by nothing but enthusiasm
    for s, n in ((-1, "mitt_r"), (1, "mitt_l")):
        h = m.node(n, "root", at=(s * 1.02, -.16, .78))
        h.add([x.scale(.86) for x in mitt(s)])
    # ---- what he carries: a wicker basket on his back, filled in by the game
    b = m.node("basket", "body", at=(0, .66, .52))
    weave = lathe([(.0, -.30), (.28, -.30), (.315, -.25), (.375, .12), (.40, .26), (.365, .275), (.335, .15), (.28, -.21), (.0, -.23)], "wood_light", seg=24).round(40)
    weave.paint("wood", where=lambda c, n: (int((c.z + 1) / .06) + int((math.degrees(math.atan2(c.x, c.y)) + 360) / 15.0)) % 2 == 0 and n.z < .5)
    b.add(weave.scale(1.08, .80, 1))
    b.add(tube([(math.cos(a) * .418, math.sin(a) * .31, .27) for a in [2 * math.pi * k / 22 for k in range(22)]], .033, "wood_dark", seg=7, closed=True))
    for z in (-.26, -.02):
        r = .30 if z < -.2 else .352
        b.add(tube([(math.cos(a) * r * 1.10, math.sin(a) * r * .82, z) for a in [2 * math.pi * k / 22 for k in range(22)]], .018, "wood_dark", seg=6, closed=True))
    for s in (-1, 1):
        body.add(tube([(s * .24, .60, .80), (s * .31, .50, .91), (s * .33, .40, .955)], .03, "red_dark", seg=6, smooth_path=3))
    return m


def lump(nr):
    """A lump of ice as it lies in the basket: blue glass with white edges."""
    from ice import carve
    cuts = [[(0, 4, .5), (90, -5, .47), (180, 6, .46), (270, 3, .5), (0, 88, .46), (0, -90, .48)],
            [(20, 10, .5), (95, -8, .44), (160, 12, .52), (235, 4, .46), (300, -6, .5), (0, 80, .44), (0, -90, .46)],
            [(0, 6, .56), (72, -4, .46), (144, 8, .50), (216, 2, .48), (288, 10, .46), (40, 66, .48), (0, -90, .42)]][nr]
    m = Model("lump", ao=0, ground=False)
    s = carve(cuts).bevel(.085, 1, 20).flat()
    low, high, r = min(v.co.z for v in s.bm.verts), max(v.co.z for v in s.bm.verts), random.Random(nr + 3)
    s.bm.normal_update()
    sizes = sorted((f.calc_area() for f in s.bm.faces), reverse=True)
    for f in s.bm.faces:
        edge, k = f.calc_area() < sizes[len(cuts) - 1] * .98, r.uniform(-.10, .10)
        for l in f.loops:
            t = (l.vert.co.z - low) / (high - low)
            c = "#f4fdff" if edge else shade(mix("#3f97dc", "#93dcfa", max(0, min(1, t * .8 + f.normal.z * .25 + .05))), k)
            l[s.col] = (*rgb(c), .10 if edge else .16 * t)
    m.node("body").add(s.scale(.30))
    return m


def hat_party():
    """The knitted cap he wears in Long Night."""
    m = Model("cap", ground=False)
    n = m.node("body")
    n.add(lathe([(.17, -.02), (.21, .0), (.215, .05), (.20, .08), (.17, .16), (.10, .25), (.0, .29)], "teal", seg=22).round())
    n.add(lathe([(.20, -.03), (.235, -.01), (.235, .06), (.20, .08)], "cream", seg=22).round())
    n.add(ball(.07, "cream", detail=2).rough(.02, 9).move(0, 0, .32))
    return m


if __name__ == "__main__":
    run("hero", {"coalby": coalby, "cap": hat_party, **{f"lump_{k}": (lambda k=k: lump(k)) for k in range(3)}})
