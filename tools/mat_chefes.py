# Ícones dos materiais de chefe feitos à mão (D0401 a D0409): 22x22 lógicos, salvos em 2x como o resto do catálogo.
# Uso: python3 mat_chefes.py <pasta de ícones> [prévia.png]
import math, sys
sys.path.insert(0, '/mnt/project-files/ruptura/tools')
from pix import Tela, R, cor, mistura, rampa, previa

L = 22
ITENS = {}

def reg(id_):
    def deco(fn):
        ITENS[id_] = fn()
        return fn
    return deco

CERA = [cor('#4a3418'), cor('#8a6c38'), cor('#c8ae6c'), cor('#ecdca4'), cor('#fff8dc')]
PAVIO = [cor('#120c0c'), cor('#2a1c1c'), cor('#4a3430')]
AREIA = R['areia']
CORDA = [cor('#2a0e10'), cor('#5c1c1c'), cor('#983430'), cor('#c86450'), cor('#f0a888')]
ESPELHO = [cor('#182438'), cor('#3c5c84'), cor('#84b0d0'), cor('#c8e8f4'), cor('#ffffff')]
LUZ = R['luz']
CARMIM = [cor('#2a060c'), cor('#6a1018'), cor('#a82430'), cor('#dc5450'), cor('#ffa894')]
CORRUP = [cor('#140c24'), cor('#34205c'), cor('#5c3c94'), cor('#8c6cc8'), cor('#c8b0f0')]
VIDRO = R['vidro']
OURO = R['ouro']
VERDETE = [cor('#0c2a24'), cor('#1c5c4c'), cor('#3c9478'), cor('#7cc8a4'), cor('#c8f4dc')]


@reg('D0401')
def cera():
    # toco de vela apagada: cilindro com o topo visto de cima, cera escorrida para um lado só e fumaça no pavio
    t = Tela(L, L)
    t.disco(13.5, 19, 6, CERA, ry=1.8)                        # poça, toda para a direita
    t.ret(7, 8, 13, 19, CERA[2])                              # corpo reto
    t.ret(7, 8, 8, 19, CERA[4]); t.ret(9, 8, 9, 19, CERA[3])
    t.ret(13, 8, 13, 19, CERA[1])
    t.disco(10, 8, 3.5, [CERA[3], CERA[4], CERA[4]], ry=1.7)  # topo
    t.anel(10, 8, 3.5, CERA[1], ry=1.7, de=10, ate=170)       # beirada do topo, que dá o volume do cilindro
    t.px(10, 8, CERA[1]); t.px(11, 8, CERA[2])                # cova do pavio
    for (x, y0, y1) in ((12, 10, 15), (14, 11, 17)):          # escorridos do lado direito
        t.linha(x, y0, x, y1, CERA[4])
    t.px(14, 10, CERA[3]); t.px(15, 17, CERA[3]); t.px(15, 18, CERA[4])
    t.linha(10, 7, 11, 4, PAVIO[1])                           # pavio
    t.px(11, 4, PAVIO[0])
    t.px(11, 3, cor('#ff7a2a'))                               # resto de brasa
    t.px(12, 2, cor('#8a8690', 170)); t.px(11, 1, cor('#8a8690', 120)); t.px(12, 0, cor('#8a8690', 70))
    return t.contorno(cor('#1c1208'))


@reg('D0402')
def fio_areia():
    # novelo de fio de areia: bola de fio dourado com voltas cruzadas e a ponta se desfazendo em grãos
    t = Tela(L, L)
    t.disco(10, 11, 7.2, AREIA)
    for k in range(-6, 8, 3):                                 # voltas num sentido
        t.linha(4, 11 + k, 16, 11 + k - 5, AREIA[1])
    for k in range(-4, 9, 4):                                 # voltas cruzadas
        t.linha(5, 6 + k, 15, 9 + k, AREIA[4])
    # recorta o que saiu da bola
    for y in range(L):
        for x in range(L):
            if math.hypot(x - 10, y - 11) > 7.4: t.apaga(x, y)
    t.poli_linha([(15, 15), (17, 17), (16.5, 19), (18.5, 20)], AREIA[3])   # ponta solta
    for (x, y) in ((19, 18), (20, 20), (18, 16), (20, 17)):   # grãos caindo
        t.px(x, y, AREIA[2])
    t.px(7, 7, AREIA[4]); t.px(6, 8, AREIA[4])
    return t.contorno(cor('#2a1c08'))


@reg('D0403')
def presa():
    # presa de loba curva, de gelo: raiz larga embaixo, ponta fina em cima, com geada na raiz
    t = Tela(L, L)
    G = R['gelo']
    pts_fora = [(5, 19), (4, 15), (5, 10), (8, 6), (12, 3), (17, 1.5)]
    pts_dentro = [(17, 1.5), (14, 6), (12, 10), (11.5, 15), (12, 19)]
    t.poli(pts_fora + pts_dentro[1:], G, luz=(-0.8, -0.4), bisel=2.5)
    t.poli_linha([(6, 16), (6.5, 11), (9, 7), (13, 4)], G[4])     # brilho do dorso
    t.poli_linha([(11, 17), (11, 12), (12.5, 8)], G[1])           # sombra do lado de dentro
    t.linha(5, 19, 12, 19, G[2])
    for (x, y) in ((4, 20), (7, 20), (10, 20), (12, 20), (6, 21), (11, 21)):   # geada na raiz
        t.px(x, y, cor('#ffffff'))
    t.brilho(15, 4, cor('#ffffff'), 1)
    return t.contorno(cor('#101c3c'))


@reg('D0404')
def corda():
    # corda de titereiro: meada de corda vermelha (laço comprido com o vão no meio), amarrada, com a cruzeta de madeira
    t = Tela(L, L)
    M = R['madeira']
    ang = math.radians(-24)
    ca, sa = math.cos(ang), math.sin(ang)
    for y in range(L):
        for x in range(L):
            dx, dy = x - 9.5, y - 12.5
            u, v = dx * ca - dy * sa, dx * sa + dy * ca
            fora = (u / 5.6) ** 2 + (v / 8.6) ** 2
            dentro = (u / 2.1) ** 2 + (v / 5.0) ** 2
            if fora > 1 or dentro < 1: continue
            faixa = int((u * 0.9 + v * 1.1) + 40) % 3            # torcido da corda
            lado = (u + v * 0.3) < 0                             # metade iluminada
            if faixa == 0: c = CORDA[1] if not lado else CORDA[2]
            elif faixa == 1: c = CORDA[2] if not lado else CORDA[3]
            else: c = CORDA[3] if not lado else CORDA[4]
            t.px(x, y, c)
    # amarração no meio da meada
    for k in range(-6, 7):
        x, y = 9.5 + k * ca * 1.0, 12.5 - k * sa * 1.0
        for j in (-1, 0, 1):
            xx, yy = x + j * sa * -1, y + j * ca
            if t.pega(int(round(xx)), int(round(yy)))[3] > 0 or abs(k) < 3:
                t.px(xx, yy, cor('#e8dcb0') if j <= 0 else cor('#9a8c64'))
    t.poli_linha([(14, 5), (16, 4), (17.5, 5.5)], CORDA[3])   # ponta que sobe até a cruzeta
    t.linha(14, 2, 21, 6, M[2], 2)                            # cruzeta
    t.linha(19.5, 1, 16.5, 8, M[3], 2)
    t.px(14, 2, M[4]); t.px(20, 1, M[4]); t.px(21, 7, M[1])
    return t.contorno(cor('#1a0808'))


@reg('D0405')
def caco_espelho():
    # caco de espelho: lasca comprida e pontuda, reflexo em faixas diagonais e um resto da moldura de prata na base
    t = Tela(L, L)
    pts = [(3, 20), (5, 11), (10, 5), (18, 1), (15, 9), (11, 14), (9, 20.5)]
    E = ESPELHO
    t.poli(pts, [E[1], E[2], E[3]], luz=(-0.7, -0.6))
    # faixas do reflexo, recortadas na forma
    from pix import _dentro
    for y in range(L):
        for x in range(L):
            if not _dentro(x, y, pts): continue
            k = (x + y) % 9
            if k in (0, 1): t.px(x, y, E[4])
            elif k == 2: t.px(x, y, E[3])
            elif k in (5, 6): t.px(x, y, E[1])
    t.poli_linha([(3, 20), (5, 11), (10, 5), (18, 1)], E[4])    # fio de cima, lascado
    t.poli_linha([(18, 1), (15, 9), (11, 14), (9, 20)], E[0])   # fio de baixo, na sombra
    t.poli([(3, 20), (9, 20.5), (9, 18), (4, 17)], R['ferro'])  # resto da moldura
    t.px(5, 18, R['ferro'][4]); t.px(7, 19, R['ferro'][3])
    t.brilho(9, 8, cor('#ffffff'), 2)
    t.px(13, 8, cor('#c8a0ff')); t.px(12, 9, cor('#c8a0ff', 200))   # o reflexo "errado": um ponto de outra cor
    return t.contorno(cor('#0c1424'))


@reg('D0406')
def elo():
    # elo de corrente feito de luz: dois elos cruzados, o de trás mais apagado, com halo
    t = Tela(L, L)
    t.halo(11, 11, 11, cor('#ffe060'), 0.5)
    t.anel(7.5, 13.5, 5, LUZ[1], esp=2, ry=3.2)               # elo de trás
    t.anel(7.5, 13.5, 5, LUZ[2], esp=1, ry=3.2, de=180, ate=330)
    g = Tela(L, L)                                            # elo da frente, em pé
    g.anel(14, 8.5, 3.4, LUZ[3], esp=2, ry=5.6)
    g.anel(14, 8.5, 3.4, LUZ[4], esp=1, ry=5.6, de=150, ate=300)
    g.anel(14, 8.5, 3.4, LUZ[1], esp=1, ry=5.6, de=-10, ate=80)
    g.contorno(cor('#6a4a08'))
    t2 = Tela(L, L)
    t2.cola(t)
    # contorno só no elo de trás, sem apagar o halo
    base = Tela(L, L)
    base.anel(7.5, 13.5, 5, LUZ[1], esp=2, ry=3.2)
    base.anel(7.5, 13.5, 5, LUZ[2], esp=1, ry=3.2, de=180, ate=330)
    base.contorno(cor('#6a4a08'))
    t2.cola(base)
    t2.cola(g)
    t2.brilho(12, 4, cor('#ffffff'), 1)
    return t2


@reg('D0407')
def sutura():
    # sutura viva: retalho de carne de duas cores (roxo corrompido e carmim) costurado no meio, com um olho pequeno
    t = Tela(L, L)
    t.poli([(2, 6), (10, 3), (11, 18), (4, 19), (1.5, 13)], CORRUP, bisel=3)
    t.poli([(11, 3), (19, 5), (20.5, 12), (18, 19), (11, 18)], CARMIM, luz=(0.5, -0.8), bisel=3)
    for y in range(4, 18, 3):                                 # pontos da costura
        t.linha(8, y, 13, y + 1, cor('#e8dcb0'))
        t.px(8, y, cor('#fff8dc')); t.px(13, y + 1, cor('#9a8c64'))
    t.linha(10.5, 3, 10.5, 18, cor('#14060c'))                # o corte
    t.disco(15.5, 9.5, 2.2, [cor('#5a4a10'), cor('#c8a428'), cor('#fff08a')])   # olho de icor
    t.px(15, 9, cor('#14060c')); t.px(16, 10, cor('#14060c'))
    t.px(5, 9, CORRUP[4]); t.px(4, 14, cor('#a4dc3c')); t.px(6, 15, cor('#a4dc3c'))   # pústulas
    return t.contorno(cor('#12060c'))


@reg('D0408')
def escama():
    # escama de vidro: gota larga e translúcida, com nervura no meio e reflexo de arco-íris na borda
    t = Tela(L, L)
    pts = [(11, 1.5), (16, 4), (19, 9), (18, 15), (11, 20.5), (4, 15), (3, 9), (6, 4)]
    t.poli(pts, VIDRO, luz=(-0.6, -0.8), bisel=4)
    t.linha(11, 3, 11, 18, VIDRO[1])                          # nervura
    for (x0, y0, x1, y1) in ((11, 6, 6, 9), (11, 10, 5, 13), (11, 14, 7, 16), (11, 6, 16, 9), (11, 10, 17, 13), (11, 14, 15, 16)):
        t.linha(x0, y0, x1, y1, VIDRO[2])
    iris = [cor('#ff8a8a'), cor('#ffd27a'), cor('#b4ff9a'), cor('#8ad4ff'), cor('#c8a0ff')]
    for i, (x, y) in enumerate(((5, 6), (4, 8), (4, 10), (4, 12), (5, 14))):   # borda irisada
        t.px(x, y, iris[i])
    t.linha(7, 4, 9, 3, VIDRO[4]); t.px(6, 5, VIDRO[4])
    t.brilho(14, 6, cor('#ffffff'), 1)
    return t.contorno(cor('#0c2028'))


@reg('D0409')
def dobrao():
    # dobrão afogado: moeda de ouro com caveira em relevo, meio coberta de verdete e uma craca
    t = Tela(L, L)
    t.disco(11, 11, 8.6, OURO)
    t.anel(11, 11, 7, OURO[1], esp=1)                         # friso
    t.anel(11, 11, 7, OURO[4], esp=1, de=180, ate=280)
    # caveira
    t.ascii(['.###.',
             '#####',
             '#o#o#',
             '#####',
             '.#-#.',
             '.#.#.'], {'#': OURO[4], 'o': OURO[0], '-': OURO[1]}, 9, 8)
    # verdete tomando a parte de baixo
    for y in range(L):
        for x in range(L):
            if t.pega(x, y)[3] == 0: continue
            d = (x - 11) * 0.5 + (y - 11) * 0.9
            if d > 3.2 + math.sin(x * 1.7) * 1.3:
                k = 3 if (x + y) % 3 == 0 else 2
                t.px(x, y, VERDETE[k] if d < 6 else VERDETE[1])
    t.disco(16, 15.5, 2.2, R['osso'])                         # craca
    t.px(16, 15, cor('#2a2018'))
    t.brilho(7, 6, cor('#ffffff'), 1)
    return t.contorno(cor('#241404'))


if __name__ == '__main__':
    dest = sys.argv[1]
    for id_, t in ITENS.items():
        t.salvar(f'{dest}/{id_}.png', 2)
    if len(sys.argv) > 2:
        previa([(k, v) for k, v in ITENS.items()], sys.argv[2], 10, 9)
    print(len(ITENS), 'ícones')
