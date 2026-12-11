# Ícones das relíquias (0.7.1), 32x32, desenhados em código: formas simples sem suavização, depois uma luz vinda de
# cima à esquerda (borda clara em cima, escura embaixo), o contorno escuro puxado para a cor da relíquia e um brilho.
# Uso: python3 reliquias_icones.py <pasta de saída>
import sys, os, math
from PIL import Image, ImageDraw

W = 32
def mix(a, b, k): return tuple(int(round(a[i] + (b[i] - a[i]) * max(0, min(1, k)))) for i in range(3))
def claro(c, k): return mix(c, (255, 255, 255), k)
def escuro(c, k): return mix(c, (14, 10, 22), k)

def nova():
    im = Image.new('RGBA', (W, W), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)

def luz(im, forca=0.35):
    px = im.load()
    a = [[px[x, y][3] for x in range(W)] for y in range(W)]
    for y in range(W):
        for x in range(W):
            if a[y][x] == 0: continue
            r, g, b, al = px[x, y]
            cima = y == 0 or a[y - 1][x] == 0 or (x > 0 and a[y][x - 1] == 0)
            baixo = y == W - 1 or a[y + 1][x] == 0 or (x < W - 1 and a[y][x + 1] == 0)
            if cima and not baixo: r, g, b = claro((r, g, b), forca)
            elif baixo and not cima: r, g, b = escuro((r, g, b), forca)
            px[x, y] = (r, g, b, al)

def contorno(im, cor):
    px = im.load()
    c = escuro(cor, 0.82) + (255,)
    cheio = [[px[x, y][3] > 0 for x in range(W)] for y in range(W)]
    for y in range(W):
        for x in range(W):
            if cheio[y][x]: continue
            if any(0 <= x + dx < W and 0 <= y + dy < W and cheio[y + dy][x + dx] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[x, y] = c

def brilho(im, x, y, cor):
    px = im.load()
    for dx, dy, a in ((0, 0, 255), (1, 0, 150), (-1, 0, 150), (0, 1, 150), (0, -1, 150)):
        if 0 <= x + dx < W and 0 <= y + dy < W:
            px[x + dx, y + dy] = claro(cor, 0.7) + (a,) if (dx or dy) else (255, 255, 255, 255)

def rl01():   # Passo do Véu: chave fantasma com um véu caindo do anel
    cor = (140, 220, 255)
    im, d = nova()
    metal, sombra = (170, 210, 235), (90, 130, 170)
    d.ellipse((4, 3, 15, 14), fill=metal)
    d.ellipse((7, 6, 12, 11), fill=(0, 0, 0, 0))
    for i in range(14):                       # a haste em diagonal
        x, y = 13 + i, 12 + i
        d.rectangle((x - 1, y - 1, x + 1, y), fill=metal if i % 4 else sombra)
    d.polygon([(22, 24), (25, 21), (27, 23), (24, 26)], fill=metal)       # dentes
    d.polygon([(25, 27), (28, 24), (29, 26), (27, 28)], fill=metal)
    # o véu: tecido translúcido descendo do anel
    for y in range(12, 28):
        larg = 2 + (y - 12) // 3
        for x in range(4 - (y - 12) // 6, 4 + larg):
            if 0 <= x < W and not ((x * 3 + y) % 7 == 0 and y > 16):
                im.putpixel((x, y), claro(cor, 0.55 if (x + y // 2) % 3 else 0.3) + (215,))
    luz(im); contorno(im, cor); brilho(im, 6, 4, cor)
    return im

def rl02():   # Ampulheta da Maré Parada
    cor = (140, 230, 240)
    im, d = nova()
    madeira = (150, 100, 60)
    d.rectangle((7, 3, 24, 6), fill=madeira); d.rectangle((7, 25, 24, 28), fill=madeira)
    d.rectangle((8, 6, 9, 25), fill=(120, 80, 50)); d.rectangle((22, 6, 23, 25), fill=(120, 80, 50))
    vidro = claro(cor, 0.6) + (130,)
    d.polygon([(10, 7), (21, 7), (17, 15), (14, 15)], fill=vidro)
    d.polygon([(14, 16), (17, 16), (21, 24), (10, 24)], fill=vidro)
    d.polygon([(12, 20), (19, 20), (21, 24), (10, 24)], fill=(50, 120, 190))           # a água embaixo
    d.polygon([(11, 8), (20, 8), (19, 10), (12, 10)], fill=(70, 150, 210))              # a água que sobrou em cima
    d.point([(15, 16), (16, 17), (15, 18)], fill=(230, 252, 255))                       # a gota parada no meio
    luz(im, 0.3); contorno(im, cor); brilho(im, 12, 12, cor)
    return im

def rl03():   # Égide do Limiar: escudo de pipa com cruz de ouro
    cor = (255, 210, 120)
    im, d = nova()
    ouro, prata = (230, 180, 80), (200, 206, 222)
    d.polygon([(5, 4), (26, 4), (26, 14), (16, 29), (15, 29), (5, 14)], fill=ouro)
    d.polygon([(7, 6), (24, 6), (24, 14), (16, 26), (15, 26), (7, 14)], fill=prata)
    d.rectangle((14, 7, 17, 23), fill=ouro); d.rectangle((9, 11, 22, 13), fill=ouro)
    d.rectangle((15, 9, 16, 12), fill=claro(ouro, 0.5))
    luz(im); contorno(im, cor); brilho(im, 9, 7, cor)
    return im

def rl04():   # Asas da Cicatriz: par de asas com uma gema rachada no meio
    cor = (120, 190, 255)
    im, d = nova()
    for s in (-1, 1):
        for k in range(4):                    # penas, das de cima para as de baixo
            x0 = 16 + s * 3
            x1 = 16 + s * (14 - k * 2)
            y0, y1 = 9 + k * 4, 12 + k * 4
            pts = [(x0, y0), (x1, y0 - 3 + k), (x1 - s * 2, y1), (x0, y1 + 1)]
            d.polygon(pts, fill=mix((210, 235, 255), (80, 130, 220), k / 3))
    d.polygon([(16, 9), (19, 14), (16, 21), (13, 14)], fill=(235, 245, 255))
    d.line([(17, 11), (15, 15), (17, 18)], fill=(60, 110, 220))                          # a cicatriz na gema
    luz(im, 0.3); contorno(im, cor); brilho(im, 15, 11, cor)
    return im

def rl05():   # Coração Bifronte: metade roxa, metade vermelha, costurado no meio
    cor = (200, 90, 200)
    im, d = nova()
    roxo, verm = (170, 70, 180), (210, 50, 70)
    d.ellipse((4, 6, 16, 18), fill=roxo); d.ellipse((15, 6, 27, 18), fill=verm)
    d.polygon([(4, 13), (16, 13), (16, 28)], fill=roxo); d.polygon([(16, 13), (27, 13), (16, 28)], fill=verm)
    for y in range(9, 26, 3):                 # pontos da costura
        d.point([(15, y), (17, y + 1), (16, y + 1)], fill=(240, 230, 220))
    d.point([(7, 9), (8, 9), (7, 10)], fill=claro(roxo, 0.6))
    luz(im); contorno(im, cor); brilho(im, 22, 9, (255, 150, 160))
    return im

def rl06():   # Coroa de Espelhos: coroa de prata com três cacos de espelho por pontas
    cor = (220, 230, 255)
    im, d = nova()
    prata = (190, 196, 214)
    d.rectangle((5, 19, 26, 26), fill=prata)
    espelho = (170, 220, 250)
    for cx, alt in ((9, 9), (16, 4), (23, 9)):
        d.polygon([(cx - 3, 19), (cx, alt), (cx + 3, 19)], fill=espelho)
        d.line([(cx - 1, 17), (cx, alt + 3)], fill=(245, 252, 255))
    for x, c in ((9, (120, 200, 255)), (16, (255, 120, 180)), (23, (120, 200, 255))):
        d.rectangle((x - 1, 21, x + 1, 23), fill=c)
    luz(im, 0.3); contorno(im, cor); brilho(im, 16, 6, cor)
    return im

def rl07():   # Olho do Eclipse: amuleto de disco negro com coroa de fogo, preso num cordão
    cor = (255, 110, 60)
    im, d = nova()
    d.arc((9, 0, 22, 12), 180, 360, fill=(120, 80, 50), width=2)
    for i in range(12):                       # raios da coroa
        a = i * math.pi / 6
        x, y = 16 + math.cos(a) * 13, 18 + math.sin(a) * 12
        d.line([(16 + math.cos(a) * 8, 18 + math.sin(a) * 8), (x, y)], fill=(255, 150, 60) if i % 2 else (255, 210, 120), width=2)
    d.ellipse((7, 9, 25, 27), fill=(255, 120, 50))
    d.ellipse((9, 11, 23, 25), fill=(20, 12, 24))
    d.ellipse((13, 15, 19, 21), fill=(60, 20, 30))
    d.point([(15, 17), (16, 17)], fill=(255, 200, 120))                                  # o olho que brilha no escuro
    luz(im, 0.25); contorno(im, cor); brilho(im, 11, 12, cor)
    return im

def rl08():   # Carretel do Primeiro Fio: carretel de ouro com o fio enrolado e uma ponta solta
    cor = (255, 235, 170)
    im, d = nova()
    ouro = (220, 170, 80)
    d.rectangle((6, 4, 25, 7), fill=ouro); d.rectangle((6, 24, 25, 27), fill=ouro)
    for y in range(8, 24):
        c = (255, 230, 150) if y % 2 else (230, 190, 100)
        d.line([(9, y), (22, y)], fill=c)
    d.line([(9, 8), (9, 23)], fill=(200, 150, 70))
    pts = [(22 + t / 12 * 7, 16 + math.sin(t / 12 * math.pi * 1.5) * 5) for t in range(13)]   # a ponta solta, em curva
    d.line(pts, fill=(255, 245, 200), width=1)
    luz(im, 0.3); contorno(im, cor); brilho(im, 8, 5, cor)
    return im

RELIQUIAS = [rl01, rl02, rl03, rl04, rl05, rl06, rl07, rl08]

if __name__ == '__main__':
    saida = sys.argv[1]
    os.makedirs(saida, exist_ok=True)
    for i, f in enumerate(RELIQUIAS):
        f().save(os.path.join(saida, f'RL{i + 1:02}.png'))
    print('feito', len(RELIQUIAS))
