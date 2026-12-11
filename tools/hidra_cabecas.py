# Hidra de Fuligem: separa a arte em camadas, no código (sem gerar imagem).
# A folha original tem as três cabeças pintadas junto do corpo; para cortar uma cabeça o jogo escondia um retângulo,
# que levava junto pedaços do pescoço e das outras cabeças. Aqui cada quadro das fases 1 e 2 vira:
#   - corpo sem cabeças, com os tocos dos pescoços pintados (fica na folha principal, no mesmo lugar)
#   - três folhas pequenas, uma por cabeça (raio/fuligem, gelo, fogo), desenhadas por cima enquanto a cabeça vive
# uso: python3 hidra_cabecas.py <folha original> <pasta de saída> [painel.png]
import sys, math
import numpy as np
from PIL import Image
sys.path.insert(0, __file__.rsplit('/', 1)[0])
from boneco import quadro, _dentro, painel

L, A, C = 152, 139, 13
orig = Image.open(sys.argv[1]).convert('RGBA')
saida = sys.argv[2]
Q = lambda i: np.array(quadro(orig, i, L, A, C))

# quadros com cabeças separáveis: fase 1 (0-46) e fase 2 (64-89)
QUADROS = list(range(0, 47)) + list(range(64, 90))


def fase_de(i):
    return 1 if i < 47 else 2


def dentro_poli(poli):
    m = np.zeros((A, L), dtype=bool)
    xs = [p[0] for p in poli]; ys = [p[1] for p in poli]
    for y in range(max(0, int(min(ys))), min(A, int(max(ys)) + 1)):
        for x in range(max(0, int(min(xs))), min(L, int(max(xs)) + 1)):
            if _dentro(x + 0.5, y + 0.5, poli):
                m[y, x] = True
    return m


def desloca(poli, dy):
    return [(x, y + dy) for x, y in poli]


# regiões de cada cabeça na fase 1 (px do quadro); a fase 2 é a mesma arte 8 px mais baixa, com a cabeça de fuligem a mais
P_RAIO = [(64, 0), (128, 0), (128, 50), (118, 56), (100, 57.5), (72, 57.5), (64, 52)]
P_GELO = [(92, 44), (152, 44), (152, 92), (96, 92), (92, 84)]
P_FOGO = [(100.5, 81), (152, 72), (152, 110), (118, 110), (108, 106), (100.5, 103)]
P_FOGO_CHAMA = [(118, 60), (152, 60), (152, 130), (118, 130)]   # só pixels de chama
P_FUMACA = [(0, 0), (70, 0), (70, 62), (74, 70), (70, 79), (58, 76), (40, 70), (0, 60)]   # fase 2, já na altura certa
DY2 = 8


def azul(a):
    r, g, b = a[:, :, 0].astype(int), a[:, :, 1].astype(int), a[:, :, 2].astype(int)
    return (a[:, :, 3] > 0) & (b > r + 18) & (g >= r) & (b > 55)


def branco(a):
    return (a[:, :, 3] > 0) & (a[:, :, :3].min(axis=2) > 205)


def escuro(a):
    return (a[:, :, 3] > 0) & (a[:, :, :3].max(axis=2) < 46)


def chama(a):
    r, g, b = a[:, :, 0].astype(int), a[:, :, 1].astype(int), a[:, :, 2].astype(int)
    return (a[:, :, 3] > 0) & (r > 150) & (r > b + 60)


def roxo(a):
    r, g, b = a[:, :, 0].astype(int), a[:, :, 1].astype(int), a[:, :, 2].astype(int)
    return (a[:, :, 3] > 0) & (b > g + 6) & (r > g)


def dilata(m, onde, vezes=1):
    for _ in range(vezes):
        n = m.copy()
        n[1:, :] |= m[:-1, :]; n[:-1, :] |= m[1:, :]; n[:, 1:] |= m[:, :-1]; n[:, :-1] |= m[:, 1:]
        m = m | (n & onde)
    return m


def vizinhos(m):
    n = np.zeros_like(m)
    n[1:, :] |= m[:-1, :]; n[:-1, :] |= m[1:, :]; n[:, 1:] |= m[:, :-1]; n[:, :-1] |= m[:, 1:]
    n[1:, 1:] |= m[:-1, :-1]; n[:-1, :-1] |= m[1:, 1:]; n[1:, :-1] |= m[:-1, 1:]; n[:-1, 1:] |= m[1:, :-1]
    return n


def separa(i):
    a = Q(i)
    f = fase_de(i)
    dy = 0 if f == 1 else DY2
    op = a[:, :, 3] > 0
    reg_g = dentro_poli(desloca(P_GELO, dy))
    # gelo: azul, mais os brancos do sopro grudados nele, mais o contorno escuro que só encosta em azul
    g = azul(a) & reg_g
    g = dilata(g, branco(a) & reg_g, 6)
    resto_claro = op & ~g & ~escuro(a)
    borda = escuro(a) & vizinhos(g) & ~vizinhos(resto_claro) & reg_g
    g = g | borda
    # raio (fase 1) ou fuligem + cabeça de cima (fase 2)
    reg_r = dentro_poli(desloca(P_RAIO, dy))
    r = op & reg_r & ~g
    if f == 2:
        fum = dentro_poli(P_FUMACA)
        r = r | (op & fum & ~g & (roxo(a) | escuro(a)))
        # as labaredas que lambem o pescoço de cima abaixo do corte vão junto com a cabeça
        r = r | (chama(a) & dentro_poli([(58, 48), (100, 48), (100, 86), (58, 86)]) & ~g)
    # fogo
    reg_f = dentro_poli(desloca(P_FOGO, dy))
    fo = op & reg_f & ~g
    fo = fo | (chama(a) & dentro_poli(desloca(P_FOGO_CHAMA, dy)) & ~g & ~r)
    corpo = op & ~g & ~r & ~fo
    return a, corpo, r, g, fo


def camada(a, m):
    o = np.zeros_like(a)
    o[m] = a[m]
    return o


def toco(o, cx, cy, rx, ry, cores):
    """Tampa do pescoço cortado: elipse de carne escura com brasa no miolo."""
    for y in range(int(cy - ry - 1), int(cy + ry + 2)):
        for x in range(int(cx - rx - 1), int(cx + rx + 2)):
            if not (0 <= x < L and 0 <= y < A):
                continue
            d = ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2
            if d <= 1.0:
                o[y, x] = (*(cores[0] if d > 0.62 else cores[1] if d > 0.25 else cores[2]), 255)


def tapa_buraco(o, corpo, g, y0, y1, x_ini, borda_x):
    """Onde a cabeça de gelo ficava na frente do pescoço de cima, sobra um buraco: repete a textura do pescoço até a borda."""
    for y in range(y0, y1):
        bx = int(round(borda_x(y)))
        for x in range(x_ini, bx + 1):
            if g[y, x] and not corpo[y, x]:
                # copia do pixel 4 à esquerda (textura do pescoço), escurecendo na beira
                fonte = x - 4
                while fonte > 0 and not corpo[y, fonte]:
                    fonte -= 1
                if corpo[y, fonte]:
                    cor = o[y, fonte].astype(float)
                    k = 0.55 if x >= bx - 1 else 0.85
                    o[y, x] = (cor[0] * k, cor[1] * k, cor[2] * k, 255)


# tocos discretos: carne escura, com um miolo de brasa fraco (o brilho forte e a fumaça são postos pelo jogo)
BRASA = [(24, 12, 12), (62, 24, 18), (128, 52, 26)]
GELO_T = [(18, 22, 34), (40, 58, 84), (86, 130, 168)]
ROXO_T = [(22, 12, 28), (52, 26, 66), (104, 60, 130)]
RAIO_T = [(26, 20, 14), (66, 44, 26), (132, 100, 48)]


def limpa_ilhas(o, minimo=40):
    """Tira do corpo os pedacinhos soltos (faíscas e restos de recorte que ficaram fora das cabeças)."""
    h, w = o.shape[:2]
    visto = np.zeros((h, w), dtype=bool)
    for y0 in range(h):
        for x0 in range(w):
            if o[y0, x0, 3] == 0 or visto[y0, x0]:
                continue
            pilha, comp = [(x0, y0)], []
            visto[y0, x0] = True
            while pilha:
                x, y = pilha.pop()
                comp.append((x, y))
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h and not visto[ny, nx] and o[ny, nx, 3] > 0:
                            visto[ny, nx] = True
                            pilha.append((nx, ny))
            if len(comp) < minimo:
                for x, y in comp:
                    o[y, x] = 0


def monta():
    corpos, cab = {}, {0: {}, 1: {}, 2: {}}
    for i in QUADROS:
        a, corpo, r, g, fo = separa(i)
        f = fase_de(i)
        dy = 0 if f == 1 else DY2
        o = camada(a, corpo)
        limpa_ilhas(o)
        tapa_buraco(o, corpo, g, 57 + dy, 84 + dy, 90, lambda y: 98 + (y - 50 - dy) * 0.1)
        # tocos pintados: pescoço de cima (corte deitado), gelo (cotoco atrás do pescoço) e fogo (corte de pé, no peito)
        xs = np.nonzero(o[58 + dy, 60:110, 3])[0]
        if len(xs):
            x0, x1 = 60 + xs.min(), 60 + xs.max()
            toco(o, (x0 + x1 + 1) / 2, 58.5 + dy, (x1 - x0 + 1) / 2, 2.2, RAIO_T if f == 1 else ROXO_T)
        toco(o, 101, 77 + dy, 2.6, 3.6, GELO_T)
        ys = np.nonzero(o[80 + dy:108 + dy, 99, 3])[0]
        if len(ys):
            y0, y1 = 80 + dy + ys.min(), 80 + dy + ys.max()
            toco(o, 99.5, (y0 + y1 + 1) / 2, 2.4, (y1 - y0 + 1) / 2, BRASA)
        if f == 2:
            toco(o, 64, 73, 5, 2.4, ROXO_T)
        corpos[i] = o
        cab[0][i] = camada(a, r); cab[1][i] = camada(a, g); cab[2][i] = camada(a, fo)
    return corpos, cab


corpos, cab = monta()

# folha principal: os quadros das fases 1 e 2 passam a ser só o corpo
nova = np.array(orig)
for i, o in corpos.items():
    nova[(i // C) * A:(i // C) * A + A, (i % C) * L:(i % C) * L + L] = o
Image.fromarray(nova).save(f'{saida}/HidraDeFuligem.png')

# folhas das cabeças: recorte comum a todos os quadros de cada cabeça
linhas = []
for e in range(3):
    x0, y0, x1, y1 = L, A, 0, 0
    for i in QUADROS:
        ys, xs = np.nonzero(cab[e][i][:, :, 3])
        if len(xs):
            x0, y0, x1, y1 = min(x0, xs.min()), min(y0, ys.min()), max(x1, xs.max() + 1), max(y1, ys.max() + 1)
    w, h = x1 - x0, y1 - y0
    cols = 13
    lin = math.ceil(len(QUADROS) / cols)
    folha = Image.new('RGBA', (cols * w, lin * h), (0, 0, 0, 0))
    for k, i in enumerate(QUADROS):
        folha.paste(Image.fromarray(cab[e][i][y0:y1, x0:x1]), ((k % cols) * w, (k // cols) * h))
    folha.save(f'{saida}/HidraCabeca{e}.png')
    linhas.append(f'        new({x0}, {y0}, {w}, {h}),   // cabeça {e}: canto no quadro e tamanho da célula; folha {folha.size}')
print('\n'.join(linhas))

if len(sys.argv) > 3:
    amostra = [0, 4, 9, 13, 17, 18, 22, 26, 30, 34, 35, 40, 46, 64, 68, 72, 73, 77, 81, 85, 89]
    qs = [Image.fromarray(corpos[i]) for i in amostra]
    painel(qs, sys.argv[3], 2, 7)
    # e as cabeças sozinhas, lado a lado
    qs2 = []
    for i in amostra:
        im = Image.new('RGBA', (L, A), (0, 0, 0, 0))
        for e in range(3):
            c = cab[e][i].copy()
            tint = [(255, 255, 120), (120, 220, 255), (255, 120, 80)][e]
            im.alpha_composite(Image.fromarray(c))
        qs2.append(im)
    painel(qs2, sys.argv[3].replace('.png', '_cab.png'), 2, 7)
