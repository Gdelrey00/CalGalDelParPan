"""
CalGalDelParPan - upgrade icon generator.

Draws the twelve 16x16 pixel-art icons used by the level-based upgrade system and writes
them, scaled 8x with hard edges, to Assets/Art/UI/Upgrades. Only touches that folder.

    python Tools/AssetGen/generate_upgrade_icons.py

Requires: Pillow.
"""
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Art", "UI", "Upgrades")
SCALE = 8

PALETTE = {
    ".": (0, 0, 0, 0),
    "k": (20, 18, 28, 255),     # outline
    "r": (222, 52, 62, 255),    # red
    "R": (255, 128, 128, 255),  # light red
    "w": (255, 255, 255, 255),
    "y": (255, 200, 54, 255),   # gold
    "Y": (255, 236, 150, 255),  # light gold
    "o": (255, 140, 40, 255),   # orange
    "g": (70, 200, 100, 255),   # green
    "G": (160, 245, 170, 255),  # light green
    "b": (70, 125, 240, 255),   # blue
    "B": (150, 195, 255, 255),  # light blue
    "c": (80, 225, 235, 255),   # cyan
    "p": (160, 90, 230, 255),   # purple
    "P": (215, 175, 255, 255),  # light purple
    "s": (120, 128, 148, 255),  # steel
    "S": (205, 210, 222, 255),  # light steel
}

ICONS = {
    "upgrade_vitality": [  # heart with a plus
        "................",
        "..kkkk....kkkk..",
        ".kRRrrk..kRrrrk.",
        "kRRrrrrkkrrrrrrk",
        "kRrrrrrrrrrrrrrk",
        "krrrrrrwwrrrrrrk",
        "krrrrrrwwrrrrrrk",
        "krrrrwwwwwwrrrrk",
        "krrrrwwwwwwrrrrk",
        ".krrrrrwwrrrrrk.",
        "..krrrrwwrrrrk..",
        "...krrrrrrrrk...",
        "....krrrrrrk....",
        ".....krrrrk.....",
        "......kkkk......",
        "................",
    ],
    "upgrade_strength": [  # sword
        ".............kk.",
        "............kSSk",
        "...........kSsSk",
        "..........kSsSk.",
        ".........kSsSk..",
        "........kSsSk...",
        ".......kSsSk....",
        "..kk..kSsSk.....",
        "..kyk.kSSk......",
        "...kykSSk.......",
        "....kyyk........",
        "...kykkyk.......",
        "..kok..kyk......",
        ".kook...kk......",
        ".kook...........",
        "..kk............",
    ],
    "upgrade_fortitude": [  # shield
        "................",
        "..kkkkkkkkkkkk..",
        ".kBBBBBBbbbbbbk.",
        ".kBwwBBBbbbbbbk.",
        ".kBwBBBBbbbbbbk.",
        ".kBBBBBBbbbbbbk.",
        ".kBBBBBBbbbbbbk.",
        ".kbbbbbbbbbbbbk.",
        ".kbbbbbbbbbbbbk.",
        "..kbbbbbbbbbbk..",
        "..kbbbbbbbbbbk..",
        "...kbbbbbbbbk...",
        "....kbbbbbbk....",
        ".....kbbbbk.....",
        "......kkkk......",
        "................",
    ],
    "upgrade_recovery": [  # green cross
        "................",
        ".....kkkkkk.....",
        ".....kGGggk.....",
        ".....kGgggk.....",
        ".....kGgggk.....",
        ".kkkkkGgggkkkkk.",
        ".kGGGGGgggggggk.",
        ".kGgggggggggggk.",
        ".kGgggggggggggk.",
        ".kkkkkggggkkkkk.",
        ".....kggggk.....",
        ".....kggggk.....",
        ".....kggggk.....",
        ".....kkkkkk.....",
        "................",
        "................",
    ],
    "upgrade_agility": [  # double chevron
        "................",
        "................",
        "..kk.....kk.....",
        "..kck....kck....",
        "...kck....kck...",
        "....kck....kck..",
        ".....kck....kck.",
        "......kck....kck",
        "......kck....kck",
        ".....kck....kck.",
        "....kck....kck..",
        "...kck....kck...",
        "..kck....kck....",
        "..kk.....kk.....",
        "................",
        "................",
    ],
    "upgrade_rapid_fire": [  # three bullets
        "................",
        "..kk...kk...kk..",
        ".kYyk.kYyk.kYyk.",
        ".kYyk.kYyk.kYyk.",
        ".kYyk.kYyk.kYyk.",
        ".kYyk.kYyk.kYyk.",
        ".kkkk.kkkk.kkkk.",
        ".kook.kook.kook.",
        ".kook.kook.kook.",
        ".kook.kook.kook.",
        ".kook.kook.kook.",
        ".kkkk.kkkk.kkkk.",
        "................",
        "..s....s....s...",
        ".s....s....s....",
        "................",
    ],
    "upgrade_precision": [  # crosshair
        "................",
        "......kkkk......",
        "....kkrrrrkk....",
        "...krrkkkkrrk...",
        "..krk..rr..krk..",
        "..krk..rr..krk..",
        ".krk...rr...krk.",
        ".krrrrr..rrrrrk.",
        ".krrrrr..rrrrrk.",
        ".krk...rr...krk.",
        "..krk..rr..krk..",
        "..krk..rr..krk..",
        "...krrkkkkrrk...",
        "....kkrrrrkk....",
        "......kkkk......",
        "................",
    ],
    "upgrade_multishot": [  # three shots from one barrel
        "YY.....YY.....YY",
        "YYk....YY....kYY",
        ".kyy...yy...yyk.",
        "...yy..yy..yy...",
        "....yy.yy.yy....",
        ".....yyyyyy.....",
        "......yyyy......",
        ".....kkkkkk.....",
        ".....kSSSSk.....",
        ".....ksssSk.....",
        ".....ksssSk.....",
        ".....ksssSk.....",
        "....kkkkkkkk....",
        "....kssssssk....",
        "....kkkkkkkk....",
        "................",
    ],
    "upgrade_piercing_shot": [  # arrow through a target
        "................",
        "................",
        ".....kkkkk......",
        "....ksssssk.....",
        "...ksssssssk....",
        "...ksssssssk.P..",
        "...ksssssssk.PP.",
        "PPPPPPPPPPPPPPPP",
        "PPPPPPPPPPPPPPPP",
        "...ksssssssk.PP.",
        "...ksssssssk.P..",
        "...ksssssssk....",
        "....ksssssk.....",
        ".....kkkkk......",
        "................",
        "................",
    ],
    "upgrade_regeneration": [  # green heart with an up arrow
        "................",
        "..kkkk....kkkk..",
        ".kGGggk..kGgggk.",
        "kGGggggkkggggggk",
        "kGggggwwwwgggggk",
        "kgggggwwwwgggggk",
        "kggggwwwwwwggggk",
        "kggggggwwggggggk",
        "kggggggwwggggggk",
        ".kgggggwwgggggk.",
        "..kggggwwggggk..",
        "...kggggggggk...",
        "....kggggggk....",
        ".....kggggk.....",
        "......kkkk......",
        "................",
    ],
    "upgrade_berserker": [  # flame
        ".......r........",
        "......rr....r...",
        ".r....rrr..rr...",
        ".rr..rrrr.rrr...",
        ".rrr.rroorrrrr..",
        "..rrrrroorrrr...",
        "..rrrroooorrr.r.",
        ".rrrrroooooorrr.",
        ".rrrroooyoooorr.",
        ".rrroooyyyooorr.",
        ".rrooyyyYyyyoor.",
        "..rrooyYYYyoor..",
        "..rrrooyyyoorr..",
        "...rrroooooor...",
        "....rrrrrrrrr...",
        "......rrrrr.....",
    ],
    "upgrade_second_chance": [  # golden heart with a halo
        "....kkkkkkkk....",
        "...kYYYYYYYYk...",
        "....kkkkkkkk....",
        "................",
        "..kkkk....kkkk..",
        ".kYYyyk..kYyyyk.",
        "kYYyyyykkyyyyyyk",
        "kYyyyyyyyyyyyyyk",
        "kyyyyyyyyyyyyyyk",
        ".kyyyyyyyyyyyyk.",
        "..kyyyyyyyyyyk..",
        "...kyyyyyyyyk...",
        "....kyyyyyyk....",
        ".....kyyyyk.....",
        "......kkkk......",
        "................",
    ],
}


def draw(rows):
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    px = im.load()
    for y, row in enumerate(rows[:16]):
        for x, ch in enumerate(row[:16]):
            px[x, y] = PALETTE.get(ch, (0, 0, 0, 0))
    return im.resize((16 * SCALE, 16 * SCALE), Image.NEAREST)


def main():
    os.makedirs(OUT, exist_ok=True)
    for name, rows in ICONS.items():
        bad = [i for i, r in enumerate(rows) if len(r) != 16]
        if len(rows) != 16 or bad:
            raise SystemExit(name + ": every icon needs 16 rows of 16 characters (bad rows: " + str(bad) + ")")
        draw(rows).save(os.path.join(OUT, name + ".png"))
        print("wrote UI/Upgrades/" + name + ".png")


if __name__ == "__main__":
    main()
