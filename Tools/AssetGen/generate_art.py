"""
CalGalDelParPan - art generator.

Builds every sprite the game uses from the team's reference images
(Tools/AssetGen/source) plus procedurally drawn pixel art, and writes them into
Assets/Art. Re-run any time a source image changes:

    python Tools/AssetGen/generate_art.py

Requires: Pillow, numpy.
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageOps

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Tools", "AssetGen", "source")
ART = os.path.join(ROOT, "Assets", "Art")


def out(sub, name):
    d = os.path.join(ART, sub)
    os.makedirs(d, exist_ok=True)
    return os.path.join(d, name)


def load(name):
    return Image.open(os.path.join(SRC, name)).convert("RGBA")


# ---------------------------------------------------------------- helpers
def trim(im, pad=0):
    bbox = im.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox()
    im = im.crop(bbox)
    if pad:
        im = ImageOps.expand(im, pad, fill=(0, 0, 0, 0))
    return im


def fit_height(im, h):
    w = max(1, round(im.width * h / im.height))
    return im.resize((w, h), Image.LANCZOS)


def sticker(im, outline=6, color=(20, 18, 28, 255), white=0):
    """Collage 'sticker' look: optional white rim, then a dark outline."""
    im = ImageOps.expand(im, outline + white + 2, fill=(0, 0, 0, 0))
    a = im.getchannel("A").point(lambda v: 255 if v > 40 else 0)
    layers = []
    if white:
        wa = a.filter(ImageFilter.MaxFilter(white * 2 + 1))
        wl = Image.new("RGBA", im.size, (255, 255, 255, 255))
        wl.putalpha(wa)
        a = wa
        layers.append(wl)
    oa = a.filter(ImageFilter.MaxFilter(outline * 2 + 1))
    ol = Image.new("RGBA", im.size, color)
    ol.putalpha(oa)
    base = ol
    for l in layers:
        base = Image.alpha_composite(base, l)
    return Image.alpha_composite(base, im)


def rounded_mask(size, r):
    m = Image.new("L", size, 0)
    ImageDraw.Draw(m).rounded_rectangle([0, 0, size[0] - 1, size[1] - 1], r, fill=255)
    return m


def key_out(im, rgb, tol, feather=12):
    """Remove a flat background colour connected to the image border."""
    arr = np.array(im).astype(np.int32)
    diff = np.sqrt(((arr[:, :, :3] - np.array(rgb)) ** 2).sum(axis=2))
    bg = diff < tol
    # flood fill from the border so interior pixels of a similar colour survive
    h, w = bg.shape
    seen = np.zeros_like(bg)
    stack = [(y, x) for y in range(h) for x in (0, w - 1)] + [(y, x) for x in range(w) for y in (0, h - 1)]
    while stack:
        y, x = stack.pop()
        if y < 0 or y >= h or x < 0 or x >= w or seen[y, x] or not bg[y, x]:
            continue
        seen[y, x] = True
        stack.extend(((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)))
    alpha = np.where(seen, 0, 255).astype(np.uint8)
    a = Image.fromarray(alpha).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(feather / 10))
    im = im.copy()
    im.putalpha(a)
    return im


def px(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def save(im, sub, name):
    im.save(out(sub, name))
    print("wrote", sub + "/" + name, im.size)


# ---------------------------------------------------------------- characters
def characters():
    H = 256
    # Player (Adul): the team's custom asset, already transparent
    p = trim(load("player.png"))
    save(sticker(fit_height(p, H - 16), 5, white=3), "Characters", "player.png")

    a = trim(load("underling_a.png"))
    save(sticker(fit_height(a, H - 16), 5), "Characters", "underling_a.png")

    b = trim(load("underling_b.png"))
    save(sticker(fit_height(b, H - 16), 5), "Characters", "underling_b.png")

    pkk = trim(load("boss_pkk.png"))
    save(sticker(fit_height(pkk, 384), 7), "Characters", "boss_pkk.png")

    # Level 7 boss: portrait part of the profile card (name / button / close icon removed)
    card = load("boss_hospital_card.png").crop((22, 20, 158, 248))
    card.putalpha(rounded_mask(card.size, 14))
    save(sticker(fit_height(card, 384), 7, white=4), "Characters", "boss_hospital.png")

    # Support companion (reinforcement ally): green outline + white rim so it never reads as an enemy
    comp = trim(load("companion.png"))
    save(sticker(fit_height(comp, H - 16), 5, color=(24, 150, 86, 255), white=3), "Characters", "companion.png")

    fin = load("boss_final.png")
    fin = key_out(fin, fin.getpixel((8, 8))[:3], 70)
    fin = trim(fin)
    save(sticker(fit_height(fin, 448), 8), "Characters", "boss_final.png")


# ---------------------------------------------------------------- portraits / story / maps
def portraits():
    # HUD face for the support companion: head and shoulders from the reference, in a rounded frame
    face = load("companion.png").crop((455, 0, 775, 320))
    bg = Image.new("RGBA", face.size, (46, 140, 92, 255))
    face = Image.alpha_composite(bg, face)
    face.putalpha(rounded_mask(face.size, 36))
    save(fit_height(face, 256), "Portraits", "companion_face.png")

    n = trim(load("npc_neighbor.png"))
    save(fit_height(n, 512), "Portraits", "npc_neighbor.png")

    nurse = load("npc_nurse_panel.png").crop((680, 490, 896, 830)).convert("RGB")
    nurse = fit_height(nurse.convert("RGBA"), 512)
    save(nurse, "Portraits", "npc_nurse.png")

    ad = load("npc_adul_card_large.png").convert("RGBA")
    save(fit_height(ad, 512), "Portraits", "npc_adul.png")

    for name in ("story_school", "story_hospital", "story_police"):
        im = load(name + ".png").convert("RGB")
        # crop to 16:9 and strip the source credit band along the bottom edge
        w, h = im.size
        th = int(w * 9 / 16)
        if th > h:
            tw = int(h * 16 / 9)
            im = im.crop(((w - tw) // 2, 0, (w - tw) // 2 + tw, h))
        else:
            im = im.crop((0, 0, w, th))
        if name == "story_school":
            w, h = im.size
            im = im.crop((0, 0, w, h - 24)).resize((w, h), Image.LANCZOS)
        im = im.resize((1280, 720), Image.LANCZOS)
        im.save(out("Story", name + ".jpg"), quality=90)
        print("wrote Story/" + name + ".jpg")

    for name in ("map_school", "map_hospital", "map_police"):
        im = load(name + ".png").convert("RGB")
        im.save(out("Maps", name + ".png"))
        print("wrote Maps/" + name + ".png", im.size)


# ---------------------------------------------------------------- pixel art FX / items
INK = (18, 16, 26, 255)


def pixel_art():
    # pistol held by the player, pointing right (pivot set at grip in Unity)
    g = px(18, 9)
    d = ImageDraw.Draw(g)
    d.rectangle([0, 1, 15, 5], fill=INK)
    d.rectangle([1, 2, 14, 4], fill=(70, 74, 88, 255))
    d.rectangle([1, 2, 14, 2], fill=(120, 126, 142, 255))
    d.rectangle([15, 2, 17, 4], fill=INK)
    d.rectangle([2, 5, 6, 8], fill=INK)
    d.rectangle([3, 5, 5, 7], fill=(150, 40, 40, 255))  # red grip, matches the cap
    save(g, "Pixel", "gun.png")

    # player bullet with a fading tracer tail (tail on the left, travels right)
    bl = px(16, 4)
    for x in range(16):
        t = x / 15
        a = int(255 * t ** 1.6)
        col = (255, int(200 + 55 * t), int(60 + 195 * t ** 3), a)
        for y in (1, 2):
            bl.putpixel((x, y), col)
        if x > 11:
            bl.putpixel((x, 0), (255, 230, 120, int(a * 0.5)))
            bl.putpixel((x, 3), (255, 230, 120, int(a * 0.5)))
    bl.putpixel((15, 1), (255, 255, 255, 255))
    bl.putpixel((15, 2), (255, 255, 255, 255))
    save(bl, "Pixel", "bullet.png")

    def orb(name, outer, inner):
        o = px(10, 10)
        d = ImageDraw.Draw(o)
        d.ellipse([0, 0, 9, 9], fill=INK)
        d.ellipse([1, 1, 8, 8], fill=outer)
        d.ellipse([3, 3, 6, 6], fill=inner)
        o.putpixel((3, 3), (255, 255, 255, 255))
        save(o, "Pixel", name)

    orb("orb_red.png", (220, 40, 60, 255), (255, 170, 170, 255))
    orb("orb_pink.png", (230, 60, 150, 255), (255, 190, 230, 255))
    orb("orb_blue.png", (60, 110, 240, 255), (180, 220, 255, 255))

    # the reference fireball, used by the level 5 boss
    fb = trim(load("fireball.png"))
    fb = fb.rotate(-90, expand=True)  # flame tail points left, travel direction right
    save(fit_height(fb, 64), "Pixel", "fireball.png")

    mf = px(12, 12)
    d = ImageDraw.Draw(mf)
    d.polygon([(0, 6), (6, 3), (11, 6), (6, 9)], fill=(255, 190, 40, 255))
    d.polygon([(2, 6), (6, 4), (10, 6), (6, 8)], fill=(255, 240, 150, 255))
    d.line([(6, 0), (6, 11)], fill=(255, 210, 80, 200))
    d.rectangle([5, 5, 7, 7], fill=(255, 255, 255, 255))
    save(mf, "Pixel", "muzzle_flash.png")

    sp = px(5, 5)
    for x, y in [(2, 0), (2, 1), (0, 2), (1, 2), (2, 2), (3, 2), (4, 2), (2, 3), (2, 4)]:
        sp.putpixel((x, y), (255, 255, 255, 255))
    save(sp, "Pixel", "spark.png")

    c = px(16, 16)
    ImageDraw.Draw(c).ellipse([0, 0, 15, 15], fill=(255, 255, 255, 255))
    save(c, "Pixel", "circle.png")

    ring = px(32, 32)
    ImageDraw.Draw(ring).ellipse([0, 0, 31, 31], outline=(255, 255, 255, 255), width=3)
    save(ring, "Pixel", "ring.png")

    sh = px(24, 8)
    ImageDraw.Draw(sh).ellipse([0, 0, 23, 7], fill=(0, 0, 0, 110))
    save(sh, "Pixel", "shadow.png")

    sq = px(4, 4)
    ImageDraw.Draw(sq).rectangle([0, 0, 3, 3], fill=(255, 255, 255, 255))
    save(sq, "Pixel", "square.png")

    # crosshair
    ch = px(17, 17)
    d = ImageDraw.Draw(ch)
    for col, w in ((INK, 3), ((255, 255, 255, 255), 1)):
        d.ellipse([3, 3, 13, 13], outline=col, width=w)
        d.line([(8, 0), (8, 4)], fill=col, width=w)
        d.line([(8, 12), (8, 16)], fill=col, width=w)
        d.line([(0, 8), (4, 8)], fill=col, width=w)
        d.line([(12, 8), (16, 8)], fill=col, width=w)
    ch.putpixel((8, 8), (230, 40, 50, 255))
    save(ch, "Pixel", "crosshair.png")

    heart_rows = [
        "..XX...XX..",
        ".XRRX.XRRX.",
        "XRWRRXRRRRX",
        "XRRRRRRRRRX",
        "XRRRRRRRRRX",
        ".XRRRRRRRX.",
        "..XRRRRRX..",
        "...XRRRX...",
        "....XRX....",
        ".....X.....",
    ]

    def from_rows(rows, palette, scale=1):
        h, w = len(rows), len(rows[0])
        im = px(w, h)
        for y, r in enumerate(rows):
            for x, ch_ in enumerate(r):
                if ch_ in palette:
                    im.putpixel((x, y), palette[ch_])
        return im.resize((w * scale, h * scale), Image.NEAREST) if scale > 1 else im

    pal_heart = {"X": INK, "R": (230, 45, 60, 255), "W": (255, 255, 255, 255)}
    heart = from_rows(heart_rows, pal_heart)

    def pickup(icon, ring_col, name):
        im = px(18, 18)
        d = ImageDraw.Draw(im)
        d.ellipse([0, 0, 17, 17], fill=INK)
        d.ellipse([1, 1, 16, 16], fill=ring_col)
        d.ellipse([3, 3, 14, 14], fill=(250, 248, 240, 255))
        im.alpha_composite(icon, ((18 - icon.width) // 2, (18 - icon.height) // 2 + 1))
        save(im, "Pixel", name)

    pickup(heart.resize((9, 8), Image.NEAREST), (230, 45, 60, 255), "pickup_heal.png")
    bolt = from_rows([
        "...XXX",
        "..XYX.",
        ".XYX..",
        "XYYYYX",
        "..XYX.",
        ".XYX..",
        "XYX...",
        "XX....",
    ], {"X": INK, "Y": (255, 200, 30, 255)})
    pickup(bolt, (255, 170, 20, 255), "pickup_rapid.png")
    spread = from_rows([
        "X.....X",
        ".X.X.X.",
        "..XXX..",
        "...X...",
        "...X...",
        "..XXX..",
    ], {"X": (40, 90, 220, 255)})
    pickup(spread, (60, 110, 240, 255), "pickup_spread.png")
    shield = from_rows([
        ".XXXXX.",
        "XGGGGGX",
        "XGWGGGX",
        "XGGGGGX",
        ".XGGGX.",
        "..XGX..",
        "...X...",
    ], {"X": INK, "G": (40, 190, 120, 255), "W": (255, 255, 255, 255)})
    pickup(shield, (40, 190, 120, 255), "pickup_shield.png")

    # UI icons
    save(heart.resize((22, 20), Image.NEAREST), "UI", "icon_heart.png")
    big = from_rows([
        "..XXXX...XXXX..",
        ".XSSSSX.XSSSSX.",
        "XSWWSSSXSSSSSSX",
        "XSWSSSSSSSSSSSX",
        "XSSSSSSSSSSSSSX",
        "XSSSSSSSSSSSSDX",
        ".XSSSSSSSSSSDX.",
        "..XSSSSSSSSDX..",
        "...XSSSSSSDX...",
        "....XSSSSDX....",
        ".....XSSDX.....",
        "......XDX......",
        ".......X.......",
    ], {"X": INK, "S": (240, 100, 90, 255), "W": (255, 220, 210, 255), "D": (190, 50, 50, 255)})
    save(big, "UI", "icon_boss_heart.png")
    ammo = from_rows([
        ".XX.",
        "XYYX",
        "XYYX",
        "XOOX",
        "XOOX",
        "XOOX",
        "XOOX",
        "XXXX",
    ], {"X": INK, "Y": (255, 220, 90, 255), "O": (200, 140, 40, 255)})
    save(ammo, "UI", "icon_bullet.png")
    skull = from_rows([
        ".XXXXX.",
        "XWWWWWX",
        "XWXWXWX",
        "XWWWWWX",
        ".XWXWX.",
        ".XXXXX.",
    ], {"X": INK, "W": (240, 240, 240, 255)})
    save(skull, "UI", "icon_skull.png")


# ---------------------------------------------------------------- UI frames (9-sliced in Unity)
def ui():
    def frame(name, fill, border, hi, size=16, b=2):
        im = px(size, size)
        d = ImageDraw.Draw(im)
        d.rectangle([0, 0, size - 1, size - 1], fill=INK)
        d.rectangle([1, 1, size - 2, size - 2], fill=border)
        d.rectangle([1 + b, 1 + b, size - 2 - b, size - 2 - b], fill=fill)
        d.line([(1 + b, 1 + b), (size - 2 - b, 1 + b)], fill=hi)
        # knock the corners out for a chunky pixel look
        for x, y in [(0, 0), (size - 1, 0), (0, size - 1), (size - 1, size - 1)]:
            im.putpixel((x, y), (0, 0, 0, 0))
        save(im, "UI", name)

    frame("panel.png", (26, 28, 48, 252), (210, 40, 52, 255), (46, 50, 80, 255))
    frame("panel_light.png", (246, 242, 232, 254), (24, 22, 34, 255), (255, 255, 255, 255))

    def button(name, top, bottom, edge):
        size = 16
        im = px(size, size)
        d = ImageDraw.Draw(im)
        d.rectangle([0, 0, size - 1, size - 1], fill=INK)
        d.rectangle([1, 1, size - 2, size - 2], fill=top)
        d.rectangle([1, size - 5, size - 2, size - 2], fill=bottom)
        d.line([(2, 2), (size - 3, 2)], fill=edge)
        for x, y in [(0, 0), (size - 1, 0), (0, size - 1), (size - 1, size - 1)]:
            im.putpixel((x, y), (0, 0, 0, 0))
        save(im, "UI", name)

    button("button.png", (205, 38, 50, 255), (140, 20, 32, 255), (255, 120, 120, 255))
    button("button_hover.png", (240, 70, 70, 255), (170, 30, 40, 255), (255, 190, 180, 255))
    button("button_dark.png", (52, 58, 92, 255), (30, 34, 58, 255), (100, 110, 160, 255))

    bar = px(8, 8)
    d = ImageDraw.Draw(bar)
    d.rectangle([0, 0, 7, 7], fill=INK)
    d.rectangle([1, 1, 6, 6], fill=(60, 54, 74, 255))
    save(bar, "UI", "bar_bg.png")
    fill = px(8, 8)
    d = ImageDraw.Draw(fill)
    d.rectangle([0, 0, 7, 7], fill=(255, 255, 255, 255))
    d.rectangle([0, 0, 7, 1], fill=(255, 255, 255, 255))
    d.rectangle([0, 6, 7, 7], fill=(200, 200, 200, 255))
    save(fill, "UI", "bar_fill.png")

    badge = px(26, 26)
    d = ImageDraw.Draw(badge)
    d.ellipse([0, 0, 25, 25], fill=INK)
    d.ellipse([2, 2, 23, 23], fill=(250, 248, 240, 255))
    heart = Image.open(out("UI", "icon_heart.png")).convert("RGBA")
    navy = Image.new("RGBA", heart.size, (32, 30, 70, 255))
    navy.putalpha(heart.getchannel("A"))
    navy = navy.resize((14, 13), Image.NEAREST)
    badge.alpha_composite(navy, (6, 7))
    save(badge, "UI", "heart_badge.png")

    # red / white checkered strip, echoing Adul's cap, for title & banner trim
    chk = px(16, 16)
    d = ImageDraw.Draw(chk)
    for y in range(2):
        for x in range(2):
            col = (220, 40, 52, 255) if (x + y) % 2 == 0 else (245, 240, 235, 255)
            d.rectangle([x * 8, y * 8, x * 8 + 7, y * 8 + 7], fill=col)
    save(chk, "UI", "checker.png")

    vig = Image.new("L", (256, 256), 0)
    arr = np.zeros((256, 256), np.float32)
    yy, xx = np.mgrid[0:256, 0:256]
    r = np.sqrt(((xx - 127.5) / 128) ** 2 + ((yy - 127.5) / 128) ** 2)
    arr = np.clip((r - 0.55) / 0.6, 0, 1) ** 1.5 * 255
    vig = Image.fromarray(arr.astype(np.uint8))
    v = Image.new("RGBA", (256, 256), (255, 255, 255, 255))
    v.putalpha(vig)
    save(v, "UI", "vignette.png")


def companion_icons():
    # green "+" used by the healing particles and the heal-cooldown icon
    plus = px(9, 9)
    d = ImageDraw.Draw(plus)
    d.rectangle([3, 0, 5, 8], fill=(30, 90, 50, 255))
    d.rectangle([0, 3, 8, 5], fill=(30, 90, 50, 255))
    d.rectangle([4, 1, 4, 7], fill=(120, 255, 150, 255))
    d.rectangle([1, 4, 7, 4], fill=(120, 255, 150, 255))
    save(plus, "Pixel", "plus.png")

    icon = px(24, 24)
    d = ImageDraw.Draw(icon)
    d.ellipse([0, 0, 23, 23], fill=(20, 18, 28, 255))
    d.ellipse([2, 2, 21, 21], fill=(40, 170, 96, 255))
    d.rectangle([9, 5, 14, 18], fill=(245, 250, 245, 255))
    d.rectangle([5, 9, 18, 14], fill=(245, 250, 245, 255))
    save(icon.resize((48, 48), Image.NEAREST), "UI", "icon_heal.png")


if __name__ == "__main__":
    companion_icons()
    characters()
    portraits()
    pixel_art()
    ui()
