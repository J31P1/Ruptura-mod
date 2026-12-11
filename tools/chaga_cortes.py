# Chaga Bifronte com as cabeças cortadas (0.6.1). Gera, a partir de ChagaBifronte.png (quadros de 128x128, 16 colunas):
#  - ChagaBifronteCortada.png: o corpo das fases 1 e 2 sem uma das cabeças, com o toco do pescoço cortado.
#    Linha de quadros: variante 0 = sem a cabeça roxa, variante 1 = sem a rubra; em cada uma, 35 quadros:
#    0..8 F1Andar, 9..25 F1Mordida, 26..34 F2Andar.
#  - ChagaBifronteMetades.png: a bola da fase 3 partida ao meio. Metade 0 = roxa, metade 1 = rubra; em cada uma,
#    9 quadros de F3Idle e 14 de F3Rugido (23 por metade), com a borda do corte em carne viva.
# O original fica intacto; a classificação roxo/vermelho é pela cor, e o que não tem cor (contorno, dentes, olhos,
# chifres) vai para o lado do vizinho colorido mais perto.
import sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

R = '/mnt/project-files/ruptura'
D = R + '/src/Ruptura/Content/NPCs/Chefes/ChagaBifronte/'
L = A = 128
C = 16
src = np.array(Image.open(D + 'ChagaBifronte.png').convert('RGBA'))
CRUZ = ndi.generate_binary_structure(2, 1)


def quadro(i):
    return src[(i // C) * A:(i // C + 1) * A, (i % C) * L:(i % C + 1) * L].copy()


def classes(q):
    """0 vazio, 1 roxo, 2 vermelho (cada pixel opaco recebe um dos dois)"""
    rgb = q[..., :3].astype(float) / 255.0
    op = q[..., 3] > 20
    mx = rgb.max(-1); mn = rgb.min(-1); dl = mx - mn
    h = np.zeros(mx.shape)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    m = dl > 1e-6
    hr = np.where(mx == r, ((g - b) / np.where(m, dl, 1)) % 6, np.where(mx == g, (b - r) / np.where(m, dl, 1) + 2, (r - g) / np.where(m, dl, 1) + 4)) * 60
    h = np.where(m, hr, 0)
    sat = np.where(mx > 0, dl / np.where(mx > 0, mx, 1), 0)
    cor = op & (sat > 0.22) & (mx > 0.18)
    roxo = cor & (h >= 225) & (h <= 312)
    rubro = cor & ((h >= 330) | (h <= 25))
    c = np.zeros(op.shape, int)
    c[roxo] = 1; c[rubro] = 2
    # o resto vai para o vizinho colorido mais perto
    sem = op & (c == 0)
    if sem.any() and (c > 0).any():
        _, (iy, ix) = ndi.distance_transform_edt(c == 0, return_indices=True)
        c[sem] = c[iy[sem], ix[sem]]
    # suaviza a fronteira: maioria em 3x3, só onde é opaco
    for _ in range(2):
        r1 = ndi.uniform_filter((c == 1).astype(float), 3)
        r2 = ndi.uniform_filter((c == 2).astype(float), 3)
        c = np.where(op, np.where(r1 >= r2, 1, 2), 0)
    return c


CARNE = np.array([176, 44, 64]); CARNE_CLARA = np.array([228, 120, 128]); CONTORNO = np.array([38, 8, 16]); SANGUE = np.array([150, 14, 30])


def toco(q, cortado, semente):
    """pinta a ponta cortada: borda de carne com brilho, contorno do lado de fora e umas gotas de sangue"""
    resto = q[..., 3] > 20
    borda = resto & ndi.binary_dilation(cortado, structure=CRUZ)
    dentro = resto & ~borda & ndi.binary_dilation(borda, structure=CRUZ)
    fora = cortado & ndi.binary_dilation(borda, structure=CRUZ)
    rng = np.random.default_rng(semente)
    q[borda, :3] = CARNE
    ys, xs = np.nonzero(dentro)
    for y, x in zip(ys, xs):
        if (x + y) % 2 == 0: q[y, x, :3] = CARNE_CLARA
    q[fora, :3] = CONTORNO; q[fora, 3] = 255
    # gotas: escorrem para baixo a partir de alguns pontos da borda
    ys, xs = np.nonzero(borda)
    if len(ys):
        for k in rng.choice(len(ys), min(4, len(ys)), replace=False):
            y, x = ys[k], xs[k]
            for d in range(1, int(rng.integers(2, 6))):
                if y + d >= A or q[y + d, x, 3] > 20 and not cortado[y + d, x]: break
                q[y + d, x, :3] = SANGUE; q[y + d, x, 3] = 255
    return q


def sem_cabeca(i, lado, fase):
    q = quadro(i)
    c = classes(q)
    op = q[..., 3] > 20
    Y, X = np.mgrid[0:A, 0:L]
    if lado == 0:
        # cabeça roxa: no alto, à direita; sai tudo o que está à direita do pescoço e acima do corpo vermelho
        # (a boca dela é vermelha por dentro: o topo do corpo vermelho só conta abaixo da cabeça)
        cand = (c == 1) & (X > 80) & (Y < (52 if fase == 1 else 60))
        if cand.sum() < 30: return q
        cy, cx = np.argwhere(cand).mean(0)
        vermelho = (c == 2) & (Y > cy + 10)
        rv, nv = ndi.label(vermelho, structure=np.ones((3, 3)))
        if nv > 1:
            tv = ndi.sum(vermelho, rv, range(1, nv + 1))
            vermelho = rv == (1 + int(np.argmax(tv)))   # só o corpo vermelho, não a língua da cabeça roxa
        topo = np.where(vermelho.any(0), vermelho.argmax(0), A)
        corte = cx - 15
        cabeca = op & (X > corte + (Y - cy) * 0.3) & (Y < topo[None, :] - 1) & (Y < cy + 24)
    else:
        # cabeça rubra: embaixo da roxa, à direita; a pata da frente passa por baixo dela e fica
        cand = (c == 2) & (X > 92) & (Y > 52) & (Y < 96)
        if cand.sum() < 30: return q
        cy, cx = np.argwhere(cand).mean(0)
        corte = cx - 13
        # o toco fica arredondado: corta mais fundo em cima e embaixo do que no meio do pescoço
        linha = corte + 3 - np.maximum(0, np.abs(Y - cy) - 6) * 0.45
        cabeca = op & (c != 1) & (X > linha) & (Y > cy - 26) & (Y < min(cy + 22, 104))
    # tira só o pedaço grande ligado à cabeça (não come um dedo solto)
    r, n = ndi.label(cabeca, structure=np.ones((3, 3)))
    if n == 0: return q
    t = ndi.sum(cabeca, r, range(1, n + 1))
    cabeca = np.isin(r, [k + 1 for k, v in enumerate(t) if v >= 12])
    q[cabeca] = 0
    # migalhas que ficaram soltas do lado da cabeça
    resto = q[..., 3] > 20
    r, n = ndi.label(resto, structure=np.ones((3, 3)))
    if n > 1:
        t = ndi.sum(resto, r, range(1, n + 1))
        grande = 1 + int(np.argmax(t))
        for k in range(1, n + 1):
            if k != grande and t[k - 1] < 25:
                m = r == k
                if (X[m] > corte - 6).all(): q[m] = 0; cabeca |= m
    q = toco(q, cabeca, i * 7 + lado)
    return sem_migalhas(q)


def sem_migalhas(q, minimo=30, perto_do_corte=70, x_corte=64):
    # pedaços soltos pequenos; do lado das cabeças (x > x_corte) sai até ponta de chifre que ficou sem o resto
    resto = q[..., 3] > 20
    r, n = ndi.label(resto, structure=np.ones((3, 3)))
    if n > 1:
        t = ndi.sum(resto, r, range(1, n + 1))
        grande = 1 + int(np.argmax(t))
        for k in range(1, n + 1):
            if k == grande: continue
            m = r == k
            if t[k - 1] < minimo or (t[k - 1] < perto_do_corte and np.nonzero(m)[1].mean() > x_corte): q[m] = 0
    return q


def fronteira(q, c):
    """em cada linha, o x que melhor separa o roxo (à esquerda) do vermelho (à direita); suavizado e rasgado"""
    xs = np.arange(L)
    fr = np.full(A, np.nan)
    for y in range(A):
        roxo = c[y] == 1; rubro = c[y] == 2
        if roxo.sum() + rubro.sum() < 6: continue
        # acertos se a linha cortar em x: roxos à esquerda + vermelhos à direita
        esq = np.concatenate([[0], np.cumsum(roxo)])[:-1]
        dir_ = rubro.sum() - np.concatenate([[0], np.cumsum(rubro)])[:-1]
        fr[y] = xs[np.argmax(esq + dir_)]
    ok = ~np.isnan(fr)
    med = np.nanmedian(fr)
    fr[~ok] = med
    fr = ndi.median_filter(fr, 15, mode='nearest')
    fr = np.clip(fr, med - 12, med + 12)
    fr = ndi.uniform_filter1d(fr, 7, mode='nearest')
    rasgo = np.array([((y * 37) % 7) - 3 for y in range(A)]) * 0.8
    return fr + rasgo


def metade(i, lado):
    q = quadro(i)
    c = classes(q)
    fr = fronteira(q, c)
    Y, X = np.mgrid[0:A, 0:L]
    outro = (q[..., 3] > 20) & ((X >= fr[:, None]) if lado == 0 else (X < fr[:, None]))
    q[outro] = 0
    q = toco(q, outro, i * 11 + lado)
    return sem_migalhas(q, x_corte=999)


def folha(quadros, colunas=16):
    linhas = (len(quadros) + colunas - 1) // colunas
    f = np.zeros((linhas * A, colunas * L, 4), np.uint8)
    for k, q in enumerate(quadros):
        f[(k // colunas) * A:(k // colunas + 1) * A, (k % colunas) * L:(k % colunas + 1) * L] = q
    return f


ANIMS_CORPO = [(0, 9, 1), (9, 17, 1), (43, 9, 2)]   # F1Andar, F1Mordida, F2Andar
corpo = [sem_cabeca(ini + k, lado, fase) for lado in (0, 1) for ini, n, fase in ANIMS_CORPO for k in range(n)]
Image.fromarray(folha(corpo)).save(D + 'ChagaBifronteCortada.png')
ANIMS_BOLA = [(86, 9), (95, 14)]                     # F3Idle, F3Rugido
bola = [metade(ini + k, lado) for lado in (0, 1) for ini, n in ANIMS_BOLA for k in range(n)]
Image.fromarray(folha(bola)).save(D + 'ChagaBifronteMetades.png')
print('cortada', len(corpo), 'quadros; metades', len(bola), 'quadros')

if len(sys.argv) > 1:
    # prévia
    def tira(qs, nome):
        P = Image.new('RGBA', (L * len(qs), A), (70, 70, 70, 255))
        for k, q in enumerate(qs): P.alpha_composite(Image.fromarray(q), (k * L, 0))
        P.convert('RGB').resize((P.width * 2, P.height * 2), Image.NEAREST).save(sys.argv[1] + nome)
    tira([corpo[k] for k in range(0, 35, 3)], 'sem_roxa.png')
    tira([corpo[35 + k] for k in range(0, 35, 3)], 'sem_rubra.png')
    tira([bola[k] for k in (0, 5, 9, 14)] + [bola[23 + k] for k in (0, 5, 9, 14)], 'metades.png')
