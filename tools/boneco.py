# Boneco de recorte: monta quadros novos de um chefe a partir da arte que já existe, sem gerar imagem.
# - apaga as pernas da arte e desenha pernas novas de dois ossos (coxa e canela) com cinemática inversa
# - ciclo de caminhada, agachar, bote, inclinar o tronco, achatar e esticar
# Tudo em pixel inteiro (vizinho mais próximo), para não borrar a arte.
import math
import numpy as np
from PIL import Image


def quadro(folha, i, L, A, C):
    return folha.crop(((i % C) * L, (i // C) * A, (i % C) * L + L, (i // C) * A + A)).copy()


def _dentro(px, py, poli):
    n = len(poli)
    d = False
    j = n - 1
    for i in range(n):
        xi, yi = poli[i]
        xj, yj = poli[j]
        if (yi > py) != (yj > py) and px < (xj - xi) * (py - yi) / (yj - yi) + xi:
            d = not d
        j = i
    return d


def apagar(img, polis):
    """Apaga (deixa transparente) os pixels dentro dos polígonos."""
    a = np.array(img)
    h, w = a.shape[:2]
    for poli in polis:
        xs = [p[0] for p in poli]
        ys = [p[1] for p in poli]
        for y in range(max(0, int(min(ys))), min(h, int(max(ys)) + 1)):
            for x in range(max(0, int(min(xs))), min(w, int(max(xs)) + 1)):
                if _dentro(x + 0.5, y + 0.5, poli):
                    a[y, x] = 0
    return Image.fromarray(a)


def recortar(img, polis):
    """Devolve só os pixels dentro dos polígonos."""
    a = np.array(img)
    o = np.zeros_like(a)
    h, w = a.shape[:2]
    for poli in polis:
        xs = [p[0] for p in poli]
        ys = [p[1] for p in poli]
        for y in range(max(0, int(min(ys))), min(h, int(max(ys)) + 1)):
            for x in range(max(0, int(min(xs))), min(w, int(max(xs)) + 1)):
                if _dentro(x + 0.5, y + 0.5, poli):
                    o[y, x] = a[y, x]
    return Image.fromarray(o)


def limpar_ilhas(img, y_min, min_px=14):
    """Apaga pedacinhos soltos (ilhas pequenas) abaixo de y_min: restos de recorte."""
    a = np.array(img)
    h, w = a.shape[:2]
    visto = np.zeros((h, w), dtype=bool)
    for y0 in range(y_min, h):
        for x0 in range(w):
            if a[y0, x0, 3] == 0 or visto[y0, x0]:
                continue
            pilha, comp = [(x0, y0)], []
            visto[y0, x0] = True
            while pilha:
                x, y = pilha.pop()
                comp.append((x, y))
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h and not visto[ny, nx] and a[ny, nx, 3] > 0:
                            visto[ny, nx] = True
                            pilha.append((nx, ny))
            if len(comp) < min_px:
                for x, y in comp:
                    a[y, x] = 0
    return Image.fromarray(a)


def mover(img, dx, dy):
    o = Image.new('RGBA', img.size, (0, 0, 0, 0))
    o.paste(img, (int(round(dx)), int(round(dy))))
    return o


def inclinar(img, y0, tg, y1=0):
    """Cisalha as linhas acima de y0: cada linha anda (y0 - y) * tg pixels. tg > 0 inclina para a direita."""
    a = np.array(img)
    o = np.zeros_like(a)
    h, w = a.shape[:2]
    for y in range(h):
        d = int(round((y0 - y) * tg)) if y1 <= y < y0 else (int(round((y0 - y1) * tg)) if y < y1 else 0)
        if d == 0:
            o[y] = a[y]
        elif d > 0:
            o[y, d:] = a[y, :w - d]
        else:
            o[y, :w + d] = a[y, -d:]
    return Image.fromarray(o)


def escalar(img, sx, sy, ancora):
    """Achata/estica em volta do ponto âncora (x, y), vizinho mais próximo."""
    a = np.array(img)
    o = np.zeros_like(a)
    h, w = a.shape[:2]
    ax, ay = ancora
    for y in range(h):
        sy_ = int(math.floor(ay + (y + 0.5 - ay) / sy))
        if sy_ < 0 or sy_ >= h:
            continue
        for x in range(w):
            sx_ = int(math.floor(ax + (x + 0.5 - ax) / sx))
            if 0 <= sx_ < w:
                o[y, x] = a[sy_, sx_]
    return Image.fromarray(o)


def girar(img, ang, pivo):
    """Gira em volta do pivô (graus, anti-horário na tela), vizinho mais próximo."""
    a = np.array(img)
    o = np.zeros_like(a)
    h, w = a.shape[:2]
    c, s = math.cos(math.radians(ang)), math.sin(math.radians(ang))
    px, py = pivo
    for y in range(h):
        for x in range(w):
            dx, dy = x + 0.5 - px, y + 0.5 - py
            sx = int(math.floor(px + dx * c - dy * s))
            sy = int(math.floor(py + dx * s + dy * c))
            if 0 <= sx < w and 0 <= sy < h:
                o[y, x] = a[sy, sx]
    return Image.fromarray(o)


def por_cima(base, *camadas):
    o = base.copy()
    for c in camadas:
        o.alpha_composite(c)
    return o


def ik(h, f, a, b, dobra):
    """Joelho de uma perna de dois ossos. dobra = +1 dobra para a direita da tela, -1 para a esquerda."""
    dx, dy = f[0] - h[0], f[1] - h[1]
    d = math.hypot(dx, dy)
    d = max(abs(a - b) + 0.01, min(a + b - 0.01, d))
    ang = math.atan2(dy, dx)
    cosv = (a * a + d * d - b * b) / (2 * a * d)
    off = math.acos(max(-1, min(1, cosv)))
    # perna apontando para baixo: girar no sentido que leva o joelho para o lado pedido
    k1 = (h[0] + a * math.cos(ang - off), h[1] + a * math.sin(ang - off))
    k2 = (h[0] + a * math.cos(ang + off), h[1] + a * math.sin(ang + off))
    k, outro = (k1, k2) if (k1[0] - k2[0]) * dobra > 0 else (k2, k1)
    if k[1] > f[1] - 1 and outro[1] < k[1]:   # joelho nunca afunda abaixo do tornozelo
        k = outro
    # o pé fica onde o alcance permite
    fx = h[0] + dx / max(0.001, math.hypot(dx, dy)) * d
    fy = h[1] + dy / max(0.001, math.hypot(dx, dy)) * d
    return k, (fx, fy)


def membro(arr, p0, p1, w0, w1, perfil, borda):
    """Segmento afilado em pixel art. perfil: lista de cores de um lado ao outro da largura (lado esquerdo de quem
    vai de p0 a p1 primeiro). borda: cor do contorno."""
    h, w = arr.shape[:2]
    x0, y0 = p0
    x1, y1 = p1
    dx, dy = x1 - x0, y1 - y0
    comp = math.hypot(dx, dy) or 1
    ux, uy = dx / comp, dy / comp
    nx, ny = uy, -ux   # normal (lado esquerdo na tela com y para baixo)
    m = max(w0, w1) / 2 + 2
    for y in range(max(0, int(min(y0, y1) - m)), min(h, int(max(y0, y1) + m) + 1)):
        for x in range(max(0, int(min(x0, x1) - m)), min(w, int(max(x0, x1) + m) + 1)):
            px, py = x + 0.5 - x0, y + 0.5 - y0
            t = (px * ux + py * uy) / comp
            tc = max(0.0, min(1.0, t))
            cx, cy = x0 + dx * tc, y0 + dy * tc
            dist = math.hypot(x + 0.5 - cx, y + 0.5 - cy)
            hw = (w0 + (w1 - w0) * tc) / 2
            if dist <= hw:
                s = (px * nx + py * ny) / hw if 0 <= t <= 1 else 0
                k = int((s + 1) / 2 * len(perfil))
                k = max(0, min(len(perfil) - 1, k))
                arr[y, x] = (*perfil[k], 255)
            elif dist <= hw + 1.0 and arr[y, x, 3] == 0:
                arr[y, x] = (*borda, 255)


def poligono(arr, pts, cor, borda=None, luz=None):
    """Polígono cheio com contorno; luz = cor da fileira de cima por dentro."""
    h, w = arr.shape[:2]
    xs = [p[0] for p in pts]
    ys = [p[1] for p in pts]
    dentro = set()
    for y in range(max(0, int(min(ys)) - 1), min(h, int(max(ys)) + 2)):
        for x in range(max(0, int(min(xs)) - 1), min(w, int(max(xs)) + 2)):
            if _dentro(x + 0.5, y + 0.5, pts):
                dentro.add((x, y))
    for (x, y) in dentro:
        beira = any((x + a, y + b) not in dentro for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
        if beira and borda is not None:
            arr[y, x] = (*borda, 255)
        elif luz is not None and (x, y - 1) in dentro and (x, y - 2) not in dentro:
            arr[y, x] = (*luz, 255)
        else:
            arr[y, x] = (*cor, 255)


def gira_pts(pts, ang, pivo):
    c, s = math.cos(ang), math.sin(ang)
    return [(pivo[0] + (x - pivo[0]) * c - (y - pivo[1]) * s, pivo[1] + (x - pivo[0]) * s + (y - pivo[1]) * c) for x, y in pts]


class Perna:
    """Perna de dois ossos. face = +1 a arte olha para a direita, -1 para a esquerda."""

    def __init__(self, quadril, pe, coxa, canela, face, larg=(5.5, 4.5, 3.6), perfil=None, borda=(3, 4, 4),
                 pe_pts=None, pe_cor=(22, 22, 25), pe_luz=(60, 58, 56), dobra=None):
        self.quadril, self.pe, self.coxa, self.canela, self.face = quadril, pe, coxa, canela, face
        self.larg, self.borda = larg, borda
        self.perfil = perfil or [(45, 45, 46), (68, 65, 63), (14, 14, 17), (37, 38, 39)]
        self.pe_pts = pe_pts or [(-3, 0), (-3, -3), (1, -5), (6, -3), (11, -2), (13, 0)]
        self.pe_cor, self.pe_luz = pe_cor, pe_luz
        self.dobra = face if dobra is None else dobra

    def desenha(self, arr, dq=(0, 0), dp=(0, 0), pe_ang=0.0):
        """dq: deslocamento do quadril; dp: deslocamento do pé (tornozelo); pe_ang: giro do pé em radianos."""
        h = (self.quadril[0] + dq[0], self.quadril[1] + dq[1])
        f = (self.pe[0] + dp[0], self.pe[1] + dp[1])
        k, f = ik(h, f, self.coxa, self.canela, self.dobra)
        perfil = self.perfil if self.face < 0 else self.perfil[::-1]
        membro(arr, h, k, self.larg[0], self.larg[1], perfil, self.borda)
        membro(arr, k, f, self.larg[1], self.larg[2], perfil, self.borda)
        pts = [(f[0] + x * self.face, f[1] + 4 + y) for x, y in self.pe_pts]
        pts = gira_pts(pts, pe_ang * self.face, f)
        poligono(arr, pts, self.pe_cor, self.borda, self.pe_luz)
        return k, f


def passo(fase, passada, altura):
    """Deslocamento do pé num ciclo de caminhada (fase em radianos). Devolve (dx para a frente, dy, giro do pé)."""
    c, s = math.cos(fase), math.sin(fase)
    if s >= 0:   # apoio: pé no chão indo para trás
        return passada * c, 0.0, 0.0
    return passada * c, altura * s, 0.26 * math.sin(fase * 2)   # balanço: pé no ar voltando para a frente


def nova_folha(folha, L, A, C, quadros):
    """Acrescenta quadros no fim da folha (depois do último quadro usado). Devolve (folha nova, índice do primeiro)."""
    usados = (folha.width // L) * (folha.height // A)
    # acha o último quadro com algum pixel
    ultimo = usados - 1
    while ultimo >= 0 and quadro(folha, ultimo, L, A, C).getbbox() is None:
        ultimo -= 1
    ini = ultimo + 1
    total = ini + len(quadros)
    linhas = math.ceil(total / C)
    o = Image.new('RGBA', (C * L, linhas * A), (0, 0, 0, 0))
    o.paste(folha, (0, 0))
    for k, q in enumerate(quadros):
        i = ini + k
        o.paste(q, ((i % C) * L, (i // C) * A))
    return o, ini


def painel(quadros, caminho, escala=3, colunas=9, fundo=(40, 40, 70, 255)):
    L, A = quadros[0].size
    linhas = math.ceil(len(quadros) / colunas)
    o = Image.new('RGBA', (L * escala * min(colunas, len(quadros)), A * escala * linhas), fundo)
    for k, q in enumerate(quadros):
        f = q.resize((L * escala, A * escala), Image.NEAREST)
        o.alpha_composite(f, ((k % colunas) * L * escala, (k // colunas) * A * escala))
    o.save(caminho)


# ------------------------------------------------------------------ pernas de recorte (a própria arte da perna, cisalhada)
def mascara(img, polis):
    a = np.array(img)
    h, w = a.shape[:2]
    m = np.zeros((h, w), dtype=bool)
    for poli in polis:
        xs = [p[0] for p in poli]
        ys = [p[1] for p in poli]
        for y in range(max(0, int(min(ys))), min(h, int(max(ys)) + 1)):
            for x in range(max(0, int(min(xs))), min(w, int(max(xs)) + 1)):
                if _dentro(x + 0.5, y + 0.5, poli):
                    m[y, x] = True
    return m


def estender_sob(perna, tronco, n=5, escurece=0.8):
    """Prolonga a perna por baixo do tronco (n px para os lados e para cima), para não abrir buraco quando ela mexe."""
    p = np.array(perna)
    t = np.array(tronco)[:, :, 3] > 0
    h, w = p.shape[:2]
    o = p.copy()
    tem = p[:, :, 3] > 0
    for y in range(h):
        xs = np.nonzero(tem[y])[0]
        if len(xs) == 0:
            continue
        for x in (xs.min(), xs.max()):
            passo_ = -1 if x == xs.min() else 1
            cor = p[y, x].astype(float)
            for k in range(1, n + 1):
                nx = x + passo_ * k
                if 0 <= nx < w and not tem[y, nx] and t[y, nx]:
                    o[y, nx] = (cor[0] * escurece, cor[1] * escurece, cor[2] * escurece, 255)
                else:
                    break
    tem2 = o[:, :, 3] > 0
    for x in range(w):
        ys = np.nonzero(tem2[:, x])[0]
        if len(ys) == 0:
            continue
        y = ys.min()
        cor = o[y, x].astype(float)
        for k in range(1, n + 1):
            ny = y - k
            if ny >= 0 and t[ny, x]:
                o[ny, x] = (cor[0] * escurece, cor[1] * escurece, cor[2] * escurece, 255)
            else:
                break
    return Image.fromarray(o)


def cisalhar_perna(perna, quadril_y, joelho_y, tg1, tg2, dx=0, dy=0):
    """Coxa (do quadril ao joelho) cisalhada por tg1; canela e pé (abaixo do joelho) por tg2; depois desloca."""
    a = np.array(perna)
    o = np.zeros_like(a)
    h, w = a.shape[:2]
    for y in range(h):
        if y <= quadril_y:
            d = 0.0
        elif y <= joelho_y:
            d = (y - quadril_y) * tg1
        else:
            d = (joelho_y - quadril_y) * tg1 + (y - joelho_y) * tg2
        d = int(round(d + dx))
        ny = y + int(round(dy)) if y > quadril_y else y
        if ny < 0 or ny >= h:
            continue
        linha = np.zeros_like(a[y])
        if d == 0:
            linha = a[y].copy()
        elif d > 0:
            linha[d:] = a[y, :w - d]
        else:
            linha[:w + d] = a[y, -d:]
        # linhas que sobem ficam por baixo das que já estão lá (a perna levantada entra debaixo do tronco)
        vazio = o[ny, :, 3] == 0
        o[ny][vazio] = linha[vazio]
    return Image.fromarray(o)


def andar_recorte(troncos, base_pernas, pernas, n=6, tg=0.13, levanta=4, dobra=0.22, face=1, balanco=1, tronco_tg=0.0, y_tronco=None):
    """Ciclo de caminhada com as pernas recortadas da própria arte.
    troncos: quadros de onde sai o tronco (um por quadro do ciclo, repete se faltar)
    base_pernas: quadro de onde as pernas são recortadas
    pernas: lista de (polígono, quadril_y, joelho_y), na ordem [perna da frente, perna de trás]
    """
    polis = [p[0] for p in pernas]
    pecas = []
    tr0 = apagar(base_pernas, polis)
    for poli, qy, jy in pernas:
        peca = recortar(base_pernas, [poli])
        pecas.append(estender_sob(peca, tr0))
    qs = []
    for k in range(n):
        fa = 2 * math.pi * k / n
        o = Image.new('RGBA', base_pernas.size, (0, 0, 0, 0))
        # a perna de trás primeiro
        for idx in reversed(range(len(pernas))):
            poli, qy, jy = pernas[idx]
            f = fa + math.pi * idx
            c, s = math.cos(f), math.sin(f)
            ar = max(0.0, -s)   # 0 no apoio, até 1 no meio do balanço
            t1 = tg * c * face
            t2 = t1 - dobra * ar * face
            o.alpha_composite(cisalhar_perna(pecas[idx], qy, jy, t1, t2, 0, -levanta * ar))
        tr = apagar(troncos[k % len(troncos)], polis)
        desce = balanco if abs(math.cos(fa)) > 0.7 else 0
        if tronco_tg and y_tronco:
            tr = inclinar(tr, y_tronco, tronco_tg * math.sin(fa * 2) * face)
        o.alpha_composite(mover(tr, 0, desce))
        qs.append(o)
    return qs
