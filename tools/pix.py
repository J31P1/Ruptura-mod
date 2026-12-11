# Pequena biblioteca de pixel art feita em código: formas com sombreado por rampa, contorno automático e mapas em texto.
# Usada para os sprites desenhados à mão (um a um) sem gerador de imagem.
import math
import numpy as np
from PIL import Image

def cor(h, a=255):
    if isinstance(h, (tuple, list)): return tuple(h) if len(h) == 4 else tuple(h) + (a,)
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

def mistura(a, b, t):
    a, b = cor(a), cor(b)
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(4))

def rampa(base, n=5, quente=True):
    """rampa de n tons do escuro ao claro a partir de uma cor base, com desvio de matiz (sombra fria, luz quente)"""
    import colorsys
    r, g, b, _ = cor(base)
    h, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    out = []
    for i in range(n):
        t = i / (n - 1) - 0.5          # -0.5 .. 0.5
        hh = (h - t * 0.06 * (1 if quente else -1)) % 1.0
        ss = min(1.0, max(0.0, s * (1.0 - t * 0.55)))
        vv = min(1.0, max(0.04, v * (1.0 + t * 1.15)))
        rr, gg, bb = colorsys.hsv_to_rgb(hh, ss, vv)
        out.append((int(rr * 255), int(gg * 255), int(bb * 255), 255))
    return out

# rampas prontas (escuro -> claro)
R = {
    'ferro': [cor('#1b1d26'), cor('#363b4a'), cor('#5d6577'), cor('#8e98a8'), cor('#c9d2da')],
    'aco': [cor('#1a2030'), cor('#3a4a66'), cor('#6c86a8'), cor('#a8c4dc'), cor('#eaf6ff')],
    'ouro': [cor('#4a2a10'), cor('#8a5a18'), cor('#cf9a2a'), cor('#f6d258'), cor('#fff6b8')],
    'bronze': [cor('#2e1a10'), cor('#5e3a1c'), cor('#96652e'), cor('#c9984a'), cor('#f2d488')],
    'madeira': [cor('#24140c'), cor('#43281a'), cor('#6b4428'), cor('#96683c'), cor('#c49a62')],
    'osso': [cor('#3a3028'), cor('#7a6c58'), cor('#b8aa8c'), cor('#e2d8bc'), cor('#fffbe6')],
    'fantasma': [cor('#0c2a2a'), cor('#1c5c54'), cor('#3ea888'), cor('#86e8b8'), cor('#e2fff0')],
    'agua': [cor('#0c1c44'), cor('#1c4488'), cor('#3a84cc'), cor('#7cc8f0'), cor('#e2f8ff')],
    'gelo': [cor('#1c2c58'), cor('#3a64a8'), cor('#74b0e0'), cor('#b8e4f8'), cor('#ffffff')],
    'fogo': [cor('#5a1206'), cor('#b83410'), cor('#f07818'), cor('#ffc23a'), cor('#fff8c0')],
    'brasa': [cor('#2a0c08'), cor('#6e1c0c'), cor('#c8440e'), cor('#ff9a2a'), cor('#ffe88a')],
    'sangue': [cor('#2a060c'), cor('#6a0e18'), cor('#b01c28'), cor('#e8484a'), cor('#ffa89a')],
    'veneno': [cor('#12280c'), cor('#2c5c14'), cor('#5ca020'), cor('#a4dc3c'), cor('#ecffa0')],
    'roxo': [cor('#1c0c34'), cor('#44207a'), cor('#7c44c0'), cor('#b888f0'), cor('#f0dcff')],
    'vazio': [cor('#07040e'), cor('#1a0e30'), cor('#34205c'), cor('#6440a0'), cor('#b490f0')],
    'rosa': [cor('#3a0c2c'), cor('#8a1c5c'), cor('#d8489a'), cor('#ff94cc'), cor('#ffe0f0')],
    'pedra': [cor('#1c1a1c'), cor('#3c3836'), cor('#686058'), cor('#9a9082'), cor('#cec6b4')],
    'ambar': [cor('#3c1804'), cor('#8a4208'), cor('#d88414'), cor('#ffc444'), cor('#fff2b0')],
    'vidro': [cor('#16303a'), cor('#2e6a78'), cor('#62b4b8'), cor('#b0ecdc'), cor('#f6fffa')],
    'lua': [cor('#14243a'), cor('#2c5a6c'), cor('#52a09c'), cor('#98dcc4'), cor('#f0fff0')],
    'cobre': [cor('#2a1208'), cor('#6a2c12'), cor('#b8582a'), cor('#ec9458'), cor('#ffd8ac')],
    'couro': [cor('#1c100c'), cor('#3c2218'), cor('#5c3824'), cor('#7e5234'), cor('#a67a50')],
    'fuligem': [cor('#08070a'), cor('#1a171e'), cor('#34303a'), cor('#5a545e'), cor('#8e8892')],
    'areia': [cor('#4a3414'), cor('#8a6a2c'), cor('#c8a450'), cor('#ecd488'), cor('#fff8d0')],
    'cogumelo': [cor('#0c1444'), cor('#1c2c8c'), cor('#3c5cd8'), cor('#7ca4ff'), cor('#dcecff')],
    'quartzo': [cor('#3a1c40'), cor('#7c4484'), cor('#c080c4'), cor('#f0bcec'), cor('#fff0ff')],
    'luz': [cor('#7a5a10'), cor('#d8a828'), cor('#ffe060'), cor('#fff8b0'), cor('#ffffff')],
    'branco': [cor('#5a6068'), cor('#98a0a8'), cor('#c8ced4'), cor('#e8ecf0'), cor('#ffffff')],
    'preto': [cor('#040406'), cor('#0e0e14'), cor('#1c1c26'), cor('#30303e'), cor('#4c4c5e')],
    'verde': [cor('#0c2814'), cor('#1c5a28'), cor('#34984a'), cor('#6cd478'), cor('#c8ffc8')],
    'ciano': [cor('#062c3c'), cor('#0c6884'), cor('#18b0c8'), cor('#68ecf0'), cor('#e0ffff')],
    'laranja': [cor('#4a1c04'), cor('#a44408'), cor('#f07c10'), cor('#ffb84a'), cor('#ffecb8')],
}

class Tela:
    def __init__(s, w, h):
        s.w, s.h = w, h
        s.a = np.zeros((h, w, 4), dtype=np.uint8)

    def px(s, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < s.w and 0 <= y < s.h: s.a[y, x] = cor(c)

    def pega(s, x, y):
        if 0 <= x < s.w and 0 <= y < s.h: return tuple(int(v) for v in s.a[y, x])
        return (0, 0, 0, 0)

    def apaga(s, x, y):
        if 0 <= x < s.w and 0 <= y < s.h: s.a[y, x] = (0, 0, 0, 0)

    def linha(s, x0, y0, x1, y1, c, esp=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0)) * 2) + 1
        for i in range(n + 1):
            t = i / max(1, n)
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            if esp <= 1: s.px(x, y, c)
            else:
                r = esp / 2
                for dy in range(-int(r) - 1, int(r) + 2):
                    for dx in range(-int(r) - 1, int(r) + 2):
                        if dx * dx + dy * dy <= r * r + 0.3: s.px(x + dx, y + dy, c)

    def poli_linha(s, pts, c, esp=1):
        for i in range(len(pts) - 1): s.linha(*pts[i], *pts[i + 1], c, esp)

    def ret(s, x0, y0, x1, y1, c):
        for y in range(int(y0), int(y1) + 1):
            for x in range(int(x0), int(x1) + 1): s.px(x, y, c)

    def disco(s, cx, cy, r, ramp, luz=(-0.6, -0.7), ry=None, tons=None):
        """bola sombreada (ou elipse com ry) com a luz vindo de cima à esquerda"""
        ry = r if ry is None else ry
        lx, ly = luz; ln = math.hypot(lx, ly) or 1; lx, ly = lx / ln, ly / ln
        n = len(ramp)
        for y in range(int(cy - ry - 1), int(cy + ry + 2)):
            for x in range(int(cx - r - 1), int(cx + r + 2)):
                dx, dy = (x - cx) / max(r, 0.01), (y - cy) / max(ry, 0.01)
                d2 = dx * dx + dy * dy
                if d2 > 1.0: continue
                nz = math.sqrt(max(0.0, 1 - d2))
                l = dx * lx + dy * ly          # 1 no lado da luz, -1 no lado escuro
                v = 0.5 + l * 0.45 + (nz - 0.7) * 0.4
                i = int(min(n - 1, max(0, round(v * (n - 1)))))
                if math.hypot(dx - lx * 0.45, dy - ly * 0.45) < 0.24: i = n - 1   # reflexo
                s.px(x, y, ramp[i])

    def anel(s, cx, cy, r, c, esp=1, ry=None, de=0.0, ate=360.0):
        ry = r if ry is None else ry
        n = int(2 * math.pi * max(r, ry) * 2) + 8
        for i in range(n + 1):
            ang = math.radians(de + (ate - de) * i / n)
            x, y = cx + math.cos(ang) * r, cy + math.sin(ang) * ry
            if esp <= 1: s.px(x, y, c)
            else: s.linha(x, y, x, y, c, esp)

    def poli(s, pts, ramp, luz=(-0.6, -0.8), bisel=0.0):
        """polígono preenchido; o tom vem da posição ao longo da luz (degradê em faixas) e, com bisel, da distância à borda"""
        if not isinstance(ramp, list): ramp = [cor(ramp)]
        xs = [p[0] for p in pts]; ys = [p[1] for p in pts]
        x0, x1, y0, y1 = int(math.floor(min(xs))), int(math.ceil(max(xs))), int(math.floor(min(ys))), int(math.ceil(max(ys)))
        lx, ly = luz; ln = math.hypot(lx, ly) or 1; lx, ly = lx / ln, ly / ln
        proj = [p[0] * lx + p[1] * ly for p in pts]
        pmin, pmax = min(proj), max(proj)
        n = len(ramp)
        dentro = []
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                if _dentro(x + 0.0, y + 0.0, pts): dentro.append((x, y))
        for (x, y) in dentro:
            t = ((x * lx + y * ly) - pmin) / max(1e-6, pmax - pmin)   # 0 no lado escuro, 1 no lado da luz
            if bisel > 0:
                d = _dist_borda(x, y, pts)
                t = t * 0.6 + min(1.0, d / bisel) * 0.4
            i = int(min(n - 1, max(0, round(t * (n - 1)))))
            s.px(x, y, ramp[i])

    def contorno(s, c=None, escurece=0.45, diag=False):
        """contorno de 1 px em volta do desenho; sem cor fixa usa a cor do vizinho escurecida (contorno colorido)"""
        a = s.a.copy()
        viz = [(1, 0), (-1, 0), (0, 1), (0, -1)] + ([(1, 1), (-1, 1), (1, -1), (-1, -1)] if diag else [])
        for y in range(s.h):
            for x in range(s.w):
                if a[y, x, 3] > 40: continue
                for dx, dy in viz:
                    xx, yy = x + dx, y + dy
                    if 0 <= xx < s.w and 0 <= yy < s.h and a[yy, xx, 3] > 128:
                        if c is not None: s.a[y, x] = cor(c)
                        else:
                            r, g, b, _ = a[yy, xx]
                            s.a[y, x] = (int(r * escurece * 0.8), int(g * escurece * 0.85), int(b * escurece), 255)
                        break
        return s

    def brilho(s, x, y, c=(255, 255, 255, 255), tam=1):
        s.px(x, y, c)
        for k in range(1, tam + 1):
            f = mistura(c, (c[0], c[1], c[2], 0), k / (tam + 1) * 0.5)
            for dx, dy in ((k, 0), (-k, 0), (0, k), (0, -k)): s.px(x + dx, y + dy, f)

    def halo(s, cx, cy, r, c, forca=0.7, ry=None):
        """brilho suave por baixo do que já existe (para chamas e magias)"""
        ry = r if ry is None else ry
        c = cor(c)
        for y in range(int(cy - ry - 1), int(cy + ry + 2)):
            for x in range(int(cx - r - 1), int(cx + r + 2)):
                if not (0 <= x < s.w and 0 <= y < s.h): continue
                d = math.hypot((x - cx) / max(r, 0.01), (y - cy) / max(ry, 0.01))
                if d >= 1: continue
                al = int(255 * forca * (1 - d) ** 1.5)
                if s.a[y, x, 3] < al: s.a[y, x] = (c[0], c[1], c[2], al)

    def ascii(s, linhas, pal, x0=0, y0=0):
        for j, l in enumerate(linhas):
            for i, ch in enumerate(l):
                if ch in pal and pal[ch] is not None: s.px(x0 + i, y0 + j, pal[ch])

    def cola(s, outra, x0=0, y0=0):
        for y in range(outra.h):
            for x in range(outra.w):
                if outra.a[y, x, 3] > 0 and 0 <= x0 + x < s.w and 0 <= y0 + y < s.h:
                    s.a[y0 + y, x0 + x] = outra.a[y, x]

    def gira(s, graus):
        im = Image.fromarray(s.a, 'RGBA').rotate(graus, Image.NEAREST)
        t = Tela(s.w, s.h); t.a = np.array(im); return t

    def espelha(s):
        t = Tela(s.w, s.h); t.a = s.a[:, ::-1].copy(); return t

    def img(s): return Image.fromarray(s.a, 'RGBA')

    def salvar(s, caminho, escala=1):
        im = s.img()
        if escala != 1: im = im.resize((s.w * escala, s.h * escala), Image.NEAREST)
        im.save(caminho)

def _dentro(x, y, pts):
    d = False
    n = len(pts)
    j = n - 1
    for i in range(n):
        xi, yi = pts[i]; xj, yj = pts[j]
        if ((yi > y) != (yj > y)) and (x < (xj - xi) * (y - yi) / (yj - yi + 1e-12) + xi): d = not d
        j = i
    if d: return True
    # pontos em cima da borda contam (formas finas não somem)
    for i in range(n):
        ax, ay = pts[i]; bx, by = pts[(i + 1) % n]
        if _dist_seg(x, y, ax, ay, bx, by) <= 0.5: return True
    return False

def _dist_seg(x, y, ax, ay, bx, by):
    vx, vy = bx - ax, by - ay
    l2 = vx * vx + vy * vy
    t = 0 if l2 == 0 else max(0, min(1, ((x - ax) * vx + (y - ay) * vy) / l2))
    return math.hypot(x - (ax + vx * t), y - (ay + vy * t))

def _dist_borda(x, y, pts):
    n = len(pts)
    return min(_dist_seg(x, y, *pts[i], *pts[(i + 1) % n]) for i in range(n))

def folha(telas, colunas=None, fundo=(0, 0, 0, 0)):
    """junta quadros do mesmo tamanho numa folha"""
    colunas = colunas or len(telas)
    w, h = telas[0].w, telas[0].h
    linhas = (len(telas) + colunas - 1) // colunas
    out = Image.new('RGBA', (w * colunas, h * linhas), fundo)
    for k, t in enumerate(telas): out.paste(t.img(), ((k % colunas) * w, (k // colunas) * h))
    return out

def previa(itens, caminho, escala=6, colunas=8, fundo=(46, 48, 66, 255)):
    """painel de conferência: vários sprites ampliados lado a lado com o nome"""
    from PIL import ImageDraw
    cw = max(t.w for _, t in itens) * escala + 12
    chh = max(t.h for _, t in itens) * escala + 22
    linhas = (len(itens) + colunas - 1) // colunas
    out = Image.new('RGBA', (cw * min(colunas, len(itens)), chh * linhas), fundo)
    d = ImageDraw.Draw(out)
    for k, (nome, t) in enumerate(itens):
        im = t.img().resize((t.w * escala, t.h * escala), Image.NEAREST)
        x, y = (k % colunas) * cw + 6, (k // colunas) * chh + 16
        out.paste(im, (x, y), im)
        d.text((x, y - 14), nome, fill=(255, 255, 140, 255))
    out.save(caminho)
