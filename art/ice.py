"""Ice: the blocks Coalby smashes by the thousand, their splinters, and the everyday things that were frozen inside."""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from itertools import combinations


# ---- ice -------------------------------------------------------------------------------------------------------------

def carve(planes, shear=(0, 0)):
    """Cuts a gem out of nothing: every (turn, tilt, distance) is one flat facet. tilt 90 looks up, 0 sideways, -90 down. shear leans the result."""
    cuts = []
    for a, e, d in planes:
        a, e = math.radians(a), math.radians(e)
        cuts.append((Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))), d))
    pts = {}
    for (n1, d1), (n2, d2), (n3, d3) in combinations(cuts, 3):
        det = n1.dot(n2.cross(n3))
        if abs(det) < 1e-4:
            continue
        p = (n2.cross(n3) * d1 + n3.cross(n1) * d2 + n1.cross(n2) * d3) / det
        if all(n.dot(p) <= d + 1e-5 for n, d in cuts):
            pts[tuple(round(v, 4) for v in p)] = p
    return hull([(p.x + p.z * shear[0], p.y + p.z * shear[1], p.z) for p in pts.values()])


def crystal(r=.3, h=1.0, sides=5, tip=(0, 0), shoulder=.66, foot=.8, feet=None, start=0):
    """A stubby crystal that stands on z=0. tip moves the point sideways; feet is the number of corners at the bottom."""
    ring = lambda n, r, z, a0: [(math.cos(math.radians(a0 + 360 * k / n)) * r, math.sin(math.radians(a0 + 360 * k / n)) * r, z) for k in range(n)]
    return hull(ring(feet or sides, r * foot, 0, start) + ring(sides, r, h * shoulder, start) + [(tip[0], tip[1], h)])


TINTS = [(1, 1, 1), (.88, .99, 1), (.95, .92, 1), (.84, .97, 1), (1, .95, 1)]


def glint(shape, seed=0):
    """Gives each facet its own near-white tint: lighter when it faces up, and lighter towards its upper corners, as if light was caught inside."""
    r = random.Random(seed)
    lo, hi = min(v.co.z for v in shape.bm.verts), max(v.co.z for v in shape.bm.verts)
    shape.bm.normal_update()
    last = None
    for f in shape.bm.faces:
        hue = r.choice([t for t in TINTS if t is not last])
        last = hue
        k = .83 + .14 * f.normal.z + r.uniform(-.08, .08)
        for l in f.loops:
            g = min(1, k + .26 * ((l.vert.co.z - lo) / (hi - lo) - .5))
            l[shape.col] = (*(g * h for h in hue), 0)
    return shape.flat()


def ice(*shapes, seed=0, hang=False):
    """Puts shapes into a model, centred on the origin."""
    m = Model("ice", ao=0, ground=False)
    if not hang:
        c = [v.co for s in shapes for v in s.bm.verts]
        mid = [-(min(p[a] for p in c) + max(p[a] for p in c)) / 2 for a in range(3)]
        for s in shapes:
            s.move(*mid)
    m.node("body").add([glint(s, seed * 10 + i) for i, s in enumerate(shapes)])
    return m


def block_0():
    """Bevelled cube."""
    return ice(carve([(0, 2, .48), (90, -3, .49), (180, 3, .47), (270, 0, .49), (0, 90, .48), (0, -90, .49),
                      (2, 46, .545), (88, 43, .56), (182, 45, .58), (268, 50, .535), (45, 6, .575), (225, -4, .595), (135, -36, .62)]), seed=1)


def block_1():
    """Long brick, cut like a baguette diamond."""
    return ice(carve([(90, 4, .60), (270, -3, .60), (0, 3, .32), (180, 0, .32), (0, 90, .28), (0, -90, .28),
                      (0, 48, .355), (180, 44, .365), (90, 46, .555), (270, 50, .53), (52, 5, .555), (232, 0, .565), (318, -8, .585)]), seed=2)


def block_2():
    """Fat hexagonal column."""
    side = [(60 * k, 0, .42) for k in range(6)]
    crown = [(60 * k, 48, .59) for k in range(6)]
    return ice(carve(side + crown + [(0, 90, .5), (0, -90, .5), (38, -34, .60), (205, -42, .58)], shear=(.07, .03)), seed=3)


def block_3():
    """Wedge, like a piece of cheese."""
    return ice(carve([(0, -90, .42), (180, 4, .46), (90, 5, .46), (270, 5, .46), (0, 41, .20), (0, 0, .56), (180, 50, .56), (0, 84, .43),
                      (66, 34, .45), (294, 30, .46), (132, 12, .565), (228, 8, .575)]), seed=4)


def block_4():
    """Boulder."""
    return ice(carve([(10, 30, .45), (85, 20, .52), (150, 38, .45), (215, 15, .53), (290, 30, .46), (48, -20, .50), (120, -35, .47), (180, -15, .52),
                      (255, -38, .46), (325, -22, .50), (0, 86, .37), (0, -90, .37), (245, 60, .40)]).scale(.9, .9, 1), seed=5)


def block_5():
    """Two crystals leaning on each other."""
    return ice(crystal(.31, 1.02, 6, (.06, -.05), .70, .78, feet=5, start=12).turn(y=9, z=20).move(-.10, .05, 0),
               crystal(.25, .78, 5, (.05, 0), .62, .80, start=40).turn(y=33, z=-24).move(.12, -.08, .03), seed=6)


def block_6():
    """Thick slab."""
    edge = [(8, .52), (66, .56), (121, .52), (184, .55), (238, .53), (301, .57)]
    return ice(carve([(a, 6, d) for a, d in edge] + [(a + 3, 47, d * .735 + .075) for a, d in edge[:5]] + [(0, 88, .20), (0, -90, .20)]).scale(.94, 1, 1), seed=7)


def block_7():
    """Chunky diamond."""
    ring = lambda n, r, z, a0: [(math.cos(math.radians(a0 + 360 * k / n)) * r, math.sin(math.radians(a0 + 360 * k / n)) * r, z) for k in range(n)]
    return ice(hull(ring(8, .36, .42, 22.5) + ring(8, .58, .13, 0) + ring(4, .20, -.48, 0)), seed=8)


def block_8():
    """Corner piece: an L that can wrap around things."""
    out = [(-.5, -.5), (.38, -.5), (.5, -.36), (.5, -.04), (-.02, .02), (-.04, .5), (-.5, .46)]
    inset = [(-.36, -.37), (.31, -.37), (.38, -.29), (.38, -.15), (-.15, -.11), (-.16, .37), (-.37, .34)]
    bm = bmesh.new()
    rings = [[bm.verts.new((x * k, y * k, z)) for x, y in o] for o, k, z in ((out, .95, -.42), (out, 1, .27), (inset, 1, .42))]
    for a, b in zip(rings, rings[1:]):
        for k in range(7):
            bm.faces.new((a[k], a[(k + 1) % 7], b[(k + 1) % 7], b[k]))
    bm.faces.new(rings[-1])
    bm.faces.new(list(reversed(rings[0])))
    return ice(Shape(bm), seed=9)


def block_9():
    """Three stubby crystals that share one foot."""
    return ice(crystal(.30, .98, 4, (.04, .03), .70, .85, start=20).move(0, .10, 0),
               crystal(.25, .74, 4, (0, .05), .64, .75, feet=3, start=60).turn(y=30, z=-35).move(.08, -.04, .03),
               crystal(.24, .66, 4, (.04, 0), .62, .75, feet=3, start=10).turn(y=34, z=-150).move(-.08, -.04, .03), seed=10)


def chip_0():
    """Splinter like a small crystal."""
    return ice(hull([(-.045, -.03, -.10), (.05, -.035, -.09), (0, .05, -.10), (-.055, -.035, .02), (.055, -.04, .035), (.005, .06, .03), (.015, 0, .115)]).turn(x=25, y=40), seed=11)


def chip_1():
    """Flat shard."""
    return ice(hull([(-.10, -.02, -.03), (.03, -.07, -.025), (.11, .01, 0), (-.02, .075, -.02), (-.01, 0, .045)]), seed=12)


def chip_2():
    """Crooked little cube."""
    return ice(hull([(-.07, -.05, -.05), (.06, -.06, -.04), (.01, .07, -.055), (-.05, -.04, .06), (.065, -.02, .035), (0, .055, .05)]).turn(z=30), seed=13)


def icicle():
    """Hangs down from the origin."""
    bm = bmesh.new()
    rings = []
    for k, (r, z, dx) in enumerate(((.135, 0, 0), (.125, -.17, .005), (.075, -.50, -.015))):
        rings.append([bm.verts.new((math.cos(math.radians(90 * i + 24 * k)) * r + dx, math.sin(math.radians(90 * i + 24 * k)) * r * .9, z)) for i in range(4)])
    tip = bm.verts.new((.012, 0, -.90))
    for a, b in zip(rings, rings[1:]):
        for i in range(4):
            bm.faces.new((a[i], b[i], b[(i + 1) % 4], a[(i + 1) % 4]))
    for i in range(4):
        bm.faces.new((rings[-1][i], tip, rings[-1][(i + 1) % 4]))
    bm.faces.new(rings[0])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return ice(Shape(bm), seed=14, hang=True)


# ---- finds -----------------------------------------------------------------------------------------------------------

def find(*shapes, turn=(0, 0, 0)):
    """An everyday thing, centred on the origin and at most 0.6 m long."""
    flat = [s for x in shapes for s in (x if isinstance(x, list) else [x])]
    for s in flat:
        s.turn(*turn)
    c = [v.co for s in flat for v in s.bm.verts]
    lo, hi = [min(p[a] for p in c) for a in range(3)], [max(p[a] for p in c) for a in range(3)]
    mid = [-(a + b) / 2 for a, b in zip(lo, hi)]
    k = min(1, .6 / max(b - a for a, b in zip(lo, hi)))
    m = Model("find", ao=.45, ao_reach=.16, ground=False)
    m.node("body").add([s.move(*mid).scale(k) for s in flat])
    return m


def loft(rings, color, smooth=70, lid=True):
    """A skin over rings of points, from bottom to top, all with the same number of points."""
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in r] for r in rings]
    n = len(vs[0])
    for a, b in zip(vs, vs[1:]):
        for k in range(n):
            bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k]))
    bm.faces.new(list(reversed(vs[0])))
    if lid:
        bm.faces.new(vs[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return Shape(bm, color).round(smooth)


def foot(z, w, heel, toe, n=10):
    """One level of a boot: from the heel (+Y) to a round toe (-Y)."""
    out = []
    for k in range(n):
        a = math.radians(360 * k / n)
        s, y = math.sin(a), math.cos(a)
        out.append((math.copysign(abs(s) ** .75, s) * w * (1 - .12 * y), (heel + toe) / 2 + math.copysign(abs(y) ** .85, y) * (heel - toe) / 2, z))
    return out


def find_boot():
    """A yellow welly. The sock is still in it."""
    boot = loft([foot(-.215, .108, .165, -.265), foot(-.14, .116, .165, -.275), foot(-.08, .106, .155, -.235), foot(-.04, .092, .145, -.12), foot(.03, .084, .145, -.04), foot(.20, .096, .155, -.05)], "sun", lid=False)
    boot.fade("orange", 2, .0, -.22, .45)
    sole = loft([foot(-.265, .122, .18, -.285), foot(-.215, .122, .18, -.285)], "red", 40)
    heel = loft([foot(-.30, .11, .17, .04, 8), foot(-.262, .11, .17, .04, 8)], "red_dark", 40)
    cuff = loft([foot(.165, .106, .166, -.060), foot(.225, .112, .172, -.066), foot(.23, .090, .152, -.042)], "teal", 50)
    sock = [loft([foot(z, r, .055 + r, .055 - r, 8), foot(z + .035, r, .055 + r, .055 - r, 8)], c, 50, lid=c == "cream" and z > .28) for z, r, c in ((.215, .084, "cream"), (.25, .080, "red"), (.285, .086, "cream"))]
    return find(boot, sole, heel, cuff, sock, tube([(0, .165, .12), (0, .21, .15), (0, .20, .21), (0, .165, .20)], .014, "orange", seg=4))


def find_teapot():
    """Grandma's second best."""
    blue = "#3f86d8"
    pot = lathe([(0, -.17), (.10, -.17), (.175, -.10), (.195, -.01), (.16, .085), (.09, .125)], blue, seg=14).round(70).fade(shade(blue, -.3), 2, -.02, -.18).fade(shade(blue, .25), 2, .0, .13)
    stand = lathe([(.125, -.195), (.10, -.155)], "brass", seg=12)
    under = lathe([(0, -.195), (.125, -.195)], "brass_dark", seg=12)
    lid = lathe([(.118, .118), (.085, .16), (0, .178)], "cream", seg=12).round(60)
    spout = tube([(0, -.15, -.07), (0, -.25, -.03), (0, -.285, .07), (0, -.335, .12)], [.065, .05, .036, .036], blue, seg=7, caps=False).fade(shade(blue, .25), 2, .0, .13)
    lip = tube([(0, -.318, .104), (0, -.345, .130)], .044, "cream", seg=7).paint(shade(blue, -.5), where=lambda c, n: n.y < -.5 and n.z > .5 and c.z > .125)
    handle = tube([(0, .14, .07), (0, .235, .10), (0, .29, .03), (0, .255, -.07), (0, .16, -.09)], .025, "cream", seg=5)
    dots = [lathe([(.042, 0), (0, .014)], c, seg=8).turn(x=90).move(0, -.188, 0).turn(x=t, z=a) for a, t, c in ((48, 4, "cream"), (90, -14, "sun"), (132, 6, "cream"), (-48, 4, "cream"), (-90, -14, "sun"), (-132, 6, "cream"))]
    return find(pot, stand, under, lid, ball(.036, "brass", detail=1).move(0, 0, .20), spout, lip, handle, dots)


def find_fish():
    """Nobody was harmed: it is a tin fish with a key in its side."""
    body = lathe([(0, -.23), (.075, -.21), (.125, -.14), (.145, -.04), (.12, .08), (.06, .175), (.035, .21)], "orange", seg=11).round(70).turn(x=-90).scale(.74, 1, 1.12)
    body.paint("cream", where=lambda c, n: n.z < -.55).paint("sun", where=lambda c, n: -.02 < c.y < .10 and n.z > -.55)
    gill = [tube([(s * .062, -.10, .10), (s * .104, -.075, .01), (s * .075, -.09, -.095)], .012, "brass", seg=4) for s in (1, -1)]
    tail = plate([(-.16, .0), (-.03, -.045), (.10, -.15), (.15, -.12), (.10, 0), (.15, .12), (.10, .15), (-.03, .045)], .035, "red").turn(z=90).move(0, .24, 0)
    top = plate([(-.12, .0), (.10, .0), (.14, .09), (.05, .11), (-.05, .075)], .03, "red").turn(z=90).move(0, .01, .13)
    fins = [plate([(-.04, .03), (-.02, -.03), (.11, -.08), (.12, .0)], .022, "red").turn(z=90).turn(x=-14, z=s * 30).move(s * .085, -.03, -.06) for s in (1, -1)]
    eyes = [x for s in (1, -1) for x in (ball(.052, "eye", .15, 1).scale(.7, 1, 1).move(s * .068, -.165, .035), lathe([(.027, 0), (0, .012)], "pupil", seg=7).turn(y=s * 90).move(s * .100, -.172, .035))]
    lips = lathe([(.018, -.012), (.042, 0), (.018, .012)], "red", seg=7).turn(x=90).move(0, -.232, -.005)
    key = [rod(.012, .10, "brass", seg=5).turn(y=90).move(.085, .05, .0)] + [lathe([(.016, -.010), (.046, -.010), (.034, .014), (.016, -.010)], "brass", seg=6).turn(x=90).move(.205, .05, s * .042) for s in (1, -1)]
    return find(body, gill, tail, top, fins, eyes, lips, key)


def find_umbrella():
    """Packed for rain. It snowed."""
    roof = lathe([(.0, .175), (.20, .09), (.285, -.02), (.30, -.02), (.22, .11), (.11, .185), (.0, .205)], "red", seg=16, smooth=40)
    # the cloth hangs in scallops between eight ribs
    roof.bend(lambda v: v if int(round(math.degrees(math.atan2(v.x, -v.y)) / 22.5)) % 2 == 0 else Vector((v.x * .95, v.y * .95, v.z + (.035 if v.z < .05 else 0))))
    roof.paint("cream", where=lambda c, n: int((math.degrees(math.atan2(c.x, -c.y)) + 360) // 45) % 2 == 0)
    pole = rod(.014, .46, "wood_light", seg=6).move(0, 0, -.27)
    hook = tube([(0, 0, -.22), (0, 0, -.30), (0, -.035, -.345), (0, -.085, -.335), (0, -.10, -.28)], .024, "wood", seg=7, smooth_path=1)
    return find(roof, pole, hook, rod(.026, .025, "brass", seg=7).move(0, 0, -.235), rod(.022, .07, "brass", seg=6, top=.008).move(0, 0, .195), turn=(-18, 12, 0))


def find_clock():
    """It rang at the right time. Nobody heard it under the ice."""
    case = lathe([(0, -.08), (.15, -.075), (.195, -.03), (.195, .05), (.172, .078), (.15, .078), (.146, .045)], "teal", seg=16).turn(x=90)
    case.paint("brass", where=lambda c, n: c.y < -.068)
    face = lathe([(.152, .0), (0, .001)], "enamel", .12, seg=16).turn(x=90).move(0, -.052, 0)
    face.ao = 0
    ticks = [lathe([(.022, 0), (0, .012)], "red", seg=4).turn(x=90).move(0, -.053, .118).turn(y=90 * k) for k in range(4)]
    hands = [plate([(-.015, -.02), (.015, -.02), (.008, l), (-.008, l)], .008, "pupil").turn(y=a).move(0, -.06 - i * .006, 0) for i, (a, l) in enumerate(((-56, .075), (56, .105)))]
    nose = lathe([(.024, 0), (0, .02)], "red", seg=7).turn(x=90).move(0, -.068, 0)
    bells = [x for s in (1, -1) for x in (lathe([(.088, 0), (.074, .042), (0, .075)], "brass", seg=9).round(70).move(0, 0, .205).turn(y=s * 36), ball(.022, "red", detail=1).move(0, 0, .288).turn(y=s * 36))]
    legs = [tube([(s * .10, 0, -.14), (s * .155, 0, -.235)], [.026, .030], "brass", seg=6) for s in (1, -1)]
    hammer = [rod(.011, .09, "iron", seg=4).move(0, 0, .18), box(.055, .045, .034, "iron").move(0, 0, .27)]
    return find(case, face, ticks, hands, nose, bells, legs, hammer)


def find_book():
    """One Hundred Summer Soups."""
    w, d, h = .34, .13, .44
    covers = [box(w, .022, h, "red", bevel=.008, steps=1).move(0, s * d / 2, 0) for s in (1, -1)]
    spine = lathe([(.074, -h / 2), (.074, h / 2)], "red_dark", seg=6, sweep=180).turn(z=-180).scale(.62, 1, 1).move(-w / 2 + .005, 0, 0)
    spine = loft([[(-w / 2 + .01 - math.cos(a) * .042, math.sin(a) * (d / 2 + .011), z) for a in [math.radians(-90 + 36 * k) for k in range(6)]] for z in (-h / 2, h / 2)], "red_dark", 50)
    pages = box(w - .035, d - .02, h - .04, "cream").move(-.004, 0, 0)
    lines = [box(w - .032, .007, h - .037, "cream_dark").move(-.003, y, 0) for y in (-.028, .0, .028)]
    bands = [loft([[(-w / 2 + .008 - math.cos(a) * .050, math.sin(a) * (d / 2 + .016), z + dz) for a in [math.radians(-90 + 36 * k) for k in range(6)]] for dz in (-.014, .014)], "sun", 50) for z in (-.13, .13)]
    corner = [plate([(0, 0), (.075, 0), (0, .075)] if s > 0 else [(0, 0), (0, -.075), (.075, 0)], .034, "brass").scale(-1, 1, 1).move(w / 2 + .006, -d / 2, -s * (h / 2 + .006)) for s in (1, -1)]
    sun = [plate(star(8, .105, .068), .014, "orange").move(.01, -d / 2 - .014, .03), plate(oval(.056, n=10), .022, "sun").move(.01, -d / 2 - .016, .03)]
    title = box(.17, .012, .032, "cream").move(.01, -d / 2 - .012, -.13)
    mark = tube([(.07, 0, -h / 2 + .03), (.075, -.005, -h / 2 - .03), (.06, .0, -h / 2 - .08)], .016, "teal", seg=4)
    return find(covers, spine, pages, lines, bands, corner, sun, title, mark, turn=(0, 0, 0))


def find_wheel():
    """Off a handcart. One spoke was mended with what was at hand."""
    rim = lathe([(.262, .034), (.215, .032), (.215, -.032), (.262, -.034)], "wood_light", seg=16, smooth=30).speckle(.06, 3)
    tyre = lathe([(.258, -.036), (.282, -.030), (.282, .030), (.258, .036)], "iron", seg=16, smooth=35)
    hub = lathe([(0, -.075), (.040, -.07), (.062, -.045), (.062, .045), (.040, .07), (0, .075)], "wood", seg=8)
    hub.paint("brass", where=lambda c, n: abs(c.z) > .068)
    spokes = [rod(.018, .18, "wood_light" if k != 2 else "sky", seg=4, top=.022).turn(x=90).move(0, -.045, 0).turn(z=45 * k) for k in range(8)]
    m = find(rim, tyre, hub, spokes, turn=(90, 0, 0))
    m.ao = .25
    return m


def find_hat():
    """A top hat that has seen a few parties."""
    crown = lathe([(.13, .0), (.128, .06), (.155, .27), (.14, .285), (0, .28)], "plum", seg=14, smooth=45)
    brim = lathe([(.12, -.005), (.21, -.012), (.245, .012), (.235, .026), (.12, .014)], "plum", seg=14, smooth=60)
    brim.bend(lambda v: v + Vector((0, 0, (v.x ** 2 - v.y ** 2 * .5) * 1.1)))
    band = lathe([(.131, .015), (.141, .03), (.139, .075), (.132, .085)], "sun", seg=14, smooth=40)
    crown.fade(shade("plum", .22), 2, .05, .30)
    lean = lambda v: Vector((v.x + v.z ** 2 * .8, v.y + v.z ** 2 * .3, v.z))
    petals = [lathe([(.030, 0), (0, .014)], "enamel", seg=6).move(0, -.034, 0).turn(z=72 * k) for k in range(5)]
    flower = [p.turn(x=78, z=28).move(.072, -.138, .075) for p in petals + [lathe([(.022, .006), (0, .026)], "orange", seg=7)]]
    return find(crown.bend(lean), brim, band.bend(lean), flower, turn=(-10, 8, 0))


def find_lamp():
    """Still on. That will be a big bill."""
    base = lathe([(0, -.28), (.125, -.275), (.118, -.25), (.035, -.21), (.085, -.11), (.06, -.05), (.018, .05)], "teal", seg=11).round(55)
    ring = lathe([(.036, -.225), (.052, -.205), (.036, -.185)], "brass", seg=9)
    glow = lathe([(.19, -.02), (.11, .22), (.095, .22), (.175, -.02)], "flame", .55, seg=13, smooth=40)
    glow.fade("cream", 2, .0, .20, .8)
    trim = [lathe([(r, z - .013), (r + .014, z), (r, z + .013)], "red", seg=13) for r, z in ((.188, -.015), (.108, .215))]
    bulb = ball(.055, "cream", 1, 1).move(0, 0, .07)
    chain = [tube([(.10, -.06, .06), (.105, -.062, -.07)], .006, "brass", seg=3, caps=False), ball(.022, "brass", detail=1).move(.105, -.062, -.08)]
    return find(base, ring, glow, trim, bulb, chain, turn=(0, 6, 0))


def find_spoon():
    """For stirring soup and conducting music."""
    bowl = lathe([(0, -.05), (.06, -.040), (.088, .0), (.075, .004), (.045, -.018), (0, -.026)], "wood_light", seg=14).round(70).scale(1, 1.3, 1).fade("wood", 2, -.005, -.06)
    stick = tube([(0, .095, -.012), (0, .20, .0), (0, .38, .012), (0, .50, .008)], [.030, .021, .023, .032], "wood_light", seg=8)
    stick.fade("wood", 1, .1, .5, .4)
    wraps = [tube([(0, y, .011), (0, y + .035, .011)], .030, c, seg=8) for y, c in ((.335, "red"), (.37, "cream"), (.405, "red"))]
    bow = [plate([(0, .012), (0, -.012), (s * .075, -.045), (s * .085, .035)], .03, "teal", bevel=.006).turn(x=90).move(0, .315, .035) for s in (1, -1)] + [ball(.022, "teal_dark", detail=1).move(0, .315, .04)]
    return find(bowl, stick, wraps, bow, turn=(62, 0, 0))


def find_skate():
    """Left skate not included."""
    boot = loft([foot(-.10, .080, .13, -.19), foot(-.045, .086, .135, -.195), foot(.0, .078, .13, -.15), foot(.045, .068, .125, -.05), foot(.22, .080, .14, -.035)], "enamel", lid=False).fade(shade("sky", .2), 2, .0, -.12, .5)
    sole = loft([foot(-.128, .088, .14, -.20), foot(-.10, .088, .14, -.20)], "red", 40)
    fluff = lathe([(.065, -.03), (.100, -.020), (.104, .014), (.05, .03)], "sky", seg=10).round().scale(.92, 1.02, 1).move(0, .052, .235)
    blade = plate([(-.17, .0), (-.18, -.04), (.18, -.04), (.235, -.005), (.245, .05), (.222, .055), (.20, .012), (.16, .0)], .026, "iron_light").turn(z=-90).move(0, 0, -.19)
    posts = [rod(.026, .07, "iron_light", seg=5, top=.04).move(0, y, -.195) for y in (.085, -.115)]
    skin = BVHTree.FromBMesh(boot.bm)

    def on(x, z):
        """The spot on the front of the boot at this height, a little outside."""
        hit = skin.ray_cast(Vector((x, -1, z)), Vector((0, 1, 0)))
        return hit[0] + hit[1] * .006
    laces = [tube([on(-s * .05, z), on(0, z + .010), on(s * .05, z + .020)], .010, "red", seg=3) for z, s in ((.012, 1), (.036, -1), (.075, 1), (.112, -1), (.150, 1))]
    bow = [tube([on(0, .185), on(0, .185) + Vector((s * .058, -.028, .03)), on(0, .185) + Vector((s * .072, -.028, -.024)), on(0, .180)], .011, "red", seg=3) for s in (1, -1)]
    return find(boot, sole, fluff, blade, posts, laces, bow)


def find_mug():
    """Cocoa. It was hot when they lost it."""
    cup = lathe([(0, -.20), (.135, -.20), (.155, -.18), (.16, .16), (.168, .185), (.150, .19), (.140, .12)], "enamel", seg=16, smooth=50)
    cup.paint("red", where=lambda c, n: c.z > .155)
    cup.fade(shade("sky", .1), 2, -.05, -.22, .35)
    cocoa = lathe([(.143, .125), (0, .13)], "wood_dark", seg=12).fade("wood", 2, .125, .13, .6)
    mallows = [rod(.042, .05, c, seg=8, bevel=0).turn(x=t).move(x, y, .115) for x, y, t, c in ((.045, -.05, 12, "white"), (-.055, .035, -10, "blossom"))]
    handle = tube([(.15, 0, .10), (.235, 0, .115), (.27, 0, .02), (.235, 0, -.085), (.15, 0, -.09)], .026, "red", seg=5, smooth_path=1)
    badge = plate(heart(.085, 16), .03, "red").bend(lambda v: Vector((v.x, v.y + v.x ** 2 * 3.2, v.z))).move(0, -.158, -.01)
    return find(cup, cocoa, mallows, handle, badge)


def find_ball():
    """Last seen in August."""
    parts = []
    colors = ["red", "cream", "teal", "sun", "cream", "sky"]
    b = lathe([(0, -.24)] + [(math.sin(math.radians(a)) * .24, -math.cos(math.radians(a)) * .24) for a in (25, 50, 75, 100, 125, 152)] + [(0, .24)], "red", seg=18).round()
    for k, c in enumerate(colors):
        b.paint(c, where=lambda p, n, k=k: int(((math.degrees(math.atan2(p.x, -p.y)) + 360) % 360) // 60) == k)
    caps = [lathe([(.062, .0), (.052, .016), (0, .022)], "enamel", seg=10).turn(x=t).move(0, 0, s * .226) for s, t in ((1, 0), (-1, 180))]
    plaster = [box(.12, .012, .045, "salmon", bevel=.004, steps=1).turn(y=a).move(0, -.243, 0).turn(x=-22, z=62) for a in (45, -45)]
    return find(b, caps, plaster, turn=(28, 18, 0))


def find_horn():
    """Honk."""
    bell = lathe([(0, -.12), (.07, -.19), (.13, -.255), (.15, -.262), (.085, -.20), (.045, -.10), (.028, .02), (.022, .16)], "brass", seg=13).round(60).turn(x=90).scale(1, -1, 1)
    bell.paint("brass_dark", where=lambda c, n: c.y < -.10 and n.y < -.35 and math.hypot(c.x, c.z) < .115)
    coil = tube([(math.sin(a) * .075, .135 - .02 * k / 5, math.cos(a) * .075 - .075) for k, a in [(k, 2 * math.pi * k / 10) for k in range(11)]], .020, "brass", seg=5)
    neck = tube([(0, .14, 0), (0, .20, 0)], [.030, .038], "brass_dark", seg=8)
    bulb = lathe([(.03, .18), (.075, .215), (.095, .275), (.075, .335), (0, .365)], "red", seg=11).round(70).turn(x=-90).scale(1, 1, -1)
    bulb.fade("red_dark", 2, .02, -.09)
    return find(bell, coil, neck, bulb, turn=(14, 0, 0))


if __name__ == "__main__":
    here = globals()
    names = [f"block_{i}" for i in range(10)] + [f"chip_{i}" for i in range(3)] + ["icicle"]
    names += ["find_" + n for n in ("boot", "teapot", "fish", "umbrella", "clock", "book", "wheel", "hat", "lamp", "spoon", "skate", "mug", "ball", "horn")]
    run("ice", {n: here[n] for n in names})
