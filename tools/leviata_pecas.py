# Leviatã de Cordas esticado: recorta da folha original a frente do peixe (cabeça, costelas e nadadeiras) em cada quadro
# de nado e de mordida, apaga as cordas pintadas por cima e monta as peças da cauda. O jogo junta tudo em gomos.
# Saídas: LeviataDeCordasFrente.png (mesma grade da folha: 152x146, 13 colunas) e LeviataDeCordasCauda.png
# (gomo 32x48 | ponta da cauda 96x48, com o lado da cabeça à esquerda).
# Uso: python3 leviata_pecas.py <folha original> <pasta de saída> [previa.png]
import sys, os
from PIL import Image
import numpy as np

L, A, COLS = 152, 146, 13
POLI_A = [(27, 36), (40, 26), (56, 12), (65, 12), (78, 23), (96, 30), (122, 37), (143, 51), (145, 70), (137, 95), (120, 99), (104, 97),
          (99, 104), (88, 101), (84, 93), (79, 107), (60, 106), (58, 91), (50, 89), (21, 64)]
POLI_B = [(29, 85), (27, 60), (39, 45), (60, 39), (84, 33), (92, 19), (103, 6), (115, 9), (121, 17), (131, 29), (131, 41), (125, 51),
          (115, 57), (109, 63), (113, 83), (105, 91), (97, 85), (93, 101), (80, 103), (70, 105), (62, 109)]
QUADROS_A = list(range(0, 26))                      # F1Nadar + F1Mordida
QUADROS_B = list(range(86, 100)) + [111]            # F3Nadar + começo da F3Investida (sem a aura) + o último

def dentro(x, y, pts):
    d = False; j = len(pts) - 1
    for i in range(len(pts)):
        xi, yi = pts[i]; xj, yj = pts[j]
        if ((yi > y) != (yj > y)) and (x < (xj - xi) * (y - yi) / (yj - yi + 1e-9) + xi): d = not d
        j = i
    return d

def mascara(pts):
    m = np.zeros((A, L), dtype=bool)
    for y in range(A):
        for x in range(L):
            m[y, x] = dentro(x + 0.5, y + 0.5, pts)
    return m

def eh_corda(p):
    import colorsys
    r, g, b, a = [int(v) for v in p]
    if a < 40: return False
    if r > 222 and b > 222 and g > 190: return True                  # miolo branco da corda
    h, sat, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    # roxo, violeta e lilás (o corpo é azul-marinho, os ossos bege e a boca um roxo bem escuro)
    return 0.70 <= h <= 0.93 and ((sat > 0.42 and v > 0.42) or (sat > 0.14 and v > 0.62))

def sem_cordas(q, olho):
    """pixels de corda em cima do corpo viram a cor do vizinho mais perto; os de fora do corpo somem"""
    h, w = q.shape[:2]
    corda = np.zeros((h, w), dtype=bool)
    for y in range(h):
        for x in range(w):
            if abs(x - olho[0]) <= 5 and abs(y - olho[1]) <= 5: continue
            corda[y, x] = eh_corda(q[y, x])
    def corpo(x, y): return 0 <= x < w and 0 <= y < h and not corda[y, x] and q[y, x, 3] > 200
    out = q.copy()
    for y in range(h):
        for x in range(w):
            if not corda[y, x]: continue
            esq = next((d for d in range(1, 8) if corpo(x - d, y)), 0)
            dire = next((d for d in range(1, 8) if corpo(x + d, y)), 0)
            if not (esq and dire): out[y, x] = (0, 0, 0, 0); continue
            out[y, x] = q[y, x - esq] if esq <= dire else q[y, x + dire]
    return out

src = np.array(Image.open(sys.argv[1]).convert('RGBA'))
saida = sys.argv[2]; os.makedirs(saida, exist_ok=True)
frente = np.zeros_like(src)
mA, mB = mascara(POLI_A), mascara(POLI_B)
def celula(i): return (i % COLS) * L, (i // COLS) * A
for i in QUADROS_A + QUADROS_B:
    x0, y0 = celula(i)
    q = src[y0:y0 + A, x0:x0 + L].copy()
    if i in QUADROS_A:
        q = sem_cordas(q, (113, 53))
        q[~mA] = 0
    else:
        q[~mB] = 0
    # fica só o pedaço grande: restos de corda e lascas soltas fora do corpo somem
    al = q[..., 3] > 0
    visto = np.zeros_like(al); grupos = []
    for y in range(A):
        for x in range(L):
            if not al[y, x] or visto[y, x]: continue
            pilha = [(x, y)]; visto[y, x] = True; grupo = []
            while pilha:
                cx, cy = pilha.pop(); grupo.append((cx, cy))
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    xx, yy = cx + dx, cy + dy
                    if 0 <= xx < L and 0 <= yy < A and al[yy, xx] and not visto[yy, xx]: visto[yy, xx] = True; pilha.append((xx, yy))
            grupos.append(grupo)
    if grupos:
        maior = max(len(g) for g in grupos)
        for g in grupos:
            if len(g) < maior:
                for (cx, cy) in g: q[cy, cx] = 0
    frente[y0:y0 + A, x0:x0 + L] = q
Image.fromarray(frente, 'RGBA').save(os.path.join(saida, 'LeviataDeCordasFrente.png'))

# ---- cauda desenhada em código com as cores do próprio peixe. O lado da cabeça fica à esquerda.
# Folha 192x48: gomo de carne | gomo rasgado (a carne acaba e a espinha aparece) | vértebra amarrada por cordas | ponta com a nadadeira.
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pix import Tela, cor as C, _dentro
CONT, ESC2, ESC1, MED1, MED2, CLA1, CLA2, LUZ = (C((2, 2, 23)), C((11, 17, 45)), C((22, 28, 61)), C((32, 45, 84)), C((38, 56, 97)),
                                                 C((48, 70, 113)), C((66, 88, 125)), C((82, 108, 141)))
OSSO = [C((70, 72, 78)), C((112, 114, 108)), C((157, 158, 139)), C((204, 202, 174))]
VEIA = [C((70, 40, 130)), C((150, 80, 230)), C((226, 170, 255))]
CY = 26

def ruido(x, y, m=97):
    return ((x * 73856093) ^ (y * 19349663)) % m

def carne(t, x0, x1, meia_de, cortar=None):
    """corpo roliço com volume: luz no dorso, sombra na barriga, bandas misturadas em xadrez e escamas"""
    tons = [CLA2, LUZ, CLA1, MED2, MED1, ESC1, ESC2]
    lim = [0.10, 0.24, 0.40, 0.56, 0.72, 0.88, 1.01]
    for x in range(x0, x1):
        m = meia_de(x)
        if m <= 0: continue
        topo, base = CY - m, CY + m
        for y in range(int(round(topo)), int(round(base)) + 1):
            if cortar and cortar(x, y): continue
            f = (y - topo) / max(1.0, base - topo)
            i = next((k for k, l in enumerate(lim) if f < l), len(lim) - 1)
            # mistura na borda das bandas
            prox = lim[i] - f
            if prox < 0.035 and i + 1 < len(tons) and (x + y) % 2 == 0: i += 1
            c = tons[i]
            # escamas: meia-lua escura
            fx, fy = (x + (4 if (y // 5) % 2 else 0)) % 8, y % 5
            if 0.18 < f < 0.8 and ((fy == 0 and fx in (2, 3, 4)) or (fy == 1 and fx in (1, 5))): c = tons[min(len(tons) - 1, i + 1)]
            t.px(x, y, c)

def barbatana(t, x0, x1, base_de, alt_de, para_baixo=False):
    """membrana rasgada com raios inclinados para trás (dorsal) ou para baixo (ventral)"""
    s = 1 if para_baixo else -1
    for x in range(x0, x1):
        a = alt_de(x) - ruido(x // 2, 7, 4)
        if (x // 3) % 5 == 4: a -= 3            # rasgos
        b = base_de(x)
        for k in range(max(0, int(a))):
            y = b + s * k
            raio = (x + k // 2) % 6 == 0
            c = CLA1 if raio else (MED2 if k < a * 0.5 else MED1)
            if k == int(a) - 1: c = CLA2 if raio else MED2
            t.px(x, y, c)

def costelas(t, xs, y0, alt):
    for x in xs:
        for k in range(alt):
            xx = x + k // 3
            t.px(xx, y0 + k, OSSO[2] if k not in (0, alt - 1) else OSSO[3]); t.px(xx + 1, y0 + k, OSSO[1]); t.px(xx - 1, y0 + k, ESC2 if k % 2 else CONT)

def contorna(t, x0=0, x1=None, pontas=False):
    """contorno escuro; sem pontas = deixa as bordas esquerda e direita abertas para emendar"""
    x1 = t.w if x1 is None else x1
    a = t.a.copy()
    for y in range(t.h):
        for x in range(x0, x1):
            if a[y, x, 3]: continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                xx, yy = x + dx, y + dy
                if 0 <= xx < t.w and 0 <= yy < t.h and a[yy, xx, 3]:
                    if not pontas and dy == 0 and (x == 0 or x == t.w - 1): continue
                    t.px(x, y, CONT); break

def vertebra(t, x, tam=5, espinho=11, cordas=True):
    # tendão escuro ligando as vértebras e a corda do Véu costurando por cima
    for xx in range(x - 16, x + 16):
        if 0 <= xx < t.w:
            for dy in (-1, 0, 1): t.px(xx, CY + dy, ESC1 if dy else MED1)
    # espinhos de cima e de baixo, inclinados para trás
    for k in range(espinho):
        t.px(x + k // 2, CY - tam - k, OSSO[2]); t.px(x + 1 + k // 2, CY - tam - k, OSSO[1])
    for k in range(espinho - 3):
        t.px(x + k // 2, CY + tam + k, OSSO[2]); t.px(x + 1 + k // 2, CY + tam + k, OSSO[0])
    t.px(x + espinho // 2, CY - tam - espinho, OSSO[3])
    # corpo da vértebra
    for dy in range(-tam, tam + 1):
        larg = tam - (1 if abs(dy) == tam else 0) - (1 if abs(dy) < 2 else 0)
        for dx in range(-larg, larg + 1):
            c = OSSO[3] if dy < -tam // 2 and dx < 1 else OSSO[2] if dy < tam // 2 else OSSO[1]
            if dx == larg: c = OSSO[1] if dy < tam // 2 else OSSO[0]
            t.px(x + dx, CY + dy, c)
    if cordas:
        for k in range(-tam - 1, tam + 2):
            t.px(x - tam + (k + tam) * 2 * tam // (2 * tam + 2), CY + k, VEIA[1] if k % 2 else VEIA[2])
        for xx in range(x - 15, x + 16):
            if 0 <= xx < t.w and abs(xx - x) > tam and xx % 2 == 0: t.px(xx, CY - 2 + (xx // 2) % 2, VEIA[0] if xx % 4 else VEIA[1])

def gomo_carne():
    t = Tela(32, 48)
    barbatana(t, 0, 32, lambda x: CY - 13, lambda x: 10)
    carne(t, 0, 32, lambda x: 13)
    # janela rasgada no flanco: fundo escuro com brilho do Véu e duas costelas
    for (x, y) in [(x, y) for x in range(10, 23) for y in range(19, 31)]:
        d = ((x - 16) / 6.5) ** 2 + ((y - 25) / 6.0) ** 2
        if d < 1 - ruido(x, y, 5) * 0.06: t.px(x, y, VEIA[0] if (x + y) % 5 == 0 else ESC2 if d > 0.55 else CONT)
    costelas(t, (13, 18), 19, 12)
    for xx in range(0, 32):
        if xx % 3 != 2 and not (9 < xx < 23): t.px(xx, CY + 6, VEIA[0] if xx % 6 < 3 else VEIA[1])
    contorna(t)
    return t

def gomo_rasgado():
    t = Tela(32, 48)
    vertebra(t, 24, 5, 10)
    fim = lambda y: 17 + ruido(y, 3, 7) + (4 if y % 4 == 0 else 0)
    barbatana(t, 0, 14, lambda x: CY - 13, lambda x: 9 - x // 3)
    carne(t, 0, 28, lambda x: 13 - max(0, x - 8) * 0.35, cortar=lambda x, y: x > fim(y))
    costelas(t, (15, 20), 18, 14)
    contorna(t)
    return t

def gomo_osso():
    t = Tela(32, 48)
    vertebra(t, 16, 5, 12)
    # farrapos de pele ainda presos no espinho
    for k in range(6):
        t.px(18 + k, CY - 9 - k // 2, MED1); t.px(18 + k, CY - 8 - k // 2, ESC1)
    contorna(t)
    return t

def ponta():
    t = Tela(96, 48)
    # nadadeira da cauda: leque de raios de osso com membrana rasgada entre eles
    base = (34, CY)
    import math
    raios = [(-52, 54), (-34, 58), (-17, 50), (0, 44), (17, 50), (34, 58), (52, 54)]
    pts = [base]
    for g, comp in raios:
        r = math.radians(g)
        pts.append((base[0] + math.cos(r) * comp, base[1] + math.sin(r) * comp))
    cheio = [base] + [(base[0] + math.cos(math.radians(g)) * (comp - 4 - (6 if i % 2 else 0)), base[1] + math.sin(math.radians(g)) * (comp - 4 - (6 if i % 2 else 0)))
                      for i, (g, comp) in enumerate([(-52, 54), (-43, 50), (-34, 58), (-25, 46), (-17, 50), (-8, 40), (0, 44), (8, 40), (17, 50), (25, 46), (34, 58), (43, 50), (52, 54)])]
    for y in range(48):
        for x in range(30, 96):
            if _dentro(x, y, cheio):
                d = math.hypot(x - base[0], y - base[1]) / 58.0
                c = MED2 if d < 0.4 else MED1 if d < 0.75 else ESC1
                if ruido(x, y, 9) == 0: c = CLA1
                if ruido(x // 2, y // 2, 13) == 0 and d > 0.5: continue      # furos
                t.px(x, y, c)
    for g, comp in raios:
        r = math.radians(g)
        for k in range(4, int(comp)):
            x, y = base[0] + math.cos(r) * k, base[1] + math.sin(r) * k
            t.px(x, y, OSSO[2] if k < comp * 0.7 else OSSO[1])
            if k < comp * 0.45: t.px(x, y + 1, OSSO[1])
    vertebra(t, 8, 4, 9); vertebra(t, 24, 3, 6)
    for k in range(-5, 6): t.px(33 + abs(k) // 3, CY + k, VEIA[2] if k % 2 else VEIA[1])   # nó da corda na raiz da nadadeira
    contorna(t, pontas=True)
    for y in range(48): t.apaga(0, y) if t.pega(0, y) == CONT else None
    return t

pecas = [gomo_carne(), gomo_rasgado(), gomo_osso(), ponta()]
cauda = np.zeros((48, 192, 4), dtype=np.uint8)
for k, pc in enumerate(pecas[:3]): cauda[:, k * 32:(k + 1) * 32] = pc.a
cauda[:, 96:192] = pecas[3].a
Image.fromarray(cauda, 'RGBA').save(os.path.join(saida, 'LeviataDeCordasCauda.png'))

if len(sys.argv) > 3:
    S = 3
    p = Image.new('RGBA', (640 * S, (A * 2 + 20) * S), (46, 48, 66, 255))
    for linha, (i, piv, toco, graus) in enumerate(((0, (112, 58), (36, 72), 0.0), (86, (105, 35), (46, 96), 42.7))):
        x0, y0 = celula(i)
        fr = Image.fromarray(frente[y0:y0 + A, x0:x0 + L], 'RGBA')
        if graus: fr = fr.rotate(-graus, Image.NEAREST, center=piv)
        oy = linha * (A + 10)
        cx = 520
        x = cx - 62
        ty = oy + (toco[1] if not graus else piv[1] + 6)
        tipos = [0, 0, 0, 0, 1, 2, 2, 2, 2, 2]
        for k, tp in enumerate(tipos):
            e = 1.3 - k * 0.055
            g = Image.fromarray(cauda[:, tp * 32:tp * 32 + 32], 'RGBA').transpose(Image.FLIP_LEFT_RIGHT)
            g = g.resize((int(32 * e), int(48 * e)), Image.NEAREST)
            x -= int(25 * e)
            im = g.resize((g.width * S, g.height * S), Image.NEAREST); p.paste(im, (int(x * S), int((ty - 26 * e) * S)), im)
        e = 0.8
        g = Image.fromarray(cauda[:, 96:192], 'RGBA').transpose(Image.FLIP_LEFT_RIGHT).resize((int(96 * e), int(48 * e)), Image.NEAREST)
        x -= int(90 * e)
        im = g.resize((g.width * S, g.height * S), Image.NEAREST); p.paste(im, (int(x * S), int((ty - 26 * e) * S)), im)
        im = fr.resize((fr.width * S, fr.height * S), Image.NEAREST); p.paste(im, (int((cx - piv[0]) * S), int(oy * S)), im)
    p.save(sys.argv[3])
print('ok')
