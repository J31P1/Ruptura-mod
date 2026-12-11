# Arte dos 5 biomas subterrâneos das dimensões (0.8.0n), sem gerar nada novo na PixelLab:
# - 3 blocos no formato do jogo base (molde de arte/vanilla/tiles recolorido com rampas de cor feitas aqui):
#   Lodo do Pesadelo (Leito dos Pesadelos), Raiz de Cristal (Raízes do Sono) e Crosta de Escória (Fundo da Escória);
# - enfeites desenhados aqui, pixel a pixel: Olho do Pesadelo (2x2, fechado/meio/aberto), Vagoneta Abandonada (3x2),
#   Fumarola de Escória (2x1) e Nó Solto (1x3, três jeitos);
# - a Bolha de Pesadelo (inimigo, 4 quadros);
# - os 7 inimigos do Sonho Afogado, montados das animações já geradas (arte/bruto/inimigos/anim/sonho);
# - o fundo subterrâneo do Sonho (arte/bruto/fundos/sonho_fundo), que estava sem uso.
# Escreve em Content/Biomas e gera Content/Biomas/BiomasSub.g.cs. Uso: cd /tmp && python3 -I biomas_sub_assets.py
import os
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
BR = R + '/arte/bruto'
V = R + '/arte/vanilla/tiles'
OUT = R + '/src/Ruptura/Content/Biomas'


def lum(a):
    return a[..., 0] * 0.3 + a[..., 1] * 0.59 + a[..., 2] * 0.11


def sat(a):
    mx = a[..., :3].max(-1).astype(float)
    mn = a[..., :3].min(-1).astype(float)
    return np.where(mx > 0, (mx - mn) / np.maximum(mx, 1), 0)


def rampa(*paradas, n=64):
    """rampa de n cores passando pelas paradas (do escuro ao claro)"""
    p = np.array(paradas, float)
    t = np.linspace(0, len(p) - 1, n)
    i = np.minimum(t.astype(int), len(p) - 2)
    f = (t - i)[:, None]
    return np.clip(p[i] * (1 - f) + p[i + 1] * f, 0, 255).astype(np.uint8)


# nome: (molde, rampa da base, rampa da gema ou None)
BLOCOS = {
    'LodoDoPesadelo': (59, rampa((22, 6, 34), (58, 18, 82), (112, 42, 142), (170, 92, 205), (222, 160, 242)), None),
    'RaizDeCristal': (63, rampa((10, 18, 44), (26, 46, 96), (52, 88, 150), (84, 128, 188)),
                      rampa((40, 120, 230), (90, 190, 255), (170, 235, 255), (236, 252, 255))),
    # a crosta usa o molde da pedra: os pixels mais escuros (frestas e beiradas) viram o magma aceso por baixo
    'CrostaDeEscoria': (1, rampa((20, 14, 13), (44, 30, 27), (74, 52, 44), (108, 80, 66)),
                        rampa((170, 40, 8), (232, 104, 20), (255, 178, 60), (255, 230, 140))),
}
ESCUROS = {'CrostaDeEscoria': 0.13}   # fração dos pixels mais escuros que vira "gema" (em vez da saturação)

os.makedirs(f'{OUT}/Blocos', exist_ok=True)
for nome, (molde, r_base, r_gema) in BLOCOS.items():
    tpl = np.array(Image.open(f'{V}/Tiles_{molde}.png').convert('RGBA'))
    a = tpl[..., 3] > 0
    st = sat(tpl)
    if nome in ESCUROS:
        Lt = lum(tpl.astype(float))
        corte = np.quantile(Lt[a], ESCUROS[nome])
        eh_gema = a & (Lt <= corte)
    else:
        eh_gema = a & ((st > 0.42) if r_gema is not None else np.zeros(a.shape, bool))
    eh_base = a & ~eh_gema
    out = tpl.copy()
    L = lum(tpl.astype(float))
    for classe, r in ((eh_base, r_base), (eh_gema, r_gema)):
        if r is None or classe.sum() == 0:
            continue
        vals = L[classe]
        q = np.argsort(np.argsort(vals)) / max(1, len(vals) - 1)
        out[classe, :3] = r[(q * (len(r) - 1)).astype(int)]
    Image.fromarray(out).save(f'{OUT}/Blocos/{nome}.png')
    Image.fromarray(out[18:34, 18:34]).save(f'{OUT}/Blocos/{nome}_Item.png')
    print(nome, 'molde', molde, 'base', int(eh_base.sum()), 'gema', int(eh_gema.sum()))


# ---------------------------------------------------------------- desenho à mão (pixel a pixel)
def tela(w, h):
    return np.zeros((h, w, 4), np.uint8)


def px(im, x, y, c, a=255):
    if 0 <= x < im.shape[1] and 0 <= y < im.shape[0]:
        im[y, x] = (c[0], c[1], c[2], a)


def contorno(im, cor):
    """põe um contorno de 1 px em volta do que já foi desenhado"""
    a = im[..., 3] > 0
    viz = np.zeros_like(a)
    viz[1:, :] |= a[:-1, :]
    viz[:-1, :] |= a[1:, :]
    viz[:, 1:] |= a[:, :-1]
    viz[:, :-1] |= a[:, 1:]
    borda = viz & ~a
    im[borda] = (cor[0], cor[1], cor[2], 255)


def em_quadros(im, cols, rows):
    """corta um desenho de cols x rows blocos de 16 px no formato de folha do jogo (2 px de folga entre os pedaços)"""
    out = np.zeros((rows * 18, cols * 18, 4), np.uint8)
    for cy in range(rows):
        for cx in range(cols):
            out[cy * 18:cy * 18 + 16, cx * 18:cx * 18 + 16] = im[cy * 16:cy * 16 + 16, cx * 16:cx * 16 + 16]
    return out


def mistura(c1, c2, t):
    return tuple(int(c1[k] * (1 - t) + c2[k] * t) for k in range(3))


os.makedirs(f'{OUT}/Sub', exist_ok=True)


# Olho do Pesadelo: um caroço de carne roxa grudado na parede, com um olho que abre quando alguém passa
def olho(estado):
    im = tela(32, 32)
    cx, cy = 15.5, 16.0
    for y in range(32):
        for x in range(32):
            d = ((x - cx) / 14.5) ** 2 + ((y - cy) / 11.5) ** 2
            if d <= 1:
                t = min(1, d)
                c = mistura((118, 52, 128), (52, 18, 64), t ** 1.6)
                px(im, x, y, c)
    # veias
    rng = np.random.default_rng(7)
    for v in range(5):
        x, y = rng.integers(4, 28), rng.integers(7, 25)
        for k in range(rng.integers(4, 8)):
            if im[y, x, 3] > 0:
                px(im, x, y, (40, 10, 50))
            x += rng.integers(-1, 2)
            y += rng.integers(-1, 2)
            x, y = int(np.clip(x, 0, 31)), int(np.clip(y, 0, 31))
    contorno(im, (24, 6, 30))
    abertura = {0: 0.0, 1: 2.6, 2: 6.5}[estado]
    for x in range(7, 25):
        u = (x - 15.5) / 9.0
        meia = abertura * max(0.0, 1 - u * u)
        cima, baixo = cy - meia * 0.75, cy + meia * 0.55
        for y in range(32):
            if cima <= y <= baixo and abertura > 0:
                # esclera com o íris vermelho no meio
                di = ((x - 15.5) ** 2 + (y - cy) ** 2) ** 0.5
                if di <= 1.6:
                    c = (12, 0, 14)
                elif di <= 4.4:
                    c = mistura((236, 70, 46), (130, 12, 32), di / 4.4)
                else:
                    c = (226, 206, 230) if (x + y) % 7 else (200, 120, 140)
                px(im, x, y, c)
        # pálpebra: linha escura em cima, cílios e a dobra de baixo
        yc = int(round(cima)) - (0 if abertura > 0 else 0)
        px(im, x, yc, (18, 2, 22))
        if abertura > 0:
            px(im, x, int(round(baixo)) + 1, (40, 10, 46))
        if x in (9, 12, 15, 18, 21) and abertura < 3:
            px(im, x, yc + 1, (18, 2, 22))
            px(im, x - 1 if x < 15 else x + 1, yc + 2, (18, 2, 22))
        px(im, x, yc - 1, (150, 80, 160))
    if estado == 2:
        px(im, 14, 13, (255, 255, 255))
        px(im, 13, 14, (255, 230, 230))
    return im


folha = np.concatenate([em_quadros(olho(e), 2, 2) for e in range(3)], axis=0)
Image.fromarray(folha).save(f'{OUT}/Sub/OlhoDoPesadelo.png')
print('OlhoDoPesadelo', folha.shape)


# Vagoneta Abandonada: carrinho de mina de ferro enferrujado, com minério em cima
def vagoneta():
    im = tela(48, 32)
    ferro = (104, 88, 76)
    for y in range(9, 26):
        recuo = (y - 9) // 5
        for x in range(4 + recuo, 44 - recuo):
            t = (y - 9) / 17
            c = mistura((128, 106, 88), (62, 50, 44), t)
            if y in (12, 20):
                c = mistura(c, (40, 32, 30), 0.6)
            if (x - 4) % 9 == 0:
                c = mistura(c, (150, 120, 96), 0.5)
            px(im, x, y, c)
    for x in range(3, 45):
        px(im, x, 9, (150, 128, 108))
    # ferrugem
    rng = np.random.default_rng(3)
    for _ in range(40):
        x, y = rng.integers(6, 42), rng.integers(10, 25)
        if im[y, x, 3]:
            px(im, x, y, (150, 72, 36))
    # minério por cima
    for k in range(14):
        cx, cyy, r = rng.integers(8, 40), rng.integers(4, 9), rng.integers(2, 4)
        for y in range(cyy - r, cyy + r + 1):
            for x in range(cx - r, cx + r + 1):
                if (x - cx) ** 2 + (y - cyy) ** 2 <= r * r and y < 10:
                    c = mistura((150, 140, 136), (70, 64, 66), (y - (cyy - r)) / (2 * r + 1))
                    if rng.random() < 0.15:
                        c = (214, 160, 120)
                    px(im, x, y, c)
    # rodas
    for wx in (13, 35):
        for y in range(22, 32):
            for x in range(wx - 5, wx + 6):
                d = ((x - wx) ** 2 + (y - 26.5) ** 2) ** 0.5
                if d <= 5:
                    px(im, x, y, (36, 34, 40) if d > 3.6 else ((88, 86, 94) if d > 1.4 else (150, 146, 150)))
    contorno(im, (26, 20, 20))
    return im


folha = em_quadros(vagoneta(), 3, 2)
Image.fromarray(folha).save(f'{OUT}/Sub/VagonetaAbandonada.png')
print('VagonetaAbandonada', folha.shape)


# Fumarola de Escória: um morrinho de basalto com uma boca acesa no meio (o vapor sai pelo código)
def fumarola():
    im = tela(32, 16)
    for y in range(16):
        for x in range(32):
            alto = 6 + 8 * max(0.0, 1 - ((x - 15.5) / 15.5) ** 2) ** 0.8
            if y >= 16 - alto:
                t = (y - (16 - alto)) / max(1, alto)
                px(im, x, y, mistura((92, 70, 60), (34, 24, 22), t))
    for x in range(10, 22):
        prof = int(4 * max(0.0, 1 - ((x - 15.5) / 6) ** 2))
        for y in range(4, 4 + prof + 2):
            d = abs(x - 15.5) / 6
            px(im, x, y, mistura((255, 230, 140), (200, 60, 14), min(1, d + (y - 4) * 0.12)))
    rng = np.random.default_rng(11)
    for _ in range(18):
        x, y = rng.integers(2, 30), rng.integers(8, 16)
        if im[y, x, 3]:
            px(im, x, y, (24, 16, 14) if rng.random() < 0.6 else (255, 120, 30))
    contorno(im, (18, 12, 10))
    return im


folha = em_quadros(fumarola(), 2, 1)
Image.fromarray(folha).save(f'{OUT}/Sub/FumarolaDeEscoria.png')
print('FumarolaDeEscoria', folha.shape)


# Nó Solto: um fio carmesim pendurado com nós e pontas desfiadas (três jeitos)
def no_solto(jeito):
    im = tela(16, 48)
    fio, luz, sombra = (152, 32, 62), (214, 86, 116), (78, 10, 36)
    rng = np.random.default_rng(20 + jeito)
    x = 8.0
    fim = [40, 46, 34][jeito]
    for y in range(fim):
        x += np.sin(y * 0.35 + jeito) * 0.25
        xi = int(round(x))
        px(im, xi, y, fio)
        px(im, xi + 1, y, sombra if y % 3 else luz)
    nos = [[18], [12, 30], [22]][jeito]
    for ny in nos:
        r = 4 if jeito != 1 else 3
        for y in range(ny - r, ny + r + 1):
            for xx in range(8 - r, 8 + r + 1):
                d = ((xx - 8) ** 2 + (y - ny) ** 2) ** 0.5
                if d <= r:
                    c = luz if (xx + y) % 3 == 0 else (fio if d < r - 1 else sombra)
                    px(im, xx, y, c)
    # pontas desfiadas
    for k in range(4):
        xx = int(round(x)) + rng.integers(-2, 3)
        for y in range(fim, fim + rng.integers(2, 6)):
            px(im, xx, y, fio if k % 2 else luz)
            xx += rng.integers(-1, 2)
    if jeito == 2:
        # uma laçada solta
        for t in np.linspace(0, 2 * np.pi, 40):
            px(im, int(round(8 + 4 * np.cos(t))), int(round(30 + 5 * np.sin(t))), fio)
    contorno(im, (40, 4, 18))
    return im


folha = np.concatenate([em_quadros(no_solto(j), 1, 3) for j in range(3)], axis=1)
Image.fromarray(folha).save(f'{OUT}/Sub/NoSolto.png')
print('NoSolto', folha.shape)


# Bolha de Pesadelo: bolha roxa translúcida com uma sombra de bicho dentro (4 quadros, balançando)
def bolha(q):
    im = tela(32, 32)
    sx, sy = 1 + 0.06 * np.sin(q * np.pi / 2), 1 - 0.06 * np.sin(q * np.pi / 2)
    for y in range(32):
        for x in range(32):
            dx, dy = (x - 15.5) / (13.5 * sx), (y - 16) / (13.5 * sy)
            d = (dx * dx + dy * dy) ** 0.5
            if d <= 1:
                borda = d > 0.86
                c = (232, 190, 255) if borda else mistura((150, 90, 200), (70, 24, 110), d)
                px(im, x, y, c, 235 if borda else int(110 + 60 * d))
    # sombra de um bicho encolhido dentro (muda um pouco a cada quadro)
    for y in range(10, 24):
        for x in range(9, 23):
            dx, dy = (x - 16 - np.sin(q) * 0.8), (y - 17)
            if (dx / 5.5) ** 2 + (dy / 4.5) ** 2 <= 1 or ((dx + 4) / 2.2) ** 2 + ((dy - 4) / 1.6) ** 2 <= 1:
                px(im, x, y, (26, 6, 40), 210)
    px(im, 18, 15, (255, 70, 60))
    px(im, 14, 15, (255, 70, 60))
    for (x, y) in ((9, 8), (10, 7), (8, 9), (11, 7), (9, 9)):
        px(im, x, y, (255, 255, 255), 255)
    return im


folha = np.concatenate([bolha(q) for q in range(4)], axis=0)
os.makedirs(f'{OUT}/Inimigos', exist_ok=True)
Image.fromarray(folha).save(f'{OUT}/Inimigos/BolhaDePesadelo.png')
print('BolhaDePesadelo', folha.shape)


# ---------------------------------------------------------------- os 7 inimigos do Sonho Afogado
def pascal(s):
    return ''.join(p.capitalize() for p in s.split('_'))


INIMIGOS = ['afogado_lanterna', 'agua_viva_sino', 'aranha_agulha', 'enguia_onirica', 'esqueleto_lanterna', 'peixe_abissal', 'tecela_sonambula']
quadros = {}
d = f'{BR}/inimigos/anim/sonho'
for n in INIMIGOS:
    fs = [f'{d}/{n}_mover_{i:02d}.png' for i in range(9)] + [f'{d}/{n}_atacar_{i:02d}.png' for i in range(9)]
    ims = [Image.open(f).convert('RGBA') for f in fs]
    U = None
    for im in ims:
        bb = im.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox()
        if bb:
            U = bb if U is None else (min(U[0], bb[0]), min(U[1], bb[1]), max(U[2], bb[2]), max(U[3], bb[3]))
    W, H = ims[0].size
    x0, y0, x1, y1 = max(0, U[0] - 1), max(0, U[1] - 1), min(W, U[2] + 1), min(H, U[3] + 1)
    w, h = x1 - x0, y1 - y0
    tira = Image.new('RGBA', (w, h * 18))
    for k, im in enumerate(ims):
        tira.alpha_composite(im.crop((x0, y0, x1, y1)), (0, k * h))
    tira.save(f'{OUT}/Inimigos/{pascal(n)}.png')
    quadros[pascal(n)] = (w, h)

os.makedirs(f'{OUT}/Fundos', exist_ok=True)
Image.open(f'{BR}/fundos/sonho_fundo/00.png').convert('RGBA').save(f'{OUT}/Fundos/SonhoFundo.png')

cs = ['// Gerado por tools/biomas_sub_assets.py: não editar à mão.', 'namespace Ruptura.Content.Biomas;', '',
      'public static class ArteBiomasSub', '{']
for n, (w, h) in quadros.items():
    cs.append(f'    public const int {n}L = {w}, {n}A = {h};')
cs.append('}')
open(f'{OUT}/BiomasSub.g.cs', 'w').write('\n'.join(cs) + '\n')
print(quadros)
