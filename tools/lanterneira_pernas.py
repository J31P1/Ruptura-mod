# Lanterneira: quadros novos feitos no código a partir da arte original (sem gerar imagem).
#   fase 1: andar (9), agachar (4), bote (6)
#   fase 2: parada no chão (9), andar (9), agachar (4)
#   fase 3: rastejar de cera (9), derreter (8)
# uso: python3 lanterneira_pernas.py <folha original> <folha nova> [painel.png]
import math, sys
import numpy as np
from PIL import Image
sys.path.insert(0, __file__.rsplit('/', 1)[0])
from boneco import *

L, A, C = 117, 128, 17
orig = Image.open(sys.argv[1]).convert('RGBA')
# só os 138 quadros originais (se a folha já foi estendida, corta de volta)
orig = orig.crop((0, 0, C * L, 9 * A))
_a = np.array(orig)
for i in range(138, 153):
    _a[(i // C) * A:(i // C) * A + A, (i % C) * L:(i % C) * L + L] = 0
orig = Image.fromarray(_a)
Q = lambda i: quadro(orig, i, L, A, C)


def tela():
    return np.zeros((A, L, 4), dtype=np.uint8)


# ------------------------------------------------------------------ fase 1 (a arte olha para a esquerda)
P1_APAGA = [
    [(30, 105), (50, 105), (50, 124), (30, 124)],
    [(75.5, 105), (86.5, 105), (88, 109), (89, 124), (72, 124), (72, 113), (75.5, 110)],
]
P1_CHAO = 124
p1_e = Perna((45.5, 98), (44.5, P1_CHAO - 5), 12.5, 12.5, -1)
p1_d = Perna((80.5, 100), (81, P1_CHAO - 5), 11.5, 11.5, -1, larg=(5.5, 4.5, 3.6),
             pe_pts=[(-4, 0), (-4, -3), (0, -5), (4, -3), (6, -1), (6, 0)])


def corpo1(i, dx=0, dy=0, tg=0.0):
    c = limpar_ilhas(apagar(Q(i), P1_APAGA), 100)
    if tg:
        c = inclinar(c, 104, tg)
    return mover(c, dx, dy)


def f1(i_corpo, fe=(0, 0, 0), fd=(0, 0, 0), dx=0, dy=0, tg=0.0):
    a = tela()
    p1_d.desenha(a, (dx, dy), (fd[0], fd[1]), fd[2])
    p1_e.desenha(a, (dx, dy), (fe[0], fe[1]), fe[2])
    return por_cima(Image.fromarray(a), corpo1(i_corpo, dx, dy, tg))


def andar1():
    qs = []
    for i in range(9):
        fa = 2 * math.pi * i / 9
        e = passo(fa, 11, 7)
        d = passo(fa + math.pi, 10, 6)
        sobe = round(2 * abs(math.cos(fa)))   # o quadril desce quando os dois pés estão abertos
        # a arte olha para a esquerda: "para a frente" é x negativo
        qs.append(f1(i, (-e[0], e[1], e[2]), (-d[0], d[1], d[2]), 0, sobe))
    return qs


def agachar1():
    qs = []
    for k, (dy, tg) in enumerate([(2, 0.02), (5, 0.05), (8, 0.08), (9, 0.1)]):
        qs.append(f1(9 + k, (-2 - k, 0, 0), (2 + k, 0, 0), 0, dy, -tg))
    return qs


def bote1():
    # passo largo para a frente com o tronco jogado: o braço do candelabro varre (tronco dos quadros de arremesso)
    qs = []
    poses = [(13, -6, 6, 0.14, -9, -1), (14, -9, 5, 0.2, -14, 0), (15, -10, 4, 0.2, -15, 0),
             (17, -8, 4, 0.14, -13, 0), (19, -5, 3, 0.08, -9, 0), (21, -2, 1, 0.03, -4, 0)]
    for (ic, dx, dy, tg, pe, sobe) in poses:
        qs.append(f1(ic, (pe, sobe, 0), (5, 0, 0), dx, dy, -tg))
    return qs


# ------------------------------------------------------------------ fase 2 (olha para a esquerda; pernas penduradas na arte)
P2_APAGA = [
    [(54.5, 106), (69, 106), (70, 128), (53, 128)],
    [(74.5, 105), (89, 105), (90, 128), (73, 128)],
]
P2_CHAO = 128
PERFIL2 = [(14, 14, 17), (30, 30, 32), (45, 45, 46), (22, 22, 25), (9, 9, 9)]
PE2 = [(-4, 0), (-4, -4), (0, -6), (5, -5), (9, -3), (12, -3), (14, 0), (10, 0), (9, -1), (7, 0)]
p2_e = Perna((62, 101), (60, P2_CHAO - 5), 12.5, 12.5, -1, larg=(7.5, 6.5, 5.2), perfil=PERFIL2, pe_pts=PE2, pe_cor=(14, 14, 17), pe_luz=(45, 45, 46))
p2_d = Perna((81, 102), (84, P2_CHAO - 5), 12.5, 12.5, -1, larg=(7.5, 6.5, 5.2), perfil=PERFIL2, pe_pts=PE2, pe_cor=(14, 14, 17), pe_luz=(45, 45, 46))


def topo(img):
    b = img.getbbox()
    return b[1] if b else 0


def corpo2(i, dx=0, dy=0, tg=0.0):
    q = Q(i)
    c = limpar_ilhas(apagar(q, P2_APAGA), 100)
    if tg:
        c = inclinar(c, 106, tg)
    return mover(c, dx, dy), topo(q) - 5


def f2(i_corpo, fe=(0, 0, 0), fd=(0, 0, 0), dx=0, dy=0, tg=0.0, fixo=False):
    c, bal = corpo2(i_corpo, dx, dy, tg)
    if fixo:
        c = mover(c, 0, -bal + 1)
        bal = 1
    a = tela()
    p2_d.desenha(a, (dx, dy + bal), (fd[0], fd[1]), fd[2])
    p2_e.desenha(a, (dx, dy + bal), (fe[0], fe[1]), fe[2])
    return por_cima(Image.fromarray(a), c)


def parada2():
    return [f2(52 + i, dy=2) for i in range(9)]


def andar2():
    qs = []
    for i in range(9):
        fa = 2 * math.pi * i / 9
        e = passo(fa, 11, 7)
        d = passo(fa + math.pi, 11, 7)
        sobe = 1 + round(2 * abs(math.cos(fa)))
        qs.append(f2(52 + i, (-e[0], e[1], e[2]), (-d[0], d[1], d[2]), 0, sobe, -0.04, fixo=True))
    return qs


def agachar2():
    qs = []
    for k, (dy, tg) in enumerate([(3, 0.03), (5, 0.06), (7, 0.09), (8, 0.12)]):
        qs.append(f2(52, (-2 - k, 0, 0), (1, 0, 0), -k, dy, -tg, fixo=True))
    return qs


# ------------------------------------------------------------------ fase 3 (olha para a direita; monte de cera)
P3_BASE, P3_TOPO = 118, 84


def rastejar3():
    qs = []
    for i in range(9):
        fa = 2 * math.pi * i / 9
        src = np.array(Q(95 + i))
        o = np.zeros_like(src)
        frente = 4.0 * math.sin(fa)
        tras = 4.0 * math.sin(fa - 1.3)
        for y in range(A):
            if y < P3_TOPO:
                # tronco: balança um pouco junto
                d = int(round(1.2 * math.sin(fa - 0.6)))
                if d > 0: o[y, d:] = src[y, :L - d]
                elif d < 0: o[y, :L + d] = src[y, -d:]
                else: o[y] = src[y]
                continue
            w = ((y - P3_TOPO) / (P3_BASE - P3_TOPO)) ** 1.3
            xs = np.nonzero(src[y, :, 3])[0]
            if len(xs) == 0:
                continue
            x0, x1 = xs.min(), xs.max()
            n0 = x0 + tras * w + 1.2 * math.sin(fa - 0.6) * (1 - w)
            n1 = x1 + frente * w + 1.2 * math.sin(fa - 0.6) * (1 - w)
            for x in range(L):
                if n1 - n0 < 1: break
                t = (x + 0.5 - n0) / (n1 + 1 - n0)
                if 0 <= t < 1:
                    sx = int(x0 + t * (x1 + 1 - x0))
                    o[y, x] = src[y, min(L - 1, sx)]
        # o monte sobe e desce 1 px no meio do passo
        img = Image.fromarray(o)
        qs.append(img)
    return qs


def derreter3():
    qs = []
    base = Q(95)
    for k in range(8):
        t = (k + 1) / 8
        sy = 1 - 0.78 * t ** 1.2
        sx = 1 + 0.32 * t
        q = escalar(Q(95 + k), sx, sy, (55.5, P3_BASE))
        qs.append(q)
    return qs


grupos = [('F1Andar', andar1()), ('F1Agachar', agachar1()), ('F1Bote', bote1()),
          ('F2Parada', parada2()), ('F2Andar', andar2()), ('F2Agachar', agachar2()),
          ('F3Rastejar', rastejar3()), ('F3Derreter', derreter3())]
todos = [q for _, g in grupos for q in g]
nova, ini = nova_folha(orig, L, A, C, todos)
nova.save(sys.argv[2])
i = ini
for nome, g in grupos:
    print(f'    static readonly Anim {nome} = new({i}, {len(g)});')
    i += len(g)
print('folha', nova.size, 'quadros', i)
if len(sys.argv) > 3:
    painel(todos, sys.argv[3], 3, 9)
