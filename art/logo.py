"""The name of the game, sewn from thick cloth, and the icon of the app.

    art/.venv/bin/python art/logo.py [logo] [app] [draft]      writes Resources/Icons/logo.png and Assets/Icons/app*.png; draft: fast and rough

As in icons.py, two programs share this file: the Python of art/.venv works out the letters as reliefs (how thick the cloth is at every point, where the
thread runs, where the snow lies), Blender puts them into the light together with the real mitts, and Python adds the outline.
"""
import math, os, random, subprocess, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import icons
from icons import BLENDER, ROOT, RAW, OUT

FONT = os.path.join(ROOT, "game/Assets/Resources/Fonts/Grandstander-Heavy.ttf")
APP = os.path.join(ROOT, "game/Assets/Icons")
WORK = os.path.join(ROOT, "build/icons/logo.npz")
W, H, UNIT = 1800, 800, 400.0                                            # the finished picture; 400 of its pixels are one metre in Blender

# letter, middle x, baseline y, height of a capital, lean in degrees, cloth, thread and piping
WORD = [
    ("H", 548, 378, 322, 5, "red"), ("T", 1214, 376, 322, -6, "red"),
    ("M", 418, 758, 340, 4, "cream"), ("I", 712, 748, 330, -3, "cream"), ("T", 916, 758, 338, 3, "cream"), ("T", 1170, 748, 336, -3, "cream"), ("S", 1414, 758, 342, 5, "cream"),
]
CLOTH = {"red": ((240, 62, 48), (196, 30, 44), (255, 240, 212), (255, 214, 120)), "cream": ((255, 246, 224), (250, 212, 150), (232, 58, 50), (222, 62, 56))}


# ---- in the Python of art/.venv -----------------------------------------------------------------------------------------

def trace(mask):
    """Walks around every island and hole of a mask. Returns closed lines of (x, y), smoothed."""
    import numpy as np
    from scipy import ndimage as nd
    out = []
    ring = np.array([(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)])
    for solid in (mask, ~mask):
        lab, n = nd.label(solid)
        outside = lab[0, 0]
        for k in range(1, n + 1):
            if not solid is mask and k == outside:
                continue
            m = np.pad(lab == k, 1)
            if m.sum() < 200:
                continue
            y, x = np.argwhere(m)[0]
            at, back, path = (x, y), 4, [(x, y)]
            start = None
            while len(path) < 40000:
                for i in range(1, 9):
                    d = (back + i) % 8
                    q = (at[0] + ring[d][0], at[1] + ring[d][1])
                    if m[q[1], q[0]]:
                        break
                if start is None:
                    start = (at, q)
                elif (at, q) == start:
                    break
                at, back = q, (d + 4) % 8
                path.append(at)
            p = np.array(path[:-1], float) - 1
            out.append(np.dstack([nd.gaussian_filter1d(p[:, c], 4, mode="wrap") for c in (0, 1)])[0])
    return out


def seam(line, on, off):
    """Cuts a closed line into stitches of equal length."""
    import numpy as np
    p = np.vstack([line, line[:1]])
    at = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(p, axis=0).T))])
    n = max(3, round(at[-1] / (on + off)))
    step = at[-1] / n
    return [np.dstack([np.interp(np.linspace(k * step, k * step + step * on / (on + off), 6), at, p[:, c]) for c in (0, 1)])[0] for k in range(n)]


def relief(deep, high, colour, x0, y0, s):
    """Corners and faces of a height field. deep: distance to the edge (negative outside), high: how far it comes towards us, in pixels."""
    import numpy as np
    from scipy import ndimage as nd
    h, w = deep.shape
    use = deep > -1.5
    gy, gx = np.gradient(nd.gaussian_filter(deep, 1.2))
    y, x = np.mgrid[:h, :w].astype(float)
    out = deep < 0
    x, y = np.where(out, x - deep * gx, x), np.where(out, y - deep * gy, y)        # corners beyond the edge move onto it
    num = np.full(use.shape, -1)
    num[use] = np.arange(use.sum())
    q = np.dstack([num[:-1, :-1], num[1:, :-1], num[1:, 1:], num[:-1, 1:]]).reshape(-1, 4)
    q = q[(q >= 0).all(1)]
    v = np.dstack([(x0 + x / s - W / 2) / UNIT, -np.where(out, 0, high) / s / UNIT, (H / 2 - y0 - y / s) / UNIT])[use]
    return v.astype("float32"), q.astype("int32"), np.dstack([colour, np.zeros_like(deep)])[use].astype("float32")


def letters():
    """Works out everything that is flat about the logo and keeps it in WORK."""
    import numpy as np
    from PIL import Image, ImageDraw, ImageFont
    from scipy import ndimage as nd
    s = 1.5                                                              # relief pixels per finished pixel
    data = {}
    r = random.Random(12)
    for i, (ch, cx, base, cap, lean, cloth) in enumerate(WORD):
        f = ImageFont.truetype(FONT, 1000)
        box = f.getbbox("H", anchor="ls")
        f = ImageFont.truetype(FONT, round(1000 * cap * s / -box[1]))
        side = int(cap * s * 2.0)
        im = Image.new("L", (side, side), 0)
        b = f.getbbox(ch, anchor="ls")
        ImageDraw.Draw(im).text((side / 2 - (b[0] + b[2]) / 2, side / 2 + cap * s / 2), ch, 255, f, anchor="ls")
        im = im.rotate(lean, Image.Resampling.BICUBIC)
        a = nd.gaussian_filter(np.asarray(im).astype(float) / 255, 5 * s)           # softer corners
        a = nd.gaussian_filter((a > .46).astype(float), 1.2)
        inside = a > .5
        deep = nd.distance_transform_edt(inside) - nd.distance_transform_edt(~inside) + np.where(inside, -.5, .5) + 9 * s                  # and fatter ones
        x0, y0 = cx - side / s / 2, base - cap / 2 - side / s / 2
        # a fat pillow, quilted in diamonds, inside a round piping
        pipe = 11 * s
        t = np.clip((deep - pipe) / (46 * s), 0, 1)
        pillow = np.sqrt(np.clip(1 - (1 - t) ** 2, 0, 1)) * 40 * s
        y, x = np.mgrid[:side, :side] / s
        u, v = (x + y * .92) / 62 * math.pi, (x - y * .92) / 62 * math.pi
        quilt = (np.abs(np.sin(u)) * np.abs(np.sin(v))) ** .34
        groove = np.minimum(np.abs(np.sin(u)), np.abs(np.sin(v)))
        ease = np.clip((deep - pipe * 2.1) / (16 * s), 0, 1)
        pillow *= 1 - .30 * (1 - quilt) * ease
        q = np.clip(deep / pipe, 0, 2) - 1
        cord = np.sqrt(np.clip(1 - q * q, 0, 1)) * 17 * s
        high = nd.gaussian_filter(np.maximum(np.where(deep < pipe * 2, cord + 5 * s * np.clip(deep / pipe, 0, 1), 0), pillow), .8)
        top, low, rim, thread = (np.array(c) / 255 for c in CLOTH[cloth])
        g = np.clip((y - (side / s - cap) / 2) / cap, 0, 1)[..., None]
        col = top * (1 - g) + low * g
        col = col * (1 - (np.clip(1 - groove / .10, 0, 1) * ease)[..., None] * .22)
        twist = .5 + .5 * np.sin((x + y) * .42)                                     # the cord is twisted from two threads
        col = np.where((deep < pipe * 1.9)[..., None], rim * (1 - .13 * twist[..., None]), col)
        data[f"v{i}"], data[f"q{i}"], data[f"c{i}"] = relief(deep, high, col, x0, y0, s)
        # stitches next to the cord
        runs = []
        for line in trace(deep > pipe + 16 * s):
            for st in seam(line, 17 * s, 10 * s):
                z = nd.map_coordinates(high, [st[:, 1], st[:, 0]], order=1) + 2.0 * s
                runs.append(np.dstack([(x0 + st[:, 0] / s - W / 2) / UNIT, -z / s / UNIT, (H / 2 - y0 - st[:, 1] / s) / UNIT])[0])
        data[f"s{i}"] = np.array(runs)
        data[f"t{i}"] = np.array(thread)
        # snow on everything that looks up
        gy = np.gradient(nd.gaussian_filter(deep, 3 * s), axis=0)
        ledge = (np.abs(deep) < 1) & (gy > .82)
        snow = Image.new("L", (side, side), 0)
        d = ImageDraw.Draw(snow)
        lab, n = nd.label(nd.binary_dilation(ledge, iterations=2))
        for k in range(1, n + 1):
            py, px = np.nonzero((lab == k) & ledge)
            wide = px.max() - px.min()
            if wide < 46 * s or py.mean() > side / 2 + cap * s * .12:              # only where it would really stay
                continue
            x = px.min() + 8 * s
            while x < px.max() - 4 * s:
                yy = py[np.abs(px - x) < 3 * s].min()
                e = min(1, min(x - px.min(), px.max() - x) / (22 * s) + .40)
                rad = r.uniform(15, 22) * s * e
                d.ellipse([x - rad, yy - rad * .75, x + rad, yy + rad * 1.05], fill=255)
                if r.random() < .34 and e > .7:
                    long, thin = r.uniform(26, 62) * s, r.uniform(7.5, 10.5) * s
                    d.rounded_rectangle([x - thin, yy, x + thin, yy + long], thin, fill=255)
                x += rad * .72
        a = nd.gaussian_filter(np.asarray(snow).astype(float) / 255, 4 * s) > .5
        if a.any():
            deep2 = nd.distance_transform_edt(a) - nd.distance_transform_edt(~a) + np.where(a, -.5, .5)
            t = np.clip(deep2 / (17 * s), 0, 1)
            h2 = nd.gaussian_filter(np.sqrt(np.clip(1 - (1 - t) ** 2, 0, 1)) * 17 * s, 1.5) + np.maximum(nd.gaussian_filter(high, 5 * s), 14 * s) * np.clip(deep2 / (4 * s), 0, 1)
            lab, n = nd.label(a)
            tops = np.array([1e9] + [q[0].start for q in nd.find_objects(lab)])
            near = lab[tuple(nd.distance_transform_edt(lab == 0, return_distances=False, return_indices=True))]
            blue = np.clip((y - tops[near] / s - 14) / 70, 0, 1)[..., None]
            c2 = np.array((1, 1, 1)) * (1 - blue) + np.array((.66, .82, 1)) * blue
            data[f"sv{i}"], data[f"sq{i}"], data[f"sc{i}"] = relief(deep2, h2, c2, x0, y0, s)
    np.savez(WORK, **data)


def blend(*args):
    run = subprocess.run(["blender", "-b", "-t", "4", "--factory-startup", "--python-exit-code", "1", "-P", os.path.abspath(__file__), "--", *args], capture_output=True, text=True)
    if run.returncode:
        sys.exit(run.stdout[-3000:] + run.stderr[-3000:])


def vivid(path, k=1.10):
    import numpy as np
    from PIL import Image
    raw = np.asarray(Image.open(path).convert("RGBA")).astype("float32") / 255
    grey = raw[..., :3] @ np.array([.3, .59, .11], "float32")
    return np.dstack([np.clip(grey[..., None] + (raw[..., :3] - grey[..., None]) * k, 0, 1), raw[..., 3]])


def finish_logo():
    import numpy as np
    from PIL import Image
    pic = icons.sticker(vivid(os.path.join(RAW, "logo.png")), (W, H), 13, 5, 15)
    icons.save(Image.fromarray((pic * 255).round().astype("uint8"), "RGBA"), os.path.join(OUT, "logo.png"))


def cloth_sky(n):
    """The background of the app icon: quilted cloth, warm like the hearth in the middle, cold like the valley in the corners."""
    import numpy as np
    from scipy import ndimage as nd
    k = n * 2
    y, x = np.mgrid[:k, :k] / k
    d = np.hypot((x - .47) * 1.0, (y - .60) * 1.05)
    stops = [(0, (255, 232, 140)), (.20, (255, 190, 76)), (.38, (252, 124, 66)), (.52, (196, 74, 122)), (.64, (104, 76, 182)), (.80, (52, 92, 204)), (1, (34, 58, 150))]
    pic = np.dstack([np.interp(d, [s[0] for s in stops], [s[1][c] / 255 for s in stops]) for c in range(3)])
    f = 4                                                                # patches of cloth, each a little pillow
    u, v = (x + y) * f % 1, (x - y) * f % 1
    edge = np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v))
    fat = np.sqrt(np.clip(1 - (1 - np.clip(edge / .30, 0, 1)) ** 2, 0, 1))
    gy, gx = np.gradient(nd.gaussian_filter(fat, k / 260))
    light = np.clip(-(gx + gy) * k / 60, -1, 1)[..., None]
    pic = np.clip(pic * (.86 + .14 * fat[..., None]) + light * .075, 0, 1)
    along = np.where(np.minimum(u, 1 - u) < np.minimum(v, 1 - v), v, u)          # two rows of thread beside every seam
    dash = np.clip(np.minimum(along * 9 % 1, 1 - along * 9 % 1) * 14 - 3, 0, 1)
    thread = np.clip(1 - np.abs(edge - .085) / .014, 0, 1) * np.clip(dash, 0, 1)
    pic = pic + (np.array((1, .95, .84)) - pic) * (thread * .55)[..., None]
    r = random.Random(3)
    for _ in range(46):                                                         # snow in the corners
        a, q = r.uniform(0, 2 * math.pi), r.uniform(.52, .72)
        cx, cy, s = .47 + math.cos(a) * q, .58 + math.sin(a) * q, r.uniform(.006, .016)
        pic += (np.clip((s - np.hypot(x - cx, y - cy)) / .003, 0, 1) * .92)[..., None] * (1 - pic)
    return pic.reshape(n, 2, n, 2, 3).mean((1, 3))


def finish_app():
    import numpy as np
    from PIL import Image
    to = lambda a: Image.fromarray((np.clip(a, 0, 1) * 255).round().astype("uint8"))
    raw = vivid(os.path.join(RAW, "app.png"))
    over = lambda back, top: back * (1 - top[..., 3:]) + top[..., :3] * top[..., 3:]
    icons.save(to(over(cloth_sky(1024), icons.sticker(raw, (1024, 1024), 20, 8, 34))), os.path.join(APP, "app.png"))
    # Android cuts its own shape out of two layers and moves them: only the middle 264 of 432 pixels are safe
    small = icons.sticker(vivid(os.path.join(RAW, "app_fore.png")), (432, 432), 7, 3, 11)
    icons.save(to(small), os.path.join(APP, "app_fore.png"))
    icons.save(to(cloth_sky(432)), os.path.join(APP, "app_back.png"))


def main():
    want = sys.argv[1:] or ["logo", "app"]
    rough = ["draft"] * ("draft" in want)
    if "logo" in want:
        letters()
        blend("logo", *rough)
        finish_logo()
    if "app" in want:
        blend("app", *rough)
        finish_app()


if __name__ == "__main__" and not BLENDER:
    main()
    sys.exit()


# ---- in Blender --------------------------------------------------------------------------------------------------------

if BLENDER:
    from kit import *
    import numpy as np
    import hero
    from icons import Still, shoot, flare, sparkle, cloud, trail


class Relief:
    """A height field from letters(), in a form that icons.mesh understands."""

    def __init__(self, v, q, c):
        self.v, self.q, self.c = v, q, c

    def data(self):
        me = bpy.data.meshes.new("relief")
        me.vertices.add(len(self.v))
        me.vertices.foreach_set("co", self.v.ravel())
        me.loops.add(len(self.q) * 4)
        me.loops.foreach_set("vertex_index", self.q.ravel())
        me.polygons.add(len(self.q))
        me.polygons.foreach_set("loop_start", np.arange(len(self.q), dtype="int32") * 4)
        me.polygons.foreach_set("use_smooth", np.ones(len(self.q), bool))
        c = self.c.copy()
        c[:, :3] = np.where(c[:, :3] <= .04045, c[:, :3] / 12.92, ((c[:, :3] + .055) / 1.055) ** 2.4)
        me.color_attributes.new("c", "FLOAT_COLOR", "POINT").data.foreach_set("color", c.ravel())
        me.update(calc_edges=True)
        return me


def at(x, y, d=0.0):
    """A place in the finished picture, in metres. d comes towards us."""
    return Vector(((x - W / 2) / UNIT, -d / UNIT, (H / 2 - y) / UNIT))


def stove_door(s, x, y, r):
    """The O is Coalby's own door: a round iron frame, a fire behind a grate that grins, and two big eyes."""
    c, k = at(x, y, 0), r / UNIT
    ring = lathe([(.66, -.05), (.66, .20), (.71, .31), (.82, .37), (.94, .31), (1.0, .14), (1.0, -.05)][::-1], "#4b5a86", seg=96).round(60).turn(x=90)
    s.put(ring.fade("#8496cc", 2, -.2, 1.0, .8), c, size=k, stuff="metal")
    for q, w, y_ in ((.665, .062, -.25), (.985, .045, -.10)):
        s.put(tube([(math.cos(a) * q, y_, math.sin(a) * q) for a in [2 * math.pi * i / 96 for i in range(96)]], w, "brass", .05, seg=14, closed=True).round(), c, size=k, stuff="gold")
    for q in range(12):
        if 1 <= q <= 4:                                                  # the eyes are in the way
            continue
        a = math.radians(30 * q + 15)
        s.put(ball(.052, "brass", .05, 3), c + Vector((math.cos(a) * .835, -.355, math.sin(a) * .835)) * k, size=k, stuff="gold")
    back = lathe([(.68, 0), (.40, .01), (0, .012)], "#ff6a1c", 1, seg=64).round().turn(x=90)
    s.put(back.fade("#ffb52e", 2, .3, -.6), c, size=k)
    for fx, h, q, l in ((0, 1.10, .36, .05), (-.36, .86, .26, -.10), (.36, .88, .27, .12)):
        s.put(flare(h, q, l, fx * 9), c + Vector((fx, .0, -.66)) * k, size=(k, k * .30, k))
    for q in range(5):                                                   # the grate
        a = (q - 2) * .23
        z = math.sqrt(.42 - a * a)
        s.put(tube([(a, -.26, -z), (a * 1.10, -.33, (-z + a * a * .7 - .08) / 2), (a * 1.04, -.26, -.06 + a * a * .8)], .036, "#3a4468", seg=12, smooth_path=4).round(), c, size=k, stuff="metal")
    lip = [(a, -.28, -.06 + a * a * .8) for a in [(-.60 + 1.2 * i / 12) for i in range(13)]]
    s.put(tube(lip, .058, "brass", .05, seg=14).round(), c, size=k, stuff="gold")
    for i in (-1, 1):
        s.put([ball(.30, "eye", .25, 4).scale(1, .52, 1.10), lathe([(.27, -.03), (.315, -.02), (.33, .0), (.315, .03), (.27, .03)], "#3a4468", seg=48).scale(1, 1.10, 1).turn(x=90).move(0, .02, 0), ball(.160, "pupil", 0, 4).scale(1, .5, 1.15).move(-i * .035, -.125, -.02), ball(.058, "white", 1, 3).scale(1, .6, 1).move(-i * .035 + .06, -.205, .07), ball(.026, "white", .9, 2).move(-i * .035 - .05, -.195, -.09)], c + Vector((i * .315, -.36, .40)) * k, size=k, stuff="shiny")
        s.put(tube([(-.22, .05, -.02), (-.08, -.02, .04), (.08, -.02, .04), (.22, .05, -.02)], [.035, .062, .062, .035], "#2f3858", seg=12, smooth_path=3).round(), c + Vector((i * .33, -.46, .83)) * k, (0, i * 7, 0), size=k)


def logo():
    d = np.load(WORK)
    s = Still()
    for i in range(len(WORD)):
        s.parts.append((Relief(d[f"v{i}"], d[f"q{i}"], d[f"c{i}"]), Matrix.Identity(4), "fleece", 0))
        for run_ in d[f"s{i}"]:
            s.put(tube([tuple(p) for p in run_], [.0065, .0105, .0115, .0115, .0105, .0065], tuple(d[f"t{i}"]), .05, seg=8).round())
        if f"sv{i}" in d:
            s.parts.append((Relief(d[f"sv{i}"], d[f"sq{i}"], d[f"sc{i}"]), Matrix.Translation((0, -.012, 0)), "snow", 0))
    stove_door(s, 882, 208, 186)
    for side, x, y, lean in ((1, 216, 236, 14), (-1, 1546, 236, -14)):
        s.put(icons.upright(side, main="#ee3526"), at(x, y, 14), (0, lean, side * 8), .60, stuff="cloth")
    for x, y, r in ((1010, 452, 24), (322, 470, 18), (1330, 84, 20)):     # the snow glitters
        s.put(sparkle(r / UNIT, "white"), at(x, y, 70))
    for x, y, r in ((606, 222, 15), (1240, 232, 14), (838, 596, 15), (1390, 560, 13)):
        drip = lathe([(0, -1), (.6, -.8), (.8, -.3), (.6, .4), (.2, 1.2), (0, 1.6)], "#a9e2ff", .35, seg=24).round()
        s.put(drip, at(x, y, 62), size=r / UNIT, stuff="shiny")
    rough = "draft" in sys.argv
    shoot(s, os.path.join(RAW, "logo.png"), (W // 2, H // 2) if rough else (W * 3 // 2, H * 3 // 2), high=0, fill=.945, samples=16 if rough else 44, lens=7)


def app():
    """Coalby greets us with one big mitt."""
    s = Still()
    s.put(icons.big_coalby(), (0, 0, 0), (0, 5, 0), hide=("basket", "leg_l", "leg_r", "mitt_l", "mitt_r"), pose={**icons.PLEASED, "pipe2": dict(at=(0, 0, .04)), "pipe3": dict(at=(0, 0, .08))})
    s.put(icons.upright(1), (-.84, -.60, 1.04), (0, -16, -6), .82, stuff="cloth")
    s.put(cloud([(.36, .2, 1.96, .12), (.52, .2, 2.02, .17)]))
    rough = "draft" in sys.argv
    for name, size, fill in (("app", 1536, .88), ("app_fore", 1296, .52)):
        shoot(s, os.path.join(RAW, name + ".png"), (size // 3,) * 2 if rough else (size,) * 2, turn=10, high=6, fill=fill, samples=16 if rough else 44)


if __name__ == "__main__" and BLENDER:
    for job, draw in (("logo", logo), ("app", app)):
        if job in sys.argv:
            draw()
