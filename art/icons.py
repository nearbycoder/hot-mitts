"""The pictures of the interface: small still lifes made of the real models, with a sticker outline around them.

    art/.venv/bin/python art/icons.py [name ...]       all pictures, or only these ("patches", "u_*" and so on work as well)
    art/.venv/bin/python art/icons.py sheet            only the contact sheets in build/icons

Two programs share this file. Blender builds and lights the still lifes and leaves build/icons/raw/<name>.png. The Python of art/.venv draws the
flat signs, puts the outline around everything and writes game/Assets/Resources/Icons/<name>.png.
"""
import fnmatch, importlib.util, math, os, random, subprocess, sys, traceback, warnings

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RAW, OUT = os.path.join(ROOT, "build/icons/raw"), os.path.join(ROOT, "game/Assets/Resources/Icons")
BLENDER = importlib.util.find_spec("bpy") is not None
PLUM, CREAM = (43, 35, 80), (255, 243, 218)
BIG = {"coalby": 512, "coalby_sleep": 512, "sun_sleep": 512, "sun_awake": 512}

PATCHES = """Stuffing Breath Coal Basket Net Updraft Crackle Quick Boots FlashBoil FlashCool SteamHop HopCool BigToot Backdraft BackCool PocketSun SecondHelping Popcorn BellyFlop HeatWave
Toastie Browning Crumbs Cuppa Saucers Moka Espresso Picnic SecondLid Marching Thermos Homeward BigKettle Bellows BellowsPull BellowsCool BellowsAuto Clockwork Whistling
EndlessSummer NeverNap Hurricane GoldenMitts"""
GROUPS = {
    "things": "chip puff seed button spool coal breath basket net ice bundle keepsake geyser kettle stalk quilt bellows hearth sun neighbour hamper mitt dandelion".split(),
    "patches": ["p_" + p for p in PATCHES.split()],
    "helpers": "h_toastie h_cuppa h_moka h_picnic".split(),
    "keepsakes": ["k_" + k for k in "snow_globe skate bell horseshoe duck watch spoon teapot soldier kite music_box jam marble gnome harmonica sock lantern whisk".split()],
    "neighbours": ["n_" + k for k in "badger hen goose hedgehog fox mole frog goat rabbit bear mouse owl pig raccoon duck cat".split()],
    "badges": ["b_" + k for k in "crack puff seed top glide hugs toots frozen blast flop geysers hampers neighbours keepsakes quilt patches finds cleared early warm summer summerfast night".split()],
    "modes": "m_cosy m_summer m_night".split(),
    "faces": "coalby coalby_sleep sun_sleep sun_awake".split(),
    "signs": ["u_" + k for k in "play pause settings music sound lock check close back home jump punch fire toot boil use hug clock star badge credits quit restart left right up down hand mouse keyboard gamepad screen question".split()],
}


def chosen(args):
    """Turns arguments (names, names of groups, patterns) into names, in the order of GROUPS."""
    every = [n for g in GROUPS.values() for n in g]
    if not args:
        return every
    return [n for g, names in GROUPS.items() for n in names if any(a == g or fnmatch.fnmatchcase(n, a) for a in args)]


# ---- the sticker: outline, colours, size ------------------------------------------------------------------------------

def sticker(rgba, size, plum=7.0, cream=2.6, close=5.0):
    """Puts a soft plum outline and a thin cream line around a picture (float array, not premultiplied) and scales it to size = (w, h).

    plum, cream and close are in pixels of the finished picture; close fills narrow gaps, so the outline has no sharp notches.
    """
    import numpy as np
    from PIL import Image
    from scipy import ndimage as nd
    k = rgba.shape[0] / size[1]
    a = rgba[..., 3]
    room = int((plum + close) * k) + 2                                   # the shape may grow past the edge of the picture before it shrinks
    solid = np.pad(a > .5, room)
    # grow a lot, then shrink back: gaps narrower than 2 * close stay filled
    far = nd.distance_transform_edt(~solid)
    grown = far < (plum + close) * k
    edge = (nd.distance_transform_edt(grown) - close * k)[room:-room, room:-room]      # > 0 inside the plum shape
    edge = nd.gaussian_filter(edge, .9 * k)
    soft = lambda d: np.clip(d / (.9 * k) + .5, 0, 1)
    inner, outer = soft(edge), soft(edge + cream * k)
    # a hint of light on the upper left of the outline keeps it soft
    gy, gx = np.gradient(nd.gaussian_filter(inner, 2.2 * k))
    lit = np.clip((gx * .6 + gy * .8) * 5 * k, 0, 1)[..., None] * .30
    line = np.array(PLUM) / 255 * (1 - lit) + np.array((104, 84, 158)) / 255 * lit
    rgb = np.array(CREAM) / 255 * (1 - inner[..., None]) + line * inner[..., None]
    aa = np.clip(a, 0, 1)[..., None]
    rgb = rgb * (1 - aa) + rgba[..., :3] * aa
    out = np.dstack([rgb, np.maximum(outer, a)])
    pre = out.copy()
    pre[..., :3] *= pre[..., 3:]
    small = np.dstack([np.asarray(Image.fromarray(pre[..., c].astype("float32")).resize(size, Image.Resampling.LANCZOS)) for c in range(4)])
    al = np.clip(small[..., 3:], 0, 1)
    col = np.where(al > .002, small[..., :3] / np.maximum(al, .002), np.array(CREAM) / 255)
    return np.clip(np.dstack([col, al]), 0, 1)


def few_colours(pic, n=256, seed=1):
    """A picture with at most n colours: a quarter of the bytes, and nobody sees it. Returns a PIL image in palette mode."""
    import numpy as np
    from PIL import Image
    from scipy.cluster.vq import kmeans2
    from scipy.spatial import cKDTree
    h, w = pic.shape[:2]
    flat = pic.reshape(-1, 4).copy()
    flat[flat[:, 3] < 1 / 255] = (*[c / 255 for c in CREAM], 0)
    v = flat.copy()
    v[:, :3] *= .25 + .75 * v[:, 3:]
    live = v[flat[:, 3] > 0]
    r = np.random.default_rng(seed)
    pick = live[r.choice(len(live), min(len(live), 14000), replace=False)]
    with warnings.catch_warnings():
        warnings.simplefilter("ignore")                                  # a colour that nobody wants is fine
        mid, _ = kmeans2(pick.astype("float64"), pick[r.choice(len(pick), min(n - 1, len(pick)), replace=False)], iter=12, minit="matrix", seed=r)
    # a little ordered noise hides the steps between two colours
    bayer = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16 - .47
    noise = np.tile(bayer, (h // 4 + 1, w // 4 + 1))[:h, :w].reshape(-1, 1) * .016
    q = v.copy()
    q[:, :3] += noise
    idx = cKDTree(mid).query(q)[1] + 1
    idx[flat[:, 3] == 0] = 0
    used = np.zeros((n, 4))
    used[0] = (*[c / 255 for c in CREAM], 0)
    for c in range(4):                                                   # the mean of what really landed on each colour
        s = np.bincount(idx, flat[:, c], n)
        m = np.bincount(idx, minlength=n)
        used[1:, c] = (s / np.maximum(m, 1))[1:]
    im = Image.fromarray(idx.reshape(h, w).astype("uint8"), "P")
    im.putpalette((np.clip(used[:, :3], 0, 1) * 255).round().astype("uint8").tobytes())
    im.info["transparency"] = bytes((np.clip(used[:, 3], 0, 1) * 255).round().astype("uint8"))
    return im


def save(im, to):
    os.makedirs(os.path.dirname(to), exist_ok=True)
    extra = {"transparency": im.info["transparency"]} if "transparency" in im.info else {}
    im.save(to + ".tmp", "PNG", optimize=True, **extra)
    os.replace(to + ".tmp", to)                                      # an editor may be looking


def path(name):
    """Where a finished picture goes. Patches start with p_: Basket.png and basket.png would be one file on Windows and macOS."""
    return os.path.join(OUT, name + ".png")


def dress(name):
    """From Blender's picture to the finished icon."""
    import numpy as np
    from PIL import Image
    raw = np.asarray(Image.open(os.path.join(RAW, name + ".png")).convert("RGBA")).astype("float32") / 255
    size = BIG.get(name, 256)
    k = size / 256
    # a touch more colour, and highlights that stay colourful
    rgb, grey = raw[..., :3], raw[..., :3] @ np.array([.3, .59, .11], "float32")
    raw = np.dstack([np.clip(grey[..., None] + (rgb - grey[..., None]) * 1.10, 0, 1), raw[..., 3]])
    save(few_colours(sticker(raw, (size, size), 7 * k, 2.6 * k, 5 * k)), path(name))


# ---- signs: flat shapes, puffed up like felt ---------------------------------------------------------------------------

class Pen:
    """Draws one white-on-black shape in a square of 256 units, four times as large as it will be."""
    K = 4

    def __init__(self):
        from PIL import Image, ImageDraw
        self.im = Image.new("L", (256 * self.K,) * 2, 0)
        self.d = ImageDraw.Draw(self.im)

    def _p(self, pts):
        return [(x * self.K, y * self.K) for x, y in pts]

    def poly(self, *pts, on=1):
        self.d.polygon(self._p(pts), fill=255 * on)
        return self

    def dot(self, x, y, r, ry=None, on=1):
        ry = ry or r
        self.d.ellipse([(x - r) * self.K, (y - ry) * self.K, (x + r) * self.K, (y + ry) * self.K], fill=255 * on)
        return self

    def line(self, pts, w, on=1):
        pts = list(pts)
        self.d.line(self._p(pts), fill=255 * on, width=round(w * self.K), joint="curve")
        for x, y in pts:
            self.dot(x, y, w / 2, on=on)
        return self

    def arc(self, x, y, r, a, b, w, on=1, ry=None):
        """Degrees, 0 to the right, clockwise."""
        ry = ry or r
        n = max(6, int(abs(b - a) / 5))
        return self.line([(x + math.cos(math.radians(a + (b - a) * i / n)) * r, y + math.sin(math.radians(a + (b - a) * i / n)) * ry) for i in range(n + 1)], w, on)

    def box(self, x0, y0, x1, y1, r=8, on=1):
        self.d.rounded_rectangle([x0 * self.K, y0 * self.K, x1 * self.K, y1 * self.K], r * self.K, fill=255 * on)
        return self

    def heart(self, x, y, s, on=1):
        return self.poly(*[(x + s * 16 * math.sin(t) ** 3 / 17, y - s * (13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t)) / 17) for t in [2 * math.pi * i / 60 for i in range(60)]], on=on)

    def star(self, x, y, r, inner=.5, n=5, on=1, start=-90):
        return self.poly(*[(x + math.cos(math.radians(start + i * 180 / n)) * r * (1 if i % 2 == 0 else inner), y + math.sin(math.radians(start + i * 180 / n)) * r * (1 if i % 2 == 0 else inner)) for i in range(n * 2)], on=on)

    def soften(self, r=5):
        """Rounds every corner."""
        from PIL import ImageFilter
        self.im = self.im.filter(ImageFilter.GaussianBlur(r * self.K)).point(lambda v: 255 if v > 127 else 0)
        from PIL import ImageDraw
        self.d = ImageDraw.Draw(self.im)
        return self

    def turn(self, degrees):
        from PIL import Image, ImageDraw
        self.im = self.im.rotate(degrees, Image.Resampling.BICUBIC).point(lambda v: 255 if v > 127 else 0)
        self.d = ImageDraw.Draw(self.im)
        return self


def mitten(p, x, y, s, flip=1):
    """An oven mitt seen from the back, fingers up, with its cuff. (x, y) is the middle of the hand, s about half its height."""
    q = lambda u, v: (x + flip * u * s, y + v * s)
    p.line([q(0, -.42), q(0, .10)], 1.04 * s).poly(q(-.50, 0), q(.50, 0), q(.40, .62), q(-.40, .62)).line([q(.20, .26), q(.62, -.02), q(.74, -.24)], .36 * s).soften(3)
    p.box(x - .54 * s, y + .70 * s, x + .54 * s, y + 1.04 * s, 9)
    return p


def signs():
    """name -> function that draws it on a Pen."""
    def play(p): p.poly((76, 42), (76, 214), (216, 128)).soften(11)
    def pause(p): p.box(62, 44, 110, 212, 16).box(146, 44, 194, 212, 16)

    def settings(p):
        for k in range(8):
            a = math.radians(45 * k + 22.5)
            c, s = math.cos(a), math.sin(a)
            p.poly(*[(128 + c * r - s * w, 128 + s * r + c * w) for r, w in ((60, -24), (104, -17), (104, 17), (60, 24))])
        p.dot(128, 128, 78).soften(5).dot(128, 128, 32, on=0)

    def music(p):
        p.poly((92, 62), (206, 36), (206, 74), (92, 100)).line([(100, 70), (100, 186)], 18).line([(198, 46), (198, 164)], 18)
        p.dot(76, 190, 33, 26).dot(174, 168, 33, 26).soften(3)

    def sound(p):
        p.poly((38, 96), (78, 96), (128, 48), (128, 208), (78, 160), (38, 160)).soften(8)
        p.arc(122, 128, 48, -46, 46, 17).arc(122, 128, 88, -46, 46, 17)

    def lock(p):
        p.arc(128, 98, 42, -180, 0, 24).line([(86, 98), (86, 124)], 24).line([(170, 98), (170, 124)], 24).box(52, 112, 204, 220, 24)
        p.dot(128, 156, 16, on=0).poly((120, 160), (136, 160), (142, 194), (114, 194), on=0)

    def check(p): p.line([(52, 136), (104, 188), (206, 74)], 44)
    def close(p): p.line([(66, 66), (190, 190)], 44).line([(190, 66), (66, 190)], 44)
    def back(p): p.line([(120, 60), (54, 128), (120, 196)], 34).line([(64, 128), (206, 128)], 34)

    def home(p):
        p.poly((128, 30), (230, 126), (26, 126)).poly((54, 112), (202, 112), (202, 216), (54, 216)).box(168, 44, 194, 100, 4).soften(7)
        p.heart(128, 166, 33, on=0)

    def jump(p):
        p.poly((128, 28), (204, 108), (156, 108), (156, 164), (100, 164), (100, 108), (52, 108)).soften(7)
        p.arc(128, 150, 92, 38, 142, 20, ry=62)

    def punch(p):
        mitten(p, 128, 150, 76, -1).turn(-90)
        for a in (-40, 0, 40):
            c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
            p.line([(120 + c * 92, 128 + s * 92), (120 + c * 116, 128 + s * 116)], 17)

    def fire(p):
        p.poly((136, 20), (164, 66), (200, 108), (206, 160), (176, 214), (128, 232), (80, 214), (50, 162), (62, 108), (86, 82), (98, 112), (118, 72)).soften(9)
        q = Pen().poly((130, 118), (164, 166), (156, 202), (128, 214), (100, 202), (94, 166), (114, 154)).soften(6)
        from PIL import ImageChops
        p.im = ImageChops.subtract(p.im, q.im)

    def toot(p):
        p.poly((34, 108), (88, 108), (164, 58), (164, 202), (88, 152), (34, 152)).soften(7).line([(166, 64), (166, 196)], 20)
        for a in (-32, 0, 32):
            c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
            p.line([(150 + c * 50, 130 + s * 60), (150 + c * 80, 130 + s * 88)], 15)

    def boil(p):
        p.box(44, 120, 196, 214, 26).box(34, 112, 206, 136, 10).line([(196, 138), (236, 128)], 20)
        for x in (84, 120, 156):
            p.line([(x + 9 * math.sin(i * .9), 96 - i * 8) for i in range(8)], 14)
        p.dot(92, 172, 10, on=0).dot(122, 186, 8, on=0).dot(146, 164, 11, on=0)

    def use(p):
        # a hand that points at something
        p.line([(112, 60), (112, 150)], 42).line([(150, 120), (150, 160)], 36).line([(182, 130), (182, 168)], 32).poly((94, 120), (198, 138), (196, 188), (172, 216), (104, 216), (54, 152), (72, 132), (94, 152)).soften(5)
        p.line([(132, 124), (132, 152)], 5, on=0).line([(167, 132), (167, 156)], 5, on=0)

    def hug(p):
        p.heart(128, 100, 82)
        for s in (-1, 1):
            p.line([(128 + s * x, y) for x, y in ((104, 112), (102, 158), (74, 196), (26, 208))], 36, on=0)
            p.line([(128 + s * x, y) for x, y in ((106, 114), (102, 158), (74, 194), (22, 206))], 24)
            p.dot(128 + s * 24, 206, 18)

    def clock(p):
        p.dot(128, 134, 92).dot(128, 134, 68, on=0).line([(128, 134), (128, 88)], 16).line([(128, 134), (158, 152)], 16).box(112, 22, 144, 52, 8)

    def star(p): p.star(128, 136, 112, .54).soften(8)

    def badge(p):
        p.poly((84, 130), (132, 150), (112, 236), (88, 210), (56, 222)).poly((172, 130), (124, 150), (144, 236), (168, 210), (200, 222))
        p.star(128, 98, 80, .86, 12).soften(4).dot(128, 98, 54, on=0).star(128, 101, 42, .52)

    def credits(p):
        p.box(58, 26, 198, 230, 18)
        p.heart(128, 82, 34, on=0)
        for y, w in ((134, 44), (164, 34), (194, 44)):
            p.line([(128 - w, y), (128 + w, y)], 12, on=0)

    def quit(p):
        p.box(40, 34, 152, 222, 16).box(64, 58, 170, 198, 4, on=0)
        p.line([(104, 128), (206, 128)], 44, on=0).line([(172, 78), (222, 128), (172, 178)], 48, on=0)
        p.line([(104, 128), (210, 128)], 24).line([(174, 88), (214, 128), (174, 168)], 24)

    def restart(p):
        p.arc(128, 134, 74, -20, 270, 30).poly((128, 16), (128, 104), (194, 60))

    def arrow(p, a):
        q = [(92, 52), (168, 128), (92, 204)]
        c, s = round(math.cos(math.radians(a))), round(math.sin(math.radians(a)))
        p.line([(128 + (x - 128) * c - (y - 128) * s, 128 + (x - 128) * s + (y - 128) * c) for x, y in q], 46)

    def hand(p):
        # a mitt that taps the glass
        mitten(p, 118, 152, 80)
        p.arc(118, 104, 76, 210, 330, 17)

    def mouse(p):
        p.box(64, 34, 192, 224, 64).line([(64, 112), (192, 112)], 9, on=0).line([(128, 34), (128, 112)], 9, on=0).box(114, 56, 142, 96, 14, on=0).box(120, 62, 136, 90, 8)

    def keyboard(p):
        p.box(20, 68, 236, 190, 22)
        for x, y, w in [(34 + k * 34, 92, 20) for k in range(6)] + [(51 + k * 34, 120, 20) for k in range(5)] + [(74, 148, 108)]:
            p.box(x - 2, y, x + w, y + 18, 5, on=0)

    def gamepad(p):
        p.poly((66, 74), (190, 74), (224, 112), (242, 182), (222, 208), (196, 200), (164, 162), (92, 162), (60, 200), (34, 208), (14, 182), (32, 112)).soften(11)
        p.line([(60, 120), (100, 120)], 15, on=0).line([(80, 100), (80, 140)], 15, on=0).dot(176, 104, 10, on=0).dot(176, 138, 10, on=0).dot(159, 121, 10, on=0).dot(193, 121, 10, on=0)

    def screen(p):
        p.box(24, 42, 232, 178, 20).box(44, 62, 212, 158, 8, on=0).box(108, 176, 148, 208, 2).box(76, 198, 180, 222, 11)

    def question(p):
        p.arc(128, 88, 50, -190, 40, 36).line([(166, 120), (140, 142), (130, 168)], 36).dot(130, 214, 22)

    return dict(play=play, pause=pause, settings=settings, music=music, sound=sound, lock=lock, check=check, close=close, back=back, home=home, jump=jump, punch=punch, fire=fire, toot=toot, boil=boil, use=use, hug=hug,
                clock=clock, star=star, badge=badge, credits=credits, quit=quit, restart=restart, left=lambda p: arrow(p, 180), right=lambda p: arrow(p, 0), up=lambda p: arrow(p, -90), down=lambda p: arrow(p, 90),
                hand=hand, mouse=mouse, keyboard=keyboard, gamepad=gamepad, screen=screen, question=question)


def sign(name, draw):
    import numpy as np
    from PIL import Image
    from scipy import ndimage as nd
    p = Pen()
    draw(p)
    im = p.im
    # fill the picture: 226 of 256, like everything else
    box = im.getbbox()
    side = max(box[2] - box[0], box[3] - box[1]) * 256 / 222
    cx, cy = (box[0] + box[2]) / 2, (box[1] + box[3]) / 2
    im = im.transform((1024, 1024), Image.Transform.EXTENT, (cx - side / 2, cy - side / 2, cx + side / 2, cy + side / 2), Image.Resampling.BICUBIC)
    a = np.asarray(im).astype("float32") / 255
    deep = nd.distance_transform_edt(a > .5)
    r = 44.0
    t = np.clip(deep / r, 0, 1)
    high = nd.gaussian_filter(np.sqrt(1 - (1 - t) ** 2) * r, 5)          # a rounded edge, flat in the middle
    gy, gx = np.gradient(high)
    n = np.dstack([-gx, -gy, np.ones_like(gx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    light = np.array([-.42, -.66, .62])
    lit = np.clip(n @ (light / np.linalg.norm(light)), 0, 1)
    flat = .62 / np.linalg.norm(light)
    up = np.clip((lit - flat) * 1.9, 0, 1)[..., None]
    down = np.clip((flat - lit) * 1.35, 0, 1)[..., None]
    y = np.linspace(0, 1, 1024)[:, None, None]
    base = np.array([255, 246, 224]) / 255 * (1 - y) + np.array([250, 224, 178]) / 255 * y
    col = base * (1 - down) + np.array([214, 138, 104]) / 255 * down
    col = col * (1 - up) + up
    save(few_colours(sticker(np.dstack([col, a]), (256, 256)), 128), path(name))


# ---- contact sheets ----------------------------------------------------------------------------------------------------

def sheets():
    """All pictures side by side on cloth colours, large and at 48 pixels."""
    from PIL import Image, ImageDraw
    cloths = ["#e5484d", "#1fa5a0", "#4a2f73", "#fff3da", "#3f6fd8", "#ffc145", "#4fcf9d", "#1c1a45"]
    for g, names in GROUPS.items():
        names = [n for n in names if os.path.exists(path(n))]
        if not names:
            continue
        cols = min(8, len(names))
        rows = (len(names) + cols - 1) // cols
        big = Image.new("RGB", (cols * 200, rows * 216), "#2b2350")
        tiny = Image.new("RGB", (cols * 64, rows * 64), "#2b2350")
        d = ImageDraw.Draw(big)
        for i, n in enumerate(names):
            im = Image.open(path(n)).convert("RGBA")
            x, y, c = i % cols, i // cols, cloths[(i + i // cols * 3) % len(cloths)]
            big.paste(c, (x * 200 + 2, y * 216 + 2, x * 200 + 198, y * 216 + 198))
            a = im.resize((190, 190), Image.Resampling.LANCZOS)
            big.paste(a, (x * 200 + 5, y * 216 + 5), a)
            d.text((x * 200 + 6, y * 216 + 201), n, fill="white")
            tiny.paste(c, (x * 64 + 1, y * 64 + 1, x * 64 + 63, y * 64 + 63))
            a = im.resize((48, 48), Image.Resampling.LANCZOS)
            tiny.paste(a, (x * 64 + 8, y * 64 + 8), a)
        os.makedirs(os.path.join(ROOT, "build/icons"), exist_ok=True)
        big.save(os.path.join(ROOT, f"build/icons/sheet_{g}.png"))
        tiny.save(os.path.join(ROOT, f"build/icons/sheet_{g}_48.png"))


def main():
    args = sys.argv[1:]
    if args != ["sheet"]:
        names = chosen(args)
        flat = signs()
        for n in names:
            if n.startswith("u_"):
                sign(n, flat[n[2:]])
        solid = [n for n in names if not n.startswith("u_")]
        if solid:
            job = subprocess.Popen(["blender", "-b", "-t", "4", "--factory-startup", "--python-exit-code", "1", "-P", os.path.abspath(__file__), "--", *solid], stdout=subprocess.PIPE, text=True)
            for line in job.stdout:                                      # every picture is dressed as soon as Blender has it
                if line.startswith("Saved: "):
                    dress(os.path.basename(line.split("'")[1])[:-4])
                    print(line.split("/")[-1][:-6], flush=True)
            if job.wait():
                sys.exit("Blender gave up")
    sheets()


if __name__ == "__main__" and not BLENDER:
    main()
    sys.exit()


# ---- from here on: Blender ---------------------------------------------------------------------------------------------

if BLENDER:
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    from kit import *
    from mathutils import Euler
    import numpy as np
    import hero, helpers, keepsakes, neighbours, works, stalk, sky, valley, ice as frost

ICONS = {}


def icon(*names, **how):
    """Registers a function that fills a Still. how: turn (degrees around Z), high (how far from above), fill, samples."""
    def keep(fn):
        for n in names:
            ICONS[n] = (fn, how)
        return fn
    return keep


def matrix(at=(0, 0, 0), turn=(0, 0, 0), size=1):
    x, y, z = (math.radians(v) for v in turn)
    s = size if isinstance(size, (tuple, list)) else (size,) * 3
    return Matrix.Translation(at) @ Matrix.Rotation(z, 4, "Z") @ Matrix.Rotation(y, 4, "Y") @ Matrix.Rotation(x, 4, "X") @ Matrix.Diagonal((*s, 1))


class Still:
    """A still life: shapes with a place and a stuff (how the surface looks)."""

    def __init__(self):
        self.parts = []

    def put(self, what, at=(0, 0, 0), turn=(0, 0, 0), size=1, stuff="toy", pose=None, hide=(), only=None, cut=None, fine=0):
        """what: a Model, a Shape or lists of shapes.
        pose: {node: turn, or dict(at=, turn=, size=)} bends a model; hide / only: names of nodes, with everything on them.
        cut: height (in the model's own space) below which everything is left out. fine: smoothing steps for low meshes."""
        m = matrix(at, turn, size)
        if isinstance(what, Model):
            where, shown = {}, {}
            for i, n in enumerate(what.nodes):
                p = (pose or {}).get(n.name)
                p = p if isinstance(p, dict) else {} if p is None else {"turn": p}
                own = matrix(p.get("at", n.at), p.get("turn", n.turn), p.get("size", 1))
                where[i] = where[n.parent] @ own if n.parent >= 0 else own
                shown[i] = n.name not in hide and (shown[n.parent] if n.parent >= 0 else True)
                inside = only is None or n.name in only or (n.parent >= 0 and what.nodes[n.parent].inside)
                n.inside = only is not None and inside
                if shown[i] and inside:
                    for s in n.shapes:
                        if cut is not None:
                            s = s.copy()
                            s.bm.transform(where[i])
                            bmesh.ops.bisect_plane(s.bm, geom=s.bm.verts[:] + s.bm.edges[:] + s.bm.faces[:], plane_co=(0, 0, cut), plane_no=(0, 0, -1), clear_outer=True)
                            self.parts.append((s, m, stuff, fine))
                        else:
                            self.parts.append((s, m @ where[i], stuff, fine))
        elif isinstance(what, Shape):
            self.parts.append((what, m, stuff, fine))
        else:
            for w in what:
                self.put(w, at, turn, size, stuff, fine=fine)
        return self


# ---- surfaces ----------------------------------------------------------------------------------------------------------

def surface(stuff):
    """One material for each kind of stuff. All of them take their colour from the painted corners."""
    old = bpy.data.materials.get(stuff)
    if old:
        return old
    m = bpy.data.materials.new(stuff)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    new, link = nt.nodes.new, nt.links.new
    col = new("ShaderNodeVertexColor")
    col.layer_name = "c"
    skin = new("ShaderNodeBsdfPrincipled")
    link(col.outputs["Color"], skin.inputs["Base Color"])
    put = lambda **k: [skin.inputs[n.replace("_", " ")].__setattr__("default_value", v) for n, v in k.items()]
    put(Roughness=.48)
    if stuff == "snow":
        put(Roughness=.7, Subsurface_Weight=.25, Subsurface_Scale=.05, Emission_Strength=.10)
        link(col.outputs["Color"], skin.inputs["Emission Color"])
    elif stuff in ("cloth", "fleece"):
        put(Roughness=.85, Sheen_Weight=.10, Sheen_Roughness=.4)
        skin.inputs["Sheen Tint"].default_value = (1, .86, .8, 1)
        # a woven grain
        at, bump = new("ShaderNodeTexCoord"), new("ShaderNodeBump")
        add = None
        for axis in ("X", "Z"):
            w = new("ShaderNodeTexWave")
            w.wave_type, w.bands_direction = "BANDS", axis
            w.inputs["Scale"].default_value, w.inputs["Distortion"].default_value, w.inputs["Detail"].default_value = 9 if stuff == "cloth" else 26, .8, 0
            link(at.outputs["Object"], w.inputs["Vector"])
            if add is None:
                add = w
            else:
                mul = new("ShaderNodeMath")
                mul.operation = "MAXIMUM"
                link(add.outputs["Fac"], mul.inputs[0])
                link(w.outputs["Fac"], mul.inputs[1])
                link(mul.outputs[0], bump.inputs["Height"])
        bump.inputs["Strength"].default_value, bump.inputs["Distance"].default_value = .25, .02 if stuff == "cloth" else .006
        link(bump.outputs[0], skin.inputs["Normal"])
    elif stuff == "gold":
        put(Metallic=.50, Roughness=.28, Coat_Weight=.5, Coat_Roughness=.12, Emission_Strength=.10)
        link(col.outputs["Color"], skin.inputs["Emission Color"])
    elif stuff == "metal":
        put(Metallic=.45, Roughness=.28)
    elif stuff == "shiny":
        put(Roughness=.20, Coat_Weight=.8, Coat_Roughness=.08)
    elif stuff == "ice":
        put(Roughness=.14, Coat_Weight=1, Coat_Roughness=.05, Emission_Strength=.22)
        link(col.outputs["Color"], skin.inputs["Emission Color"])
    glow = new("ShaderNodeEmission")
    glow.inputs["Strength"].default_value = 1.12
    link(col.outputs["Color"], glow.inputs["Color"])
    share = new("ShaderNodeMath")
    share.operation = "MULTIPLY"
    share.inputs[1].default_value = .80                                 # even what glows keeps a little form
    link(col.outputs["Alpha"], share.inputs[0])
    a, b, out = new("ShaderNodeMixShader"), new("ShaderNodeMixShader"), new("ShaderNodeOutputMaterial")
    link(share.outputs[0], a.inputs[0])
    link(skin.outputs[0], a.inputs[1])
    link(glow.outputs[0], a.inputs[2])
    if stuff == "paper":                                                 # thin things that may be seen from both sides
        link(a.outputs[0], out.inputs[0])
        return m
    if stuff == "window":
        # clear glass: only its shine is seen
        fres, clear = new("ShaderNodeLayerWeight"), new("ShaderNodeBsdfTransparent")
        fres.inputs["Blend"].default_value = .25
        link(fres.outputs["Facing"], b.inputs[0])
        link(clear.outputs[0], b.inputs[1])
        link(a.outputs[0], b.inputs[2])
    else:
        # like in the game, nothing is drawn from behind
        geo, clear = new("ShaderNodeNewGeometry"), new("ShaderNodeBsdfTransparent")
        link(geo.outputs["Backfacing"], b.inputs[0])
        link(a.outputs[0], b.inputs[1])
        link(clear.outputs[0], b.inputs[2])
    link(b.outputs[0], out.inputs[0])
    return m


def mesh(shape, m, stuff, fine=0):
    """A Shape as an object, smooth where it should be. Returns (object, corners in world space)."""
    ready = not isinstance(shape, Shape)                                 # logo.py brings finished meshes
    me = shape.data() if ready else bpy.data.meshes.new("part")
    if not ready:
        shape.bm.to_mesh(me)
    n = len(me.loops)
    if n and not ready:
        c = np.empty(n * 4, "float32")
        me.attributes["c"].data.foreach_get("color", c)
        v = np.clip(c.reshape(-1, 4), 0, 1)
        v[:, :3] = np.where(v[:, :3] <= .04045, v[:, :3] / 12.92, ((v[:, :3] + .055) / 1.055) ** 2.4)
        me.attributes["c"].data.foreach_set("color", v.ravel())
    if not ready:
        me.polygons.foreach_set("use_smooth", np.full(len(me.polygons), shape.smooth > 0))
    if not ready and 0 < shape.smooth < 179:
        me.set_sharp_from_angle(angle=math.radians(shape.smooth))
    me.materials.append(surface(stuff))
    ob = bpy.data.objects.new("part", me)
    ob.matrix_world = m
    if fine:
        mod = ob.modifiers.new("s", "SUBSURF")
        mod.levels = mod.render_levels = fine
    bpy.context.scene.collection.objects.link(ob)
    p = np.empty(len(me.vertices) * 3, "float32")
    me.vertices.foreach_get("co", p)
    r = np.array(m)
    return ob, p.reshape(-1, 3) @ r[:3, :3].T + r[:3, 3]


def studio(samples=40):
    """An empty scene with the light that all pictures share: warm from the upper left, cool rims from behind, plum from below."""
    sc = bpy.context.scene
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    for me in list(bpy.data.meshes):
        bpy.data.meshes.remove(me)
    for at, size, watt, c in (((-3.4, -4.4, 5.0), 3.0, 560, (1, .90, .76)), ((3.6, 3.4, 3.2), 2.2, 620, (.46, .70, 1)), ((-4.0, 3.0, 1.2), 2.0, 260, (.62, .62, 1)), ((3.4, -4.6, -1.4), 3.5, 70, (1, .62, .72))):
        l = bpy.data.lights.new("l", "AREA")
        l.energy, l.color, l.size = watt, c, size
        o = bpy.data.objects.new("l", l)
        o.location = at
        o.rotation_euler = (-Vector(at)).to_track_quat("-Z", "Y").to_euler()
        sc.collection.objects.link(o)
    w = bpy.data.worlds.get("w") or bpy.data.worlds.new("w")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (.72, .74, .95, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = .62
    sc.world = w
    sc.render.engine = "CYCLES"
    sc.cycles.samples = samples
    sc.cycles.use_adaptive_sampling = True
    sc.cycles.use_denoising = True
    sc.cycles.denoiser = "OPENIMAGEDENOISE"
    sc.cycles.max_bounces = 5
    sc.cycles.transparent_max_bounces = 12
    sc.cycles.caustics_reflective = sc.cycles.caustics_refractive = False
    sc.render.film_transparent = True
    sc.render.use_persistent_data = False
    sc.render.image_settings.file_format, sc.render.image_settings.color_mode = "PNG", "RGBA"
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.exposure = -.26
    return sc


def shoot(still, path, size=(512, 512), turn=0, high=17, fill=.885, samples=40, lens=5.6, shift=(0, 0), roll=0):
    """Scales the still life to a ball of radius 1, turns it, and frames it so that it fills the picture."""
    sc = studio(samples)
    parts = [mesh(*p) for p in still.parts]
    allp = np.vstack([p for _, p in parts])
    spin = np.array(matrix(turn=(0, roll, turn)))[:3, :3]
    allp = allp @ spin.T
    lo, hi = allp.min(0), allp.max(0)
    mid = (lo + hi) / 2
    r = np.linalg.norm(allp - mid, axis=1).max()
    base = Matrix.Scale(1 / r, 4) @ Matrix.Translation(-Vector(mid)) @ Matrix(spin.tolist()).to_4x4()
    for o, _ in parts:
        o.matrix_world = base @ o.matrix_world
    pts = (allp - mid) / r
    a = math.radians(90 - high)
    eye = Vector((0, -math.sin(a), math.cos(a))) * lens
    rot = Matrix.Rotation(a, 3, "X")
    local = (pts - np.array(eye)) @ np.array(rot)
    u, v = local[:, 0] / -local[:, 2], local[:, 1] / -local[:, 2]
    w, h = size
    wide, tall = u.max() - u.min(), v.max() - v.min()
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.sensor_fit, cam.data.sensor_width = "HORIZONTAL", 36
    zoom = min(fill / wide, fill * h / w / tall)                         # picture widths per unit of u
    cam.data.lens = 36 * zoom
    cam.data.shift_x = (u.max() + u.min()) / 2 * zoom + shift[0]
    cam.data.shift_y = (v.max() + v.min()) / 2 * zoom + shift[1]
    cam.matrix_world = Matrix.Translation(eye) @ rot.to_4x4()
    sc.collection.objects.link(cam)
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


# ---- shapes that several pictures share --------------------------------------------------------------------------------

def sparkle(r=.2, color="#fff6c8", points=4, inner=.30):
    """A twinkle, facing the camera."""
    return plate(star(points, r, r * inner), r * .30, color, .9, bevel=r * .06, steps=1)


def lump(r=.3, seed=1, heat=.6):
    """A piece of coal: black on top, glowing from below. heat: how far up the glow goes."""
    rnd = random.Random(seed)
    pts = []
    while len(pts) < 11:                                                 # corners that keep away from each other
        v = Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-1, 1)))
        if .3 < v.length < 1 and all((v.normalized() - q).length > .62 for q in pts):
            pts.append(v.normalized())
    s = hull([v * r * rnd.uniform(.90, 1.06) for v in pts], "#37324c")
    s.bevel(r * .10, 2, 12).round(24)
    for f in s.bm.faces:
        for l in f.loops:
            k = max(0, min(1, (-l.vert.co.z / r + heat * 1.1 - .55) * 1.5))
            l[s.col] = (*(mix("#3a3550", "#ff5a1a", k / .6) if k < .6 else mix("#ff5a1a", "#ffc24a", (k - .6) / .4)), min(1, k * 1.3))
    return s


def flare(h=1.0, r=.34, lean=0.0, seed=0):
    """A toy flame: three soft drops in front of each other."""
    out = []
    for k, (c, g) in enumerate((("#ff4d1c", .80), ("#ff9420", .9), ("#ffe36e", 1))):
        q, y = (1, .70, .42)[k], (0, -.42, -.72)[k]
        prof = [(0, 0), (.62, .04), (.94, .16), (1, .30), (.88, .48), (.64, .64), (.38, .80), (.14, .94), (0, 1)]
        s = lathe([(a * r * q, b * h * q) for a, b in prof], c, g, seg=24).round()
        s.bend(lambda v: Vector((v.x + lean * (v.z / h) ** 2 * h + math.sin(v.z / h * 5 + seed) * r * .18 * v.z / h, v.y * .62 + y * r, v.z + k * h * .03)))
        out.append(s.fade("#ff7a22" if k == 0 else c, 2, h * .5, 0, .6))
    return out


def cloud(balls, color="#f8fbff", low="#c9c6ee", glow=.12):
    """Fat steam: [(x, y, z, r)]. Blue from below."""
    bottom = min(z - r for _, _, z, r in balls)
    top = max(z + r for _, _, z, r in balls)
    return [ball(r, color, glow, 4).move(x, y, z).fade(low, 2, bottom + (top - bottom) * .55, bottom, .9) for x, y, z, r in balls]


def ribbon(points, w=.1, color="white", glow=0, taper=True, steps=5, seg=12):
    """A fat stroke that gets thin at both ends."""
    n = len(points)
    r = [w * (.25 + .75 * math.sin(math.pi * min(.5, .06 + k / (n - 1) * .94)) if taper and k < n / 2 else .25 + .75 * math.sin(math.pi * min(.5, .06 + (n - 1 - k) / (n - 1) * .94)) if taper else 1) for k in range(n)]
    return tube(points, r, color, glow, seg=seg, smooth_path=steps).round()


def gem(seed=1, size=.3):
    """A chip of ice: a chunk off a cube, with bright edges."""
    rnd = random.Random(seed)
    far = [size * rnd.uniform(.62, .95) for _ in range(3)]
    pts = []
    for x in (-1, 1):
        for y in (-1, 1):
            for z in (-1, 1):
                v = Vector((x * far[0], y * far[1], z * far[2]))
                if (x, y, z) == (1, -1, 1):                              # the corner that broke off
                    pts += [v * .97 + Vector((-far[0] * .75, 0, 0)), v * .97 + Vector((0, far[1] * .70, 0)), v * .97 + Vector((0, 0, -far[2] * .70))]
                else:
                    pts.append(v * rnd.uniform(.84, 1.06))
    s = hull(pts, "ice")
    s.bevel(size * .075, 2, 14)
    s.bm.normal_update()
    for f in s.bm.faces:
        t = f.normal.z * .55 + .45 - f.normal.x * .16
        c = "#f4fdff" if f.calc_area() < size * size * .13 else mix("#2f8ae6", "#c4f0ff", min(1, max(0, t)))
        for l in f.loops:
            l[s.col] = (*c, .14) if not isinstance(c, str) else (*rgb(c), .25)
    s.smooth = 16
    return s


def cube_of_ice(w=1.0):
    """The block everybody knows: a fat cube with a bevel and a bright top."""
    s = box(w, w, w, "#7fd6f7", .05, bevel=w * .13, steps=2)
    s.bm.normal_update()
    for f in s.bm.faces:
        n = f.normal
        edge = max(abs(n.x), abs(n.y), abs(n.z)) < .985
        c = "#f3fdff" if edge else "#c9f2ff" if n.z > .9 else "#5cbcf0" if n.x < -.5 or n.y < -.5 else "#4aa3e6"
        for l in f.loops:
            l[s.col] = (*mix(c, "#2b7fd6", max(0, min(.42, (.15 * w - l.vert.co.z) / w * .5)) if n.z < .5 else 0), .16)
    s.smooth = 20
    return s


def arrow3(h=1.0, w=.7, color="sun", glow=.2, d=.22):
    """A fat arrow that points up."""
    o = [(-w * .24, 0), (w * .24, 0), (w * .24, h * .48), (w * .5, h * .48), (0, h), (-w * .5, h * .48), (-w * .24, h * .48)]
    return plate(o, d, color, glow, bevel=.05, steps=2)


def note(h=.6, color="#6a4bd0"):
    """A fat eighth note."""
    return [ball(h * .20, color, .15, 3).scale(1.25, .7, .95).turn(y=20).move(0, 0, h * .17), tube([(h * .20, 0, h * .20), (h * .20, 0, h)], h * .055, color, .15, seg=10), tube([(h * .20, 0, h * .97), (h * .34, 0, h * .78), (h * .46, 0, h * .66), (h * .42, 0, h * .46)], [h * .06, h * .10, h * .09, h * .03], color, .15, seg=10, smooth_path=4).scale(1, .7, 1)]


def waves(at, direction, radii, spread=38, w=.07, color="#fff3da", glow=.5):
    """Arcs of sound in the XZ plane. direction in degrees, 0 = to the right, 90 = up."""
    out = []
    for r in radii:
        out.append(tube([(at[0] + math.cos(math.radians(direction + a)) * r, at[1], at[2] + math.sin(math.radians(direction + a)) * r) for a in [spread * (k / 6 - 1) for k in range(13)]], w, color, glow, seg=10).round())
        for s in (-1, 1):
            a = math.radians(direction + s * spread)
            out.append(ball(w, color, glow, 2).move(at[0] + math.cos(a) * r, at[1], at[2] + math.sin(a) * r))
    return out


def upright(side=1, **k):
    """A mitt that stands up and shows its back, without the loop to hang it up."""
    return [s.turn(x=-90).turn(z=180) for s in hero.mitt(side, **k) if max(v.co.y for v in s.bm.verts) < .72]


def gilded(shapes):
    """Paints shapes in shades of gold, light stays light and dark stays dark."""
    for s in shapes:
        for f in s.bm.faces:
            for l in f.loops:
                c = l[s.col]
                v = .3 * c[0] + .5 * c[1] + .2 * c[2]
                l[s.col] = (*(mix("#8a4a12", "#ffc531", v / .42) if v < .42 else mix("#ffc531", "#fff1b0", (v - .42) / .58)), c[3] * .3)
    return shapes


# ---- pictures: what you gather -----------------------------------------------------------------------------------------

def round_puff(happy=False):
    """The puff of the game with rounder balls and a finely drawn face."""
    up = .345
    m = Model("puff", ground=False)
    b = m.node("body")
    b.add(works.heap([(c, r, 4) for c, r in works.PUFF], up))
    c, r = Vector(works.PUFF[0][0]) + Vector((0, 0, up)), works.PUFF[0][1]
    on = lambda x, z, d=.004: c + Vector((x, -math.sqrt(r * r - x * x - z * z) - d, z))
    for s in (-1, 1):
        bow = -1 if happy else 1
        b.add(tube([on(s * .105 + math.cos(a) * .056, .040 - bow * math.sin(a) * .040 + (.02 if happy else 0)) for a in [math.pi * k / 8 for k in range(9)]], [.006, .012, .015, .016, .016, .016, .015, .012, .006], "#4a2f5c", seg=8).round())
        b.add(lathe([(1, -.1), (.8, .12), (0, .2)], "#ff8f98", .2, seg=24).turn(x=90).scale(.052, .05, .034).turn(z=s * 38).move(*on(s * .178, -.042, .0)).round())
        b.add(ball(.075, "#ffab9c", .12, 3).scale(1, 1.25, .75).move(s * .11, -.06, .055))
    b.add(ball(.022, "#7a2f4c", 0, 2).scale(1, .5, 1.25).move(*on(0, -.036)))
    return m


def fat_button(color="teal", thread="sun", r=.5, holes="#0b2f3a"):
    """A round button that faces the camera."""
    up, low = shade(color, .28), shade(color, -.30)
    out = [lathe([(0, -.14), (.80, -.14), (.96, -.06), (1, .03), (.95, .15), (.84, .19), (.74, .15), (.68, .06), (0, .05)], color, .06, seg=64).round(50)]
    out[0].paint(up, .12, where=lambda c, n: math.hypot(c.x, c.y) > .76 and n.z > .35).paint(low, .02, where=lambda c, n: c.z < -.05)
    for x in (-1, 1):
        for y in (-1, 1):
            out.append(lathe([(.185, .04), (.165, .085), (.12, .06)], up, .1, seg=20).round().move(x * .25, y * .25, 0))
            out.append(lathe([(.135, .062), (0, .062)], holes, seg=20).move(x * .25, y * .25, 0))
    for s in (-1, 1):
        out.append(tube([(-.27 * s, -.27, .07), (-.16 * s, -.16, .17), (.16 * s, .16, .17), (.27 * s, .27, .07)], [.06, .085, .085, .06], thread, .15, seg=12, smooth_path=3).round())
    return [s.scale(r).turn(x=90) for s in out]


def sunseed():
    """The seed of the game, rounder, with two fat leaves."""
    prof = [(0, 0), (.16, .015), (.30, .07), (.385, .17), (.405, .30), (.36, .44), (.26, .59), (.155, .72), (.08, .81), (0, .84)]
    grain = lathe(prof, "#ffd23a", .30, seg=72).round().fade("#fff3a0", 2, .10, .42, .7).fade("#ffc42e", 2, .46, .8)
    grain.paint("#ff8a1c", .25, where=lambda c, n: (math.degrees(math.atan2(c.x, -c.y)) + 368) % 60 < 22)
    out = [grain, tube([(0, 0, .80), (.01, 0, .90), (.0, 0, .98)], [.05, .042, .036], "stem", .1, seg=12, smooth_path=2).round()]
    for s in (-1, 1):
        leaf = ball(.17, "leaf_light", .15, 3).bend(lambda v: Vector((v.x * 1.15, v.y * .30 - .25 * v.x * v.x, v.z * .52 * (1 - .9 * max(0, v.x) / .17 * .6)))).fade("leaf", 0, .05, -.18)
        out.append(leaf.turn(y=s * -28 if s > 0 else -28).scale(s, 1, 1).move(s * .17, -.02, 1.04))
    return out


def fat_spool(hues=("red", "orange", "sun", "leaf", "teal", "#4f7fe0", "#a05ad0"), needle=True):
    out = [lathe([(0, 0), (.27, 0), (.30, .03), (.30, .09), (.26, .12), (.17, .13)], "wood_light", seg=40).round(50), lathe([(.17, .67), (.26, .68), (.30, .71), (.30, .77), (.27, .80), (.07, .80), (.06, .77), (0, .77)], "wood_light", seg=40).round(50)]
    out[1].paint("wood_dark", where=lambda c, n: math.hypot(c.x, c.y) < .065)
    step = .54 / len(hues)
    for k, h in enumerate(hues):
        z = .67 - (k + .5) * step
        out.append(lathe([(.19, z - step * .55), (.232, z - step * .36), (.248, z), (.232, z + step * .36), (.19, z + step * .55)], h, .10, seg=40).round())
    if needle:
        a, b = Vector((.34, -.30, .02)), Vector((-.26, -.34, .92))
        out.append(tube([a, a.lerp(b, .15), b], [.004, .026, .030], "#dff0fb", .15, seg=12).round())
        out.append(tube([(math.cos(q) * .038, 0, math.sin(q) * .072) for q in [2 * math.pi * k / 18 for k in range(18)]], .018, "#dff0fb", .15, seg=8, closed=True).turn(y=-33.7).move(*(b + (b - a).normalized() * .062)))
        out.append(tube([b + (b - a).normalized() * .06 + Vector((0, .05, 0)), b + Vector((-.06, -.04, .03)), b + Vector((-.17, .02, -.18)), b + Vector((-.12, .05, -.42)), (-.22, -.06, .60)], .022, hues[0], .1, seg=8, smooth_path=5).round())
    return out


def full_basket(s, chips, seeds=3, size=.2, rise=.30):
    """Coalby's basket with ice in it."""
    s.put(hero.coalby(), only=("basket",), pose={"basket": dict(at=(0, 0, 0)), "body": dict(at=(0, 0, 0))})
    r = random.Random(seeds)
    for k in range(chips):
        ring = 0 if k < 1 else 1 if k < 6 else 2
        a, d = k * 2.4 + seeds, (0, .24, .27)[ring]
        s.put(gem(seeds * 10 + k, size * r.uniform(.9, 1.15)), (math.cos(a) * d * 1.05, math.sin(a) * d * .8, rise + (.16, .03, -.02)[ring] + r.uniform(0, .05)), (r.uniform(-40, 40), r.uniform(-40, 40), r.uniform(0, 360)), stuff="ice")


def landing_net(s, puffs=1):
    """A net on a stick, held so that one looks into the hoop."""
    tilt = dict(turn=(0, -40, 0))
    r, deep = .62, .62
    s.put(tube([(math.cos(a) * r, 0, math.sin(a) * r) for a in [2 * math.pi * k / 48 for k in range(48)]], .075, "red", seg=14, closed=True).round(), **tilt)
    s.put([tube([(0, 0, -r - .02), (0, 0, -r - .60)], [.075, .085], "wood_light", seg=16), lathe([(.09, 0), (.125, .03), (.125, .16), (.09, .20)], "brass", seg=20).move(0, 0, -r - .20), lathe([(.0, 0), (.09, .0), (.12, .05), (.11, .14), (.08, .17)], "red", seg=20).move(0, 0, -r - .72)], **tilt)
    prof = lambda t: r * math.cos(t * 1.45) ** .55
    for k in range(14):
        a = 2 * math.pi * k / 14
        s.put(tube([(math.cos(a + t * .4) * prof(t), t * deep, math.sin(a + t * .4) * prof(t)) for t in [q / 7 for q in range(8)]], .026, "#fff6e2", .1, seg=7).round(), **tilt)
    for t in (.22, .42, .62, .82):
        s.put(tube([(math.cos(a) * prof(t), t * deep, math.sin(a) * prof(t)) for a in [2 * math.pi * k / 36 for k in range(36)]], .026, "#fff6e2", .1, seg=7, closed=True).round(), **tilt)
    if puffs == 1:
        s.put(round_puff(), (.02, -.06, -.42), (0, 0, -12), 1.14)
    else:
        for x, y, z, q, a in ((.02, -.30, -.50, 1.0, -12), (-.50, -.05, -.12, .84, -30), (.48, -.02, -.10, .84, 12), (.0, -.02, .14, .84, -8)):
            s.put(round_puff(), (x, y, z), (0, x * 30, a), q)


def snow_on(w, seed=1, thick=.17):
    """A cap of snow for something square, hanging over the edge here and there."""
    out = [box(w * 1.06, w * 1.06, thick, "snow", .12, bevel=thick * .46, steps=3).round()]
    r = random.Random(seed)
    for side in range(4):
        x = -w * .40
        while x < w * .44:
            q = r.uniform(.07, .12) * w
            out.append(ball(q, "snow", .12, 3).scale(1, .62, r.uniform(1.1, 1.8)).move(x, -w * .49, -thick * .30).turn(z=side * 90))
            x += q * 1.7
    for s in out:
        s.fade("#cfd6f6", 2, 0, -thick * 1.4, .8)
    return out


def pear(n=40, w=.62, h=1.0):
    """The outline of a hand bellows, the narrow end down."""
    out = []
    for k in range(n):
        a = 2 * math.pi * k / n
        z = math.sin(a)
        out.append((math.cos(a) * w * (1 - .62 * max(0, -z) ** 1.5), z * h * (1.15 if z < 0 else .72)))
    return out


def hand_bellows(gap=.62, face=False, folds=3):
    """The bellows everybody knows from the fireside, nozzle down. They open towards the top."""
    board, leather = "wood_light", "red"
    open_ = lambda v, side: Vector((v.x, v.y + side * gap * .5 * max(0, min(1.4, (v.z + 1.05) / 1.6)), v.z))
    out = []
    for side in (-1, 1):
        b = plate(pear(), .12, board, bevel=.035, steps=2).round(50)
        b.fade("wood", 2, .6, -1.1, .7)
        h = tube([(0, 0, .60), (0, 0, .80), (0, 0, 1.08)], [.17, .13, .15], board, seg=20, smooth_path=3).round().scale(1, .5, 1)
        out += [x.bend(lambda v: open_(v, side)) for x in (b, h)]
    # leather in three folds
    o = pear(48, .60, .97)
    bm = bmesh.new()
    rows = []
    for f in range(folds * 2 + 1):
        t = -1 + f / folds
        k = 1.0 if f % 2 else .84
        rows.append([bm.verts.new(open_(Vector((x * k, t * .02, z * (k if z > 0 else 1))), t * .98)) for x, z in o])
    for a, b in zip(rows, rows[1:]):
        for i in range(len(o)):
            bm.faces.new((a[i], a[(i + 1) % len(o)], b[(i + 1) % len(o)], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    skin = Shape(bm, leather).round(50)
    out.append(skin)
    out += [tube([(0, 0, -1.0), (0, 0, -1.28), (0, 0, -1.52)], [.19, .125, .105], "brass", seg=24, smooth_path=3, caps=False).round(), lathe([(.10, -.06), (.15, -.05), (.17, 0), (.15, .05), (.10, .06)], "brass", seg=24).move(0, 0, -1.52), lathe([(.12, 0), (0, 0.01)], "#2a1c20", seg=20).turn(x=180).move(0, 0, -1.54)]
    front = lambda z: -.06 - gap * .5 * max(0, min(1.4, (z + 1.05) / 1.6))
    lean = math.degrees(math.atan(gap * .5 / 1.6))
    if face:                                                             # upside down, for bellows that blow upwards
        def stick_on(x, z, out_, *shapes):
            return [q.turn(x=lean).move(x, front(z) - out_, z) for q in shapes]
        for s in (-1, 1):
            out += stick_on(s * .21, -.16, .02, ball(.19, "eye", .25, 3).scale(1, .5, 1.1), ball(.105, "pupil", 0, 3).scale(1, .5, 1.1).move(-s * .025, -.07, .01), ball(.036, "white", 1, 2).move(-.035 - s * .025, -.125, -.045), ball(.018, "white", 1, 2).move(.04 - s * .025, -.12, .05))
            out += stick_on(s * .37, .10, -.01, ball(.085, "blush", .2, 2).scale(1.1, .3, .7))
        out += stick_on(0, .16, .01, tube([(-.10, 0, -.04), (0, -.01, .03), (.10, 0, -.04)], .028, "pupil", seg=8, smooth_path=3).round())
    else:
        out.append(plate(star(5, .30, .155), .09, "sun", .05, bevel=.025, steps=2).turn(x=lean).move(0, front(.02) - .03, .02))
    for a in range(0, 360, 30):
        x, z = math.cos(math.radians(a)) * .52 * (1 - .62 * max(0, -math.sin(math.radians(a))) ** 1.5), math.sin(math.radians(a)) * .86 * (1.15 if math.sin(math.radians(a)) < 0 else .72)
        if z > -.8:
            out.append(ball(.038, "brass", .05, 2).move(x, 0, z).bend(lambda v: open_(v, -1) + Vector((0, -.065, 0))))
    return out


@icon("chip", turn=0, high=16)
def _(s):
    s.put(gem(4, .62), (-.08, 0, .10), (12, -16, 28), stuff="ice").put(gem(9, .36), (.54, -.34, -.28), (0, 20, 62), stuff="ice").put(gem(17, .28), (-.58, -.40, -.36), (10, -20, 15), stuff="ice").put(sparkle(.20, "white"), (.46, -.5, .52))


@icon("puff", turn=-16, high=8)
def _(s):
    s.put(round_puff())


@icon("seed", turn=-8, high=10)
def _(s):
    s.put(sunseed(), turn=(0, -8, 0))


@icon("button", turn=-16, high=12)
def _(s):
    s.put(fat_button(), stuff="shiny")


@icon("spool", turn=0, high=16)
def _(s):
    s.put(fat_spool())


@icon("coal", turn=0, high=12)
def _(s):
    s.put(flare(1.15, .40, .10, 1), (.04, .30, .02)).put(flare(.78, .28, -.2, 3), (-.42, .26, .0)).put(flare(.72, .27, .3, 5), (.50, .24, .0))
    s.put(lump(.46, 3, .62), (0, -.10, 0), (0, 0, 10)).put(lump(.29, 8, .7), (.52, -.22, -.16)).put(lump(.27, 11, .7), (-.52, -.20, -.18))


@icon("breath", turn=0, high=0)
def _(s):
    def gust(x0, x1, z, r, up=1, w=.10, c="#f4fdff", low="#58bdea"):
        pts = [(x0 + (x1 - x0) * k / 5, 0, z + .04 * math.sin(k * 1.5)) for k in range(6)]
        for k in range(1, 11):
            a, q = math.radians(-90 + k * 27), r * (1 - .035 * k)
            pts.append((x1 + math.cos(a) * q, -.004 * k, z + up * (r + math.sin(a) * q)))
        return ribbon(pts, w, c, .16, steps=4, seg=16).fade(low, 0, x0 + .9, x0 - .1, .95)
    s.put(gust(-.80, .36, .10, .33, 1, .165)).put(gust(-.62, .52, -.26, .25, -1, .15), (0, -.12, 0)).put(gust(-.58, -.22, .46, .17, 1, .12), (0, .1, 0))


@icon("basket", turn=-24, high=24)
def _(s):
    full_basket(s, 7, 3, .17, .20)


@icon("net", turn=-14, high=6)
def _(s):
    landing_net(s)


@icon("ice", turn=-34, high=24)
def _(s):
    s.put(cube_of_ice(), stuff="ice").put(snow_on(1.0, 5, .18), (0, 0, .52))
    for x, z, h in ((-.20, -.10, .30), (-.04, -.22, .16)):                # light on the glass
        s.put(tube([(x - h * .4, -.512, z - h * .5), (x + h * .4, -.512, z + h * .5)], .032, "white", .6, seg=10).round())
        s.put(ball(.032, "white", .6, 2).move(x - h * .4, -.512, z - h * .5)).put(ball(.032, "white", .6, 2).move(x + h * .4, -.512, z + h * .5))


@icon("bundle", turn=-16, high=12)
def _(s):
    s.put(works.bundle())


@icon("keepsake", turn=-30, high=22)
def _(s):
    s.put(box(1, 1, .72, "#8d6be0", bevel=.07, steps=3).fade("#5b3fb5", 2, .0, -.36, .7), stuff="cloth").put(box(1.12, 1.12, .24, "#a888f2", bevel=.06, steps=3), (0, 0, .42), stuff="cloth")
    for t in (0, 90):
        s.put([box(.22, 1.03, .74, "sun", .08, bevel=.02).turn(z=t), box(.23, 1.15, .26, "sun", .08, bevel=.02).turn(z=t).move(0, 0, .42)])
    for side in (-1, 1):
        s.put(tube([(0, 0, 0), (side * .22, 0, .30), (side * .50, 0, .36), (side * .56, 0, .14), (side * .28, 0, .02), (0, 0, 0)], [.05, .10, .12, .12, .10, .05], "sun", .10, seg=14, smooth_path=5).round().scale(1, 1.5, 1), (0, 0, .56), (0, 0, 32))
    s.put(ball(.13, "orange", .1, 3), (0, -.04, .62)).put(sparkle(.20), (-.62, -.62, .72), (0, 12, 30))


@icon("geyser", turn=-20, high=15)
def _(s):
    s.put(works.geyser(), pose={"lid": dict(at=(1.15, .25, .75), turn=(0, 62, 0))}, hide=("chain",))
    water = lathe([(.50, .2), (.40, .6), (.34, 1.2), (.36, 1.9), (.46, 2.4), (.2, 2.6), (0, 2.6)], "#5cc4f5", .18, seg=28).round().fade("#eafaff", 2, .9, 2.5)
    s.put(water, stuff="shiny")
    for k in range(7):
        a = k * .9
        s.put(tube([(math.cos(a) * .46, math.sin(a) * .46, .4), (math.cos(a) * .37, math.sin(a) * .37, 1.2), (math.cos(a) * .42, math.sin(a) * .42, 2.2)], [.05, .06, .09], "#eafaff", .3, seg=8, smooth_path=2).round())
    s.put(cloud([(0, 0, 2.75, .62), (-.62, -.05, 2.55, .44), (.62, -.05, 2.60, .46), (-.30, -.25, 3.05, .40), (.36, -.1, 3.10, .42), (-1.02, 0, 2.25, .25), (1.05, 0, 2.22, .28), (-.25, -.45, .95, .30), (.45, -.40, .90, .26)]))
    s.put([ball(.11, "#bfeaff", .3, 2).scale(1, 1, 1.3).move(*p) for p in ((-1.25, -.2, 1.7), (1.3, -.2, 1.65), (-.95, -.3, 1.35))])


@icon("kettle", turn=-30, high=12)
def _(s):
    s.put(works.kettle(), hide=("fire",)).put(flare(1.05, .38, 0, 1), (0, -.35, .40)).put(flare(.80, .30, -.2, 2), (-.50, -.35, .40)).put(flare(.80, .30, .2, 3), (.50, -.35, .40))


@icon("stalk", turn=-14, high=14)
def _(s):
    s.put(stalk.planter(), size=.86)
    for k in range(2):
        s.put(stalk.stem(), (.03 * math.sin(k * 2), 0, 1.15 + k * .62), (0, 0, k * 50), (.72 - k * .06, .72 - k * .06, .36), fine=1)
    s.put(stalk.leaf(), (-.30, -.25, 1.72), (10, 0, -62), .70).put(stalk.leaf(), (.30, -.2, 1.95), (12, 0, 66), .70)
    s.put(stalk.bud(), (0, 0, 2.25), size=1.25, stuff="paper")


@icon("quilt", turn=-8, high=20)
def _(s):
    s.put(works.quilt(), turn=(-16, 0, 0), stuff="cloth")


@icon("hearth", turn=-14, high=24)
def _(s):
    s.put(works.hearth(), hide=("embers",)).put(flare(1.75, .52, .06, 2), (0, 0, .72)).put(flare(1.15, .36, -.2, 4), (-.50, -.12, .72)).put(flare(1.10, .36, .22, 1), (.52, -.12, .72)).put(flare(.7, .26, 0, 3), (.05, -.62, .80))


AWAKE = dict(hide=("cap", "mouth_sleep", "lid_l", "lid_r"))


@icon("sun", turn=0, high=0)
def _(s):
    s.put(sky.sun(), **AWAKE)


@icon("hamper", turn=-24, high=20)
def _(s):
    s.put(works.hamper())


@icon("mitt", turn=-16, high=10, roll=-10)
def _(s):
    s.put(upright(1), stuff="cloth")


@icon("dandelion", turn=0, high=4)
def _(s):
    s.put(stalk.dandelion(), turn=(0, -14, 0), hide=("stem",), stuff="paper")            # the head is the picture, so the stalk is cut short
    s.put(ball(.20, "wood_light", .12, 3).fade("wood_dark", 2, 1.6, 1.42, .8), (-.39, -.50, 1.58), stuff="paper")
    s.put(tube([(.10, 0, .30), (.05, 0, .74), (-.04, 0, 1.22), (0, 0, 1.60)], [.092, .084, .076, .064], "stem", seg=10, smooth_path=3).fade("leaf_light", 2, .4, 1.5), turn=(0, -14, 0))
    s.put(ball(.30, "leaf", .05, 3).bend(lambda v: Vector((v.x * 1.5 + .40, v.y * .35, v.z * .52 * (1.25 - abs(v.x) * 1.5) + .5 * v.x))), (.02, -.06, .46))
    for x, z, q, a in ((.62, 1.62, .30, 24), (.80, 1.06, .23, 44)):                      # two have let go already
        s.put([tube([(0, 0, 0), (math.sin(k) * .62, 0, .30 + .50 * math.cos(k))], [.075, .095], "#f4f8ff", .3, seg=8).round().scale(q / .5) for k in (-1.25, -.62, 0, .62, 1.25)], (x, -.2, z), (0, a, 0))
        s.put(tube([(0, 0, 0), (0, 0, -.46)], [.050, .070], "#fff3da", .2, seg=8).round().scale(q / .5), (x, -.2, z), (0, a, 0))
        s.put(ball(.125, "wood_light", .1, 3).scale(1, 1, 1.7).move(0, 0, -.56).scale(q / .5), (x, -.2, z), (0, a, 0))


@icon("h_toastie", "p_Toastie", turn=-16, high=12)
def _(s):
    s.put(helpers.toastie(), hide=("plug",))


@icon("h_cuppa", "p_Cuppa", turn=-14, high=16)
def _(s):
    s.put(helpers.cuppa())


@icon("h_moka", "p_Moka", turn=-14, high=12)
def _(s):
    s.put(helpers.moka())


@icon("h_picnic", "p_Picnic", turn=-14, high=14)
def _(s):
    s.put(helpers.picnic())


# ---- pictures: patches -------------------------------------------------------------------------------------------------

def eyes_on(s, gap, y, z, r, look=(0, 0), turn=(0, 0, 0), angry=0.0):
    """Two shiny eyes on something that has no face of its own."""
    for k in (-1, 1):
        s.put([ball(r, "eye", .3, 3).scale(1, .5, 1.12), ball(r * .56, "pupil", 0, 3).scale(1, .5, 1.12).move(look[0] * r - k * r * .12, -r * .34, look[1] * r), ball(r * .20, "white", 1, 2).move(look[0] * r - k * r * .12 + r * .18, -r * .62, look[1] * r + r * .24)], (k * gap, y, z), turn)
        if angry:
            s.put(tube([(-r * .95, 0, 0), (0, -r * .12, r * .10), (r * .95, 0, 0)], [r * .10, r * .20, r * .10], "pupil", seg=8, smooth_path=3).round(), (k * gap, y - r * .28, z + r * 1.18), (0, k * angry, 0))


def trail(pts, w, color, glow=.4):
    """A streak that gets thinner towards its start."""
    n = len(pts)
    return tube(pts, [w * (.12 + .88 * k / (n - 1)) for k in range(n)], color, glow, seg=10, smooth_path=3).round()


def bolt(h=1.0, color="#ffd83a"):
    return plate([(x * h, z * h) for x, z in ((.08, .5), (-.26, -.06), (-.03, -.06), (-.14, -.5), (.27, .12), (.04, .12), (.24, .5))][::1], .16 * h, color, .45, bevel=.03 * h, steps=2)


def stopwatch(s, at=(0, 0, 0), size=1.0, rim="brass", share=.30, body="red"):
    """A kitchen stopwatch; share is the coloured slice on its face."""
    out = [lathe([(0, -.16), (.80, -.16), (.97, -.08), (1, .04), (.95, .14), (.83, .16), (.80, .10), (.0, .10)], rim, seg=64).round(50).turn(x=90)]
    out.append(lathe([(0, .105), (.79, .105)][::-1], "#fff8e8", .2, seg=64).turn(x=90))
    n = 24
    out.append(plate([(0, 0)] + [(math.sin(2 * math.pi * share * k / n) * .70, math.cos(2 * math.pi * share * k / n) * .70) for k in range(n, -1, -1)], .02, "orange", .25).move(0, -.12, 0))
    for k in range(12):
        a = math.radians(30 * k)
        out.append(box(.055, .02, .15 if k % 3 == 0 else .08, "navy").move(0, -.125, .66).turn(y=math.degrees(a)))
    out.append(tube([(0, -.16, -.08), (0, -.16, .56)], [.05, .035], "navy", seg=10).turn(y=360 * share))
    out.append(ball(.10, "navy", 0, 3).scale(1, .6, 1).move(0, -.17, 0))
    out += [rod(.13, .18, rim, seg=24, bevel=.02).move(0, 0, .98), lathe([(.0, 0), (.20, 0), (.23, .04), (.23, .15), (.18, .20), (0, .20)], body, seg=24).round(50).move(0, 0, 1.14)]
    for k in (-1, 1):
        out.append(lathe([(0, 0), (.11, 0), (.12, .08), (0, .11)], body, seg=16).move(0, 0, 1.02).turn(y=k * 38))
    s.put(out, at, size=size, stuff="shiny")


def toast(dark=0.0, bite=False):
    """A slice of toast with a soft crust, one unit high. dark: 0 = pale gold, 1 = nearly coal."""
    o = [(-.36, .0), (.36, .0), (.40, .05), (.40, .52), (.47, .64), (.47, .80), (.38, .93), (.20, .985), (0, 1.0), (-.20, .985), (-.38, .93), (-.47, .80), (-.47, .64), (-.40, .52), (-.40, .05)]
    crust, crumb = mix("#c0702e", "#4a2a20", dark), mix("#ffdf98", "#9a5526", dark)
    a, b = plate(o, .24, crust, bevel=.05, steps=3).round(60), plate([(x * .84, .06 + z * .88) for x, z in o], .10, crumb, .06, bevel=.025, steps=2).round(60).move(0, -.10, 0)
    if bite:
        for x, z, r in ((.36, .98, .17), (.50, .78, .17), (.16, 1.08, .15)):
            hole = lambda r, y: rod(r, .8, mix("#ffe9b8", "#c98a48", dark), seg=24, base=False).turn(x=90).move(x, y, z)
            a, b = cut(a, hole(r, 0)), cut(b, hole(r * 1.04, 0))
        a.smooth = b.smooth = 40
    return [a, b.fade(shade(crumb, -.16), 2, .55, .95, .7)]


def steam(x, z, h, w=.07, side=1, color="#f4f7ff"):
    """One curl of steam."""
    return tube([(x + side * .10 * math.sin(k * 1.35) * (.4 + k * .12), 0, z + h * k / 7) for k in range(8)], [w * q for q in (.35, .8, 1, 1.05, 1, .85, .6, .2)], color, .25, seg=12, smooth_path=3).round()


def popcorn(r=.2, seed=1):
    rnd = random.Random(seed)
    out = [ball(r * .62, "#fff3cf", .12, 3)]
    for k in range(6):
        a, e = k * 1.05 + rnd.uniform(-.3, .3), rnd.uniform(-.7, .9)
        out.append(ball(r * rnd.uniform(.42, .56), ("#fffaf0", "#fff0c0", "#ffe08a")[k % 3], .12, 3).move(math.cos(a) * r * .62 * math.cos(e), math.sin(a) * r * .62 * math.cos(e), math.sin(e) * r * .62))
    return out


def gear(r=.6, teeth=10, color="brass", d=.2, hole=.28):
    o = []
    for k in range(teeth):
        a = 2 * math.pi * k / teeth
        for da, q in ((-.30, .80), (-.20, 1), (.20, 1), (.30, .80)):
            b = a + da * 2 * math.pi / teeth
            o.append((math.cos(b) * r * q, math.sin(b) * r * q))
    g = plate(o, d, color, bevel=r * .03, steps=2)
    g = cut(g, rod(r * hole, d * 3, shade(color, -.3), seg=28, base=False).turn(x=90))
    g.smooth = 35
    return [g, tube([(math.cos(a) * r * .56, -d * .5, math.sin(a) * r * .56) for a in [2 * math.pi * k / 40 for k in range(40)]], r * .045, shade(color, .3), seg=8, closed=True).round()]


def alarm_clock(gold=False):
    """A round clock on two feet, wide awake."""
    c = "brass" if gold else "teal"
    out = [lathe([(0, -.30), (.70, -.30), (.95, -.14), (1, .06), (.96, .20), (.84, .24), (.80, .16), (0, .16)], c, seg=64).round(50).turn(x=90), lathe([(.80, .165), (0, .165)], "#fff8e8", .2, seg=64).turn(x=90)]
    for s in (-1, 1):
        out.append(lathe([(.36, 0), (.35, .12), (.27, .25), (.12, .33), (0, .34)], "brass" if gold else "red", seg=32).round(60).move(0, 0, 1.02).turn(y=s * 34))
        out.append(ball(.07, c, 0, 2).move(0, 0, 1.38).turn(y=s * 34))
        out.append(tube([(s * .52, .0, -.80), (s * .74, 0, -1.12)], [.10, .13], c, seg=16).round())
        out.append(ball(.14, c, 0, 3).move(s * .75, 0, -1.12))
    out.append(tube([(-.30, 0, 1.18), (-.22, 0, 1.42), (0, 0, 1.52), (.22, 0, 1.42), (.30, 0, 1.18)], .05, c, seg=12, smooth_path=4).round())
    for k in range(12):
        out.append(box(.05, .02, .13 if k % 3 == 0 else .07, "#8a4a12" if gold else "navy").move(0, -.18, .68).turn(y=30 * k))
    return out


def star_burst(r=1.0, n=12, inner=.62, color="#ffcf33", y=.3, glow=.35):
    return plate(star(n, r, r * inner), .12, color, glow, bevel=.03).move(0, y, 0)


def boots(s, color="red", trim="cream"):
    """A pair of winter boots on the march, towards -Y."""
    def one():
        dark = shade(color, -.28)
        shaft = lathe([(0, .20), (.30, .20), (.31, .40), (.30, .70), (.33, .98), (0, .98)], color, seg=40).round(70).bend(lambda v: Vector((v.x, v.y * 1.08 + .04, v.z)))
        foot = ball(.36, color, 0, 4).bend(lambda v: Vector((v.x * .95, v.y * 1.55 - .20, max(-.16, v.z * .92) + .24))).round(60)
        out = [shaft.fade(dark, 2, .5, .18, .5), foot.fade(dark, 2, .24, .06, .7)]
        sole = [(math.cos(a) * .37, math.sin(a) * .60 - .20) for a in [2 * math.pi * k / 40 for k in range(40)]]
        out.append(plate(sole, .13, "#5a3140", bevel=.03, steps=2).round(50).turn(x=90).scale(1, -1, 1).move(0, .0, .055))
        out += [ball(.115, trim, .06, 3).move(math.sin(a) * .29, math.cos(a) * .31 + .04, 1.0 + (k % 2) * .02) for k, a in enumerate([2 * math.pi * k / 11 for k in range(11)])]
        out.append(tube([(math.sin(a) * .34, math.cos(a) * .36 + .03, .52) for a in [2 * math.pi * k / 32 for k in range(32)]], .045, "sun", .08, seg=10, closed=True).round())
        out.append(box(.17, .07, .17, "brass", .05, bevel=.03).move(0, -.35, .52))
        out.append(plate(heart(.11), .05, trim, .1, bevel=.015).turn(z=90).move(.335, .05, .74))
        return out
    s.put([x.turn(x=8) for x in one()], (-.32, -.22, 0))
    s.put([x.turn(x=-32) for x in one()], (.34, .22, .34))


def kitchen_whistle():
    """Coalby's steam whistle: a brass bell with a mouth, on a red valve."""
    out = [lathe([(0, .0), (.24, .0), (.27, .05), (.24, .12), (.13, .16), (.12, .42), (.30, .50), (.36, .56), (.36, .66), (.30, .70)], "brass", seg=48).round(45), lathe([(.18, .68), (.18, .86)], "#3a2418", seg=32)]
    out.append(lathe([(.30, .84), (.38, .84), (.40, .90), (.40, 1.62), (.38, 1.68), (.30, 1.72), (.26, 1.84), (.12, 1.94), (.10, 2.02), (.15, 2.10), (.13, 2.20), (0, 2.26)], "brass", seg=48).round(45))
    out += [lathe([(.40, z - .035), (.435, z), (.40, z + .035)], "brass_dark", seg=48).round() for z in (.98, 1.56)]
    out += [tube([(.10, 0, .30), (.42, 0, .34), (.62, 0, .50)], [.05, .05, .06], "iron", seg=12, smooth_path=3).round(), ball(.14, "red", .05, 3).move(.66, 0, .56)]
    return out


@icon("p_Stuffing", turn=-14, high=10, roll=-6)
def _(s):
    def fat(v):
        k = max(0, min(1, (v.z + .36) / .5))
        k = k * k * (3 - 2 * k)
        return Vector((v.x * (1 + .34 * k), v.y * (1 + .62 * k), v.z * (1 + .05 * k)))
    s.put([x.bend(fat) for x in upright(1)], stuff="cloth")
    r = random.Random(2)
    for k in range(9):                                                   # it bursts at the seam
        s.put(ball(r.uniform(.10, .17), "white", .12, 3), (-.36 + r.uniform(-.22, .20), -.16 + r.uniform(-.15, .1), .86 + r.uniform(-.06, .16)))
    s.put(ball(.07, "white", .15, 3), (-.80, -.2, .98)).put(ball(.05, "white", .15, 3), (-.62, -.2, 1.18))


@icon("p_Breath", turn=0, high=4)
def _(s):
    s.put(cloud([(0, 0, 0, .62), (-.42, .10, .20, .36), (.50, .08, .10, .40), (.10, .12, .46, .42), (.46, .14, .36, .30), (-.26, .12, .48, .30), (.36, .05, -.30, .36), (-.10, .05, -.40, .36)], "#eaf6ff", "#9cb4f0", .08))
    for k, x, r in ((-1, -.40, .25), (1, .24, .27)):
        s.put(ball(r, "#ff8fa0", .12, 4).fade("#ffc0c4", 2, .0, r), (x, -.44, -.12))
        s.put(tube([(k * .05 - .12, 0, .0), (-.0, -.02, -.065), (.12 + k * .05, 0, .0)], [.015, .032, .015], "#33265e", seg=10, smooth_path=4).round(), (x * .80 - .02, -.64, .24))
    s.put(tube([(math.cos(a) * .10, 0, math.sin(a) * .10) for a in [2 * math.pi * k / 20 for k in range(20)]], .055, "#f0607a", seg=12, closed=True).round(), (-.12, -.74, -.16)).put(ball(.09, "#5a1f3c", 0, 2), (-.12, -.70, -.16))
    for z0, z1, x1, w in ((-.20, -.28, -1.02, .085), (-.28, -.56, -.86, .075), (-.12, -.02, -.94, .07)):
        s.put(trail([(x1, -.8, z1), (x1 * .7, -.82, z1 * .8 + z0 * .2), (-.34, -.82, z0)][::-1], w, "#8fdcf5", .2))


@icon("p_Coal", turn=-18, high=20)
def _(s):
    rim = lambda v: Vector((v.x * (1 - .22 * max(0, v.z) * (v.x > 0)), v.y, v.z + (max(0, -v.x - .1) * .55 * max(0, v.z / .8))))
    s.put([lathe([(0, 0), (.42, 0), (.46, .05), (.60, .55), (.70, .80), (.66, .80), (.56, .55), (.40, .1), (0, .1)], "#5b6fa8", seg=48).round(45).fade("#8fa4dc", 2, .2, .8).bend(rim), lathe([(.455, .05), (.49, .08), (.48, .14)], "brass", seg=48), lathe([(.57, .42), (.605, .45), (.60, .50)], "brass", seg=48)], stuff="metal")
    s.put(tube([(.70, 0, .80), (.64, 0, 1.0), (.42, 0, 1.36), (0, 0, 1.50), (-.42, 0, 1.38), (-.70, 0, 1.16)], .045, "brass", seg=12, smooth_path=4).round())
    for k, (x, y, z, q) in enumerate(((0, 0, .86, .32), (-.34, -.20, .84, .25), (.34, -.14, .76, .26), (-.40, .22, .90, .25), (.30, .28, .80, .25), (.0, -.38, .78, .23))):
        s.put(lump(q, 20 + k, .95), (x, y, z), (0, 0, k * 40))
    s.put(flare(.50, .17, .1, 2), (-.12, -.10, 1.02)).put(flare(.36, .12, -.1, 4), (.32, .0, .92))


@icon("p_Basket", turn=-30, high=18)
def _(s):
    full_basket(s, 7, 3, .17, .20)
    r = random.Random(8)
    for k, (x, y, z) in enumerate(((0, 0, .60), (-.20, -.10, .48), (.20, -.06, .50), (.02, .18, .50), (-.34, .05, .34), (.36, .05, .34), (.06, -.22, .42))):
        s.put(gem(60 + k, .165), (x, y, z), (r.uniform(-25, 25), r.uniform(-25, 25), k * 50), stuff="ice")
    s.put(gem(80, .10), (.66, -.2, .48), (20, 20, 0), stuff="ice").put(gem(81, .085), (-.62, -.1, .56), (0, 40, 0), stuff="ice")


@icon("p_Net", turn=-14, high=6)
def _(s):
    landing_net(s, 4)


@icon("p_Updraft", turn=0, high=12)
def _(s):
    n = 64
    for w, off, c, c2 in ((.15, 0, "#ff6a2a", "#ffc23a"), (.10, 180, "#ffb02e", "#fff0a8")):
        pts, rad = [], []
        for k in range(n):
            t = k / (n - 1)
            a = math.radians(off + t * 900)
            q = .16 + .74 * t ** 1.1
            pts.append((math.cos(a) * q, math.sin(a) * q * .8, -1.0 + t * 1.8))
            rad.append(w * (.2 + .8 * math.sin(math.pi * min(.5, t * 1.6 + .04))) * (1 if t < .9 else (1.02 - t) / .12))
        s.put(tube(pts, rad, c, .30, seg=12).round().fade(c2, 2, -.6, .8))
    for k, (x, y, z, q) in enumerate(((-.42, -.60, .30, .20), (.52, -.50, -.08, .17), (.05, -.72, .78, .23), (-.10, -.45, -.55, .14))):
        s.put(gem(30 + k, q), (x, y, z), (30 * k, 20, 50 * k), stuff="ice")


def cracked(s, at=(0, 0, 0), size=1.0, turn=(0, 0, 0)):
    """A block of ice with burning cracks. The blow landed on the front edge."""
    s.put(cube_of_ice(), at, turn, size, stuff="ice")
    lines = [[(.18, -.50, .10), (.02, -.50, .24), (-.08, -.50, .16), (-.24, -.50, .40)], [(.18, -.50, .10), (.0, -.50, .0), (-.06, -.50, -.12), (-.26, -.50, -.16), (-.40, -.50, -.34)], [(.18, -.50, .10), (.22, -.50, -.10), (.10, -.50, -.24), (.14, -.50, -.43)], [(.18, -.50, .10), (.36, -.50, .0), (.50, -.36, .05)],
             [(.50, -.36, .05), (.50, -.20, -.06), (.50, -.10, .06), (.50, .12, -.02), (.50, .20, .12), (.50, .40, .14)], [(.50, -.20, -.06), (.50, -.16, -.24), (.50, .02, -.40)], [(.18, -.50, .10), (.26, -.50, .30), (.20, -.49, .50), (.24, -.30, .50), (.10, -.12, .50), (.16, .10, .50), (.04, .30, .50)], [(.10, -.12, .50), (-.12, -.10, .50), (-.22, .10, .50)]]
    for q in lines:
        n = len(q)
        w = [.034 * (1 - .7 * k / (n - 1)) for k in range(n)]
        s.put([tube(q, [v * 1.75 for v in w], "#ff6a1c", .9, seg=8).round(), tube([(x * 1.012, y * 1.012, z * 1.012) for x, y, z in q], w, "#fff0a0", 1, seg=8).round()], at, turn, size)
    s.put(plate(star(8, .17, .07), .06, "#fff6c0", 1, bevel=.01).move(.18, -.53, .10), at, turn, size)


@icon("p_Crackle", turn=-38, high=22)
def _(s):
    cracked(s)
    for k, (x, y, z, q) in enumerate(((.05, -.85, .42, .10), (.55, -.75, .30, .08), (-.35, -.80, .02, .07))):
        s.put(gem(40 + k, q), (x, y, z), (40 * k, 20, 20), stuff="ice")


def flying_mitt(s, at, tilt=0, size=1.0, side=1, streak="#ffd45a", **look):
    """A mitt on its way to the right, with streaks behind."""
    s.put(upright(side, **look), at, (0, 90 + tilt, 0), size, stuff="cloth")
    for z, n in ((.30, .50), (.0, .75), (-.30, .45)):
        a = matrix(at, (0, 90 + tilt, 0), size)
        s.put(trail([tuple(a @ Vector((z, 0, -.72 - n * (1 - k / 4)))) for k in range(5)], .07 * size, streak, .5))


@icon("p_Quick", turn=0, high=6)
def _(s):
    flying_mitt(s, (.28, -.35, -.46), -10, .92, -1)
    flying_mitt(s, (-.10, .35, .52), -18, .80, 1, "#ff9d4a", main="teal", patch="cream")


@icon("p_Boots", turn=-66, high=12)
def _(s):
    boots(s)
    for x, z, n in ((-.30, .22, .55), (.0, .58, .70), (-.30, .92, .50)):
        s.put(trail([(x, .55 + n * (1 - k / 4), z) for k in range(5)], .075, "#ffb84a", .5))


@icon("p_FlashBoil", turn=0, high=6)
def _(s):
    s.put(star_burst(1.02, 12, .66), (0, .2, .0), (0, 8, 0)).put(star_burst(.80, 12, .70, "#fff2a6", .3, .6), (0, .02, 0), (0, 20, 0))
    s.put(round_puff(True), (-.02, -.10, -.66), (0, 0, -12), 1.85).put(bolt(.82), (.66, -.95, -.48), (0, -10, 0))


@icon("p_FlashCool", turn=-12, high=8)
def _(s):
    stopwatch(s, share=.32)
    s.put(round_puff(True), (-.58, -.55, -1.10), (0, 0, -8), 1.15)


@icon("p_SteamHop", turn=-18, high=-6)
def _(s):
    s.put(big_coalby(), (0, 0, .08), (0, 5, 0), 1.12, hide=("basket",), pose={"mitt_l": dict(at=(1.10, -.15, 1.42), turn=(-62, 22, 0)), "mitt_r": dict(at=(-1.10, -.15, 1.42), turn=(-62, -22, 0)), "leg_l": (25, 0, 0), "leg_r": (-18, 0, 0)})
    s.put(cloud([(0, -.1, -.42, .48), (-.55, -.05, -.50, .38), (.55, -.05, -.50, .38), (-.95, 0, -.66, .25), (.95, 0, -.66, .25), (-.28, -.3, -.80, .34), (.30, -.3, -.80, .34)]))


def jar(s):
    """A preserving jar; one looks into it, like into the snow globe of the game."""
    r = .56
    g = lathe([(0, .02), (r * .9, .02), (r, .10), (r, .95), (r * .94, 1.06), (r * .78, 1.14), (r * .78, 1.24)], "#86ccf6", .45, seg=48).round(60).fade("#3f86d8", 2, .9, .1)
    bmesh.ops.reverse_faces(g.bm, faces=g.bm.faces)
    s.put(g)
    s.put([lathe([(r * .80, 1.14), (r * .92, 1.16), (r * .92, 1.23), (r * .80, 1.25)], "#d9f4ff", .3, seg=48).round(), lathe([(r * .86, 0), (r * 1.0, .0), (r * 1.06, .07), (r * 1.0, .13), (r * .9, .10)], "#d9f4ff", .3, seg=48).round()], stuff="shiny")
    s.put(lathe([(0, 1.12), (r * .72, 1.12), (r * .80, 1.46), (r * .74, 1.52), (0, 1.52)], "wood_light", seg=32).round(40).speckle(.06, 3))
    for a, z0, z1, w in ((-38, .22, .98, .035), (-27, .55, .98, .022)):
        x, y = math.sin(math.radians(a)) * r * 1.01, -math.cos(math.radians(a)) * r * 1.01
        s.put(tube([(x, y, z0), (x * 1.01, y * 1.01, (z0 + z1) / 2), (x, y, z1)], [w * .6, w, w * .6], "white", .8, seg=10, smooth_path=3).round())


@icon("p_HopCool", turn=-8, high=12)
def _(s):
    jar(s)
    s.put(cloud([(0, -.02, .46, .34), (-.22, .02, .36, .22), (.24, .0, .34, .22), (-.16, .0, .66, .22), (.16, .02, .70, .22), (0, .0, .86, .18), (.0, -.12, .28, .20)], "white", "#cdd8ff", .72))
    s.put(arrow3(.66, .54, "orange", .2, .16), (.46, -.62, -.06), (-6, 8, 0)).put(cloud([(-.50, -.3, 1.40, .15), (-.68, -.28, 1.54, .17), (-.50, -.3, 1.66, .13)]))


@icon("p_BigToot", turn=0, high=8, roll=14)
def _(s):
    s.put(kitchen_whistle(), (0, 0, 0), (0, 0, 0), (1.25, 1.25, 1), stuff="gold")
    s.put(waves((0, -.05, 1.15), 168, (.80, 1.08), 27, .080, "#fff3da", .45)).put(waves((0, -.05, 1.15), 12, (.80, 1.08), 27, .080, "#fff3da", .45))
    s.put(cloud([(.02, .1, 2.38, .22), (-.26, .12, 2.50, .22), (.26, .12, 2.50, .24), (0, .14, 2.70, .26)]))


@icon("p_Backdraft", turn=0, high=6)
def _(s):
    s.put(flare(2.1, .78, .04, 2), (.50, .25, -.50), (0, -48, 0))
    s.put(flare(1.2, .34, .10, 1), (.10, .35, -.62), (0, -66, 0)).put(flare(1.2, .34, -.10, 4), (.62, .35, -.06), (0, -30, 0))
    core = ball(.52, "#ffb52e", .65, 4).fade("#ff6a1c", 2, .1, -.5).fade("#ffe88a", 2, .15, .5)
    s.put(core, (.34, -.30, -.36))
    eyes_on(s, .17, -.80, -.32, .135, (.15, -.05), angry=-20)
    s.put(tube([(-.15, 0, .05), (0, -.03, -.03), (.15, 0, .05)], [.02, .035, .02], "#6a1a10", seg=10, smooth_path=4).round(), (.34, -.79, -.58))
    s.put([ball(.07, "#ffd84a", 1, 2).move(*p) for p in ((-.95, -.1, .15), (-.35, -.1, .92), (.02, 0, 1.02))])


@icon("p_BackCool", turn=0, high=24)
def _(s):
    lean = dict(turn=(0, 0, -38))
    pan = box(1.0, 1.1, .34, "#5b6fa8", bevel=.10, steps=3)
    pan = cut(pan, box(.84, 1.2, .40, "#33405f", bevel=.07, steps=2).move(0, -.12, .12))
    pan.smooth = 35
    s.put(pan, stuff="metal", **lean)
    s.put([tube([(0, .50, .02), (0, .85, .12), (0, 1.30, .20)], [.10, .075, .085], "#5b6fa8", seg=16, smooth_path=3).round(), tube([(0, 1.22, .19), (0, 1.75, .28)], [.11, .12], "red", seg=20).round(), ball(.14, "brass", 0, 3).move(0, 1.78, .285), lathe([(.10, 0), (.14, .03), (.14, .09), (.10, .12)], "brass", seg=20).turn(x=-80).move(0, 1.16, .18)], **lean)
    for k, (x, y, z, r) in enumerate(((-.22, -.28, .22, .25), (.22, -.22, .22, .26), (.0, .14, .24, .25), (.02, -.14, .50, .24), (-.28, .16, .18, .18), (.28, .20, .18, .18))):
        s.put(lump(r, 50 + k, 1.12), (x * .8 + y * .62, y * .8 - x * .62, z), (10 * k, 0, 60 * k))
    s.put(flare(.62, .20, .12, 2), (-.12, -.05, .66)).put(flare(.42, .14, -.15, 5), (.20, .0, .60)).put(flare(.34, .12, -.15, 5), (-.40, .02, .50))


@icon("p_PocketSun", turn=-8, high=4)
def _(s):
    s.put(sky.sun(), (0, .10, .54), (0, 6, 0), .64, **AWAKE)
    o = [(-.80, .42), (-.80, -.42), (-.70, -.62), (-.10, -1.02), (.10, -1.02), (.70, -.62), (.80, -.42), (.80, .42)]
    bulge = lambda v: Vector((v.x, v.y - .20 * max(0, 1 - (v.x / .9) ** 2) * (1 if v.y < 0 else 0), v.z))
    p = plate(o, .34, "#4a74d8", bevel=.09, steps=3).round(60).fade("#2f4fa8", 2, .0, -1.0)
    bmesh.ops.subdivide_edges(p.bm, edges=p.bm.edges[:], cuts=3, use_grid_fill=True)
    s.put(p.bend(bulge), (0, -.42, 0), stuff="cloth")
    s.put(box(1.72, .40, .28, "#5f8af0", bevel=.08, steps=3).bend(lambda v: bulge(v)), (0, -.42, .40), stuff="cloth")
    rim = [(-.66, .20), (-.66, -.38), (-.58, -.53), (-.06, -.88), (.06, -.88), (.58, -.53), (.66, -.38), (.66, .20)]
    for (a, b), (c, d) in zip(rim, rim[1:]):
        n = max(1, round(math.hypot(c - a, d - b) / .17))
        for k in range(n):
            u, w = (k + .18) / n, (k + .82) / n
            q = [bulge(Vector((a + (c - a) * t, -.17, b + (d - b) * t))) + Vector((0, -.435, 0)) for t in (u, w)]
            s.put(tube(q, .026, "#ffd45a", .15, seg=8).round())
    for k in range(9):
        q = [bulge(Vector((-.72 + .18 * (k + t), -.20, .40))) + Vector((0, -.435, 0)) for t in (.05, .70)]
        s.put(tube(q, .026, "#ffd45a", .15, seg=8).round())
    for x in (-.76, .76):
        s.put(lathe([(.075, 0), (.06, .04), (0, .05)], "brass", seg=20).turn(x=90), (x, -.66, .40), stuff="gold")


@icon("p_SecondHelping", turn=0, high=10)
def _(s):
    dish = [lathe([(0, -.02), (.62, -.02), (.72, .05), (1.02, .13), (1.06, .17), (1.02, .20), (.70, .12), (.60, .05), (0, .05)], "#f4f1ff", .06, seg=72).round(60)]
    dish[0].paint("#4fa3f0", .06, where=lambda c, n: math.hypot(c.x, c.y) > .99).paint("#8fc8f8", .06, where=lambda c, n: .60 < math.hypot(c.x, c.y) < .72)
    s.put([d.turn(x=90) for d in dish], (0, .30, -.02), stuff="shiny")
    s.put(sky.sun(), (0, -.05, -.02), (0, 8, 0), .56, **AWAKE)
    fork = [tube([(0, 0, -.95), (0, 0, -.35), (0, 0, .10)], [.085, .055, .050], "#dfe8f6", seg=14, smooth_path=3).round(), ball(.20, "#dfe8f6", 0, 3).scale(.95, .35, 1.0).move(0, 0, .28)] + [tube([(x, 0, .30), (x * 1.15, 0, .72)], [.048, .036], "#dfe8f6", seg=10).round() for x in (-.14, 0, .14)]
    spoon = [tube([(0, 0, -.95), (0, 0, -.35), (0, 0, .25)], [.085, .055, .050], "#dfe8f6", seg=14, smooth_path=3).round(), ball(.25, "#dfe8f6", 0, 4).scale(.86, .30, 1.25).move(0, 0, .50)]
    s.put(fork, (-1.30, .1, .0), stuff="metal").put(spoon, (1.30, .1, .0), stuff="metal")


def carton():
    """A striped paper bag, wider at the top."""
    out = []
    for side in range(4):
        for k in range(6):
            x0, x1 = -1 + k / 3, -1 + (k + 1) / 3
            lo, hi = .36, .52
            q = [(x0 * lo, 0), (x1 * lo, 0), (x1 * hi, 1.0), ((x0 + x1) / 2 * hi, 1.09), (x0 * hi, 1.0)]
            p = plate(q, .03, "red" if k % 2 == 0 else "#fff6e4").bend(lambda v: Vector((v.x, v.y - lo - (hi - lo) * v.z, v.z)))
            out.append(p.turn(z=side * 90))
    return out


@icon("p_Popcorn", turn=-26, high=16)
def _(s):
    s.put(carton())
    for k, (x, y, z) in enumerate(((-.30, -.30, 1.06), (.0, -.36, 1.08), (.32, -.30, 1.06), (-.36, .0, 1.10), (.36, .0, 1.10), (0, 0, 1.22), (-.2, .25, 1.18), (.22, .25, 1.18), (-.18, -.14, 1.30), (.18, -.10, 1.32), (.0, .1, 1.44))):
        s.put(popcorn(.205, k), (x, y, z), (0, 0, 50 * k))
    s.put(popcorn(.19, 30), (-.72, -.30, 1.52)).put(popcorn(.21, 31), (.62, -.40, 1.72)).put(popcorn(.15, 32), (-.18, -.3, 1.98))


@icon("p_BellyFlop", turn=0, high=2)
def _(s):
    s.put(star_burst(2.0, 14, .72, "#ffcf33", 0, .3), (0, 1.15, -.40), (0, 0, 0)).put(star_burst(1.52, 14, .72, "#fff2a6", 0, .5), (0, 1.0, -.36), (0, 13, 0))
    s.put(big_coalby(), (-.06, -.2, -1.12), (20, 8, 0), 1.22, hide=("basket",), pose={"mitt_l": dict(at=(1.22, -.10, 1.10), turn=(-80, 52, 0)), "mitt_r": dict(at=(-1.22, -.10, 1.10), turn=(-80, -52, 0)), "leg_l": (12, -36, 0), "leg_r": (12, 36, 0)})
    for k, (x, z, q) in enumerate(((-1.55, -1.20, .30), (1.50, -1.28, .32), (-.85, -1.62, .24), (.80, -1.66, .22), (-2.0, -.55, .20), (2.02, -.62, .19))):
        s.put(gem(70 + k, q), (x, -.6, z), (30 * k, 20, 40 * k), stuff="ice")


@icon("p_HeatWave", turn=0, high=10)
def _(s):
    s.put(cube_of_ice(.86), (0, .10, -.60), (0, 0, -34), stuff="ice")
    for k, (x, h, c) in enumerate(((-.60, 1.5, "#ff8a1f"), (0, 1.9, "#ff5a1f"), (.60, 1.5, "#ff8a1f"))):
        pts = [(x + .15 * math.sin(q * .95 + 0.3), -.62 - .02 * k, -.88 + h * q / 11) for q in range(12)]
        s.put(tube(pts, [.05, .10, .125, .135, .14, .14, .135, .125, .11, .09, .065, .03], c, .55, seg=14, smooth_path=2).round().fade("#ffd84a", 2, -.2, -.88 + h))


@icon("p_Browning", turn=-18, high=10)
def _(s):
    s.put(toast(.86))
    eyes_on(s, .17, -.16, .52, .10, (0, 0), angry=-6)
    s.put(tube([(-.13, 0, .03), (0, -.02, -.02), (.13, 0, .05)], [.015, .028, .015], "#2a1512", seg=10, smooth_path=4).round(), (0, -.165, .30))
    for k in (-1, 1):
        s.put(ball(.055, "#e2603a", .2, 2).scale(1.2, .3, .8), (k * .30, -.165, .38))
    s.put(steam(-.22, 1.04, .42, .06)).put(steam(.16, 1.06, .52, .07, -1))
    for x in (-.40, .40):
        s.put(flare(.40, .13, x * .3, 2), (x, -.20, -.06))


@icon("p_Crumbs", turn=-16, high=10)
def _(s):
    s.put(toast(.08, True), turn=(0, -8, 0))
    r = random.Random(4)
    for k, (x, z, q) in enumerate(((.62, .88, .10), (.78, 1.06, .07), (.50, 1.16, .08), (.80, .66, .06), (.30, 1.28, .055), (.95, .86, .05), (.68, 1.24, .045), (-.50, -.10, .07), (.52, .10, .06), (-.62, .12, .045))):
        s.put(hull([Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1))).normalized() * q for _ in range(12)], ("#c0702e", "#ffd98e", "#e09a4a")[k % 3], .05).bevel(q * .12, 1, 20).round(40), (x, -.20, z))


@icon("p_Saucers", turn=0, high=26)
def _(s):
    for k, (c, d, x) in enumerate((("#58b8f0", "#ffffff", .05), ("#ff8fa8", "#fff6e4", -.07), ("#4fcf9d", "#fff6e4", .06), ("#ffc145", "#ffffff", -.02))):
        p = lathe([(0, 0), (.42, 0), (.48, .03), (.86, .16), (1.0, .24), (1.02, .28), (.98, .30), (.84, .23), (.46, .10), (0, .10)], d, .04, seg=72).round(50)
        p.paint(c, .04, where=lambda q, n: math.hypot(q.x, q.y) > .90 or (n.z > 0 and .50 < math.hypot(q.x, q.y) < .84) or n.z < -.2)
        s.put(p, (x, 0, k * .24), stuff="shiny")
    top = 3 * .24 + .10
    cup = lathe([(0, .04), (.20, .04), (.24, .0), (.27, .04), (.42, .20), (.50, .46), (.52, .62), (.48, .62), (.44, .42), (.3, .2), (0, .16)], "#fff8ea", .05, seg=56).round(50).paint("#ff8fa8", .05, where=lambda c, n: c.z > .55)
    s.put(cup, (-.02, 0, top), stuff="shiny")
    s.put(tube([(.46, 0, .48), (.70, 0, .52), (.76, 0, .34), (.60, 0, .18), (.40, 0, .20)], .05, "#fff8ea", .05, seg=14, smooth_path=5).round(), (-.02, 0, top), stuff="shiny")
    s.put([plate(heart(.13), .04, "red", .05, bevel=.01).move(-.02, -.50, top + .36)])


@icon("p_Espresso", turn=-18, high=26)
def _(s):
    s.put(lathe([(0, 0), (.50, 0), (.90, .12), (1.0, .18), (.97, .22), (.50, .09), (0, .09)], "#e5484d", .02, seg=64).round(50), stuff="shiny")
    cup = lathe([(0, .10), (.28, .10), (.31, .06), (.34, .12), (.52, .34), (.60, .70), (.62, .90), (.57, .92), (.53, .80), (0, .80)], "#fff8ea", .04, seg=64).round(50).paint("#e5484d", .04, where=lambda c, n: math.hypot(c.x, c.y) > .565 and .74 < c.z < .86)
    s.put(cup, stuff="shiny")
    s.put(lathe([(.565, .815), (.50, .825), (0, .825)], "#6a3418", .05, seg=64).round().paint("#d8924a", .1, where=lambda c, n: math.hypot(c.x, c.y) > .50))
    s.put(plate(heart(.26), .03, "#f0c88a", .15, bevel=.01).turn(x=-90), (0, -.0, .835), (0, 0, 14))
    s.put(tube([(.56, 0, .74), (.84, 0, .78), (.92, 0, .56), (.74, 0, .36), (.48, 0, .34)], .065, "#fff8ea", .04, seg=14, smooth_path=5).round(), stuff="shiny")
    for x, side, h in ((-.18, 1, .80), (.16, -1, .95)):
        s.put(steam(x, .95, h, .085, side))
    for x, y, t in ((-.70, -.72, 30), (-.36, -.92, -30)):
        s.put([ball(.17, "#5a2f1c", 0, 3).scale(.78, 1.12, .62), tube([(.0, -.18, .075), (.035, -.06, .115), (-.035, .06, .115), (0, .18, .075)], .020, "#2a1410", seg=8, smooth_path=3).round()], (x, y, .16), (20, 0, t), stuff="shiny")


@icon("p_SecondLid", turn=-20, high=18)
def _(s):
    s.put(helpers.picnic(), pose={"lid_l2": (0, -98, 0), "lid_r2": (0, 98, 0)}, hide=("leg_0", "leg_1", "leg_2", "leg_3"))
    for k, (x, y, z, q, a) in enumerate(((-.26, -.04, .56, .62, -20), (.26, -.04, .56, .62, 10), (0, -.10, .82, .70, -5))):
        s.put(round_puff(k == 2), (x, y, z), (0, x * 30, a), q)


@icon("p_Marching", turn=0, high=20)
def _(s):
    s.put(lathe([(.74, -.36), (.78, -.30), (.78, .30), (.74, .36)], "red", seg=64).round(40))
    for z in (-.36, .36):
        s.put(lathe([(.74, z - .08), (.84, z - .07), (.86, z), (.84, z + .07), (.74, z + .08)], "sun", .05, seg=64).round(60), stuff="shiny")
    s.put(lathe([(.76, .40), (.70, .43), (0, .44)], "#fff8ea", .06, seg=64).round(50))
    for k in range(10):
        a, b = math.radians(36 * k), math.radians(36 * k + 18)
        p = lambda q, z, r=.80: (math.sin(q) * r, -math.cos(q) * r, z)
        s.put([tube([p(a, .28), p(b, -.28)], .028, "#fff6e2", .1, seg=8).round(), tube([p(b, -.28), p(b + b - a, .28)], .028, "#fff6e2", .1, seg=8).round()])
    for k in (-1, 1):
        s.put([tube([(0, 0, 0), (0, 0, 1.15)], [.048, .062], "wood_light", seg=14).round(), ball(.105, "wood_light", 0, 3).scale(1, 1, 1.25)], (k * -.14, -.22, .56), (-22, k * 50, 0))
    s.put(note(.58, "#5a3fd0"), (-.30, .10, 1.28), (0, -10, 0)).put(note(.42, "#ff6a3a"), (.28, .15, 1.50), (0, 12, 0))


@icon("p_Thermos", turn=0, high=14, roll=-12)
def _(s):
    s.put(lathe([(0, 0), (.40, 0), (.45, .06), (.45, .22)], "#3a4468", seg=48).round(45), stuff="metal")
    body = lathe([(.445, .20)] + [(.445, .22 + .035 * k) for k in range(30)] + [(.40, 1.30), (.32, 1.38)], "red", seg=64).round(60)
    for f in body.bm.faces:                                              # tartan
        c = f.calc_center_median()
        a, z = math.degrees(math.atan2(c.x, -c.y)) % 45, c.z % .28
        k = (a < 14) + (z < .09)
        col = "red" if k == 0 else mix("red", "#26355f", .55) if k == 1 else "#26355f"
        col = "#ffd45a" if abs(a - 28) < 3 or abs(z - .185) < .018 else col
        for l in f.loops:
            l[body.col] = (*rgb(col), 0)
    s.put(body)
    s.put(lathe([(.45, .18), (.475, .20), (.475, .25), (.45, .27)], "#dfe8f6", seg=48).round(), stuff="metal").put(lathe([(.36, 1.34), (.38, 1.36), (.38, 1.44), (.34, 1.46)], "#dfe8f6", seg=48).round(), stuff="metal")
    s.put(lathe([(.36, 1.44), (.38, 1.46), (.36, 1.86), (.33, 1.92), (.0, 1.94)], "#fff0d2", seg=48).round(50).fade("#e6cfa6", 2, 1.7, 1.44), stuff="shiny")
    s.put(tube([(.43, 0, 1.12), (.72, 0, 1.08), (.76, 0, .70), (.70, 0, .40), (.43, 0, .36)], .065, "#3a4468", seg=14, smooth_path=5).round(), stuff="metal")
    cup = lathe([(0, 0), (.24, 0), (.30, .05), (.36, .42), (.32, .43), (.28, .34), (0, .34)], "#fff0d2", seg=48).round(50).paint("#8a4a24", where=lambda c, n: n.z > .8 and c.z > .2)
    s.put(cup, (-.78, -.30, -.04), (0, 12, 0), stuff="shiny")
    s.put(steam(-.72, .48, .62, .075)).put(steam(-.52, .46, .42, .055, -1))


def little_house(roof="red"):
    """A cottage with a heart on its door."""
    out = [box(1.0, .86, .72, "#fff0d2", bevel=.04, base=True), plate([(-.50, .70), (.50, .70), (0, 1.24)], .84, "#fff0d2")]
    for k in (-1, 1):
        out.append(box(.88, 1.10, .14, roof, bevel=.05, steps=3).fade(shade(roof, -.25), 0, k * -.1, k * -.44).turn(y=k * 46).move(k * .32, 0, 1.02))
    out += [box(.22, .22, .46, "brick", bevel=.03).move(.30, .16, 1.30), box(.28, .28, .10, "#fff0d2", bevel=.03).move(.30, .16, 1.54)]
    out += [box(.34, .06, .50, "teal", bevel=.03, base=True).move(-.16, -.44, 0), plate(heart(.085), .05, "sun", .3, bevel=.01).move(-.16, -.48, .30)]
    out += [box(.24, .05, .24, "flame", .9, bevel=.02).move(.24, -.43, .36), box(.30, .05, .05, "wood", bevel=.01).move(.24, -.455, .22), box(.035, .04, .24, "wood").move(.24, -.46, .36), box(.24, .04, .035, "wood").move(.24, -.46, .36)]
    return out


@icon("p_Homeward", turn=-24, high=14)
def _(s):
    s.put(little_house())
    pts = [(-1.06, -.75, .05), (-1.16, -.72, .72), (-1.02, -.68, 1.34), (-.66, -.62, 1.68), (-.30, -.58, 1.46)]
    s.put(tube(pts, [.06, .09, .115, .13, .13], "#ffc93c", .35, seg=14, smooth_path=6).round())
    s.put(plate([(-.30, 0), (.30, 0), (0, -.44)], .20, "#ffc93c", .35, bevel=.05, steps=2), (-.27, -.57, 1.52), (0, -40, 0))


@icon("p_BigKettle", turn=0, high=14)
def _(s):
    k = works.kettle()
    body = next(n for n in k.nodes if n.name == "body")
    body.shapes = [x for x in body.shapes if max(v.co.z for v in x.bm.verts) > 1.5]
    fat = lambda v: Vector((v.x * 1.22, v.y * 1.22, v.z))
    for x in body.shapes:
        x.bend(fat)
    s.put(k, hide=("fire", "hopper", "spout"), pose={"lid": dict(at=(.10, 0, 3.86), turn=(0, 10, 0), size=1.1), "needle": dict(at=(0, -1.395 * 1.22, 2.17))})
    s.put(next(n for n in works.kettle().nodes if n.name == "spout").shapes, (-1.42, 0, 2.02))
    for i in range(9):
        a = i * 2.4
        d = 0 if i == 0 else .62
        s.put(gem(90 + i, .46), (math.cos(a) * d, math.sin(a) * d, 3.35 + (.25 if i == 0 else 0)), (40 * i, 20, 50 * i), stuff="ice")
    s.put(arrow3(1.35, 1.1, "leaf", .15, .34), (1.45, -1.5, 1.35), (0, 6, 0))


@icon("p_Whistling", turn=0, high=8, roll=8)
def _(s):
    k = works.kettle()
    body = next(n for n in k.nodes if n.name == "body")
    body.shapes = [x for x in body.shapes if max(v.co.z for v in x.bm.verts) > 1.5]
    s.put(k, hide=("fire", "hopper"), pose={"lid": dict(at=(.05, 0, 3.30), turn=(0, 9, 0))})
    tip = Vector((-2.15, 0, 3.22))
    s.put(cloud([(*(tip + Vector(p[:3])), p[3]) for p in ((-.12, 0, .30, .30), (-.50, .05, .62, .40), (-.10, .1, .85, .42), (-.60, 0, 1.10, .46), (.05, .05, 1.30, .38), (-.30, 0, 1.52, .42))]))
    s.put(note(1.15, "#5a3fd0"), (.95, -.2, 4.15), (0, 14, 0)).put(note(.85, "#1fa7a0"), (1.75, -.2, 3.35), (0, 20, 0))


@icon("p_BellowsPull", turn=-58, high=16, roll=0)
def _(s):
    s.put(hand_bellows(1.7, folds=5), turn=(-90, 0, 0))
    for k, (x, y, z, q) in enumerate(((.10, -2.05, .22, .20), (.42, -2.42, -.12, .25), (-.35, -2.50, .30, .22), (.0, -2.30, -.50, .16))):
        s.put(gem(110 + k, q), (x, y, z), (30 * k, 10, 40), stuff="ice")


@icon("p_BellowsCool", turn=0, high=14)
def _(s):
    s.put([lathe([(0, 0), (.62, 0), (.68, .05), (.68, .34), (.62, .42), (.34, .74), (.20, .84), (.14, .96)], "teal", seg=56).round(45), lathe([(.67, .10), (.70, .14), (.70, .22), (.67, .26)], "sun", .05, seg=56), lathe([(.14, .92), (.20, .94), (.20, 1.04), (.13, 1.08)], "brass", seg=40)], stuff="shiny")
    s.put(tube([(0, 0, 1.0), (-.10, 0, 1.30), (-.50, 0, 1.66), (-.98, 0, 1.78)], [.13, .10, .065, .045], "brass", seg=16, smooth_path=5).round(), stuff="shiny")
    s.put(tube([(.42, 0, .66), (.80, 0, .92), (1.02, 0, .62), (.92, 0, .24), (.64, 0, .14)], .065, "teal_dark", seg=14, smooth_path=5).round(), stuff="shiny")
    drop = lathe([(0, -.22), (.12, -.18), (.17, -.06), (.14, .07), (.06, .20), (0, .30)], "#ffb52e", .25, seg=32).round()
    s.put(drop, (-1.06, -.05, 1.38), size=1.15, stuff="shiny")
    s.put(gear(.52, 9, "#b9c9ea", .18), (-.78, -.15, .46), (0, 8, 0), stuff="metal")
    s.put(plate(heart(.20), .06, "cream", .1, bevel=.015), (.04, -.70, .24), (0, 0, 0))


@icon("p_BellowsAuto", turn=-26, high=6, roll=0)
def _(s):
    s.put(hand_bellows(.9, face=True), turn=(0, 164, 0))
    s.put(cloud([(-.46, -.02, 1.72, .22), (-.74, .0, 1.86, .26), (-.30, .02, 1.98, .25), (-.60, .02, 2.14, .28), (-.92, .04, 2.08, .17)]))


@icon("bellows", "p_Bellows", turn=-58, high=16, roll=0)
def _(s):
    s.put(hand_bellows(1.15), turn=(0, 0, 0))


@icon("p_Clockwork", turn=-10, high=10)
def _(s):
    water = lathe([(.42, -.3), (.30, .2), (.26, .8), (.34, 1.2), (.2, 1.4), (0, 1.4)], "#5cc4f5", .2, seg=28).round().fade("#f2fcff", 2, .2, 1.2)
    s.put(water, (.0, .35, .2), stuff="shiny")
    s.put(cloud([(0, .3, 1.72, .36), (-.42, .28, 1.56, .29), (.42, .28, 1.58, .30), (-.18, .2, 1.98, .26), (.22, .22, 2.0, .28), (-.74, .3, 1.30, .18), (.74, .3, 1.32, .19)]))
    s.put(gear(.86, 11, "brass", .26), (-.18, -.05, .14), (0, 6, 0), stuff="shiny").put(gear(.50, 8, "#d9794a", .24), (.86, -.15, -.30), (0, 10, 0), stuff="shiny")
    s.put([ball(.22, "red", 0, 3).scale(1, .5, 1)], (-.18, -.22, .14), stuff="shiny")


def glitter(s, *spots):
    for x, y, z, r in spots:
        s.put(sparkle(r, "#fffbe6"), (x, y, z))


@icon("p_EndlessSummer", turn=0, high=4)
def _(s):
    s.put(star_burst(1.0, 16, .78, "#fff0b0", 0, .1), (0, .42, 0), (0, 11, 0), 1.60, stuff="gold")
    rays = [x for x in gilded([plate(star(16, 1.0, .72), .34, "#ffc531", bevel=.05, steps=2)])]
    s.put(rays, (0, .20, 0), (0, 0, 0), 1.42, stuff="gold")
    face = lathe([(0, -.2), (.86, -.2), (.97, -.08), (1.0, .05), (.94, .20), (.72, .36), (.40, .44), (0, .47)], "#ffc938", .12, seg=64).round().turn(x=90)
    s.put(face, stuff="gold")
    for k in (-1, 1):                                                    # sunglasses
        o = [(-.36, .20), (.36, .22), (.38, .02), (.22, -.24), (-.10, -.26), (-.34, -.08)]
        s.put(plate([(x * -k, z) for x, z in (o if k < 0 else o[::-1])][::-1], .12, "#2b2350", bevel=.05, steps=3).round(50), (k * .42, -.50, .18), (0, 0, k * 14), stuff="shiny")
        s.put(tube([(k * .42 - .16, 0, .06), (k * .42 + .02, 0, .26)], .035, "#8fa6ff", .5, seg=8).round(), (0, -.585, .10))
    s.put(tube([(-.14, 0, 0), (0, -.02, .05), (.14, 0, 0)], .05, "#2b2350", seg=10, smooth_path=3).round(), (0, -.54, .24))
    s.put(tube([(-.36, .05, .08), (-.18, -.02, -.10), (0, -.04, -.15), (.18, -.02, -.10), (.36, .05, .08)], [.03, .05, .055, .05, .03], "#8a3a10", seg=12, smooth_path=4).round(), (0, -.47, -.34))
    glitter(s, (-1.18, -.6, 1.12, .34), (1.22, -.6, -.98, .28), (1.14, -.6, 1.18, .18))


@icon("p_NeverNap", turn=-10, high=8)
def _(s):
    s.put(gilded(alarm_clock(True)[:1]), stuff="gold").put(alarm_clock(True)[1]).put(alarm_clock(True)[2:], stuff="gold")
    eyes_on(s, .28, -.20, .12, .235, (0, 0))
    s.put(lathe([(1, -.02), (.0, .06)], "#7a1f22", .1, seg=32).turn(x=90).scale(.17, .3, .20), (0, -.18, -.36))
    glitter(s, (-1.10, -.5, 1.22, .32), (1.16, -.5, .10, .24), (1.02, -.5, 1.42, .18))


@icon("p_Hurricane", turn=0, high=12)
def _(s):
    for k in range(7):
        t = k / 6
        r = .20 + .86 * t ** 1.15
        x = .16 * math.sin(t * 4.2)
        n = 40
        ring = [(math.cos(a) * r * (1 + .04 * math.sin(3 * a)), math.sin(a) * r * .62, .05 * math.sin(a + k)) for a in [2 * math.pi * (q / n) + k for q in range(n)]]
        band = tube(ring, .105 + .055 * t, "brass", seg=14, closed=True).round()
        s.put(gilded([band.scale(1, 1, 1)]), (x, 0, -1.0 + t * 1.75), (0, 6 - 12 * (k % 2), 0), stuff="gold")
    eyes_on(s, .25, -.80, .38, .18, (0, 0), angry=-14)
    s.put(tube([(-.20, 0, .05), (0, -.05, -.04), (.20, 0, .05)], [.03, .05, .03], "#8a3a10", seg=10, smooth_path=4).round(), (.0, -.80, .04))
    glitter(s, (-.98, -.5, -.30, .30), (.92, -.5, -.62, .24), (-.72, -.5, -.96, .17))


@icon("p_GoldenMitts", turn=0, high=8)
def _(s):
    look = dict(main="red", trim="cream", patch="cream")
    s.put(gilded(upright(-1, **look)), (.52, .18, .0), (0, 24, 0), stuff="gold").put(gilded(upright(1, **look)), (-.52, -.18, .0), (0, -24, 0), stuff="gold")
    glitter(s, (-.98, -.8, .86, .30), (1.02, -.8, .80, .24), (.62, -.8, -.62, .20))


# ---- pictures: keepsakes and neighbours ----------------------------------------------------------------------------------

# turn around Z, how far from above, lean
KEEPS = dict(snow_globe=(-10, 10, 0), skate=(-34, 10, 0), bell=(-10, 10, 8), horseshoe=(-10, 8, 0), duck=(-34, 12, 0), watch=(-10, 8, 0), spoon=(-14, 8, 34), teapot=(-14, 16, 0), soldier=(-14, 8, 0), kite=(-12, 6, 22), music_box=(-26, 18, 0), jam=(-14, 12, 0), marble=(-14, 14, 0),
             gnome=(-14, 8, 0), harmonica=(-14, 20, -24), sock=(-20, 8, 0), lantern=(-14, 10, 0), whisk=(-14, 8, 34))
for _k, (_t, _h, _r) in KEEPS.items():
    def _fill(s, k=_k):
        m = getattr(keepsakes, k)()
        if k == "snow_globe":                                            # its own light: no lamp reaches what is under the glass
            for q in m.nodes[0].shapes:
                if min(v.co.z for v in q.bm.verts) > .11:
                    for f in q.bm.faces:
                        for l in f.loops:
                            l[q.col] = (*l[q.col][:3], max(.62, l[q.col][3]))
        s.put(m, stuff="shiny" if k in ("marble", "teapot", "bell", "watch") else "toy")
    icon("k_" + _k, turn=_t, high=_h, roll=_r)(_fill)


def portrait(s, name, up=0.0):
    """The head of a neighbour, looking at us. up: where the neck ends."""
    m = getattr(neighbours, name)()
    hide = [n.name for n in m.nodes if n.name in ("prop", "arm_l", "arm_r", "leg_l", "leg_r", "tail", "ring", "scarf", "cheese", "wheels_front", "wheels_back")]
    i = next(i for i, n in enumerate(m.nodes) if n.name == "head")
    neck = m.matrix(i).translation.z
    s.put(m, hide=hide, pose=dict(head=(0, 0, 0), body=(0, 0, 0)), cut=neck - .04 + up)


for _k, _t in dict(badger=-20, hen=-24, goose=-40, hedgehog=-24, fox=-24, mole=-18, frog=-14, goat=-24, rabbit=-16, bear=-18, mouse=-18, owl=-16, pig=-16, raccoon=-20, duck=-26, cat=-18).items():
    icon("n_" + _k, turn=_t, high=8)(lambda s, k=_k: portrait(s, k, .20 if k == "goose" else 0))


@icon("neighbour", turn=-14, high=10)
def _(s):
    portrait(s, "rabbit")
    r = random.Random(6)
    for k in range(9):                                                   # up to the chin in ice
        a = math.radians(40 * k + 10)
        s.put(gem(200 + k, r.uniform(.15, .20)), (math.sin(a) * .30, -math.cos(a) * .28, .585 + r.uniform(-.03, .05)), (r.uniform(-30, 30), r.uniform(-30, 30), 40 * k), stuff="ice")


# ---- pictures: badges --------------------------------------------------------------------------------------------------

def embroidered(s, cloth, rim):
    """The round base of a badge: cloth, a fat stitched rim, and a dashed seam."""
    s.put(lathe([(0, -.10), (.94, -.10), (.96, 0), (.90, .04), (.60, .075), (0, .09)], cloth, seg=72).round().turn(x=90), stuff="cloth")
    s.put(tube([(math.cos(a), -.03, math.sin(a)) for a in [2 * math.pi * k / 72 for k in range(72)]], .135, rim, seg=16, closed=True).round())
    n = 60
    for k in range(n):                                                   # thread wound around the rim
        a = 2 * math.pi * k / n
        p = [(1 + math.cos(b) * .138, math.sin(b) * .138) for b in [math.radians(200 - 36 * q) for q in range(7)]]
        s.put(tube([(r * math.cos(a + i * .011), -.03 - y, r * math.sin(a + i * .011)) for i, (r, y) in enumerate(p)], .026, shade(rim, .22 if k % 2 else .10), seg=6).round())
    for k in range(26):
        a, b = 2 * math.pi * k / 26, 2 * math.pi * (k + .58) / 26
        s.put(tube([(math.cos(q) * .795, -.085, math.sin(q) * .795) for q in (a, (a + b) / 2, b)], .020, shade(cloth, .55), .05, seg=6).round())


def felt(outline, color, thick=.12, at=(0, 0), lift=.0, glow=.06, bevel=.035):
    """A piece of padded felt sewn onto a badge."""
    return plate(outline, thick, color, glow, bevel=bevel, steps=3).round(60).move(at[0], -.12 - thick / 2 - lift, at[1])


def badge(name, cloth, rim):
    """Registers the picture of one badge; the function adds what is on it."""
    def keep(fn):
        def whole(s):
            embroidered(s, cloth, rim)
            fn(s)
        icon("b_" + name, turn=-8, high=8)(whole)
        return fn
    return keep


@badge("crack", "#3f6fd8", "#ffc145")
def _(s):
    cracked(s, (.0, -.46, -.02), .78, (18, 0, -38))


@badge("puff", "#1fa5a0", "#fff3da")
def _(s):
    s.put(round_puff(True), (0, -.36, -.55), (0, 0, -6), 1.62)


@badge("seed", "#7a3e9c", "#8fd14a")
def _(s):
    s.put(sunseed(), (0, -.34, -.62), (0, 0, 0), 1.06)


@badge("top", "#55b7f2", "#4fa53c")
def _(s):
    s.put(tube([(-.10, -.22, -.90), (.06, -.24, -.45), (-.02, -.26, .0), (0, -.28, .16)], [.12, .11, .10, .09], "leaf", seg=14, smooth_path=4).round())
    for k in (-1, 1):
        s.put(ball(.30, "leaf_light", .05, 3).bend(lambda v: Vector((v.x + .28, v.y * .35, v.z * .55 * (1.2 - abs(v.x) * 1.6)))).turn(y=-24).scale(k, 1, 1), (k * .04, -.28, -.34))
    s.put(stalk.bud(), (0, -.40, .10), size=.36, stuff="paper")
    s.put(cloud([(-.62, -.30, -.30, .18), (-.40, -.34, -.36, .22), (-.80, -.26, -.40, .13), (.56, -.30, -.58, .19), (.36, -.34, -.64, .17), (.76, -.26, -.66, .12)]))


@badge("glide", "#4a6fe0", "#fff3da")
def _(s):
    s.put(stalk.dandelion(), (-.26, -.42, -.62), (0, 20, 0), .66, stuff="paper")
    for x, z, n in ((-.62, .10, .34), (-.52, -.14, .26)):                # the wind
        s.put(trail([(x + n * k / 4, -.24, z + .03 * math.sin(k)) for k in range(5)], .050, "#cfe6ff", .3))
    s.put(cloud([(.40, -.28, -.46, .15), (.58, -.26, -.50, .11), (.22, -.26, -.50, .11)]))


@badge("hugs", "#ff8fa8", "#e5484d")
def _(s):
    s.put(felt(heart(.50, 40), "#e5303c", .26, (0, .12), bevel=.09))
    for k in (-1, 1):
        s.put(upright(k), (k * .52, -.56, -.36), (0, -k * 42, 0), .52, stuff="cloth")


@badge("toots", "#e5484d", "#ffc145")
def _(s):
    s.put(kitchen_whistle(), (.0, -.44, -.66), (0, 0, 0), .58, stuff="gold")
    s.put(waves((0, -.34, -.08), 180, (.46, .66), 34, .045)).put(waves((0, -.34, -.08), 0, (.46, .66), 34, .045))


@badge("frozen", "#2c4fb0", "#bfeaff")
def _(s):
    for k in range(6):
        arm = [tube([(0, 0, 0), (0, 0, .68)], .062, "#f1fbff", .3, seg=10).round(), ball(.062, "#f1fbff", .3, 2).move(0, 0, .68)]
        for z, w in ((.28, .20), (.47, .17)):
            for q in (-1, 1):
                arm += [tube([(0, 0, z), (q * w, 0, z + w * .8)], .046, "#f1fbff", .3, seg=10).round(), ball(.046, "#f1fbff", .3, 2).move(q * w, 0, z + w * .8)]
        s.put(arm, (0, -.22, 0), (0, 60 * k, 0))
    s.put(ball(.21, "#bfeaff", .3, 3).scale(1, .6, 1), (0, -.26, 0))
    for k in (-1, 1):
        s.put(ball(.034, "pupil", 0, 2), (k * .075, -.385, .03))
    s.put(tube([(-.05, 0, -.02), (0, 0, .012), (.05, 0, -.02)], .016, "pupil", seg=6, smooth_path=2).round(), (0, -.39, -.06))


@badge("blast", "#4a2f73", "#ff8a3c")
def _(s):
    s.put(felt(star(12, .72, .46), "#ff5a2a", .10, glow=.25)).put(felt(star(12, .54, .34, 75), "#ffc22e", .12, lift=.08, glow=.4)).put(felt(star(10, .33, .20), "#fff4c0", .12, lift=.18, glow=.6))
    for k, (x, z, q) in enumerate(((-.56, .46, .16), (.58, .40, .18), (.50, -.50, .15), (-.54, -.44, .17), (.0, .70, .12), (.02, -.02, .20))):
        s.put(gem(130 + k, q), (x, -.46, z), (30 * k, 20, 40 * k), stuff="ice")


@badge("flop", "#1c8fc8", "#fff3da")
def _(s):
    s.put(felt(star(10, .70, .50), "#ffcf33", .10, (0, -.18), glow=.25))
    s.put(ball(.40, "#4a5578", 0, 4).fade("#8a98c4", 2, .05, .4), (0, -.46, -.05), stuff="shiny")
    s.put(plate(star(5, .20, .10), .05, "sun", .1, bevel=.012), (0, -.87, -.04))
    for x, z, n in ((-.30, .44, .30), (0, .50, .36), (.30, .44, .30)):
        s.put(trail([(x, -.40, z + n * (1 - k / 4)) for k in range(5)], .055, "#fff3da", .4))


@badge("geysers", "#e5663c", "#5cc4f5")
def _(s):
    s.put([x.move(0, -.26, 0) for x in (boulder_row() )])
    for k, (a, h, w) in enumerate(((0, .92, .12), (-22, .74, .085), (22, .74, .085))):
        pts = [(math.sin(math.radians(a)) * h * t * (1 + .5 * t), -.30 - .02 * (k == 0), -.48 + h * t) for t in (0, .25, .5, .75, 1)]
        s.put(tube(pts, [w * .7, w, w, w * 1.05, w * 1.1], "#5cc4f5", .2, seg=14, smooth_path=3).round().fade("#f2fcff", 2, -.1, .45), stuff="shiny")
    s.put(cloud([(0, -.36, .50, .18), (-.20, -.34, .44, .14), (.20, -.34, .44, .14), (-.50, -.32, .32, .12), (.50, -.32, .32, .12), (-.62, -.32, .16, .075), (.62, -.32, .16, .075)]))


def boulder_row():
    out = []
    for x, z, r, k in ((-.40, -.56, .20, 1), (.40, -.56, .20, 2), (-.16, -.62, .19, 3), (.16, -.62, .19, 4)):
        out.append(ball(r, "stone_light", 0, 2).rough(.06, 5, k).round(30).scale(1, .7, .8).fade("stone", 2, 0, -.2).move(x, 0, z))
    return out


@badge("hampers", "#ffc145", "#1fa5a0")
def _(s):
    s.put(fat_button("#e5484d", "#fff3da", .40, "#4a1020"), (-.20, -.30, .20), (0, -10, 0), stuff="shiny").put(fat_button("teal", "sun", .33), (.36, -.42, -.04), (0, 20, 0), stuff="shiny").put(fat_button("#6a5ae0", "#fff3da", .29, "#1c1a45"), (-.10, -.50, -.40), (0, 8, 0), stuff="shiny")


@badge("neighbours", "#4fcf9d", "#8a5a3c")
def _(s):
    s.put([x.scale(.80) for x in little_house()], (.04, -.52, -.60), (4, 0, 0))
    s.put(plate(heart(.15), .07, "#ff5a78", .15, bevel=.02), (-.42, -.50, .42), (0, -14, 0)).put(plate(heart(.11), .07, "#ff5a78", .15, bevel=.02), (-.60, -.48, .12), (0, 10, 0))


@badge("keepsakes", "#b0533c", "#ffc145")
def _(s):
    s.put(box(1.30, .36, .12, "wood_light", bevel=.03), (0, -.34, -.40)).put([box(.12, .28, .20, "wood", bevel=.03).move(x, 0, 0) for x in (-.42, .42)], (0, -.32, -.54))
    s.put(keepsakes.teapot(), (-.30, -.40, -.34), (0, 0, -10), 1.05, stuff="shiny").put(keepsakes.snow_globe(), (.32, -.42, -.34), (0, 0, 10), .98)
    s.put(sparkle(.15), (.02, -.50, .50))


@badge("quilt", "#1fa5a0", "#e5484d")
def _(s):
    cols = ("#e5484d", "#fff3da", "#ffc145", "#fff3da", "#3f6fd8", "#fff3da", "#ff8fa8", "#fff3da", "#4fcf9d")
    for k in range(9):
        x, z = (k % 3 - 1) * .36, (1 - k // 3) * .36
        s.put(box(.35, .16, .35, cols[k], .04, bevel=.07, steps=3).round(), (x, -.22, z), stuff="cloth")
        if k % 2:
            s.put(plate(heart(.10) if k in (1, 7) else star(5, .12, .06), .04, ("#e5484d", "#1fa5a0")[k % 4 == 1], .05, bevel=.01), (x, -.315, z))
    s.parts[-13:] = [(a, matrix(turn=(0, 8, 0)) @ m, b, c) for a, m, b, c in s.parts[-13:]]


@badge("patches", "#3f6fd8", "#ff8fa8")
def _(s):
    s.put(felt([(-.42, -.42), (.42, -.42), (.42, .42), (-.42, .42)], "#ffc145", .14, (-.04, -.06), bevel=.05))
    s.put(felt(heart(.26, 30), "#e5484d", .10, (-.04, -.04), .10))
    for k in range(4):
        for q in (-.26, 0, .26):
            c, d = math.cos(math.pi / 2 * k), math.sin(math.pi / 2 * k)
            s.put(tube([(c * .34 - d * q - .04, -.275, d * .34 + c * q - .06), (c * .52 - d * q - .04, -.20, d * .52 + c * q - .06)], .028, "#fff3da", .1, seg=8).round())
    a, b = Vector((.10, -.42, .66)), Vector((.66, -.42, -.34))
    s.put(tube([b, b.lerp(a, .2), a], [.006, .040, .046], "#e6f1fb", .15, seg=12).round(), stuff="metal")
    s.put(tube([(.10, -.42, .60), (-.18, -.40, .72), (-.46, -.36, .56), (-.56, -.30, .34), (-.46, -.28, .20)], .030, "#e5484d", .1, seg=10, smooth_path=5).round())


@badge("finds", "#8a5a3c", "#4fcf9d")
def _(s):
    s.put(frost.find_boot(), (.0, -.40, -.06), (0, 14, -62), 1.55)
    s.put(question(), (.44, -.50, .36))


def question():
    """A question mark made of felt."""
    q = [(math.cos(math.radians(a)) * .15, 0, math.sin(math.radians(a)) * .15 + .12) for a in (170, 130, 90, 45, 0, -40)] + [(.02, 0, -.06), (0, 0, -.14)]
    return [tube(q, .058, "#ffc145", .2, seg=12, smooth_path=4).round(), ball(.066, "#ffc145", .2, 3).move(0, 0, -.30)]


@badge("cleared", "#ff8a3c", "#ffc145")
def _(s):
    s.put(sky.sun(), (0, -.30, .10), (0, 0, 0), .42, **AWAKE)
    for x, z, r, c in ((-.30, -.62, .36, "#4fae4a"), (.30, -.66, .38, "#6cc653")):
        hill = ball(r, c, .02, 4).scale(1.25, .34, .80)
        s.put(hill, (x, -.40, z + .06))


@badge("early", "#8fd8f0", "#ff8a3c")
def _(s):
    c = alarm_clock()
    s.put(c, (0, -.40, -.06), (0, 0, 0), .46, stuff="shiny")
    s.put([tube([(0, 0, 0), (0, 0, .24)], .032, "navy", seg=8).round().turn(y=-50), tube([(0, 0, 0), (0, 0, .17)], .036, "navy", seg=8).round().turn(y=60), ball(.045, "red", 0, 2)], (0, -.51, -.06))


@badge("warm", "#c8323c", "#fff3da")
def _(s):
    s.put(flare(1.30, .44, .06, 1), (0, -.36, -.60))
    for k in (-1, 1):
        s.put(ball(.055, "pupil", 0, 3).scale(1, .5, 1.25), (k * .10, -.86, -.30)).put(ball(.05, "#ff8f7a", .3, 2).scale(1.2, .3, .8), (k * .20, -.80, -.40))
    s.put(tube([(-.07, 0, .02), (0, 0, -.03), (.07, 0, .02)], .020, "pupil", seg=8, smooth_path=4).round(), (0, -.88, -.42))


def lolly(colors=("#e5484d", "#ff8a3c", "#ffd23a")):
    """An ice lolly in three colours with a bite missing."""
    o = [(-.30, -.48), (.30, -.48), (.30, .28)] + [(math.cos(math.radians(a)) * .30, .28 + math.sin(math.radians(a)) * .30) for a in range(15, 180, 15)] + [(-.30, .28)]
    b = plate(o, .26, colors[0], .08, bevel=.07, steps=3).round(60)
    bmesh.ops.bisect_plane(b.bm, geom=b.bm.verts[:] + b.bm.edges[:] + b.bm.faces[:], plane_co=(0, 0, .16), plane_no=(0, 0, 1))
    bmesh.ops.bisect_plane(b.bm, geom=b.bm.verts[:] + b.bm.edges[:] + b.bm.faces[:], plane_co=(0, 0, -.16), plane_no=(0, 0, 1))
    b.paint(colors[1], .08, where=lambda c, n: c.z < .16).paint(colors[2], .08, where=lambda c, n: c.z < -.16)
    out = [b, box(.14, .09, .44, "wood_light", bevel=.03).move(0, 0, -.64)]
    out += [tube([(x, -.135, -.34), (x, -.145, 0), (x, -.135, .30)], .030, "white", .25, seg=8).round() for x in (-.12, .08)]
    return out


@badge("summer", "#ffc145", "#ff8fa8")
def _(s):
    s.put(lolly(), (0, -.40, .10), (0, 20, 0), 1.10, stuff="shiny")


@badge("summerfast", "#1fa5a0", "#ffc145")
def _(s):
    drop = lathe([(0, -.46), (.20, -.43), (.36, -.32), (.43, -.14), (.40, .04), (.28, .24), (.14, .42), (.04, .56), (0, .62)], "#3fa6f2", .10, seg=56).round().fade("#a6e0ff", 2, .0, .6)
    s.put(drop.scale(1, .42, 1), (-.08, -.24, -.06), stuff="shiny").put(bolt(1.10), (.12, -.52, -.06), (0, 12, 0))


def moon(r=.6, color="#ffe9a0", glow=.35):
    o = [(math.cos(math.radians(a)) * r, math.sin(math.radians(a)) * r) for a in range(50, 311, 12)] + [(math.cos(math.radians(a)) * r * .80 + r * .34, math.sin(math.radians(a)) * r * .80) for a in range(288, 71, -12)]
    return plate(o, r * .36, color, glow, bevel=r * .11, steps=3).round(60)


@badge("night", "#2a2f80", "#b9a0ea")
def _(s):
    s.put(moon(.58), (-.06, -.36, .02), (0, -18, 0))
    for x, z, r in ((.34, .30, .16), (.46, -.10, .10), (.20, -.42, .12)):
        s.put(plate(star(5, r, r * .5), .07, "#fff6c8", .5, bevel=.02), (x, -.34, z), (0, 12, 0))


# ---- pictures: modes and faces -----------------------------------------------------------------------------------------

@icon("m_cosy", turn=-20, high=20)
def _(s):
    cup = lathe([(0, 0), (.56, 0), (.64, .05), (.68, .16), (.68, 1.18), (.64, 1.22), (.58, 1.18), (.56, .92), (0, .92)], "#fff3da", seg=64).round(50)
    s.put(cup, stuff="shiny")
    s.put(lathe([(.58, 1.0), (.30, 1.01), (0, 1.01)], "#8a4a2c", .05, seg=48))
    s.put(tube([(.64, 0, 1.0), (1.04, 0, 1.02), (1.14, 0, .62), (.98, 0, .26), (.62, 0, .24)], .105, "#fff3da", seg=16, smooth_path=5).round(), stuff="shiny")
    for k in range(40):                                                  # a knitted sleeve
        a = 2 * math.pi * k / 40
        s.put(tube([(math.cos(a) * r, math.sin(a) * r, z) for r, z in ((.69, .22), (.735, .30), (.745, .55), (.735, .80), (.69, .88))], .062, "#e5484d" if k % 4 else "#ff7a6a", seg=8, smooth_path=2).round())
    for z in (.24, .86):
        s.put(tube([(math.cos(a) * .72, math.sin(a) * .72, z) for a in [2 * math.pi * k / 48 for k in range(48)]], .075, "#b92c35", seg=10, closed=True).round())
    s.put(plate(heart(.24, 40), .12, "#fff3da", .1, bevel=.035, steps=3).round(60), (0, -.80, .55))
    for k, (x, y, z, q, a) in enumerate(((-.24, -.16, .98, .74, -10), (.24, -.04, 1.00, .66, 12))):
        s.put(round_puff(k == 1), (x, y, z), (0, x * 20, a + 14), q)
    s.put(steam(-.10, 1.55, .55, .075)).put(steam(.24, 1.50, .70, .085, -1))


@icon("m_summer", turn=0, high=4)
def _(s):
    s.put(sky.sun(), (0, .1, 0), (0, 0, 0), hide=("cap", "mouth_sleep", "lid_l", "lid_r", "eye_l", "eye_r"))
    for k in (-1, 1):
        o = [(-.36, .20), (.36, .22), (.38, .02), (.22, -.24), (-.10, -.26), (-.34, -.08)]
        s.put(plate([(x * -k, z) for x, z in (o if k < 0 else o[::-1])][::-1], .14, "#2b2350", bevel=.05, steps=3).round(50), (k * .42, -.52, .20), (0, 0, k * 14), stuff="shiny")
        s.put(tube([(k * .42 - .16, 0, .06), (k * .42 + .02, 0, .26)], .040, "#8fa6ff", .6, seg=8).round(), (0, -.62, .12))
    s.put(tube([(-.14, 0, 0), (0, -.02, .05), (.14, 0, 0)], .05, "#2b2350", seg=10, smooth_path=3).round(), (0, -.56, .26))
    s.put(lolly(), (1.05, -.80, -.86), (0, 24, 0), 1.35, stuff="shiny")


@icon("m_night", turn=-10, high=6)
def _(s):
    s.put(moon(1.0), (-.10, .1, .10), (0, -16, 0))
    for x, z, w, deep in ((-.74, .30, .13, .07), (-.60, -.16, .10, .05)):            # asleep, and smiling about it
        s.put(tube([(-w, 0, 0), (-w * .5, 0, -deep * .8), (0, 0, -deep), (w * .5, 0, -deep * .8), (w, 0, 0)], [.018, .032, .036, .032, .018], "#8a5230", seg=10, smooth_path=3).round(), (x, -.13, z), (0, -16, 0))
    s.put(ball(.10, "#ff9d7a", .3, 3).scale(1.1, .25, .75), (-.76, -.10, .05), (0, -16, 0))
    s.put(keepsakes.lantern(), (.42, -.45, -.92), (0, 0, -14), 1.55)
    s.put(flare(.42, .13, 0, 1), (.42, -.46, -.62))
    for x, z, r in ((.46, .82, .20), (.86, .52, .13), (-.86, -.82, .15)):
        s.put(plate(star(5, r, r * .5), .10, "#fff6c8", .5, bevel=.03), (x, -.2, z), (0, 12, 0))


def big_coalby():
    """Coalby with rounder rounds, for pictures that show him large."""
    keep = hero.lathe, hero.tube, hero.ball
    hero.lathe = lambda p, color="white", glow=0, seg=32, **k: keep[0](p, color, glow, seg * 2, **k)
    hero.tube = lambda p, r=.05, color="white", glow=0, seg=10, **k: keep[1](p, r, color, glow, seg * 2, **{**k, "smooth_path": max(2, k.get("smooth_path", 0))})
    hero.ball = lambda r=1, color="white", glow=0, detail=3, squash=1.0: keep[2](r, color, glow, detail + 1, squash)
    m = hero.coalby()
    hero.lathe, hero.tube, hero.ball = keep
    body = next(n for n in m.nodes if n.name == "body")                  # the rounder belly swallows the cheeks
    body.add([ball(.098, "blush", .2, 4).scale(1, .34, .64).turn(x=-6, z=k * 36).move(k * .415, -.528, .478) for k in (-1, 1)])
    for n in m.nodes:                                                    # under a lamp iron looks grey: give it back the blue of the game
        for s in n.shapes:
            for f in s.bm.faces:
                for l in f.loops:
                    r, g, b, a = l[s.col]
                    if b > r * 1.15 and b > g:
                        v = (r + g + b) / 3
                        l[s.col] = (max(0, v + (r - v) * 1.7), max(0, v + (g - v) * 1.7), min(1, v + (b - v) * 1.7), a)
    return m


# brows up: pleased to see you
PLEASED = {"brow_l": dict(at=(.225, -.62, .985), turn=(0, 10, 0)), "brow_r": dict(at=(-.225, -.62, .985), turn=(0, -10, 0))}


def face_of_coalby(s, asleep=False):
    """His face and the two mitts, close up."""
    short = {"pipe2": dict(at=(0, 0, .08)), "pipe3": dict(at=(0, 0, .12))}
    hide = ("basket", "leg_l", "leg_r", "mitt_l", "mitt_r")
    if not asleep:
        s.put(big_coalby(), pose={**short, **PLEASED}, hide=hide)
        for k in (-1, 1):
            s.put(upright(-k), (k * .78, -.66, .44), (0, k * 18, 0), .60, stuff="cloth")
        return
    s.put(big_coalby(), pose={**short, "brow_l": dict(at=(.215, -.63, .95), turn=(0, 12, 0)), "brow_r": dict(at=(-.215, -.63, .95), turn=(0, -12, 0)), "body": dict(at=(0, 0, .30), turn=(4, 4, 0))}, hide=(*hide, "pupil_l", "pupil_r", "lid_l", "lid_r"))
    tilt = matrix((0, 0, .30), (4, 4, 0))
    for k in (-1, 1):
        at = tilt @ Vector((k * .205, -.545, .705))
        s.put(ball(.180, "#8496c4", .05, 4).scale(1, .66, 1.12).fade("#5f72a4", 2, 0, -.2), at, (4, 4, 0))
        line = [(x, -.120 - .012 * (1 - (x / .16) ** 2), -.02 - .085 * (1 - (x / .16) ** 2)) for x in (-.15, -.10, -.05, 0, .05, .10, .15)]
        s.put(tube(line, [.010, .018, .022, .024, .022, .018, .010], "#1b1a24", seg=10, smooth_path=2).round(), at, (4, 4, 0))
        for x in (-.13, -.02, .10):
            s.put(tube([(x, -.128, -.075 - .03 * (abs(x) < .05)), (x * 1.25, -.150, -.145 - .03 * (abs(x) < .05))], [.016, .005], "#1b1a24", seg=8).round(), at, (4, 4, 0))
        s.put(upright(-k), (k * .80, -.64, .38), (0, k * 104, 0), .58, stuff="cloth")
    for x, z, q in ((.58, 1.40, .15), (.88, 1.64, .20), (1.24, 1.92, .26)):          # zzz
        s.put(tube([(-q * .5, 0, q * .5), (q * .5, 0, q * .5), (-q * .5, 0, -q * .5), (q * .5, 0, -q * .5)], q * .20, "#fff3da", .4, seg=10).round(), (x, -.1, z), (0, 10, 0))
        s.put([ball(q * .20, "#fff3da", .4, 2).move(a * q * .5, 0, b * q * .5) for a in (-1, 1) for b in (-1, 1)], (x, -.1, z), (0, 10, 0))


@icon("coalby", turn=-12, high=10)
def _(s):
    face_of_coalby(s)


@icon("coalby_sleep", turn=-12, high=10)
def _(s):
    face_of_coalby(s, True)


@icon("sun_awake", turn=0, high=0)
def _(s):
    s.put(sky.sun(), **AWAKE)


@icon("sun_sleep", turn=0, high=0)
def _(s):
    s.put(sky.sun(), hide=("mouth_smile",))


if __name__ == "__main__" and BLENDER:
    os.makedirs(RAW, exist_ok=True)
    for n in sys.argv[sys.argv.index("--") + 1:]:
        if n not in ICONS:
            print("no picture for", n)
            continue
        fn, how = ICONS[n]
        random.seed(n)
        s = Still()
        try:
            fn(s)
        except Exception:                                                # one broken picture does not stop the others
            traceback.print_exc()
            continue
        shoot(s, os.path.join(RAW, n + ".png"), (BIG.get(n, 256) * 2,) * 2, **how)
