"""The eighteen keepsakes of Dapplebrook: small treasures that somebody lost in the snow, each frozen in a ball of ice.

Every one stands on the ground at its own origin and looks towards -Y. What shines sits in a node of its own, "glow".
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
from neighbours import Group, Skin, bands, blob, clean, egg, sheet, stain, trim


def thing(*shapes, glow=None, tilt=(0, 0, 0), up=0.0):
    """A keepsake from its shapes, set down on the ground. tilt leans it over a little, which makes it look left behind."""
    m = Model("", ao=.5, ao_reach=.3)
    n = m.node("body", turn=tilt)
    n.add(*shapes)
    if glow:
        m.node("glow", "body").add(*glow)
    clean(m)
    low = min((m.matrix(i) @ v.co).z for i, q in enumerate(m.nodes) for s in q.shapes for v in s.bm.verts)
    n.at.z = up - low
    return m


def bow(size, color, knot=None, tails=.0):
    """A tied ribbon looking at -Y, with the knot at the origin."""
    out, n = Group(), (8, 5) if size > .06 else (6, 4)
    for s in (-1, 1):
        out.append(egg(size, size * .42, size * .62, color, *n).bend(lambda v: Vector((v.x, v.y, v.z * (.45 + .7 * min(1, abs(v.x + s * size) / (size * 1.5)))))).move(s * size, 0, 0))
        if tails:
            out.append(plate([(-size * .3, 0), (size * .3, 0), (size * .42, -tails), (0, -tails * .78), (-size * .42, -tails)][::-1], size * .16, color).turn(y=s * -24).move(s * size * .2, -size * .12, 0))
    out.append(egg(size * .42, size * .5, size * .42, knot or color, n[1], 3))
    return out


def hoop(r, z, color, h=.014, out=.012, seg=18):
    """A thin ring around something round."""
    return lathe([(r - .008, z - h), (r + out, z), (r - .008, z + h)], color, seg=seg)


def stud(r, color):
    """A rivet or a button, looking at -Y."""
    return lathe([(r, 0), (r * .8, r * .4), (0, r * .55)], color, seg=6).turn(x=90)


def snow_globe():
    """A cottage in a snowstorm, as if there was not enough snow outside.

    The glass is a ball turned inside out: the game does not draw faces from behind, so one always looks into it.
    The preview does draw them, so there the glass hides the cottage.
    """
    body = [lathe([(.15, .0), (.25, .0), (.265, .02), (.265, .055), (.235, .075), (.225, .125), (.205, .15), (.10, .15)], "wood", seg=17), hoop(.232, .095, "brass", .020, .012, 17)]
    body.append(plate([(-.07, -.02), (.07, -.02), (.07, .02), (-.07, .02)], .02, "brass").turn(x=-4).move(0, -.262, .038))
    middle, r = .365, .245
    arc = [(math.cos(a) * r, middle + math.sin(a) * r) for a in [math.radians(v) for v in (-62, -40, -15, 12, 40, 66)]] + [(0, middle + r)]
    glass = lathe(arc, "#bfe6fb", .25, seg=20).fade("#6fa9e6", 2, .25, .60).round()
    bmesh.ops.reverse_faces(glass.bm, faces=glass.bm.faces)
    # light on the glass
    shine = lambda a0, a1, e, w: tube([(math.sin(math.radians(a)) * math.cos(math.radians(e)) * r * 1.0, -math.cos(math.radians(a)) * math.cos(math.radians(e)) * r * 1.0, middle + math.sin(math.radians(e)) * r) for a in [a0 + (a1 - a0) * k / 4 for k in range(5)]], [.003, w, w, w, .003], "white", .9, seg=3, caps=False)
    body += [glass, shine(-70, -20, 42, .010), shine(-12, -4, 42, .009)]
    inside = [lathe([(.105, .140), (.185, .196), (.224, .255), (.16, .272), (.07, .284), (0, .288)], "snow", .12, seg=16).round()]
    house = [box(.13, .11, .10, "butter", .15).move(0, 0, .05), plate([(-.065, 0), (.065, 0), (0, .07)], .11, "butter", .15).move(0, 0, .10)]
    house += [box(.105, .15, .022, "red").turn(y=s * 47).move(s * .042, 0, .137) for s in (-1, 1)] + [box(.10, .155, .015, "snow", .2).turn(y=s * 47).move(s * .042, 0, .155) for s in (-1, 1)]
    house += [box(.035, .01, .06, "wood_dark").move(-.025, -.057, .03), box(.03, .03, .07, "brick").move(.04, .025, .18)]
    inside += [s.turn(z=12).move(-.05, .0, .265) for s in house]
    inside += [p.move(.115, .02, .25) for p in (rod(.014, .06, "wood_dark", seg=5), rod(.065, .09, "leaf_dark", .15, seg=7, top=0).move(0, 0, .04), rod(.05, .08, "leaf_dark", .15, seg=7, top=0).move(0, 0, .09), rod(.033, .06, "snow", .2, seg=7, top=0).move(0, 0, .135))]
    rnd = random.Random(4)
    for k in range(11):
        a, h = rnd.uniform(0, 6.28), rnd.uniform(.40, .56)
        d = rnd.uniform(.05, .15)
        inside.append(rod(.011, .011, "white", .6, seg=3, top=0).move(math.cos(a) * d, math.sin(a) * d, h))
    for p in inside:
        p.ao = 0
    window = [box(.032, .012, .032, "flame", 1).turn(z=12).move(-.027, -.052, .318)]
    return thing(body, inside, glow=window)


def skate():
    """The left one. The right one is still looking for it."""
    form = [(.16, .085, .17, -.03), (.165, .095, .20, -.04), (.21, .10, .205, -.05), (.26, .095, .165, -.02), (.31, .085, .11, .03), (.40, .082, .095, .04), (.50, .092, .105, .04), (.54, .094, .108, .04)]
    boot = blob([(.16, 0, 0, -.03), *form, (.535, .07, .085, .04), (.46, 0, 0, .04)], "red", 14).round(70)
    boot.paint("red_dark", where=lambda c, n: c.z < .20)
    skin = Skin(boot)
    out = [boot, lathe([(.95, -.035), (1.18, -.03), (1.18, .03), (.94, .035), (.80, -.03)], "cream", seg=14).scale(.092, .108, 1).move(0, .04, .545).rough(.010, 14)]
    for k in range(4):
        z = .275 + k * .062
        y = [skin.ray((x, -3, z), (0, 1, 0))[0] for x in (-.045, .045)]
        for s in (0, 1):
            q = skin.ray(((-.045, .045)[1 - s], -3, z + .05), (0, 1, 0))[0]
            out.append(tube([y[s] + Vector((0, -.004, 0)), (y[s] + q) / 2 + Vector((0, -.018, 0)), q + Vector((0, -.004, 0))], .009, "cream", seg=4, caps=False))
        out += [egg(.013, .010, .013, "brass", 5, 3).move(*p) for p in y]
    out += bow(.045, "cream", tails=.10).turn(x=14).move(0, -.085, .535)
    # the blade, with a curl in front
    out.append(plate([(x, z) for x, z in ((.21, .0), (.23, .02), (.225, .045), (-.16, .045), (-.21, .06), (-.245, .10), (-.235, .14), (-.205, .145), (-.20, .165), (-.245, .17), (-.275, .12), (-.255, .055), (-.21, .018), (-.15, .0))], .022, "steel").turn(z=90))
    for y in (-.13, .10):
        out.append(plate([(-.05, 0), (.05, 0), (.028, .075), (.045, .13), (-.045, .13), (-.028, .075)], .03, "iron_light").turn(z=90).move(0, y, .04))
    return thing(out, tilt=(0, 4, 0))


def bell():
    """Rings by itself when somebody in the valley laughs."""
    body = lathe([(.19, .05), (.235, .0), (.262, .015), (.258, .055), (.205, .135), (.178, .27), (.165, .37), (.10, .46), (.0, .48)], "brass", seg=18).round(60)
    body.fade("#ffd166", 2, .32, .02, .6)
    hollow = lathe([(.19, .05), (.15, .22), (0, .30)], "brass_dark", seg=12)
    bmesh.ops.reverse_faces(hollow.bm, faces=hollow.bm.faces)
    out = [body, hollow, hoop(.208, .135, "brass_dark", .018, .014, 18), hoop(.172, .350, "brass_dark", .018, .014, 18)]
    out += [plate(star(5, .038, .017), .016, "cream").turn(x=-8).move(0, -.186, .24).turn(z=a) for a in range(0, 360, 72)]
    out += [tube([(math.cos(a) * .05, 0, .51 + math.sin(a) * .058) for a in [2 * math.pi * k / 8 for k in range(8)]], .018, "brass_dark", seg=5, closed=True)]
    out += [tube([(0, 0, .26), (0, 0, .03)], .012, "iron", seg=5), egg(.048, .048, .048, "iron", 8, 5).move(0, 0, .02)]
    out += bow(.085, "red", "red_dark", .20).move(0, -.035, .51)
    return thing(out, tilt=(6, 8, 0))


def horseshoe():
    """Open at the top, or the luck falls out."""
    line = [(math.sin(a) * .225, .255 - math.cos(a) * .235) for a in [math.radians(-146 + 292 * k / 14) for k in range(15)]]
    bm = bmesh.new()
    rows = []
    for i, (x, z) in enumerate(line):
        d = Vector((x, 0, (z - .255) * .96)).normalized()
        w = .058 + .012 * math.cos(math.pi * (i / 7 - 1))
        c = Vector((x, 0, z))
        rows.append([bm.verts.new(c + d * a * w + Vector((0, b, 0))) for a, b in ((-1, -.028), (-.35, -.042), (.75, -.042), (1, -.028), (1, .03), (-1, .03))])
    for p, q in zip(rows, rows[1:]):
        for k in range(6):
            bm.faces.new((p[k], p[(k + 1) % 6], q[(k + 1) % 6], q[k]))
    bm.faces.new(list(reversed(rows[0])))
    bm.faces.new(rows[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    iron = Shape(bm, "copper").round(40)
    iron.paint("#f0a06a", where=lambda c, n: n.y < -.9)
    out = [iron]
    for k in (2, 4, 6, 8, 10, 12):
        x, z = line[k]
        d = Vector((x, 0, z - .255)).normalized()
        out.append(box(.026, .03, .026, "sun", bevel=.006, steps=1).turn(y=45 + math.degrees(math.atan2(d.x, d.z))).move(x + d.x * .012, -.044, z + d.z * .012))
    for s in (-1, 1):
        x, z = line[0 if s < 0 else -1]
        out.append(box(.135, .095, .04, "brass", bevel=.012, steps=1).turn(y=s * -56).move(x, 0, z + .01))
    # a clover for good measure
    leaf = lambda a: plate(heart(.075, 12), .022, "leaf" if a in (45, 225) else "#74c552").move(0, 0, .078).turn(y=a, x=-8)
    out += [p.move(.0, -.075, .13) for p in [leaf(a) for a in (45, 135, 225, 315)] + [egg(.02, .012, .02, "sun", 6, 4).move(0, -.012, 0), tube([(0, .004, 0), (.02, .004, -.09), (.06, .0, -.125)], .008, "leaf_dark", seg=5)]]
    return thing(out, tilt=(-6, 0, 0))


def duck():
    """Wind it up and it walks in circles, quacking like a hinge."""
    form = [(.12, 0, 0, .0), (.125, .10, .17, .0), (.18, .155, .245, .0), (.19, .158, .25, .0), (.25, .168, .27, .0), (.33, .14, .235, .02), (.38, .08, .16, .05), (.40, 0, 0, .06)]
    b = blob(form, "sun", 14).paint("orange", where=lambda c, n: c.z < .185).bend(lambda v: Vector((v.x, v.y, v.z + max(0, v.y - .10) ** 2 * 2.6)))
    out = [b, Skin(b).belt(.022, "brass", z=.19, lift=.010, seg=14)]
    for s in (-1, 1):
        # tin-printed wings
        wing = [plate([(-.10, .045), (-.07, -.035), (.02, -.065), (.12, -.030), (.17, .045), (.05, .075)], .02, "teal")]
        wing += [box(.07, .010, .014, "cream").turn(y=14).move(.055 - k * .014, -.011, .035 - k * .030) for k in range(3)]
        for p in wing:
            if s < 0:
                p.scale(-1, 1, 1)
            out.append(p.turn(x=-12, z=s * 90).move(s * .168, .025, .275))
        # flat feet that walk on their own
        out.append(plate([(-.05, .07), (-.07, -.08), (-.02, -.065), (.0, -.10), (.02, -.065), (.07, -.08), (.05, .07)], .030, "orange").turn(x=-90).turn(z=180).move(s * .085, -.02 + s * .035, .015))
        out.append(rod(.016, .12, "brass_dark", seg=6).move(s * .085, .02, .02))
    head = egg(.115, .125, .115, "sun", 12, 7).move(0, -.175, .455)
    face = Skin(head)
    out += [head, hoop(.098, 0, "red", .024, .016, 12).turn(x=24).move(0, -.135, .362)]
    out += [egg(.062, .085, .022, "orange", 8, 4).turn(x=-6).move(0, -.315, .447), egg(.050, .065, .018, "terracotta", 8, 4).turn(x=10).move(0, -.295, .425)]
    for s in (-1, 1):
        out += [face.pin(p, s * .055, .49) for p in (lathe([(.034, 0), (0, .008)], "white", seg=9).turn(x=90), lathe([(.019, .007), (0, .013)], "black", seg=8).turn(x=90))]
        out.append(face.pin(lathe([(.022, 0), (0, .006)], "red", seg=8).turn(x=90), s * .085, .43))
    out.append(tube([(0, -.16, .56), (0, -.13, .605), (0, -.09, .60)], [.020, .014, .004], "orange", seg=5))
    # the key
    key = [tube([(0, 0, 0), (0, .13, 0)], .014, "brass_dark", seg=6)]
    key += [tube([(s * (.060 + math.cos(a) * .052), .135, math.sin(a) * .052) for a in [2 * math.pi * k / 7 for k in range(7)]], .017, "brass", seg=5, closed=True) for s in (-1, 1)]
    out += [p.turn(y=24, x=14).move(0, .20, .34) for p in key]
    return thing(out)


def watch():
    """It stopped at four minutes to spring."""
    c = .30
    out = [lathe([(0, -.05), (.19, -.040), (.25, .005), (.24, .035), (.215, .045), (.205, .03), (.15, .03)], "brass", seg=22).round(40)]
    out += [lathe([(.207, .031), (0, .032)], "enamel", seg=22), lathe([(.088, .033), (.0, .036)], "#ffe3a8", seg=14)]
    for k in range(12):
        out.append(box(.012 if k % 3 else .020, .032 if k % 3 else .046, .008, "navy" if k % 3 else "red").move(0, .172, .034).turn(z=30 * k))
    out += [plate([(-.014, -.03), (.014, -.03), (.02, .06), (0, .105), (-.02, .06)], .01, "navy").turn(x=-90).turn(z=-124).move(0, 0, .042), plate([(-.009, -.035), (.009, -.035), (.013, .10), (0, .165), (-.013, .10)], .01, "navy").turn(x=-90).turn(z=26).move(0, 0, .050), rod(.016, .03, "brass", seg=8).move(0, 0, .03), sheet(heart(.07, 12), "#ffd166").turn(x=90).move(0, 0, -.052)]
    out = [p.turn(x=90) for p in out]
    out += [lathe([(.03, .235), (.032, .262), (.052, .268), (.050, .315), (0, .326)], "brass_dark", seg=9)]
    out.append(tube([(math.cos(a) * .062, 0, .34 + math.sin(a) * .058) for a in [2 * math.pi * k / 9 for k in range(9)]], .013, "brass", seg=4, closed=True))
    out = [p.move(0, 0, c) for p in out]
    # the chain runs down behind and curls up in front
    path = [(.06, .03, .62), (.17, .05, .43), (.27, .03, .21), (.29, -.06, .04), (.18, -.20, .015), (-.02, -.235, .015), (-.20, -.17, .015)]
    for i, (p, q) in enumerate(zip(path, path[1:])):
        p, q = Vector(p), Vector(q)
        for t in (.0, .5):
            a, b = p.lerp(q, t), p.lerp(q, t + .5)
            way = (b - a).normalized()
            side = way.cross(Vector((.1, .3, 1))).normalized()
            if (i * 2 + (t > 0)) % 2:
                side = way.cross(side)
            m, h = (a + b) / 2, (b - a).length * .62
            out.append(tube([m + way * h * math.cos(u) + side * .030 * math.sin(u) for u in [2 * math.pi * k / 5 for k in range(5)]], .011, "brass" if i % 2 else "sun", seg=3, closed=True))
    return thing(out, tilt=(-8, 0, 0))


def spoon():
    """Grandfather's good spoon. Soup tastes better with it, and that is a fact."""
    wood = blob([(.0, 0, 0), (.004, .034, .026), (.05, .042, .030), (.16, .030, .025), (.30, .026, .022), (.42, .034, .026, .002), (.49, .050, .026, .024), (.53, 0, 0, .036)], "wood_light", 12)
    # the bowl: a rim, a hollow in front and a round back
    bm = bmesh.new()
    rows = [[bm.verts.new((x * k, y, .615 + z * k)) for x, z in oval(.125, .165, 16)] for k, y in ((0, .030), (.45, .026), (.80, .006), (.86, -.016), (1, -.012), (.96, .030), (.55, .066), (0, .072))]
    for a, b in zip(rows, rows[1:]):
        for k in range(16):
            bm.faces.new((a[k], a[(k + 1) % 16], b[(k + 1) % 16], b[k]))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bowl = Shape(bm, "wood_light").round(60)
    bowl.paint("wood", where=lambda c, n: c.y < .035 and math.hypot(c.x / .125, (c.z - .615) / .165) < .81 and n.y < 0)
    skin = Skin(wood)
    out = [wood, bowl, skin.pin(sheet(heart(.026, 10), "red_dark"), 0, .062, .004)]
    out += [skin.belt(.014, c, z=z, lift=.005, seg=10) for z, c in ((.105, "red"), (.13, "teal"))]
    # first prize, every year
    rosette = [lathe([(0, -.004), (.090, .010), (.05, .026), (0, .03)], "sun", seg=20).bend(lambda v: v * (1 + .10 * (round(math.atan2(v.x, v.y) * 10 / math.pi) % 2)) if v.length > .07 else v), lathe([(.055, .024), (.052, .036), (0, .038)], "red", seg=14)]
    rosette = [p.turn(x=90) for p in rosette] + [plate(star(5, .036, .016), .012, "cream").move(0, -.042, 0)]
    rosette += [plate([(-.026, 0), (.026, 0), (.034, -.16), (.0, -.13), (-.034, -.16)][::-1], .012, c).turn(y=s * -16).move(s * .03, -.004, -.05) for s, c in ((-1, "red"), (1, "sun"))]
    out += [p.move(0, -.035, .36) for p in rosette]
    return thing(out, tilt=(-5, 11, 0))


def teapot():
    """Blue as a summer evening, with one chip on the spout."""
    blue = "#2f7fd6"
    pot = lathe([(0, .0), (.13, .0), (.14, .02), (.125, .035), (.19, .08), (.245, .17), (.25, .25), (.215, .33), (.14, .388)], blue, seg=18).round(60)
    pot.fade("#58a9ee", 2, .14, .40, .8)
    skin = Skin(pot)
    out = [pot]
    for z, n, o in ((.13, 8, 0), (.22, 9, 20), (.31, 8, 0)):
        for k in range(n):
            a = math.radians(o + 360 * k / n)
            p, q = skin.ray((math.sin(a) * 2, -math.cos(a) * 2, z), (-math.sin(a), math.cos(a), 0))
            s = lathe([(.026, 0), (0, .006)], "cream", seg=6)
            bmesh.ops.transform(s.bm, matrix=Matrix.Translation(p + q * .002) @ q.to_track_quat("Z", "Y").to_matrix().to_4x4(), verts=s.bm.verts)
            out.append(s)
    out += [hoop(.143, .395, "cream", .016, .016, 18), lathe([(.145, .40), (.12, .445), (.05, .475), (0, .48)], blue, seg=14).fade("#58a9ee", 2, .40, .48), egg(.036, .036, .038, "red", 8, 5).move(0, 0, .505)]
    spout = tube([(-.20, 0, .15), (-.30, 0, .19), (-.335, 0, .29), (-.37, 0, .37), (-.405, 0, .395)], [.068, .055, .040, .034, .038], blue, seg=8, smooth_path=1, caps=False).fade("#58a9ee", 2, .14, .40, .8)
    out += [spout, lathe([(.036, -.01), (.046, .0), (.040, .012), (.028, .006), (0, -.02)], "cream", seg=9).turn(y=-58).move(-.405, 0, .395)]
    out.append(tube([(.20, 0, .33), (.30, 0, .37), (.375, 0, .30), (.36, 0, .19), (.27, 0, .13), (.21, 0, .12)], [.026, .027, .027, .025, .022, .018], "cream", seg=6, smooth_path=1, caps=False))
    # the tea label
    out += [tube([(.07, -.11, .43), (.10, -.19, .36), (.09, -.262, .27)], .005, "cream", seg=3), box(.07, .008, .085, "sun").turn(x=-8, y=8).move(.088, -.272, .225), sheet(heart(.02, 9), "red").turn(x=-8, y=8).move(.088, -.280, .225)]
    return thing(out)


def soldier():
    """There was not enough tin for the second leg. He stands straighter than all the others."""
    out = [lathe([(.10, .0), (.175, .0), (.185, .012), (.175, .05), (.0, .055)], "leaf", seg=16).round(40)]
    out += [tube([(0, 0, .05), (0, 0, .24)], [.044, .052], "navy", seg=9, caps=False), egg(.052, .085, .040, "black", 8, 4).move(0, -.025, .075), tube([(.049, -.0, .10), (.053, 0, .24)], .007, "red", seg=4)]
    coat = blob([(.22, 0, 0), (.225, .095, .078), (.27, .088, .072), (.33, .085, .070), (.41, .112, .082), (.455, .085, .065), (.475, 0, 0)], "red", 12)
    skin = Skin(coat)
    out += [coat, skin.belt(.024, "white", z=.275, lift=.008, seg=10), skin.pin(box(.032, .012, .032, "brass"), 0, .275, .010)]
    for s in (-1, 1):
        out.append(tube([skin.front(x * s, z)[0] + Vector((0, -.004, 0)) for x, z in ((.085, .43), (.03, .36), (-.045, .29))], .011, "white", seg=4))
        out += [skin.pin(stud(.012, "brass"), s * .022, z, .002) for z in (.335, .425)]
        out.append(lathe([(.050, 0), (0, .022)], "sun", seg=9).move(s * .115, 0, .438))
        arm = tube([(s * .115, 0, .44), (s * .142, -.005, .35), (s * .132, -.03, .255)] if s > 0 else [(s * .115, 0, .44), (s * .148, -.02, .345), (s * .105, -.088, .315)], [.036, .034, .030], "red", seg=7, caps=False)
        hand = (.132, -.035, .228) if s > 0 else (-.098, -.112, .315)
        out += [arm, egg(.032, .032, .032, "white", 6, 4).move(*hand)]
    # face under a bearskin hat
    head = egg(.083, .080, .085, "#f7c9a4", 11, 7).move(0, 0, .545)
    face = Skin(head)
    out += [head, hoop(.056, .474, "brass", .012, .010, 9)]
    for s in (-1, 1):
        out += [face.pin(lathe([(.012, 0), (0, .005)], "black", seg=6).turn(x=90).scale(1, 1, 1.3), s * .030, .562, .001), face.pin(lathe([(.019, 0), (0, .005)], "#ff8a7a", .1, seg=8).turn(x=90), s * .050, .528, .001)]
        out.append(tube([(0, -.084, .530), (s * .022, -.086, .526), (s * .045, -.076, .538)], [.007, .008, .002], "wood_dark", seg=4))
    hat = blob([(.575, .075, .075), (.60, .104, .10), (.68, .112, .106), (.765, .086, .082), (.797, 0, 0)], "black", 11).rough(.006, 22)
    out += [hat, tube([(-.082, -.012, .595), (-.065, -.052, .50), (0, -.072, .468), (.065, -.052, .50), (.082, -.012, .595)], .007, "sun", seg=4), egg(.02, .02, .055, "red", 6, 4).turn(y=-12).move(-.108, 0, .68)]
    # the rifle, at the shoulder
    out += [p.turn(y=-5, x=5).move(-.112, -.112, .32) for p in (box(.028, .045, .12, "wood").move(0, .0, -.02), tube([(0, 0, .02), (0, 0, .40)], .013, "iron", seg=5), tube([(0, 0, .38), (0, 0, .46)], [.009, .001], "steel", seg=4, caps=False), box(.034, .034, .02, "brass").move(0, 0, .13))]
    return thing(out)


def kite():
    """Has been to the top of the sky and did not like to come down."""
    top, low, side, mid = .37, -.40, .27, .10
    out, nose = [], -.03
    mids = []
    for k, (a, b, c) in enumerate((((0, top), (-side, mid), "red"), ((-side, mid), (0, low), "sun"), ((0, low), (side, mid), "red"), ((side, mid), (0, top), "sun"))):
        mids.append(((a[0] + b[0]) / 2 * .90, .012, ((a[1] + b[1]) / 2 - mid) * .90 + mid))
        for y, flip in ((0, False), (.012, True)):
            bm = bmesh.new()
            vs = [bm.verts.new(p) for p in ((0, nose + y, mid), (a[0], y, a[1]), (mids[-1][0], y + .012, mids[-1][2]), (b[0], y, b[1]))]
            bm.faces.new(vs[::-1] if flip else vs)
            sail = Shape(bm, shade(c, -.15) if flip else c).flat()
            # all its corners lie under the sticks, so a baked shadow would turn the whole cloth dark
            sail.ao = 0
            out.append(sail)
    rim = [(0, 0, top), (-side, 0, mid), (0, 0, low), (side, 0, mid)]
    out += [tube([rim[k], mids[k], rim[(k + 1) % 4]], .011, "cream", seg=4) for k in range(4)]
    out += [tube([(0, -.010, top + .02), (0, nose - .012, mid), (0, -.010, low - .02)], .013, "wood_light", seg=5), tube([(-side - .02, -.006, mid), (0, nose - .012, mid), (side + .02, -.006, mid)], .013, "wood_light", seg=5)]
    # a face, so that the birds know who is coming
    for s in (-1, 1):
        out += [lathe([(.036, 0), (0, .012)], "eye", .2, seg=10).turn(x=90).scale(1, 1, 1.15).move(s * .075, -.024, .165), lathe([(.018, .010), (0, .018)], "pupil", seg=8).turn(x=90).move(s * .070, -.024, .163)]
    out.append(tube([(-.075, -.030, .03), (-.04, -.034, -.005), (0, -.040, -.018), (.04, -.034, -.005), (.075, -.030, .03)], [.005, .010, .011, .010, .005], "red_dark", seg=5))
    # the tail with its ribbons, curled on the ground
    lean = Matrix.Rotation(math.radians(-8), 3, "Y") @ Matrix.Rotation(math.radians(-8), 3, "X")
    path = [lean @ Vector((0, 0, low)), (.06, -.03, low - .09), (.17, -.06, low - .155), (.30, -.10, low - .165), (.36, -.20, low - .165), (.27, -.29, low - .165), (.12, -.27, low - .165)]
    out.append(tube(path, .010, "cream", seg=4, smooth_path=1))
    flying = len(out) - 1
    for p, a, c in ((path[1], 20, "teal"), (path[2], 10, "orange"), (path[4], 70, "#4aa8ee"), (path[6], -10, "red")):
        out += bow(.048, c).turn(x=-30, z=a).move(p[0], p[1], p[2] + .015)
    return thing([p.scale(.84) for p in [p.turn(x=-8, y=-8) for p in out[:flying]] + out[flying:]])


def music_box():
    """Plays eleven notes of a waltz and then thinks for a while."""
    w, d = .25, .18
    out = [box(w * 2, d * 2, .20, "plum", bevel=.022, steps=1).move(0, 0, .13), box(w * 2 + .04, d * 2 + .04, .04, "wood_dark", bevel=.012, steps=1).move(0, 0, .03)]
    out += [egg(.035, .035, .03, "brass", 6, 3).move(s * (w - .01), t * (d - .01), .012) for s in (-1, 1) for t in (-1, 1)]
    out += [box(w * 2 - .05, d * 2 - .05, .01, "red").move(0, 0, .232)] + [box(.02, d * 2 - .044, .022, "brass").move(s * (w - .012), 0, .232) for s in (-1, 1)] + [box(w * 2, .02, .022, "brass").move(0, s * (d - .012), .232) for s in (-1, 1)]
    out += [plate(star(8, .062, .03), .012, "sun").move(0, -d - .004, .13), stud(.018, "red").move(0, -d - .010, .13)]
    out += [tube([(s * .09, -d - .004, .13), (s * .14, -d - .004, .165), (s * .19, -d - .004, .13), (s * .14, -d - .004, .095)], .006, "sun", seg=4, closed=True) for s in (-1, 1)]
    # the lid, with a mirror inside
    lid = [box(w * 2, .05, d * 2, "plum", bevel=.018, steps=1).move(0, 0, d), box(w * 2 - .07, .012, d * 2 - .07, "brass").move(0, -.026, d), box(w * 2 - .10, .012, d * 2 - .10, "ice_light", .25).move(0, -.031, d)]
    lid += [box(.016, .004, .22, "white", .7).turn(y=32).move(x, -.039, d + .01) for x in (-.08, -.035)]
    out += [p.turn(x=-14).move(0, d - .005, .235) for p in lid]
    # the comb and the drum that plucks it
    drum = lathe([(0, -.16), (.042, -.16), (.042, .16), (0, .16)], "brass", seg=10).turn(y=90).move(-.02, .095, .262)
    out.append(drum)
    out += [box(.010, .010, .010, "brass_dark").move(x, .095 + math.sin(a) * -.045, .262 + math.cos(a) * .045) for x, a in ((-.12, .3), (-.06, .7), (.0, .0), (.06, .5))]
    # a mouse who dances
    out += [p.move(.0, -.055, .238) for p in (lathe([(.055, 0), (.055, .012), (0, .014)], "brass", seg=10), tube([(0, 0, .01), (0, 0, .09)], .008, "#b9a7c4", seg=5), lathe([(.02, .075), (.088, .085), (.03, .118)], "pink", seg=14).bend(lambda v: v * (1 + .10 * (round(math.atan2(v.x, v.y) * 7 / math.pi) % 2)) if math.hypot(v.x, v.y) > .06 else v), blob([(.11, 0, 0), (.115, .022, .02), (.15, .026, .022), (.175, 0, 0)], "blossom", 8), egg(.040, .038, .038, "#b9a7c4", 8, 5).move(0, 0, .205), egg(.009, .009, .008, "red", 5, 3).move(0, -.04, .20))]
    for s in (-1, 1):
        out += [egg(.026, .010, .026, "pink", 7, 4).move(s * .038, -.052, .48), egg(.006, .005, .008, "black", 5, 3).move(s * .015, -.090, .452), tube([(s * .02, -.055, .395), (s * .060, -.06, .45), (s * .022, -.058, .505)], .008, "#b9a7c4", seg=4)]
    # the crank
    out += [tube([(w, -.02, .13), (w + .05, -.02, .13), (w + .055, -.02, .20)], .012, "brass", seg=5), tube([(w + .045, -.02, .20), (w + .10, -.02, .20)], .020, "red", seg=7)]
    return thing(out, tilt=(0, 0, -8))


def jam():
    """Strawberry, last summer. It remembers."""
    body = [lathe([(.08, .0), (.165, .0), (.195, .02), (.20, .045)], "ice_light", .15, seg=18).round(60), lathe([(.20, .345), (.185, .375), (.15, .41), (.15, .45)], "ice_light", .15, seg=18).round(60)]
    fruit = lathe([(.20, .045), (.204, .19), (.20, .345), (.0, .350)], "#e0283a", .45, seg=18).fade("#ff6a4d", 2, .10, .34).round(60)
    # seeds and berries pressed against the glass
    for k in range(8):
        a, z = math.radians(56 + k * 35), .10 + (k * 37 % 100) / 100 * .20
        body.append(egg(.034, .012, .038, "#b5172c", 6, 3, glow=.35).turn(z=math.degrees(a)).move(math.sin(a) * .200, -math.cos(a) * .200, z))
    # gingham over the lid, tied with string
    cloth = lathe([(0, .492), (.10, .49), (.158, .475), (.168, .44), (.225, .355)][::-1], "cream", seg=24).round(60)
    cloth.bend(lambda v: Vector((v.x * (1 + .10 * math.cos(8 * math.atan2(v.x, v.y))), v.y * (1 + .10 * math.cos(8 * math.atan2(v.x, v.y))), v.z - .012 * math.cos(8 * math.atan2(v.x, v.y)))) if v.z < .40 else v)
    cloth.paint("red", where=lambda c, n: (int((math.degrees(math.atan2(c.x, c.y)) + 360.1) / 15) + (c.z < .41) + (c.z < .46) + (c.z < .485)) % 2 == 0)
    under = cloth.copy().paint("cream_dark")
    bmesh.ops.reverse_faces(under.bm, faces=under.bm.faces)
    body += [cloth, trim(under, lambda c: c.z > .43).scale(.97, .97, 1), hoop(.170, .440, "wood_light", .012, .012, 18)]
    body += bow(.038, "wood_light", tails=.07).move(0, -.185, .44)
    # the label: somebody can draw
    wrap = lambda v: Vector((math.sin(v.x / .205) * (.207 - v.y), -math.cos(v.x / .205) * (.207 - v.y), v.z))
    lab = [box(.21, .006, .15, "cream")]
    bmesh.ops.subdivide_edges(lab[0].bm, edges=[e for e in lab[0].bm.edges if abs(e.verts[0].co.x - e.verts[1].co.x) > .1], cuts=4)
    lab += [sheet([(0, -.050), (.030, -.020), (.040, .012), (.022, .028), (-.022, .028), (-.040, .012), (-.030, -.020)], "red").move(0, -.006, 0), sheet(star(5, .032, .012, 90), "leaf").scale(1.1, 1, .7).move(0, -.010, .032)]
    lab += [sheet(oval(.003, .006, 4), "sun").move(x, -.009, z) for x, z in ((-.015, .0), (.015, .002), (0, -.02))]
    lab += [box(.04, .004, .006, "stone").move(s * .078, -.006, z) for s in (-1, 1) for z in (-.02, .0, .02)]
    body += [p.move(0, 0, .195).bend(wrap) for p in lab]
    return thing(body, glow=[fruit])


def marble():
    """There is a whole storm in it, a friendly one."""
    r, seg, rows = .28, 24, 12
    colors = ["#2a6fc4", "#2a6fc4", "#4aa0e6", "cream", "sun", "orange", "red", "#4aa0e6"]
    swirl = egg(r, r, r, "#2a6fc4", seg, rows, glow=.28)
    for k, c in enumerate(colors):
        swirl.paint(c, .28, where=lambda p, n: int((math.degrees(math.atan2(p.x, -p.y)) + 720) / (360 / seg)) % len(colors) == k)
    # painted straight, then twisted
    swirl.bend(lambda v: Matrix.Rotation(v.z / r * 1.5, 3, "Z") @ v)
    out = [swirl.turn(x=24, y=-28).move(0, 0, r + .075)]
    shine = lambda a0, a1, e, w, n=4: tube([(math.sin(math.radians(a)) * math.cos(math.radians(e)) * r, -math.cos(math.radians(a)) * math.cos(math.radians(e)) * r, r + .075 + math.sin(math.radians(e)) * r) for a in [a0 + (a1 - a0) * k / n for k in range(n + 1)]], [.003] + [w] * (n - 1) + [.003], "white", 1, seg=4)
    out += [shine(-62, -18, 44, .014), shine(-8, 2, 43, .012, 2)]
    # its cushion
    pillow = lathe([(.10, .0), (.17, .0), (.24, .050), (.225, .100), (.15, .118), (.06, .08)], "red", seg=16).round()
    out += [pillow.bend(lambda v: Vector((v.x * (1 + .16 * abs(math.sin(2 * math.atan2(v.x, v.y)))), v.y * (1 + .16 * abs(math.sin(2 * math.atan2(v.x, v.y)))), v.z)))]
    out += [p.move(s * .195, t * .195, .045) for s in (-1, 1) for t in (-1, 1) for p in (egg(.022, .022, .022, "sun", 6, 4), rod(.026, .045, "sun", seg=6, top=.012).move(0, 0, -.045))]
    return thing(out)


def gnome():
    """Moves only when nobody looks. He has moved quite far."""
    out = [lathe([(0, 0), (.175, 0), (.18, .02), (.15, .04), (0, .045)], "stone", seg=11).rough(.012, 8)]
    for s in (-1, 1):
        out.append(egg(.062, .095, .048, "wood_dark", 8, 5).move(s * .068, -.045, .078))
    coat = blob([(.09, 0, 0), (.095, .12, .105), (.13, .150, .135), (.22, .155, .145, -.01), (.32, .125, .115), (.39, .08, .075), (.40, 0, 0)], "#2f74c4", 12)
    skin = Skin(coat)
    out += [coat, skin.belt(.036, "black", z=.185, lift=.010, seg=12), skin.pin(box(.055, .014, .048, "brass"), 0, .185, .012), skin.pin(box(.026, .018, .020, "black"), 0, .185, .014)]
    head = egg(.095, .090, .085, "#f7c5a0", 10, 6).move(0, -.015, .425)
    beard = blob([(.185, 0, 0, -.155), (.22, .035, .025, -.155), (.30, .088, .045, -.135), (.37, .112, .060, -.09), (.415, .105, .060, -.055), (.435, 0, 0, -.03)], "white", 10).fade("#cbd5ea", 2, .33, .18)
    out += [head, beard, egg(.030, .030, .028, "#ff9c86", 7, 4).move(0, -.125, .420)]
    for s in (-1, 1):
        out += [egg(.042, .022, .020, "white", 6, 3).turn(y=s * 16).move(s * .038, -.125, .392), egg(.013, .009, .016, "black", 5, 3).move(s * .040, -.100, .448), egg(.026, .012, .010, "white", 5, 3).turn(y=s * -14).move(s * .042, -.104, .466), egg(.020, .008, .014, "blush", 5, 3).move(s * .064, -.078, .418)]
        out.append(egg(.022, .016, .026, "#f7c5a0", 5, 3).move(s * .096, .0, .43))
    hat = tube([(0, 0, .475), (0, .0, .505), (0, .01, .575), (.012, .025, .65), (.045, .04, .72), (.092, .042, .785)], [.118, .112, .082, .052, .028, .002], "red", seg=11, caps=False).round(60)
    out += [hat, hoop(.116, .490, "red_dark", .018, .016, 11)]
    # a wheelbarrow is too heavy, so he carries a toadstool
    out += [tube([(.118, 0, .33), (.165, -.04, .26), (.125, -.12, .225)], [.040, .038, .032], "#2f74c4", seg=7, caps=False), egg(.036, .036, .032, "sun", 6, 4).move(.110, -.140, .225), tube([(-.118, 0, .33), (-.175, .0, .25), (-.150, -.055, .185)], [.040, .038, .032], "#2f74c4", seg=7, caps=False), egg(.036, .036, .032, "sun", 6, 4).move(-.145, -.075, .175)]
    out += [p.turn(y=8).move(.118, -.165, .0) for p in (blob([(.04, 0, 0), (.045, .034, .034), (.14, .022, .022), (.30, .024, .024)], "cream", 7), lathe([(.02, .285), (.105, .285), (.112, .305), (.080, .360), (0, .388)], "red", seg=11).round(60))]
    cap = Skin(out[-1])
    out += [cap.pin(lathe([(q, 0), (0, .006)], "cream", seg=6).turn(x=90), x, z, .001) for x, z, q in ((.115, .345, .017), (.17, .325, .014), (.205, .31, .011))]
    return thing(out)


def harmonica():
    """Somebody always played it badly and everybody misses it."""
    w = .37
    out = [box(w * 2, .13, .075, "red", bevel=.010, steps=1)]
    for k in range(10):
        x = (k - 4.5) * .066
        out += [sheet([(-.022, -.022), (.022, -.022), (.022, .022), (-.022, .022)], "#3a1420").move(x, -.0665, 0)]
        if k < 9:
            out.append(box(.008, .008, .062, "red_dark").move(x + .033, -.066, 0))
    cover = [(-.075, 0), (-.070, .028), (-.035, .058), (.03, .062), (.070, .030), (.075, 0)]
    for s in (-1, 1):
        bm = bmesh.new()
        rows = [[bm.verts.new((x, y * k, z * k2)) for y, z in cover] for x, k, k2 in ((-w * .97, .9, .15), (-w * .90, 1, 1), (w * .90, 1, 1), (w * .97, .9, .15))]
        for p, q in zip(rows, rows[1:]):
            for k in range(5):
                bm.faces.new((p[k], q[k], q[k + 1], p[k + 1]))
        bm.faces.new(rows[0])
        bm.faces.new(rows[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        top = Shape(bm, "steel").round(40).fade("#e8f0fa", 2, .02, .06)
        if s < 0:
            top.scale(1, 1, -1)
        out.append(top.move(0, 0, s * .038))
        out += [egg(.016, .016, .010, "brass", 6, 3).move(t * w * .93, 0, s * .052) for t in (-1, 1)]
        out.append(box(w * 2 + .01, .145, .012, "brass").move(0, 0, s * .040))
        if s > 0:
            out += [p.turn(x=62).move(0, -.046, .084) for p in (plate(star(5, .030, .013), .010, "sun"), box(.14, .010, .010, "sun").move(.12, 0, 0), box(.14, .010, .010, "sun").move(-.12, 0, 0), box(.09, .010, .008, "sun").move(.12, 0, -.022), box(.09, .010, .008, "sun").move(-.12, 0, -.022))]
    out = [p.turn(x=-14, y=-13) for p in out]
    # two notes that got stuck in it
    note = lambda c: [egg(.040, .018, .030, c, 8, 5).turn(y=-20), box(.013, .014, .15, c).move(.034, 0, .075), plate([(.03, .15), (.03, .115), (.085, .075), (.095, .10), (.07, .13)][::-1], .008, c)]
    out += [p.turn(y=14).move(.10, .0, .20) for p in note("teal")] + [p.turn(y=-10).scale(.85).move(-.16, .02, .13) for p in note("orange")]
    return thing(out)


def sock():
    """Knitted with love and with whatever wool was left."""
    path = [(0, .12, .66), (0, .12, .56), (0, .12, .45), (0, .115, .34), (0, .10, .24), (0, .06, .155), (0, -.02, .115), (0, -.12, .105), (0, -.20, .105), (0, -.255, .105), (0, -.275, .105)]
    size = [.118, .115, .108, .104, .112, .122, .108, .104, .098, .070, .012]
    wool = tube(path, size, "cream", seg=14, caps=False).round(70)
    bands(wool, ("red", "cream", "red", "cream", "teal", "teal", "red", "cream", "teal", "teal"), 14)
    wool.scale(.82, 1, 1)
    skin = Skin(wool)
    stain(wool, "sun", lambda v: .105 - math.hypot(v.y - .19, v.z - .10))
    out = [wool]
    cuff = lathe([(.095, .60), (.135, .605), (.145, .63), (.145, .70), (.130, .72), (.10, .715), (.09, .66)], "teal", seg=20).round(60)
    cuff.bend(lambda v: Vector((v.x * (1 + .05 * (round(math.atan2(v.x, v.y) * 10 / math.pi) % 2)), v.y * (1 + .05 * (round(math.atan2(v.x, v.y) * 10 / math.pi) % 2)), v.z)))
    out += [cuff.scale(.84, 1, 1).move(0, .12, 0), lathe([(.11, .69), (0, .68)], "#4a1f3a", seg=12).scale(.84, 1, 1).move(0, .12, 0)]
    out.append(tube([(0, .235, .69), (0, .30, .74), (0, .325, .70), (0, .27, .64), (0, .23, .65)], .014, "red", seg=5, smooth_path=1))
    # darned at the ankle, and a heart
    for s in (-1, 1):
        hit = lambda y, z: skin.ray((s * 2, y, z), (-s, 0, 0))
        p, n = hit(-.10, .13)
        m = Matrix.Translation(p + n * .002) @ n.to_track_quat("-Y", "Z").to_matrix().to_4x4()
        parts = [box(.085, .012, .075, "orange")] + [tube([(a * .034, -.008, t * .07), (a * .052, -.003, t * .07)], .005, "cream", seg=3) for a in (-1, 1) for t in (-.3, .3)] + [tube([(t * .07, -.008, a * .030), (t * .07, -.003, a * .048)], .005, "cream", seg=3) for a in (-1, 1) for t in (-.3, .3)]
        q, k = hit(.12, .395)
        h = Matrix.Translation(q + k * .001) @ k.to_track_quat("-Y", "Z").to_matrix().to_4x4()
        parts2 = [plate(heart(.052, 12), .016, "sun")]
        for group, mat in ((parts, m), (parts2, h)):
            for o in group:
                bmesh.ops.transform(o.bm, matrix=mat, verts=o.bm.verts)
                out.append(o)
    return thing(out, tilt=(0, 0, -62))


def lantern():
    """The lamplighter hung it on the last post. He still comes by to look at it."""
    out = [lathe([(.10, 0), (.165, 0), (.175, .02), (.14, .05), (.145, .12), (.12, .145), (.04, .15)], "red", seg=12).round(45), hoop(.147, .09, "brass", .018, .014, 14)]
    out += [lathe([(.150, .44), (.10, .51), (.07, .52), (.088, .555), (.07, .588), (0, .60)], "red", seg=14).round(45), hoop(.152, .435, "brass", .020, .020, 14)]
    under = lathe([(0, .425), (.145, .43)], "brass_dark", seg=14)
    out += [under] + [stud(.012, "black").move(0, -.069, .537).turn(z=a) for a in range(0, 360, 60)]
    # the cage around the light
    for k in range(6):
        out.append(tube([(0, -.125, .135), (0, -.153, .23), (0, -.153, .34), (0, -.128, .435)], .010, "brass", seg=4, caps=False).turn(z=60 * k + 30))
    out.append(lathe([(.146, .275), (.166, .285), (.146, .295), (.146, .275)], "brass", seg=15))
    out.append(tube([(-.165, 0, .44), (-.187, 0, .56), (-.15, 0, .67), (-.06, 0, .738), (.06, 0, .738), (.15, 0, .67), (.187, 0, .56), (.165, 0, .44)], .011, "iron", seg=5))
    out += [tube([(-.055, 0, .738), (.055, 0, .738)], .023, "wood", seg=7)] + [egg(.02, .02, .02, "brass", 6, 4).move(s * .168, 0, .442) for s in (-1, 1)]
    out += [tube([(.14, 0, .075), (.205, 0, .075)], .010, "brass", seg=5), lathe([(.03, -.008), (.034, 0), (0, .01)], "brass", seg=8).turn(y=90).move(.205, 0, .075), lathe([(.05, .145), (.04, .18), (0, .19)], "brass_dark", seg=10)]
    flame = blob([(.175, 0, 0), (.185, .035, .035), (.225, .066, .066), (.275, .055, .055), (.325, .030, .030, -.004), (.375, .012, .012, .006), (.40, 0, 0, .012)], "ember", 9, glow=1).fade("flame", 2, .33, .20)
    core = blob([(.185, 0, 0, -.042), (.20, .022, .018, -.052), (.235, .032, .024, -.054), (.275, .018, .014, -.048), (.30, 0, 0, -.042)], "cream", 7, glow=1)
    return thing(out, glow=[flame, core])


def whisk():
    """Grandma's. It beat cream, eggs, and once a burglar."""
    out = [lathe([(0, .0), (.028, .004), (.040, .03), (.030, .12), (.034, .19), (.040, .25), (.034, .275)], "red", seg=10).round(60), lathe([(.030, .262), (.043, .268), (.043, .31), (.028, .36), (0, .362)], "brass", seg=10), hoop(.033, .098, "cream", .014, .008, 10)]
    out.append(tube([(math.cos(a) * .026, 0, -.018 + math.sin(a) * .026) for a in [2 * math.pi * k / 8 for k in range(8)]], .007, "brass", seg=4, closed=True))
    for k in range(4):
        line = [(-.024, 0, .345), (-.075, 0, .45), (-.135, 0, .57), (-.135, 0, .67), (-.075, 0, .745), (0, 0, .770 + k * .002), (.075, 0, .745), (.135, 0, .67), (.135, 0, .57), (.075, 0, .45), (.024, 0, .345)]
        out.append(tube(line, .0095, "#c9d6e6", seg=5, caps=False).turn(z=45 * k + 10))
    # a good spoonful of cream, still there
    cream = blob([(.60, 0, 0, -.01), (.61, .045, .045, -.01), (.65, .100, .096), (.70, .118, .112), (.75, .088, .084), (.79, .050, .048, .0), (.83, .018, .018, .012), (.85, 0, 0, .022)], "cream", 12)
    out += [cream.bend(lambda v: Vector((v.x * (1 + .07 * math.sin(4 * math.atan2(v.x, v.y) + v.z * 22)), v.y * (1 + .07 * math.sin(4 * math.atan2(v.x, v.y) + v.z * 22)), v.z)))]
    out += [tube([(x, y, z), (x * 1.02, y * 1.02, z - l)], [.020, .014], "cream", seg=6) for x, y, z, l in ((-.05, -.070, .645, .080), (.045, -.05, .63, .045))] + [egg(.018, .018, .024, "cream", 6, 4).move(-.051, -.071, .555)]
    out.append(egg(.032, .032, .030, "red", 8, 5).move(.012, -.008, .862))
    out.append(tube([(.012, -.008, .885), (.02, -.005, .92), (.045, 0, .94)], .005, "leaf_dark", seg=4))
    out = [p.scale(.84) for p in out]
    return thing(out, tilt=(5, 14, 0))


def shell():
    """The ball of ice around a keepsake."""
    r = random.Random(12)
    m = Model("", ao=0)
    pts = []
    for k in range(24):
        z = 1 - 2 * (k + .5) / 24
        a = k * 2.39996 + r.uniform(-.12, .12)
        q = math.sqrt(1 - z * z)
        pts.append((math.cos(a) * q * .55, math.sin(a) * q * .55, .55 + z * .57))
    m.node("body").add(hull(pts, "#eefaff").flat().speckle(.06, 3))
    return m


MAKERS = {"snow_globe": snow_globe, "skate": skate, "bell": bell, "horseshoe": horseshoe, "duck": duck, "watch": watch, "spoon": spoon, "teapot": teapot, "soldier": soldier, "kite": kite, "music_box": music_box, "jam": jam, "marble": marble, "gnome": gnome, "harmonica": harmonica, "sock": sock, "lantern": lantern, "whisk": whisk, "shell": shell}

if __name__ == "__main__":
    run("keepsakes", MAKERS)
