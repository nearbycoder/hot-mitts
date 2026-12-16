"""Four kitchen things that woke up: Toastie, Cuppa, Moka and Picnic. They have Coalby's eyes and their own ideas about shoes."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from works import crescent, decal, ring_of, seam, spot, stick, stud


# ---- parts they share ------------------------------------------------------------------------------------------------

def eyes(m, gap, y, z, r=.15, lid="iron_light", rim="iron_dark", toe=0):
    """Coalby's eyes with fewer triangles: the same nodes, the same pivots, the lid folded back the same way. toe turns them outwards."""
    k = r / .172
    for s, n in ((-1, "eye_r"), (1, "eye_l")):
        e = m.node(n, "body", at=(s * gap, y, z), turn=(0, 0, s * toe))
        e.add(lathe([(.130, -.11), (.172, .0), (.149, .086), (.086, .149), (0, .172)], "eye", .22, seg=16).round().turn(x=90).scale(k, .62 * k, 1.10 * k))
        e.add(lathe([(.160, -.04), (.197, -.015), (.190, .030), (.160, .040)], rim, seg=16).round(70).scale(k, 1.10 * k, k).turn(x=90).move(0, .010 * k, 0))
        p = m.node(n.replace("eye", "pupil"), n, at=(s * -.022 * k, -.082 * k, -.004 * k))
        p.add(lathe([(.088, .0), (.062, .062), (0, .088)], "pupil", seg=12).round().turn(x=90).scale(k, .42 * k, 1.18 * k))
        p.add(spot(.031, "white", 7, .014, 1).turn(x=90).scale(k).move(.032 * k, -.034 * k, .046 * k))
        p.add(spot(.014, "white", 5, .010, .8).turn(x=90).scale(k).move(-.03 * k, -.034 * k, -.04 * k))
        l = m.node(n.replace("eye", "lid"), n, turn=(-62, 0, 0))
        l.add(lathe([(.184, .0), (.176, .065), (.137, .132), (.070, .176), (.0, .186)], lid, seg=16).scale(k, .70 * k, 1.04 * k).round(80))


def legs(m, gap, hip, sock="iron_dark", shoe="brass", sole="brass_dark", r=.055, length=1.0):
    """Two stubby legs with big round shoes. hip is the height of the pivot, the shoes stand on the ground."""
    for s, n in ((-1, "leg_r"), (1, "leg_l")):
        l = m.node(n, "root", at=(s * gap, 0, hip))
        l.add(tube([(0, 0, .04), (s * .012, 0, -hip * .40), (s * .010, 0, -hip + .07)], [r * 1.15, r, r * .95], sock, seg=8).round(80))
        l.add(ring_of(r * 1.22, -hip + .115, .018, shoe, 8, 4).round().move(s * .010, 0, 0))
        f = m.node(n.replace("leg", "foot"), n, at=(s * .010, 0, -hip + .085))
        shape = ball(.115, shoe, detail=2).bend(lambda v: Vector((v.x * .98, v.y * 1.35 - .045, max(-.085, v.z * .82)))).round(60)
        f.add(shape.fade(sole, 2, -.02, -.085))


def loft(rows, color="white", seg=28, power=4.0, close=True):
    """Stacks rounded rectangles: [(z, half width, half depth), ...] from bottom to top. power 2 is an oval, 4 a pillow, 8 nearly a box."""
    bm = bmesh.new()
    rings = []
    for z, rx, ry in rows:
        ring = []
        for k in range(seg):
            a = 2 * math.pi * (k + .5) / seg
            c, s = math.cos(a), math.sin(a)
            ring.append(bm.verts.new((math.copysign(abs(c) ** (2 / power), c) * rx, math.copysign(abs(s) ** (2 / power), s) * ry, z)))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for k in range(seg):
            bm.faces.new((a[k], a[(k + 1) % seg], b[(k + 1) % seg], b[k]))
    if close:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    return Shape(bm, color).round(50)


def on_front(shape, skin, lift=.006):
    """Lays a flat painted shape on whatever is behind it, seen from the front."""
    for v in shape.bm.verts:
        hit = skin.ray_cast(Vector((v.co.x, -3, v.co.z)), Vector((0, 1, 0)))
        if hit[0]:
            v.co.y = hit[0].y + v.co.y - lift
    return shape.round()


def smile(skin, x, z, r=.12, thick=.06, sweep=130, color="pupil", tongue=None):
    out = [on_front(decal(crescent(r, thick, sweep, 9), color).move(x, 0, z + r), skin)]
    if tongue:
        out.append(on_front(decal(oval(thick * .75, thick * .30, 8), tongue).move(x, 0, z - thick * .10), skin, .009))
    for s in out:
        s.ao = 0
    return out


def cheeks(skin, gap, z, r=.06, color="blush"):
    out = [on_front(spot(r, color, 10, 0, .12).turn(x=90).scale(1.15, 1, .75).move(s * gap, 0, z), skin, .012) for s in (-1, 1)]
    for s in out:
        s.ao = 0
    return out


# ---- Toastie ---------------------------------------------------------------------------------------------------------

def slice_of_toast(mood=1):
    """A slice with a crust and a face of crumbs. Pivot at the bottom."""
    shape = [(-.135, .0), (.135, .0), (.140, .20), (.165, .25), (.160, .31), (.105, .350), (0, .362), (-.105, .350), (-.160, .31), (-.165, .25), (-.140, .20)]
    crust = plate(shape, .075, "#b5682c", bevel=.014).round(60)
    out = [crust.fade("#8d4a22", 2, .30, .37, .6)]
    for side in (-1, 1):
        crumb = decal([(x * .83, .018 + z * .91) for x, z in shape], "#ffdc93").fade("#f2b45c", 2, .24, .34, .8).move(0, -.0395, 0)
        out.append(crumb if side < 0 else crumb.turn(z=180))
    for s in (-1, 1):
        out.append(decal(oval(.019, .026, 8), "#5b2c1c").move(s * .060, -.043, .255))
        out.append(decal(oval(.022, .014, 6), "#f7946a").move(s * .100, -.042, .205))
    if mood > 0:
        out.append(decal(crescent(.045, .022, 150, 7), "#5b2c1c").move(0, -.043, .235))
    else:
        out.append(decal(oval(.020, .024, 8), "#5b2c1c").move(0, -.043, .195))
    for s in out[1:]:
        s.ao = 0
    return out


def toastie():
    m = Model("toastie", ao=.42, ao_reach=.3, ground=False)
    m.node("root")
    body = m.node("body", "root", at=(0, 0, .22))
    # a plump shell of mint enamel between a chrome skirt and a chrome roof
    shell = loft([(.05, .425, .235), (.12, .452, .258), (.30, .462, .268), (.44, .450, .256), (.53, .415, .222)], "#8fe0b8", 28, 4, close=False)
    shell.fade("#c9f5dc", 2, .25, .53, .7).fade("#4fae8e", 2, .16, .05, .7)
    skin = BVHTree.FromBMesh(shell.bm)
    body.add(shell)
    skirt = loft([(-.02, .40, .215), (.0, .455, .262), (.045, .472, .278), (.085, .455, .262)], "steel", 28, 4)
    body.add(skirt.fade("#e8f1f8", 2, .0, .06).fade("iron_light", 2, .02, -.02, .6))
    roof = loft([(.50, .440, .245), (.525, .452, .256), (.555, .440, .245), (.595, .385, .190), (.605, .350, .160)], "#e8f1f8", 28, 4)
    body.add(roof.fade("steel", 2, .53, .50, .9).fade("#b9c8d8", 2, .57, .61, .8))
    for s in (-1, 1):
        # the slots, with a raised frame
        hole = [(x * .172, z * .052) for x, z in ((-1, -.5), (-.9, -1), (.9, -1), (1, -.5), (1, .5), (.9, 1), (-.9, 1), (-1, .5))]
        body.add(decal(hole, "#33222c").turn(x=-90).move(s * .185, .01, .609))
        body.add(tube([(x + s * .185, z + .01, .607) for x, z in hole], .013, "#f4f9ff", seg=4, closed=True).round())
        # three speed lines on each flank, because it is fast
        for k in range(3):
            z = .20 + k * .075
            path = []
            for q in range(5):
                a = math.radians(-38 + 19 * q)
                hit = skin.ray_cast(Vector((math.cos(a) * s * 2, math.sin(a) * 1.2, z)), Vector((-math.cos(a) * s, -math.sin(a) * .6, 0)))[0]
                path.append(hit)
            body.add(tube(path, [.004, .014, .015, .014, .004], "#f4f9ff", seg=5).round())
    eyes(m, .168, -.285, .375, .148, "#6cc9a0", "iron", 6)
    body.add(smile(skin, 0, .150, .16, .075, 118, "pupil", "red"), cheeks(skin, .325, .215, .062))
    # a browning dial low on one side, like a beauty spot
    dial = lathe([(.046, -.01), (.050, .02), (.040, .034), (0, .036)], "red", seg=10).round(50).turn(x=90)
    body.add(dial.move(.335, -.268, .125), decal([(-.007, .0), (.007, .0), (.007, .036), (-.007, .036)], "cream").move(.335, -.306, .125))
    for s, n, mood in ((-1, "toast_r", 1), (1, "toast_l", -1)):
        m.node(n, "body", at=(s * .185, .01, .46)).add(slice_of_toast(mood))
    # the lever slides in a groove on its left side
    body.add(box(.02, .028, .26, "#33222c").move(.457, 0, .34))
    lever = m.node("lever", "body", at=(.462, 0, .43))
    lever.add(box(.07, .022, .022, "steel").move(.03, 0, 0), lathe([(.030, -.03), (.046, -.016), (.046, .016), (.030, .03), (0, .034)], "red", seg=10).round(60).turn(y=90).move(.085, 0, 0))
    legs(m, .20, .235, "steel", "red", "red_dark")
    # the tail: a curly cord with a plug
    tail = m.node("plug", "body", at=(0, .255, .12))
    cord = [(0, .0, 0)]
    for k in range(17):
        a = math.radians(50 * k)
        cord.append((math.sin(a) * .050, .05 + k * .0165, .035 + math.cos(a) * .050 + k * .0135 - .05))
    end = Vector(cord[-1]) + Vector((0, .05, .05))
    tail.add(tube(cord + [tuple(end)], .016, "red_dark", seg=5).round())
    tail.add(lathe([(0, .0), (.026, .004), (.050, .035), (.054, .085), (.040, .10), (0, .10)], "cream", seg=8).round(60).turn(x=-45).move(*end))
    for s in (-1, 1):
        tail.add(box(.014, .026, .07, "brass").move(s * .022, 0, .13).turn(x=-45).move(*end))
    return m


# ---- Cuppa -----------------------------------------------------------------------------------------------------------

def blossom(r, petals, heart_="sun", n=5):
    """A painted flower, facing up from z = 0."""
    out = [spot(r * .52, petals, 7, .007).move(0, r * .58, 0).turn(z=k * 360 / n) for k in range(n)]
    return out + [spot(r * .34, heart_, 7, .016)]


def cuppa():
    m = Model("cuppa", ao=.40, ao_reach=.3, ground=False)
    m.node("root")
    body = m.node("body", "root", at=(0, 0, .20))
    out = [(0, .0), (.19, .0), (.205, .04), (.30, .085), (.395, .20), (.430, .34), (.428, .47), (.445, .535)]
    cup = lathe(out + [(.430, .556), (.402, .530), (.37, .34), (.22, .18), (0, .165)], "enamel", seg=26).round(60)
    cup.fade("#e9d3d8", 2, .16, .02, .7)
    inner = lambda c, n: math.hypot(c.x, c.y) < .41 and c.z > .10 and Vector((c.x, c.y, 0)).dot(n) < .02 and c.z < .53
    cup.paint("#ff9fb0", where=lambda c, n: inner(c, n) and n.z > -.2 and (c.z > .17)).paint("sun", where=lambda c, n: c.z > .50).paint("sun", where=lambda c, n: c.z < .04 and n.z < .5)
    body.add(cup)
    skin = BVHTree.FromBMesh(cup.bm)

    def lay(shapes, a, z, spin=0):
        d = Vector((math.sin(math.radians(a)), -math.cos(math.radians(a)), 0))
        p, n, _, _ = skin.ray_cast(Vector((0, 0, z)) + d, -d)
        body.add([stick(s.turn(z=spin), p + n * .002, n) for s in shapes])
    for a, z, r, c in ((58, .40, .075, "pink"), (128, .34, .085, "sky"), (205, .40, .08, "pink"), (166, .26, .06, "sun"), (248, .33, .085, "lilac"), (-60, .36, .078, "sky"), (90, .24, .05, "lilac")):
        lay(blossom(r, c, "red" if c == "sun" else "sun"), a, z, a)
    for a, z, spin in ((45, .32, 30), (72, .30, -40), (108, .42, 50), (147, .42, -40), (186, .33, 20), (226, .43, -60), (232, .24, 30), (268, .42, 60), (-47, .27, -30), (-75, .25, 40)):
        leaf = hull([(0, -.045, 0), (.020, 0, .002), (-.020, 0, .002), (0, .045, 0), (0, 0, .010)], "leaf").round()
        lay([leaf], a, z, spin)
    eyes(m, .158, -.410, .375, .132, "#ff9fb0", "#b9607e", 14)
    body.add(smile(skin, 0, .140, .105, .062, 130, "pupil", "red"), cheeks(skin, .262, .205, .056, "#ff8f9c"))
    # the saucer is a sun hat, pushed back; it hangs on the rim of the cup behind
    hat = m.node("saucer", "body", at=(0, .462, .47), turn=(-74, 0, 0))
    far = .17
    disc = lathe([(0, .050), (.15, .050), (.28, .030), (.40, -.035), (.422, -.024), (.41, .0), (.30, .062), (.18, .092), (.170, .122), (.135, .122), (.13, .088), (0, .088)], "enamel", seg=24).round(50)
    disc.paint("sun", where=lambda c, n: math.hypot(c.x, c.y) > .39).paint("#ff9fb0", where=lambda c, n: (n.z < 0 and math.hypot(c.x, c.y) < .15) or (n.z > 0 and .30 < math.hypot(c.x, c.y) < .40))
    hat.add(disc.move(0, -far, 0))
    for k in range(8):
        a = math.radians(45 * k + 22)
        hat.add(spot(.036, ("pink", "sky")[k % 2], 7, .008).turn(x=180).turn(x=24).turn(z=math.degrees(a)).move(math.sin(a) * .285, -far - math.cos(a) * .285, .024))
    for k in range(6):
        a = math.radians(60 * k)
        hat.add(spot(.040, "sky", 7, .010).turn(x=24).turn(z=math.degrees(a)).move(math.sin(a) * .265, -far - math.cos(a) * .265, .077))
    # the handle is an arm with the fist on the hip
    arm = m.node("handle_l", "body", at=(.415, 0, .42))
    arm.add(tube([(-.02, 0, .0), (.10, 0, .055), (.205, 0, .005), (.205, 0, -.11), (.10, 0, -.195), (.0, 0, -.215)], [.052, .050, .046, .044, .042, .046], "enamel", seg=8, smooth_path=1).round())
    arm.add(ring_of(.056, 0, .016, "sun", 8, 4).round().turn(y=60).move(.055, 0, -.208))
    arm.add(ball(.062, "#ff9fb0", detail=2).scale(1, 1.1, .9).move(-.002, 0, -.215))
    legs(m, .135, .225, "#ff9fb0", "teal", "teal_dark", .050)
    m.node("load", "body", at=(0, 0, .37))
    return m


# ---- Moka ------------------------------------------------------------------------------------------------------------

def facets(profile, color, n=8):
    """Like lathe(), but with flat sides, one of them in front."""
    return lathe(profile, color, seg=n).turn(z=180 / n).flat()


def moka():
    m = Model("moka", ao=.42, ao_reach=.3, ground=False)
    m.node("root")
    body = m.node("body", "root", at=(0, 0, .19))
    shine, dark = "#f2a06a", "#b4552f"
    boiler = facets([(.27, -.015), (.335, .02), (.335, .07), (.265, .30), (.245, .315)], "#e88a52").fade(dark, 2, .14, .0, .8).fade(shine, 2, .12, .30, .8)
    jug = facets([(.240, .355), (.262, .37), (.385, .735), (.395, .745), (.395, .775), (.36, .775), (.335, .72), (0, .66)], "#e88a52").fade(dark, 2, .52, .36, .7).fade(shine, 2, .50, .75, .9)
    for s, k in ((boiler, 1), (jug, 2)):
        s.speckle(.035, k)
        body.add(s)
    jug.paint("#4a2a26", where=lambda c, n: n.z > .3 and math.hypot(c.x, c.y) < .34).paint("brass", where=lambda c, n: c.z > .737 and math.hypot(c.x, c.y) > .34)
    body.add(decal([(math.cos(a) * .27, math.sin(a) * .27) for a in [math.radians(22.5 + 45 * k) for k in range(8)]], dark).turn(x=90).move(0, 0, -.015))
    # the waist, with a knurled brass ring
    body.add(lathe([(.235, .30), (.283, .312), (.288, .336), (.283, .360), (.235, .372)], "brass", seg=20).round(40).speckle(.10, 4))
    skin = BVHTree.FromBMesh(jug.bm)
    eyes(m, .142, -.350, .605, .136, "#f2a06a", "#7a3b28", 7)
    # he does not find this funny
    for s in (-1, 1):
        brow = tube([(s * .035, -.425, .700), (s * .10, -.445, .735), (s * .19, -.425, .785), (s * .255, -.37, .800)], [.020, .036, .032, .012], "#33202a", seg=6, smooth_path=1).round()
        body.add(brow)
    tache = m.node("moustache", "body", at=(0, -.355, .452))
    for s in (-1, 1):
        half = tube([(s * -.004, 0, .010), (s * .075, -.030, -.012), (s * .165, -.015, -.030), (s * .245, .030, .010), (s * .270, .052, .075), (s * .232, .050, .108)], [.030, .058, .046, .030, .018, .007], "#33202a", seg=8, smooth_path=2).round()
        tache.add(half.fade("#6b4450", 2, .01, .07, .7))
    # a valve for a nose, a bow tie, a medal
    body.add(lathe([(.030, -.02), (.044, .0), (.040, .035), (0, .050)], "brass", seg=10).round().turn(x=90).move(0, -.345, .515))
    for s in (-1, 1):
        wing = plate([(0, -.022), (.115, -.062), (.125, 0), (.115, .062), (0, .022)], .045, "red", bevel=.010).round(60)
        body.add(wing.scale(s, 1, 1).turn(z=s * 14).move(0, -.300, .336))
    body.add(ball(.034, "red_dark", detail=1).round().move(0, -.315, .336))
    body.add(stick(lathe([(.045, 0), (.045, .014), (.030, .026), (0, .022)], "brass", seg=6).flat(), (0, -.290, .165), (0, -1, .28)))
    # the lid with its black knob: a bowler hat, nearly
    lid = m.node("lid", "body", at=(0, .355, .775))
    top = facets([(0, .0), (.385, .0), (.40, .012), (.385, .035), (.20, .115), (.085, .130), (0, .130)], "#e88a52").fade(shine, 2, .03, .12).speckle(.035, 5).move(0, -.355, 0)
    lid.add(top, lathe([(.030, .115), (.034, .145), (.066, .175), (.070, .215), (.040, .245), (0, .250)], "#33202a", seg=10).round().move(0, -.355, 0))
    lid.add(box(.12, .05, .04, "brass").move(0, .01, .012))
    # the spout points to his right, the handle to his left
    sp = m.node("spout", "body", at=(-.325, 0, .70))
    beak = hull([(.0, -.105, .075), (.0, .105, .075), (.015, -.045, -.15), (.015, .045, -.15), (-.235, 0, .100), (-.20, 0, .060), (-.03, -.085, .078), (-.03, .085, .078)], "#e88a52").flat()
    sp.add(beak.fade(shine, 2, -.08, .07, .9).paint("brass", where=lambda c, n: n.z > .9))
    h = m.node("handle", "body", at=(.36, 0, .70))
    grip = tube([(-.02, 0, .035), (.10, 0, .050), (.205, 0, .030), (.225, 0, -.06), (.205, 0, -.23), (.175, 0, -.32)], [.034, .038, .044, .046, .042, .026], "#33202a", seg=8, smooth_path=1).round(50)
    h.add(grip.scale(1, .80, 1).fade("#6b4450", 2, -.02, .08, .6), lathe([(.040, -.02), (.046, .0), (.040, .02)], "brass", seg=8).turn(y=85).move(.03, 0, .042))
    # black shoes with white spats
    legs(m, .125, .215, "cream", "#3a2c3c", "#1f1722", .052)
    return m


# ---- Picnic ----------------------------------------------------------------------------------------------------------

def rounded(u, rx, ry, power=3.4):
    """A point on a rounded rectangle; u runs once around from 0 to 1, starting at the back."""
    a = 2 * math.pi * u + math.pi / 2
    c, s = math.cos(a), math.sin(a)
    k = (abs(c / rx) ** power + abs(s / ry) ** power) ** (-1 / power)
    return Vector((c * k, s * k, 0))


def weave(cells, place, light="wood_light", dark="wood_dark", over=.70, closed=True, seed=1):
    """Basketwork on any surface. cells = (across, rows); place(u, v) gives the point for 0..1 across and 0..1 up."""
    nx, nz = cells
    bm = bmesh.new()
    s = Shape(bm)
    r = random.Random(seed)
    low, high = mix(light, dark, .50), shade(light, .10)
    for j in range(nz):
        shift = (j % 2) * .5
        cuts = [(i + shift, i + shift + over, 1) for i in range(nx)] + [(i + shift + over, i + shift + 1, 0) for i in range(nx)]
        for a, b, top in cuts:
            parts = [(a, b)]
            if not closed:
                parts = [(max(0, a), min(nx, b))] if a < nx else []
                if j % 2 and a == shift:
                    parts.append((0, shift))
            for p, q in parts:
                if q - p < .01:
                    continue
                v = [bm.verts.new(place(x / nx, z / nz)) for x, z in ((p, j), (q, j), (q, j + 1), (p, j + 1))]
                k = 1 + r.uniform(-.07, .07)
                for n, l in enumerate(bm.faces.new(v).loops):
                    c = (low if n < 2 else high) if top else rgb(dark)
                    l[s.col] = (*(min(1, w * k) for w in c), 0)
    return s.round(40)


def gingham(i, j, red="red", white="cream"):
    return red if i % 2 and j % 2 else white if not (i % 2 or j % 2) else mix(red, white, .45)


def picnic():
    m = Model("picnic", ao=.42, ao_reach=.3, ground=False)
    m.node("root")
    body = m.node("body", "root", at=(0, 0, .20))
    rx, ry, h = .56, .33, .48
    out = lambda v: 1 - .16 * (1 - v) ** 1.6
    # u has to run counter-clockwise for the strands to face outwards
    body.add(weave((18, 6), lambda u, v: rounded(u, rx * out(v), ry * out(v)) + Vector((0, 0, h * v))))
    hoop = lambda z, k, r, c="wood_dark", n=18: tube([rounded(i / n, rx * k, ry * k) + Vector((0, 0, z)) for i in range(n)], r, c, seg=4, closed=True).round()
    body.add(hoop(.01, .855, .032), hoop(h, 1.0, .030, "wood"))
    body.add(decal([tuple(rounded(i / 16, rx * .85, ry * .85))[:2] for i in range(16)], "wood_dark").turn(x=90).move(0, 0, .0))
    body.add(loft([(.02, rx * .82, ry * .82), (h * .5, rx * .92, ry * .92), (h, rx * .965, ry * .965)], "#4a2a1f", 16, 3.4, close=False))
    inside = decal([tuple(rounded(i / 16, rx * .96, ry * .96))[:2] for i in range(16)], "#5d3326").turn(x=-90).move(0, 0, h - .10)
    wall = loft([(h - .10, rx * .955, ry * .955), (h + .01, rx * .96, ry * .96)], "#7a4630", 16, 3.4, close=False)
    bmesh.ops.reverse_faces(wall.bm, faces=wall.bm.faces)
    # a beam under the bail closes the gap between the flaps
    beam = decal([(-.05, -ry * .96), (.05, -ry * .96), (.05, ry * .96), (-.05, ry * .96)], "wood_dark").turn(x=-90).move(0, 0, h + .02)
    body.add(inside, wall, beam)
    skin = BVHTree.FromBMesh(loft([(0, rx * .84, ry * .84), (h * .5, rx * .95, ry * .95), (h, rx, ry)], seg=32, power=3.4).bm)
    eyes(m, .165, -.345, .290, .140, "wood_light", "#4a2a1c", 6)
    body.add(smile(skin, 0, .078, .12, .064, 130, "pupil", "red"), cheeks(skin, .335, .155, .058))
    # the bail: two bent canes wrapped with ribbon in the middle
    for x in (-.035, .035):
        body.add(tube([(x, -ry - .01, h - .10), (x, -ry + .00, h + .12), (x, -ry * .62, h + .33), (x, 0, h + .42), (x, ry * .62, h + .33), (x, ry - .00, h + .12), (x, ry + .01, h - .10)], .025, "wood", seg=4, smooth_path=1).round())
    body.add(tube([(0, -.12, h + .398), (0, 0, h + .420), (0, .12, h + .398)], [.050, .054, .050], "red", seg=8).scale(1.25, 1, 1).round(60))
    for s in (-1, 1):
        body.add(stick(stud(.030, .024, "brass", 7), (0, s * (ry + .012), h - .07), (0, s, 0)))
    # the cloth hangs out all around, longer at the corners
    cloth = m.node("cloth", "body", at=(0, 0, h))
    n, rows = 36, 3
    bm = bmesh.new()
    c_ = Shape(bm, "cream")

    def hang(i, j):
        u = i / n
        p = rounded(u, rx, ry)
        corner = abs(math.sin(4 * math.pi * u)) ** 2
        front = max(0, -p.y / ry) ** 3 * max(0, 1 - abs(p.x) / .36)
        drop = (.085 + .115 * corner + .020 * math.sin(i * 2.4)) * (1 - .55 * front)
        t = j / rows
        wave = .012 * math.sin(i * 1.9) * t
        q = rounded(u, rx + .030 + .020 * math.sin(t * 2.6) + wave, ry + .030 + .020 * math.sin(t * 2.6) + wave)
        return q + Vector((0, 0, .035 - drop * t * 1.15))
    grid = [[bm.verts.new(hang(i, j)) for i in range(n)] for j in range(rows + 1)]
    top = [bm.verts.new(rounded(i / n, rx - .06, ry - .06) + Vector((0, 0, .030))) for i in range(n)]
    for i in range(n):
        k = (i + 1) % n
        for j in range(rows):
            f = bm.faces.new((grid[j + 1][i], grid[j + 1][k], grid[j][k], grid[j][i]))
            for l in f.loops:
                l[c_.col] = (*rgb(gingham(i, j)), 0)
        f = bm.faces.new((grid[0][i], grid[0][k], top[k], top[i]))
        for l in f.loops:
            l[c_.col] = (*rgb(gingham(i, 1)), 0)
    cloth.add(c_.round(60))
    # two woven flaps that meet under the bail
    for s, name in ((1, "lid_l2"), (-1, "lid_r2")):
        flap = m.node(name, "body", at=(s * .012, 0, h + .045))
        w, d = rx - .02, ry - .015

        def lay(u, v, s=s):
            # u runs from front to back, v from the hinge to the far end
            x = v * w * .985
            y = (1 - (x / w) ** 3.4) ** (1 / 3.4) * d
            yy = (u * 2 - 1) * y
            return Vector((s * x, -s * yy, .055 * (1 - (x / w) ** 2) * (1 - (yy / d) ** 2) + .012))
        flap.add(weave((5, 5), lay, closed=False, seed=s + 5))
        edge = [(0, -d), (0, d)] + [tuple((lambda q: (abs(q.x), q.y))(rounded(.5 * k / 10, w, d)))[:2] for k in range(1, 10)]
        edge = [(x * s, y, .008) for x, y in edge]
        flap.add(tube(edge, .024, "wood", seg=4, closed=True).round())
        flap.add(decal([(x, y) for x, y, _ in edge], "#5d3326").turn(x=90).move(0, 0, .004))
        flap.add(box(.035, .11, .018, "brass").move(s * .03, -d * .45, .034), box(.035, .11, .018, "brass").move(s * .03, d * .45, .034))
    # four quick legs in striped socks
    for k, (sx, sy) in enumerate(((1, -1), (-1, -1), (1, 1), (-1, 1))):
        l = m.node(f"leg_{k}", "root", at=(sx * .33, sy * .165, .23))
        l.add(tube([(0, 0, .03), (sx * .008, 0, -.05), (sx * .012, 0, -.10), (sx * .012, 0, -.16)], [.060, .052, .050, .050], "cream", seg=6, caps=False).round(80).paint("red", where=lambda c, n: -.10 < c.z < -.05))
        shoe = lathe([(0, -.07), (.078, -.07), (.098, -.015), (.072, .050), (0, .080)], "#8a4b2c", seg=9).round(75).bend(lambda v: Vector((v.x, v.y * 1.32 - .035, v.z)))
        l.add(shoe.fade("wood_dark", 2, -.02, -.07).move(sx * .012, 0, -.16))
    m.node("load", "body", at=(0, 0, h - .09))
    return m


MODELS = {"toastie": toastie, "cuppa": cuppa, "moka": moka, "picnic": picnic}

if __name__ == "__main__":
    run("helpers", MODELS)
