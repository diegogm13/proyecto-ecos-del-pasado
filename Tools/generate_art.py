"""
Generador de pixel art de Ecos del Pasado.
Dibuja personajes, enemigos, tiles, objetos e íconos con la paleta del GDD (§9) y los
guarda como PNG en Assets/Art. Se ejecuta con:  python -I Tools/generate_art.py
Todo es determinista (semillas fijas): volver a ejecutarlo produce los mismos archivos.
"""
import math
import random
import sys
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
SPR = ROOT / "Assets" / "Art" / "Sprites"
TIL = ROOT / "Assets" / "Art" / "Tiles"
ICO = ROOT / "Assets" / "Art" / "Icons"
for d in (SPR, TIL, ICO):
    d.mkdir(parents=True, exist_ok=True)

T = 32  # tamaño del tile y del cuadro de personaje


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


def shade(c, f):
    return (max(0, min(255, int(c[0] * f))), max(0, min(255, int(c[1] * f))),
            max(0, min(255, int(c[2] * f))), c[3])


# Paleta del GDD: naturaleza (verde/tierra), cultura (azul maya/jade), amenaza (acero/carmesí), tiempo (cian/violeta)
P = {
    "outline": rgb("#2B1D16"),
    "skin_light": rgb("#E8B48A"), "skin_maya": rgb("#B87A4B"), "skin_old": rgb("#A06A42"),
    "hair_dark": rgb("#2A1E1A"), "hair_grey": rgb("#B9B4AE"),
    "hoodie": rgb("#F07F22"), "jeans": rgb("#3B5C9E"), "shoe": rgb("#F2F2F2"), "backpack": rgb("#7A7F87"),
    "huipil": rgb("#F4EFE3"), "mural_red": rgb("#B8382E"), "jade": rgb("#3FA37B"), "maya_blue": rgb("#4DA6C8"),
    "manta": rgb("#E3D7BF"), "sandal": rgb("#8A5A33"),
    "steel": rgb("#9AA4AE"), "crimson": rgb("#8E1B26"),
    "grass": rgb("#4F8A3A"), "grass_dark": rgb("#3C6E2D"), "grass_light": rgb("#6FA54A"),
    "earth": rgb("#9B7048"), "earth_dark": rgb("#7C5634"), "sacbe": rgb("#DCD3BC"),
    "water": rgb("#2F8FA6"), "water_deep": rgb("#1F6A84"), "water_light": rgb("#6FC4D2"),
    "rock": rgb("#A79F8D"), "rock_dark": rgb("#857D6B"),
    "trunk": rgb("#6B4528"), "leaf": rgb("#2F6B2A"), "leaf_light": rgb("#4C8E37"),
    "thatch": rgb("#C9A457"), "thatch_dark": rgb("#9E7E3A"), "stucco": rgb("#EDE4CF"),
    "corn": rgb("#7DAA3C"), "corn_cob": rgb("#E8C547"),
    "fire1": rgb("#FFD24A"), "fire2": rgb("#F2862B"), "fire3": rgb("#C8402A"),
    "marble": rgb("#D9D6CF"), "marble_dark": rgb("#BDB9B0"), "wall": rgb("#5C4B5E"),
    "cyan": rgb("#4FE3F0"), "violet": rgb("#8C5BD6"),
    "snake": rgb("#5E8F2F"), "snake_belly": rgb("#C9C26A"),
    "jaguar": rgb("#D9A23A"), "jaguar_spot": rgb("#4A3218"),
}


def new(w=T, h=T):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def outline(img, color=P["outline"]):
    """Contorno de 1 px alrededor de los píxeles opacos (aspecto pixel art)."""
    w, h = img.size
    src = img.load()
    out = img.copy()
    dst = out.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] != 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] > 128 and src[nx, ny] != P["shadow"]:
                    dst[x, y] = color
                    break
    return out


P["shadow"] = (0, 0, 0, 70)


def rect(d, x0, y0, x1, y1, c):
    d.rectangle([x0, y0, x1, y1], fill=c)


def noise_tile(base, dark, light, seed, density=0.18, size=T):
    rnd = random.Random(seed)
    img = Image.new("RGBA", (size, size), base)
    px = img.load()
    for y in range(size):
        for x in range(size):
            r = rnd.random()
            if r < density / 2:
                px[x, y] = dark
            elif r < density:
                px[x, y] = light
    return img


# ───────────────────────── Personajes ─────────────────────────

def humanoid(direction, frame, style):
    """
    Personaje top-down 3/4 en un cuadro de 32x32 con los pies en la base.
    direction: down | up | side (perfil mirando a la izquierda; la derecha es el espejo)
    frame: 0 = quieto, 1..3 = ciclo de caminata
    """
    img = new()
    d = ImageDraw.Draw(img)
    skin, hair, top, legs, shoe = style["skin"], style["hair"], style["top"], style["legs"], style["shoe"]
    swing = [0, 1, 0, -1][frame]
    bob = 1 if frame in (1, 3) else 0

    # sombra
    d.ellipse([9, 27, 22, 31], fill=P["shadow"])

    # piernas / falda
    if style.get("skirt"):
        rect(d, 10, 19 - bob, 21, 27 - bob, top)
        rect(d, 10, 25 - bob, 21, 26 - bob, style.get("detail", top))
        rect(d, 11, 28, 13, 29 + max(0, swing), shoe)
        rect(d, 18, 28, 20, 29 + max(0, -swing), shoe)
    elif direction == "side":
        rect(d, 13 - swing, 21 - bob, 15 - swing, 27, legs)
        rect(d, 16 + swing, 21 - bob, 18 + swing, 27, shade(legs, 0.85))
        rect(d, 12 - swing, 28, 15 - swing, 29, shoe)
        rect(d, 15 + swing, 28, 18 + swing, 29, shade(shoe, 0.9))
    else:
        rect(d, 12, 21 - bob, 14, 27 - swing, legs)
        rect(d, 17, 21 - bob, 19, 27 + swing, legs)
        rect(d, 12, 28 - swing, 14, 29 - swing, shoe)
        rect(d, 17, 28 + swing, 19, 29 + swing, shoe)

    # torso
    ty = 13 - bob
    if direction == "side":
        rect(d, 11, ty, 20, ty + 8, top)
        if style.get("backpack"):
            rect(d, 19, ty + 1, 22, ty + 7, style["backpack"])
        rect(d, 13 - swing, ty + 2, 15 - swing, ty + 8, shade(top, 0.85))  # brazo
        rect(d, 13 - swing, ty + 8, 15 - swing, ty + 9, skin)
    else:
        rect(d, 10, ty, 21, ty + 8, top)
        if style.get("detail"):
            rect(d, 10, ty + 5, 21, ty + 5, style["detail"])
            if direction == "down":
                rect(d, 14, ty, 17, ty + 1, style["detail"])
        if direction == "up" and style.get("backpack"):
            rect(d, 11, ty + 1, 20, ty + 7, style["backpack"])
            rect(d, 11, ty + 1, 20, ty + 1, shade(style["backpack"], 0.8))
        rect(d, 8, ty + 1 + swing, 9, ty + 7 + swing, shade(top, 0.85))
        rect(d, 22, ty + 1 - swing, 23, ty + 7 - swing, shade(top, 0.85))
        rect(d, 8, ty + 8 + swing, 9, ty + 9 + swing, skin)
        rect(d, 22, ty + 8 - swing, 23, ty + 9 - swing, skin)
        if style.get("hood") and direction == "down":
            rect(d, 12, ty, 19, ty, shade(top, 0.8))

    # cabeza
    hy = 3 - bob
    if direction == "side":
        d.ellipse([10, hy, 20, hy + 10], fill=skin)
        d.pieslice([10, hy - 1, 21, hy + 9], 180, 360, fill=hair)
        rect(d, 16, hy + 1, 21, hy + 6, hair)
        d.point((12, hy + 6), fill=P["outline"])  # ojo
        if style.get("braid"):
            rect(d, 20, hy + 6, 21, hy + 14, hair)
    elif direction == "up":
        d.ellipse([10, hy, 21, hy + 10], fill=hair)
        if style.get("braid"):
            rect(d, 15, hy + 9, 16, hy + 16, hair)
    else:
        d.ellipse([10, hy, 21, hy + 10], fill=skin)
        d.pieslice([10, hy - 1, 21, hy + 8], 180, 360, fill=hair)
        rect(d, 10, hy + 2, 11, hy + 6, hair)
        rect(d, 20, hy + 2, 21, hy + 6, hair)
        d.point((13, hy + 6), fill=P["outline"])
        d.point((18, hy + 6), fill=P["outline"])
        if style.get("braid"):
            rect(d, 9, hy + 5, 10, hy + 13, hair)
            rect(d, 21, hy + 5, 22, hy + 13, hair)

    # accesorios de cabeza
    if style.get("helmet"):
        h = style["helmet"]
        rect(d, 9, hy - 1, 22, hy + 3, h)
        rect(d, 14, hy - 4, 17, hy - 1, h)
        rect(d, 7, hy + 3, 24, hy + 3, shade(h, 0.8))
    if style.get("feather"):
        rect(d, 14, hy - 5, 15, hy, style["feather"])
        rect(d, 17, hy - 4, 18, hy, P["jade"])
    if style.get("necklace") and direction != "up":
        rect(d, 12, ty + 1, 19, ty + 1, style["necklace"])

    return outline(img)


STYLES = {
    "Emiliano": dict(skin=P["skin_light"], hair=P["hair_dark"], top=P["hoodie"], legs=P["jeans"],
                     shoe=P["shoe"], backpack=P["backpack"], hood=True),
    "SakNikte": dict(skin=P["skin_maya"], hair=P["hair_dark"], top=P["huipil"], legs=P["skin_maya"],
                     shoe=P["sandal"], detail=P["mural_red"], braid=True, skirt=True),
    "Campesino": dict(skin=P["skin_maya"], hair=P["hair_dark"], top=P["manta"], legs=P["skin_maya"],
                      shoe=P["sandal"], detail=P["earth_dark"]),
    "Abuela": dict(skin=P["skin_old"], hair=P["hair_grey"], top=P["huipil"], legs=P["skin_old"],
                   shoe=P["sandal"], detail=P["maya_blue"], braid=True, skirt=True),
    "Artesano": dict(skin=P["skin_maya"], hair=P["hair_dark"], top=P["manta"], legs=P["skin_maya"],
                     shoe=P["sandal"], detail=P["jade"]),
    "AjKinBalam": dict(skin=P["skin_old"], hair=P["hair_grey"], top=P["maya_blue"], legs=P["maya_blue"],
                       shoe=P["sandal"], detail=P["jade"], feather=P["mural_red"], necklace=P["jade"], skirt=True),
    "Soldado": dict(skin=P["skin_light"], hair=P["hair_dark"], top=P["steel"], legs=P["crimson"],
                    shoe=P["outline"], helmet=P["steel"], detail=P["crimson"]),
    # Presente (museo): visitantes de la excursión escolar
    "Maestra": dict(skin=P["skin_light"], hair=rgb("#5A3A22"), top=rgb("#6E5AA8"), legs=rgb("#55585E"),
                    shoe=P["outline"], skirt=True, detail=rgb("#4A3C78")),
    "Companero": dict(skin=P["skin_maya"], hair=P["hair_dark"], top=rgb("#3C7DC4"), legs=P["jeans"],
                      shoe=P["shoe"], backpack=rgb("#B8382E"), hood=True),
}


def characters():
    for name, style in STYLES.items():
        folder = SPR / "Characters" / name
        folder.mkdir(parents=True, exist_ok=True)
        for direction in ("down", "up", "side"):
            for f in range(4):
                img = humanoid(direction, f, style)
                if direction == "side":
                    img.save(folder / f"{name}_left_{f}.png")
                    img.transpose(Image.FLIP_LEFT_RIGHT).save(folder / f"{name}_right_{f}.png")
                else:
                    img.save(folder / f"{name}_{direction}_{f}.png")


# ───────────────────────── Enemigos ─────────────────────────

def snake(frame):
    img = new()
    d = ImageDraw.Draw(img)
    d.ellipse([7, 25, 25, 31], fill=P["shadow"])
    lift = [0, 2][frame]
    # cuerpo enrollado
    for i, (cx, cy, r) in enumerate([(16, 25, 7), (16, 21, 5)]):
        d.ellipse([cx - r, cy - r // 2 - 1, cx + r, cy + r // 2 + 1], fill=P["snake"])
        d.ellipse([cx - r + 2, cy - r // 2 + 1, cx + r - 2, cy + r // 2 - 1], fill=shade(P["snake"], 0.8))
    # cuello y cabeza
    rect(d, 15, 12 - lift, 17, 20, P["snake"])
    d.ellipse([12, 8 - lift, 20, 14 - lift], fill=P["snake"])
    d.point((14, 10 - lift), fill=P["fire1"])
    d.point((18, 10 - lift), fill=P["fire1"])
    rect(d, 16, 14 - lift, 16, 16 - lift, P["crimson"])  # lengua
    for x in (10, 14, 18, 22):
        d.point((x, 25), fill=P["snake_belly"])
    return outline(img)


def jaguar(direction, frame):
    img = new(48, 32)
    d = ImageDraw.Draw(img)
    d.ellipse([8, 25, 40, 31], fill=P["shadow"])
    swing = [0, 1, 0, -1][frame]
    rect(d, 12, 13, 34, 22, P["jaguar"])  # cuerpo
    for x, y in ((15, 15), (20, 18), (25, 14), (29, 18), (17, 20), (31, 15)):
        rect(d, x, y, x + 1, y + 1, P["jaguar_spot"])
    for i, lx in enumerate((13, 17, 28, 32)):  # patas
        off = swing if i % 2 == 0 else -swing
        rect(d, lx, 22, lx + 2, 27 + off, P["jaguar"])
    d.ellipse([3, 9, 15, 20], fill=P["jaguar"])  # cabeza (mira a la izquierda)
    rect(d, 4, 8, 6, 10, P["jaguar"])
    rect(d, 11, 8, 13, 10, P["jaguar"])
    d.point((6, 13), fill=P["outline"])
    d.point((10, 13), fill=P["outline"])
    rect(d, 34, 12, 40, 13 + swing, P["jaguar"])  # cola
    img = outline(img)
    return img if direction == "left" else img.transpose(Image.FLIP_LEFT_RIGHT)


def rustling_grass(frame):
    """Mata de hierba alta que se sacude (aviso de serpiente): más clara y alta que la hierba normal."""
    img = new(); d = ImageDraw.Draw(img)
    sway = [-2, 0, 2][frame]
    for i, x in enumerate(range(5, 29, 3)):
        h = 14 + (i * 7) % 9
        tip = x + sway + (1 if i % 2 else -1)
        color = [rgb("#B8D45A"), rgb("#9CC24A"), rgb("#D4E07A")][i % 3]
        d.line([(x, 31), (tip, 31 - h)], fill=color, width=2)
    # hojas sueltas que saltan
    for k, (x, y) in enumerate(((8, 10), (22, 7), (15, 4))):
        if (k + frame) % 2 == 0:
            d.point((x + sway, y), fill=rgb("#E8F09A"))
    return img


def snake_eyes():
    img = new(16, 8); d = ImageDraw.Draw(img)
    for x in (3, 10):
        d.ellipse([x, 2, x + 3, 5], fill=P["fire1"])
        d.point((x + 2, 3), fill=P["outline"])
    return img


def enemies():
    folder = SPR / "Enemies"
    folder.mkdir(parents=True, exist_ok=True)
    for f in range(3):
        rustling_grass(f).save(folder / f"HierbaMovida_{f}.png")
    snake_eyes().save(folder / "OjosSerpiente.png")
    for f in range(2):
        snake(f).save(folder / f"Serpiente_{f}.png")
    for direction in ("left", "right"):
        for f in range(4):
            jaguar(direction, f).save(folder / f"Jaguar_{direction}_{f}.png")


# ───────────────────────── Tiles ─────────────────────────

def tiles():
    out = {}
    # pasto con variantes
    for i in range(3):
        img = noise_tile(P["grass"], P["grass_dark"], P["grass_light"], seed=10 + i)
        if i == 2:  # flores
            d = ImageDraw.Draw(img)
            rnd = random.Random(99)
            for _ in range(5):
                x, y = rnd.randrange(2, 30), rnd.randrange(2, 30)
                d.point((x, y), fill=rnd.choice([P["fire1"], P["huipil"], P["mural_red"]]))
        out[f"Pasto_{i}"] = img
    # hierba alta (peligro de serpiente)
    for i in range(2):
        img = noise_tile(P["grass_dark"], shade(P["grass_dark"], 0.8), P["grass"], seed=30 + i)
        d = ImageDraw.Draw(img)
        rnd = random.Random(40 + i)
        for _ in range(26):
            x, y = rnd.randrange(0, 32), rnd.randrange(6, 32)
            h = rnd.randrange(4, 9)
            sway = 1 if i else 0
            d.line([(x, y), (x + sway, y - h)], fill=rnd.choice([P["grass_light"], P["corn"]]))
        out[f"HierbaAlta_{i}"] = img
    out["Tierra"] = noise_tile(P["earth"], P["earth_dark"], shade(P["earth"], 1.12), seed=50)
    out["Sacbe"] = noise_tile(P["sacbe"], shade(P["sacbe"], 0.9), shade(P["sacbe"], 1.05), seed=60, density=0.12)
    # agua animada (3 cuadros)
    for f in range(3):
        img = noise_tile(P["water"], P["water_deep"], P["water"], seed=70, density=0.25)
        d = ImageDraw.Draw(img)
        for k in range(4):
            y = (k * 8 + f * 3) % 32
            x = (k * 11 + f * 5) % 26
            d.line([(x, y), (x + 5, y)], fill=P["water_light"])
        out[f"Agua_{f}"] = img
    # roca caliza (borde del cenote, colisiona)
    img = noise_tile(P["rock"], P["rock_dark"], shade(P["rock"], 1.1), seed=80, density=0.3)
    d = ImageDraw.Draw(img)
    for y in (7, 19, 28):
        d.line([(0, y), (31, y)], fill=P["rock_dark"])
    out["Roca"] = img
    # mármol y muro del museo
    img = Image.new("RGBA", (T, T), P["marble"])
    d = ImageDraw.Draw(img)
    rect(d, 0, 0, 31, 0, P["marble_dark"])
    rect(d, 0, 0, 0, 31, P["marble_dark"])
    d.line([(4, 10), (12, 14), (20, 12)], fill=P["marble_dark"])
    out["Marmol"] = img
    img = noise_tile(P["wall"], shade(P["wall"], 0.9), shade(P["wall"], 1.08), seed=90, density=0.1)
    d = ImageDraw.Draw(img)
    rect(d, 0, 26, 31, 31, shade(P["wall"], 0.7))
    out["MuroMuseo"] = img
    # piso de la aldea y milpa
    out["TierraAldea"] = noise_tile(shade(P["earth"], 1.1), P["earth"], shade(P["earth"], 1.25), seed=100)
    img = noise_tile(P["earth_dark"], shade(P["earth_dark"], 0.85), P["earth"], seed=110)
    d = ImageDraw.Draw(img)
    for y in (6, 16, 26):
        d.line([(0, y), (31, y)], fill=shade(P["earth_dark"], 0.7))
    out["Surco"] = img
    # follaje denso: borde infranqueable de la selva
    img = noise_tile(P["leaf"], shade(P["leaf"], 0.75), P["leaf_light"], seed=120, density=0.3)
    d = ImageDraw.Draw(img)
    rnd = random.Random(121)
    for _ in range(7):
        cx, cy, r = rnd.randrange(0, 32), rnd.randrange(0, 32), rnd.randrange(5, 9)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=rnd.choice([P["leaf"], P["leaf_light"], shade(P["leaf"], 0.85)]))
    out["Follaje"] = img
    for name, img in out.items():
        img.save(TIL / f"{name}.png")


# ───────────────────────── Objetos del mundo ─────────────────────────

def tree(variant):
    img = new(64, 64)
    d = ImageDraw.Draw(img)
    d.ellipse([18, 55, 46, 63], fill=P["shadow"])
    rect(d, 28, 36, 35, 60, P["trunk"])
    rect(d, 28, 36, 29, 60, shade(P["trunk"], 0.8))
    rnd = random.Random(200 + variant)
    for _ in range(9):
        cx, cy = rnd.randrange(16, 48), rnd.randrange(10, 36)
        r = rnd.randrange(9, 14)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=P["leaf"])
    for _ in range(7):
        cx, cy = rnd.randrange(18, 44), rnd.randrange(8, 28)
        r = rnd.randrange(4, 8)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=P["leaf_light"])
    return outline(img)


def bush(fruit):
    img = new()
    d = ImageDraw.Draw(img)
    d.ellipse([5, 25, 27, 31], fill=P["shadow"])
    for cx, cy, r in ((11, 20, 7), (21, 20, 7), (16, 14, 8)):
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=P["leaf"])
    d.ellipse([12, 10, 19, 16], fill=P["leaf_light"])
    if fruit:
        for x, y in ((10, 18), (20, 14), (15, 22), (23, 21), (13, 12)):
            rect(d, x, y, x + 1, y + 1, P["mural_red"])
    return outline(img)


def campfire(frame):
    img = new()
    d = ImageDraw.Draw(img)
    d.ellipse([6, 24, 26, 31], fill=P["shadow"])
    for x0, x1 in ((7, 25), (9, 23)):
        d.line([(x0, 27), (x1, 23)], fill=P["trunk"], width=2)
        d.line([(x0, 23), (x1, 27)], fill=P["trunk"], width=2)
    for i, (x, y) in enumerate(((10, 25), (14, 27), (19, 27), (23, 25))):
        d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=P["rock"])
    h = [0, 2, 1][frame]
    d.polygon([(10, 24), (16, 8 - h), (22, 24)], fill=P["fire3"])
    d.polygon([(12, 24), (16, 12 - h), (20, 24)], fill=P["fire2"])
    d.polygon([(14, 24), (16, 16 - h), (18, 24)], fill=P["fire1"])
    return outline(img)


def palapa():
    img = new(96, 80)
    d = ImageDraw.Draw(img)
    d.ellipse([6, 70, 90, 79], fill=P["shadow"])
    rect(d, 14, 40, 81, 74, P["stucco"])  # muros
    rect(d, 14, 70, 81, 74, shade(P["stucco"], 0.85))
    rect(d, 42, 52, 53, 74, P["outline"])  # puerta
    d.polygon([(4, 44), (48, 4), (92, 44)], fill=P["thatch"])  # techo de palma
    for y in range(10, 44, 5):
        d.line([(48 - (y - 4) * 1.1, y), (48 + (y - 4) * 1.1, y)], fill=P["thatch_dark"])
    return outline(img)


def corn(frame=0):
    img = new()
    d = ImageDraw.Draw(img)
    d.ellipse([9, 27, 23, 31], fill=P["shadow"])
    rect(d, 15, 6, 16, 29, P["corn"])
    for y, s in ((10, -1), (15, 1), (20, -1), (24, 1)):
        d.line([(16, y), (16 + 7 * s, y - 4)], fill=P["corn"], width=2)
    rect(d, 17, 13, 19, 18, P["corn_cob"])
    rect(d, 14, 3, 17, 6, P["corn_cob"])
    return outline(img)


def vitrina(lit):
    img = new(32, 48)
    d = ImageDraw.Draw(img)
    rect(d, 4, 24, 27, 46, P["wall"])
    rect(d, 6, 4, 25, 24, (200, 230, 240, 110))
    rect(d, 6, 4, 25, 4, P["huipil"])
    color = P["cyan"] if lit else P["jade"]
    d.polygon([(13, 20), (16, 12), (19, 20)], fill=color)
    if lit:
        d.ellipse([10, 9, 22, 23], outline=P["cyan"])
    return outline(img)


def rock_obstacle():
    img = new()
    d = ImageDraw.Draw(img)
    d.ellipse([5, 24, 27, 31], fill=P["shadow"])
    d.ellipse([5, 12, 27, 29], fill=P["rock"])
    d.ellipse([9, 13, 20, 21], fill=shade(P["rock"], 1.12))
    return outline(img)


def museum_props():
    """Decoración de la sala maya: murales estilo Bonampak, letrero, bancas y plantas."""
    folder = SPR / "World"
    for v in range(2):
        img = new(64, 40); d = ImageDraw.Draw(img)
        rect(d, 0, 0, 63, 39, rgb("#3A2C2A"))                     # marco
        rect(d, 3, 3, 60, 36, rgb("#4FA3B8") if v == 0 else rgb("#C9A457"))  # fondo azul maya / ocre
        rnd = random.Random(300 + v)
        for i in range(3):                                        # figuras del mural
            x = 10 + i * 18
            rect(d, x, 14, x + 7, 30, rgb("#B8382E") if (i + v) % 2 == 0 else rgb("#E9D9B4"))
            d.ellipse([x, 6, x + 7, 13], fill=rgb("#A06A42"))
            rect(d, x - 1, 4, x + 8, 6, P["jade"])
        rect(d, 3, 32, 60, 34, rgb("#6E4B2E"))
        img.save(folder / f"Mural_{v}.png")
    img = new(64, 20); d = ImageDraw.Draw(img)
    rect(d, 0, 0, 63, 19, rgb("#2B1D16")); rect(d, 2, 2, 61, 17, rgb("#E8DDC4"))
    d.text((9, 4), "SALA MAYA", fill=rgb("#2B1D16"))
    img.save(folder / "Letrero.png")
    img = new(48, 24); d = ImageDraw.Draw(img)
    d.ellipse([4, 18, 44, 23], fill=P["shadow"])
    rect(d, 4, 8, 43, 13, P["trunk"]); rect(d, 4, 8, 43, 9, shade(P["trunk"], 1.25))
    rect(d, 7, 13, 9, 20, shade(P["trunk"], 0.7)); rect(d, 38, 13, 40, 20, shade(P["trunk"], 0.7))
    outline(img).save(folder / "Banca.png")
    img = new(); d = ImageDraw.Draw(img)
    d.ellipse([9, 27, 23, 31], fill=P["shadow"])
    d.polygon([(10, 20), (22, 20), (20, 29), (12, 29)], fill=rgb("#A0522D"))
    for cx, cy, r in ((16, 12, 6), (11, 15, 4), (21, 15, 4), (16, 7, 4)):
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=P["leaf_light"])
    outline(img).save(folder / "Planta.png")


def world_objects():
    folder = SPR / "World"
    folder.mkdir(parents=True, exist_ok=True)
    for v in range(3):
        tree(v).save(folder / f"Arbol_{v}.png")
    bush(False).save(folder / "Arbusto.png")
    bush(True).save(folder / "ArbustoFrutos.png")
    for f in range(3):
        campfire(f).save(folder / f"Fogata_{f}.png")
    palapa().save(folder / "Palapa.png")
    corn().save(folder / "Milpa.png")
    vitrina(False).save(folder / "Vitrina.png")
    vitrina(True).save(folder / "VitrinaBrillo.png")
    rock_obstacle().save(folder / "Piedra.png")
    museum_props()


# ───────────────────────── Íconos de objetos ─────────────────────────

def icon_canvas():
    return new(), None


def item_icons():
    icons = {}

    img = new(); d = ImageDraw.Draw(img)  # jícara (luch)
    d.ellipse([6, 12, 26, 28], fill=P["earth"]); d.ellipse([9, 12, 23, 17], fill=P["earth_dark"])
    rect(d, 6, 18, 26, 19, P["mural_red"]); icons["Jicara"] = img

    img = new(); d = ImageDraw.Draw(img)  # frutos silvestres
    for x, y in ((10, 14), (18, 12), (14, 20), (21, 20)):
        d.ellipse([x - 4, y - 4, x + 4, y + 4], fill=P["mural_red"])
    rect(d, 15, 5, 16, 10, P["leaf"]); icons["Frutos"] = img

    img = new(); d = ImageDraw.Draw(img)  # fragmento de jade
    d.polygon([(16, 4), (26, 14), (20, 28), (8, 24), (6, 12)], fill=P["jade"])
    d.polygon([(12, 12), (16, 9), (19, 14), (15, 18)], fill=shade(P["jade"], 1.3)); icons["Jade"] = img

    img = new(); d = ImageDraw.Draw(img)  # piedra
    d.ellipse([7, 10, 25, 26], fill=P["rock"]); d.ellipse([10, 12, 18, 18], fill=shade(P["rock"], 1.15)); icons["Piedra"] = img

    img = new(); d = ImageDraw.Draw(img)  # semillas de cacao
    for x, y in ((11, 13), (20, 12), (15, 21)):
        d.ellipse([x - 4, y - 5, x + 4, y + 5], fill=rgb("#6B3A22"))
        d.line([(x, y - 4), (x, y + 4)], fill=rgb("#4A2614"))
    icons["Cacao"] = img

    img = new(); d = ImageDraw.Draw(img)  # coa
    d.line([(8, 26), (22, 6)], fill=P["trunk"], width=3); d.polygon([(20, 4), (27, 3), (24, 10)], fill=P["rock_dark"]); icons["Coa"] = img

    img = new(); d = ImageDraw.Draw(img)  # camote
    d.ellipse([6, 11, 26, 22], fill=rgb("#B5503A")); d.point((12, 15), fill=P["outline"]); icons["Camote"] = img

    img = new(); d = ImageDraw.Draw(img)  # mazorca de maíz
    d.ellipse([11, 4, 21, 28], fill=P["corn_cob"]); d.polygon([(10, 28), (8, 12), (14, 26)], fill=P["corn"]); icons["Maiz"] = img

    img = new(); d = ImageDraw.Draw(img)  # cuchillo de obsidiana
    d.polygon([(8, 24), (22, 6), (25, 9), (12, 26)], fill=rgb("#2A2A33")); rect(d, 6, 24, 11, 28, P["trunk"]); icons["Cuchillo"] = img

    img = new(); d = ImageDraw.Draw(img)  # waaj (tortilla)
    d.ellipse([5, 9, 27, 25], fill=rgb("#E9D59A")); d.point((12, 14), fill=rgb("#B99B55")); d.point((20, 18), fill=rgb("#B99B55")); icons["Waaj"] = img

    for name, img in icons.items():
        img = outline(img)
        img.save(ICO / f"{name}.png")
        # silueta gris para el estado "???" (GDD: #6E6E6E)
        sil = img.copy()
        px = sil.load()
        for y in range(sil.size[1]):
            for x in range(sil.size[0]):
                if px[x, y][3] > 0:
                    px[x, y] = (110, 110, 110, 255) if px[x, y] != P["outline"] else (70, 70, 70, 255)
        sil.save(ICO / f"{name}_silueta.png")


def ui_icons():
    """Íconos 16x16 de las barras (GDD: ícono además del color, accesible para daltonismo)."""
    folder = ICO / "UI"
    folder.mkdir(parents=True, exist_ok=True)
    img = new(16, 16); d = ImageDraw.Draw(img)
    d.ellipse([1, 2, 8, 9], fill=P["mural_red"]); d.ellipse([7, 2, 14, 9], fill=P["mural_red"])
    d.polygon([(1, 6), (14, 6), (8, 14)], fill=P["mural_red"]); outline(img).save(folder / "Vida.png")
    img = new(16, 16); d = ImageDraw.Draw(img)
    d.ellipse([2, 3, 13, 13], fill=rgb("#E9D59A")); d.point((6, 7), fill=rgb("#B99B55")); outline(img).save(folder / "Hambre.png")
    img = new(16, 16); d = ImageDraw.Draw(img)
    d.polygon([(8, 1), (13, 9), (3, 9)], fill=P["water_light"]); d.ellipse([3, 6, 13, 14], fill=P["water_light"])
    outline(img).save(folder / "Sed.png")
    img = new(16, 16); d = ImageDraw.Draw(img)
    d.polygon([(8, 1), (14, 7), (11, 14), (4, 14), (2, 7)], fill=P["jade"]); outline(img).save(folder / "Intento.png")
    img = new(16, 16); d = ImageDraw.Draw(img)
    rect(d, 2, 2, 13, 13, rgb("#F2E8C9")); d.text((4, 2), "E", fill=P["outline"]); outline(img).save(folder / "TeclaE.png")
    img = new(8, 8); d = ImageDraw.Draw(img)
    rect(d, 0, 0, 7, 7, (255, 255, 255, 255)); img.save(folder / "Pixel.png")
    # viñeta radial blanca (se tiñe de rojo en la UI al recibir daño)
    w, h = 256, 144
    img = new(w, h); px = img.load()
    for y in range(h):
        for x in range(w):
            dx, dy = (x - w / 2) / (w / 2), (y - h / 2) / (h / 2)
            dist = math.sqrt(dx * dx + dy * dy)
            a = max(0.0, min(1.0, (dist - 0.55) / 0.6))
            px[x, y] = (255, 255, 255, int(255 * a * a))
    img.save(folder / "Vinieta.png")
    # marcador de objetivo: flecha hacia abajo (sobre el destino) y flecha de borde de pantalla
    img = new(16, 16); d = ImageDraw.Draw(img)
    d.polygon([(2, 3), (13, 3), (7, 13)], fill=rgb("#FFD24A")); d.polygon([(5, 4), (10, 4), (7, 9)], fill=rgb("#FFF0A0"))
    outline(img).save(folder / "Marcador.png")
    img = new(16, 16); d = ImageDraw.Draw(img)
    d.polygon([(3, 2), (14, 8), (3, 14), (6, 8)], fill=rgb("#FFD24A"))
    outline(img).save(folder / "FlechaBorde.png")


def title_art():
    """Fondo del menú (400x225): selva al atardecer, cenote y el glifo de jade brillando."""
    w, h = 400, 225
    img = Image.new("RGBA", (w, h))
    d = ImageDraw.Draw(img)
    for y in range(h):  # cielo: violeta → naranja (colores del viaje en el tiempo + atardecer)
        t = y / h
        c = (int(70 + 170 * t), int(40 + 70 * t), int(110 - 40 * t), 255)
        d.line([(0, y), (w, y)], fill=c)
    d.ellipse([280, 40, 340, 100], fill=rgb("#FFD9A0"))
    # pirámide al fondo
    d.polygon([(120, 150), (175, 70), (230, 150)], fill=rgb("#6C5A6E"))
    for k in range(5):
        y = 82 + k * 14
        d.line([(175 - (y - 70) * 0.65, y), (175 + (y - 70) * 0.65, y)], fill=rgb("#544557"))
    rect(d, 166, 62, 184, 72, rgb("#544557"))
    # selva en primer plano
    rnd = random.Random(5)
    for _ in range(70):
        x, y, r = rnd.randrange(-10, w + 10), rnd.randrange(140, 200), rnd.randrange(12, 28)
        d.ellipse([x - r, y - r, x + r, y + r], fill=rnd.choice([P["leaf"], shade(P["leaf"], 0.8), P["leaf_light"]]))
    rect(d, 0, 195, w, h, shade(P["leaf"], 0.6))
    # cenote con reflejo cian
    d.ellipse([140, 178, 260, 214], fill=P["water_deep"])
    d.ellipse([155, 184, 245, 208], fill=P["water"])
    # glifo de jade flotando
    d.polygon([(200, 120), (214, 136), (206, 156), (190, 152), (186, 134)], fill=P["jade"])
    d.ellipse([178, 112, 222, 164], outline=P["cyan"])
    d.ellipse([170, 104, 230, 172], outline=P["violet"])
    img.save(ICO / "UI" / "TituloFondo.png")

    # anillo blanco para el efecto del viaje en el tiempo (se tiñe cian/violeta)
    s = 128
    ring = new(s, s); px = ring.load()
    for y in range(s):
        for x in range(s):
            r = math.hypot(x - s / 2 + 0.5, y - s / 2 + 0.5)
            a = max(0.0, 1.0 - abs(r - 54) / 8)
            if a > 0:
                px[x, y] = (255, 255, 255, int(255 * a))
    ring.save(ICO / "UI" / "Anillo.png")


def fx():
    folder = SPR / "FX"
    folder.mkdir(parents=True, exist_ok=True)
    img = new(8, 8); d = ImageDraw.Draw(img)
    d.ellipse([1, 1, 6, 6], fill=(255, 255, 255, 255)); img.save(folder / "Particula.png")
    img = new(16, 16); d = ImageDraw.Draw(img)
    d.ellipse([2, 2, 13, 13], fill=P["rock"]); outline(img).save(folder / "PiedraLanzada.png")


if __name__ == "__main__":
    characters()
    enemies()
    tiles()
    world_objects()
    item_icons()
    ui_icons()
    title_art()
    fx()
    total = sum(1 for _ in (ROOT / "Assets" / "Art").rglob("*.png"))
    print(f"OK: {total} PNG generados en Assets/Art")
