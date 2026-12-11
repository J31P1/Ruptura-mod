# Espinheiro do Sineiro Afogado (ataque estilo Vilethorn): dois quadros 32x32 apontando para a direita.
# P120 = segmento do caule (emenda com o seguinte), P121 = ponta. Desenhado em código, sem gerador.
import math, sys
from PIL import Image

FORA = (9, 30, 34, 255); SOMBRA = (18, 68, 70, 255); BASE = (30, 110, 100, 255); LUZ = (70, 180, 150, 255); BRILHO = (150, 230, 200, 255)
E_FORA = (40, 50, 48, 255); E_BASE = (170, 200, 170, 255); E_LUZ = (236, 246, 222, 255)
CRACA = (200, 150, 110, 255)

def caule(im, x0, x1, meia, afina=False):
    px = im.load()
    for x in range(x0, x1 + 1):
        cy = 15.5 + 2.0 * math.sin(2 * math.pi * x / 32.0)
        m = meia
        if afina:
            k = (x - x0) / max(1, (x1 - x0))
            m = max(0.6, meia * (1 - k ** 1.6))
        topo = int(round(cy - m)); base = int(round(cy + m))
        for y in range(topo - 1, base + 2):
            if not (0 <= y < 32): continue
            if y == topo - 1 or y == base + 1: c = FORA
            elif y == topo: c = LUZ
            elif y == topo + 1 and m > 2: c = BASE if (x % 5) else BRILHO
            elif y >= base - 1 and m > 1.5: c = SOMBRA
            else: c = BASE
            px[x, y] = c
    return px

def espinho(im, x, lado, alt=8, incl=3):
    # triângulo saindo do caule em x, para cima (lado=-1) ou para baixo (lado=1), inclinado para a frente
    px = im.load()
    cy = 15.5 + 2.0 * math.sin(2 * math.pi * x / 32.0)
    y0 = int(round(cy + lado * 3))
    for k in range(alt):
        larg = max(1, int(round(3 * (1 - k / alt) + 0.5)))
        xx = x + int(round(incl * k / alt))
        y = y0 + lado * k
        if not (0 <= y < 32): continue
        for dx in range(-larg // 2 - 1, larg - larg // 2 + 1):
            X = xx + dx
            if not (0 <= X < 32): continue
            borda = dx == -larg // 2 - 1 or dx == larg - larg // 2
            if borda:
                if px[X, y][3] == 0 or px[X, y] == FORA: px[X, y] = E_FORA
            else:
                px[X, y] = E_LUZ if k >= alt - 3 else (E_BASE if dx <= 0 else E_LUZ)
    yt = y0 + lado * alt
    if 0 <= yt < 32 and 0 <= xx < 32: px[xx, yt] = E_FORA

def segmento():
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    caule(im, 0, 31, 3.2)
    espinho(im, 4, -1, 9, 4); espinho(im, 12, 1, 8, 4); espinho(im, 20, -1, 8, 3); espinho(im, 27, 1, 7, 3)
    px = im.load()
    for (x, y) in ((9, 17), (17, 14), (24, 18)): px[x, y] = CRACA
    return im

def ponta():
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0))
    caule(im, 0, 25, 3.2, afina=True)
    espinho(im, 3, -1, 8, 4); espinho(im, 9, 1, 7, 4); espinho(im, 14, -1, 5, 3)
    px = im.load()
    # a ponta termina num esporão claro
    for k, (x, y) in enumerate(((24, 16), (25, 16), (26, 16), (27, 15), (28, 15), (29, 14))):
        px[x, y] = E_LUZ if k > 1 else E_BASE
        for dy in (-1, 1):
            if 0 <= y + dy < 32 and px[x, y + dy][3] == 0: px[x, y + dy] = E_FORA
    px[30, 14] = E_FORA
    px[6, 17] = CRACA
    return im

if __name__ == '__main__':
    dest = sys.argv[1] if len(sys.argv) > 1 else '.'
    segmento().save(f'{dest}/P120.png'); ponta().save(f'{dest}/P121.png')
