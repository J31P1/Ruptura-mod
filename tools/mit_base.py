# Base dos sprites dos itens míticos: desenho em "espaço da arma" (diagonal de punho a ponta) e peças comuns.
# Cada ícone é composto à mão num arquivo próprio (mit_icones_*.py); aqui só ficam as ferramentas.
import math, os, sys
sys.path.insert(0, '/mnt/project-files/ruptura/tools')
from pix import Tela, R, cor, mistura, rampa, previa, _dentro, _dist_borda

K = 0.70710678
ICONES = {}     # id -> Tela
EFEITOS = {}    # nome -> Tela

def reg(id_):
    def deco(fn):
        t = fn()
        ICONES[id_] = t
        return fn
    return deco

def efe(nome):
    def deco(fn):
        t = fn()
        EFEITOS[nome] = t
        return fn
    return deco

class Diag:
    """arma na diagonal: u corre do punho (baixo à esquerda) até a ponta (cima à direita); v é a largura (positivo = lado de baixo/direita)"""
    def __init__(s, lado=48, margem=3):
        s.t = Tela(lado, lado)
        s.lado, s.m = lado, margem

    def P(s, u, v=0.0):
        return (s.m + (u + v) * K, s.lado - 1 - s.m - (u - v) * K)

    def UV(s, x, y):
        a = (x - s.m) / K            # u + v
        b = (s.lado - 1 - s.m - y) / K   # u - v
        return ((a + b) / 2, (a - b) / 2)

    def forma(s, uv, tom):
        """preenche o polígono (em u,v); tom(u, v, d) devolve a cor, d = distância à borda em pixels"""
        pts = [s.P(u, v) for u, v in uv]
        xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
        for y in range(int(math.floor(min(ys))), int(math.ceil(max(ys))) + 1):
            for x in range(int(math.floor(min(xs))), int(math.ceil(max(xs))) + 1):
                if _dentro(x, y, pts):
                    u, v = s.UV(x, y)
                    c = tom(u, v, _dist_borda(x, y, pts))
                    if c is not None: s.t.px(x, y, c)

    def lamina(s, uv, ramp, fio=True, sulco=False):
        """lâmina: metade de cima clara, metade de baixo escura, fio claro na borda de cima"""
        def tom(u, v, d):
            if sulco and abs(v) < 0.6: return ramp[1]
            if v < 0:
                return ramp[4] if (fio and d < 0.9) else ramp[3]
            return ramp[1] if d < 0.9 else ramp[2]
        s.forma(uv, tom)

    def haste(s, u0, u1, esp, ramp, faixas=None):
        """cabo roliço: claro em cima, escuro embaixo; faixas = lista de (u, cor) de amarrações"""
        h = esp / 2
        def tom(u, v, d):
            if v < -h * 0.3: return ramp[3]
            if v > h * 0.4: return ramp[1]
            return ramp[2]
        s.forma([(u0, -h), (u1, -h), (u1, h), (u0, h)], tom)
        for (u, c) in (faixas or []):
            a, b = s.P(u, -h), s.P(u, h)
            s.t.linha(a[0], a[1], b[0], b[1], c)

    def bola(s, u, v, r, ramp, ry=None):
        x, y = s.P(u, v)
        s.t.disco(x, y, r, ramp, ry=ry)

    def linha(s, u0, v0, u1, v1, c, esp=1):
        a, b = s.P(u0, v0), s.P(u1, v1)
        s.t.linha(a[0], a[1], b[0], b[1], c, esp)

    def px(s, u, v, c):
        x, y = s.P(u, v)
        s.t.px(x, y, c)

    def fim(s, contorno=True, c=None):
        if contorno: s.t.contorno(c)
        return s.t

def losango(t, cx, cy, rx, ry, ramp):
    t.poli([(cx, cy - ry), (cx + rx, cy), (cx, cy + ry), (cx - rx, cy)], ramp)

def gema(t, cx, cy, r, ramp):
    t.disco(cx, cy, r, ramp)
    t.px(cx - r * 0.4, cy - r * 0.4, ramp[-1])

def cintila(t, x, y, c=(255, 255, 255, 255), tam=1):
    t.brilho(x, y, c, tam)

def espiral(t, cx, cy, r0, r1, voltas, c, esp=1, fase=0.0):
    n = int(voltas * 60)
    ant = None
    for i in range(n + 1):
        k = i / n
        a = fase + k * voltas * 2 * math.pi
        r = r0 + (r1 - r0) * k
        p = (cx + math.cos(a) * r, cy + math.sin(a) * r)
        if ant: t.linha(ant[0], ant[1], p[0], p[1], c, esp)
        ant = p

def chama(t, cx, base, alt, larg, ramp, inclina=0.0):
    """chama em gota: larga embaixo, ponta em cima; ramp do escuro ao claro (o miolo fica claro)"""
    for y in range(int(base - alt), int(base) + 1):
        k = (base - y) / max(1, alt)             # 0 base .. 1 ponta
        w = larg / 2 * (math.sin(min(1.0, (1 - k) * 1.25) * math.pi * 0.5)) * (0.55 + 0.45 * (1 - k))
        xc = cx + inclina * k * k * alt
        for x in range(int(xc - w - 1), int(xc + w + 2)):
            d = abs(x - xc) / max(0.5, w)
            if d > 1: continue
            i = 1 + (d < 0.75) + (d < 0.45 and k < 0.6) + (d < 0.25 and k < 0.35)
            t.px(x, y, ramp[min(len(ramp) - 1, i)])

def salvar_tudo(dest_icones, dest_efeitos):
    os.makedirs(dest_icones, exist_ok=True); os.makedirs(dest_efeitos, exist_ok=True)
    for k, t in ICONES.items(): t.salvar(os.path.join(dest_icones, k + '.png'))
    for k, t in EFEITOS.items(): t.salvar(os.path.join(dest_efeitos, k + '.png'))
