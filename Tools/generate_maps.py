"""
Mapas de las zonas como texto (un carácter = un tile). Los lee el constructor de escenas de Unity.
Leyenda:
  .  pasto            ,  pasto con flores     g  hierba alta (serpientes)
  =  sacbé (camino)   W  agua (cenote)        R  roca caliza (colisión)
  #  follaje denso    T  árbol                B  arbusto        F  arbusto con frutos
  K  piedra grande    P  inicio del jugador   C  fogata (guardado)
  J  objeto "???" (jícara)  o  piedra recogible  S  Sak Nikte'
  w  orilla para beber      x  serpiente           X  salida de la zona
Ejecutar: python -I Tools/generate_maps.py
"""
import math
import random
from pathlib import Path

OUT = Path(__file__).resolve().parent.parent / "Assets" / "Data" / "Maps"
OUT.mkdir(parents=True, exist_ok=True)


def blank(w, h, fill="."):
    return [[fill] * w for _ in range(h)]


def put(g, x, y, c):
    if 0 <= y < len(g) and 0 <= x < len(g[0]):
        g[y][x] = c


def hline(g, x0, x1, y, c, width=1):
    for x in range(min(x0, x1), max(x0, x1) + 1):
        for k in range(width):
            put(g, x, y + k, c)


def vline(g, x, y0, y1, c, width=1):
    for y in range(min(y0, y1), max(y0, y1) + 1):
        for k in range(width):
            put(g, x + k, y, c)


def zona1():
    W, H = 40, 30
    g = blank(W, H)
    rnd = random.Random(7)
    for y in range(H):
        for x in range(W):
            if rnd.random() < 0.06:
                g[y][x] = ","

    # borde de selva (2 tiles), con hueco al norte para la salida hacia la aldea
    for y in range(H):
        for x in range(W):
            if x < 2 or x >= W - 2 or y < 2 or y >= H - 2:
                g[y][x] = "#"
    for x in range(24, 28):
        for y in range(0, 2):
            g[y][x] = "="

    # hierba alta con serpientes (atajo peligroso entre el claro y el cenote)
    for y in range(13, 23):
        for x in range(16, 25):
            g[y][x] = "g"

    # cenote: agua elíptica con borde de roca; la orilla oeste queda abierta para beber
    cx, cy, rx, ry = 32, 15, 5.2, 4.6
    for y in range(H):
        for x in range(W):
            d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
            if d <= 1.0:
                g[y][x] = "W"
            elif d <= 1.45 and x >= cx - 2:
                g[y][x] = "R"

    # sacbé: claro inicial → norte → este hacia el cenote → norte a la salida
    hline(g, 4, 14, 24, "=", 2)
    vline(g, 13, 11, 25, "=", 2)
    hline(g, 13, 26, 11, "=", 2)
    vline(g, 24, 2, 12, "=", 2)
    vline(g, 26, 2, 3, "=", 2)

    # objetos
    put(g, 6, 24, "P")
    put(g, 13, 18, "J")              # objeto desconocido en el camino (storyboard viñeta 06)
    put(g, 25, 17, "C")              # fogata junto al cenote
    put(g, 25, 15, "S")              # Sak Nikte' en la orilla
    put(g, 26, 15, "w")              # punto para beber
    for x, y in ((19, 16), (22, 20), (18, 21)):
        put(g, x, y, "x")
    for x, y in ((8, 21), (20, 9), (29, 23)):
        put(g, x, y, "o")
    for x, y in ((5, 20), (9, 26), (27, 8), (22, 25)):
        put(g, x, y, "F")
    for x, y in ((11, 22), (16, 25), (31, 22), (7, 14), (19, 7)):
        put(g, x, y, "B")
    for x, y in ((10, 9), (34, 25), (28, 25)):
        put(g, x, y, "K")
    trees = [(4, 5), (8, 6), (5, 11), (9, 15), (4, 17), (17, 4), (21, 5), (30, 5), (34, 7), (36, 4),
             (11, 4), (15, 8), (6, 8), (35, 22), (25, 26), (19, 26), (3, 26), (12, 27), (33, 26), (29, 4)]
    for x, y in trees:
        if g[y][x] in ".,":
            g[y][x] = "T"
    return g


def museo():
    """Sala maya del museo (presente). Leyenda: # muro · m mármol · V vitrina · J vitrina del jade ·
    M maestra · N compañero · P inicio."""
    W, H = 24, 13
    g = blank(W, H, "m")
    for y in range(H):
        for x in range(W):
            if y < 2 or y == H - 1 or x == 0 or x == W - 1:
                g[y][x] = "#"
    for x in (4, 8, 12, 16):
        put(g, x, 2, "V")
    put(g, 20, 2, "J")            # el jade, al fondo de la sala
    for x in (6, 14):
        put(g, x, 6, "V")         # vitrinas centrales
    put(g, 9, 9, "M")
    put(g, 15, 9, "N")
    put(g, 3, 10, "P")
    # decoración: murales y letrero sobre el muro (fila 1), bancas y plantas
    for x in (2, 10, 18):
        put(g, x, 1, "D")
    put(g, 6, 1, "L")
    for x in (5, 13):
        put(g, x, 9, "b")
    for x, y in ((1, 3), (22, 3), (1, 11), (22, 11)):
        put(g, x, y, "p")
    return g


def save(name, g):
    text = "\n".join("".join(row) for row in g)
    (OUT / f"{name}.txt").write_text(text, encoding="utf-8")
    print(f"{name}: {len(g[0])}x{len(g)}")
    print(text)


if __name__ == "__main__":
    save("Zona1_Selva", zona1())
    save("Prologo_Museo", museo())
