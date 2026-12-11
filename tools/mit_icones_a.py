# Ícones míticos dos chefes 1 a 7, desenhados um a um.
import math
from mit_base import *

def ruido(a, b, s=0):
    n = (int(a) * 73856093) ^ (int(b) * 19349663) ^ (s * 83492791)
    n = (n ^ (n >> 13)) * 1274126177
    return ((n ^ (n >> 16)) & 0xffff) / 65535.0

FERRUGEM = [cor('#2a120a'), cor('#5c2a12'), cor('#9a4a1c'), cor('#d6783c'), cor('#f2b070')]
LODO = [cor('#10200c'), cor('#254818'), cor('#4a7a24'), cor('#86b43c'), cor('#c8e87a')]
CERA = [cor('#5a3a1c'), cor('#a8804a'), cor('#e0c48a'), cor('#f8ecc0'), cor('#fffdf0')]
VERDETE = [cor('#0c2c2a'), cor('#1c5c54'), cor('#3a9484'), cor('#74c8b0'), cor('#c0f0dc')]
MARFIM = [cor('#4a4034'), cor('#8a7c68'), cor('#c8bca0'), cor('#ece4cc'), cor('#fffcf0')]

# ---------------------------------------------------------------- 1 Ferromandíbula
@reg('M01A')
def mandibula_de_sucata():
    d = Diag(48)
    fe, fr = R['ferro'], FERRUGEM
    d.haste(1, 32, 3.2, R['madeira'], faixas=[(6, fe[3]), (12, fe[3]), (26, fe[1])])
    d.bola(1.5, 0, 2.2, fe)
    # o bloco da cabeça: sucata rebitada, com manchas de ferrugem
    def bloco(u, v, dd):
        if dd < 1: return fe[1]
        if ruido(u / 2.6, v / 2.6, 3) > 0.7: return fr[2] if v > 0 else fr[3]
        return fe[4] if v < -7 else fe[3] if v < -1 else fe[2]
    d.forma([(30, -11), (41, -12), (43, -4), (43, 4), (41, 12), (30, 11)], bloco)
    for (u, v) in ((33, -8), (33, 8), (39, -8), (39, 8)): d.px(u, v, fe[4])
    d.linha(36, -10.5, 36, 10.5, fe[1])
    # as duas mandíbulas em pinça, com dentes do lado de dentro
    for sn in (-1, 1):
        claro = fr[4] if sn < 0 else fr[3]
        d.forma([(41, 12 * sn), (48, 12.5 * sn), (54, 8 * sn), (56, 2.5 * sn), (53.5, 3.5 * sn), (51, 7 * sn), (47, 8 * sn), (42.5, 6.5 * sn)],
                lambda u, v, dd, sn=sn, claro=claro: fr[1] if dd < 0.8 else claro if abs(v) > 8.5 else fr[2])
        for (u, v) in ((45, 5.4), (48.4, 5.6), (51, 4)):
            d.px(u, v * sn, MARFIM[4])
    return d.fim()

@reg('M01B')
def broca_do_fundo_do_brejo():
    d = Diag(48)
    fe, fr = R['ferro'], FERRUGEM
    # punho e motor
    d.haste(2, 14, 3.4, R['couro'], faixas=[(5, R['couro'][0]), (9, R['couro'][0])])
    d.forma([(13, -7), (28, -8), (30, -6), (30, 6), (28, 8), (13, 7)],
            lambda u, v, dd: fe[1] if dd < 1 else (fr[2] if ruido(u / 2, v / 2, 7) > 0.7 else fe[3] if v < -2 else fe[2]))
    d.linha(17, -7, 17, 7, fe[1]); d.linha(25, -7.5, 25, 7.5, fe[1])
    d.px(21, -4, fe[4]); d.px(21, 4, fe[4])
    # escapamento e gatilho
    d.forma([(19, -8), (23, -8), (24, -12), (20, -12)], lambda u, v, dd: fe[2] if dd > 0.7 else fe[1])
    d.px(22, -13.5, LODO[3]); d.px(23.4, -15, LODO[4])
    # a broca: cone com a rosca em espiral
    def cone(u, v, dd):
        larg = 8.5 * (1 - (u - 30) / 29.0)
        fase = (u * 1.15 + v * 0.9) % 6.0
        if fase < 1.6: return fe[1]
        if v < -larg * 0.25: return fe[4]
        return fe[3] if v < larg * 0.4 else fe[2]
    d.forma([(30, -8.5), (59, 0), (30, 8.5)], cone)
    # lodo do brejo grudado
    for (u, v) in ((36, 5), (41, 3.6), (47, -2.5), (33, -6.5)):
        d.px(u, v, LODO[2]); d.px(u + 1, v + 0.6, LODO[3])
    d.px(40, 6.6, LODO[2]); d.px(39.6, 8.4, LODO[3])
    return d.fim()

@reg('M01C')
def carapaca_solta():
    t = Tela(32, 32)
    fe, fr = R['ferro'], FERRUGEM
    # placa de carapaça abaulada: três gomos arqueados que se sobrepõem, a correia arrebentada pendendo
    for k, (y0, y1, w) in enumerate(((20, 28, 10.5), (12, 21, 12.5), (5, 13, 10))):
        for x in range(32):
            dx = (x - 16) / w
            if abs(dx) > 1: continue
            arco = 4.0 * dx * dx
            for y in range(int(y0 + arco), int(y1 + arco * 0.6) + 1):
                f = (y - (y0 + arco)) / max(1.0, (y1 + arco * 0.6) - (y0 + arco))
                tom = fe[4] if f < 0.16 else fe[3] if f < 0.5 else fe[2] if f < 0.85 else fe[1]
                if dx > 0.55 and tom != fe[1]: tom = fe[2] if tom in (fe[4], fe[3]) else fe[1]
                if ruido(x / 3.0, y / 3.0, 11 + k) > 0.8 and f > 0.2: tom = fr[3] if dx < 0.3 else fr[2]
                t.px(x, y, tom)
    for (x, y) in ((8, 10), (24, 10), (6, 18), (26, 18), (8, 25), (24, 25)): t.px(x, y, fe[4]); t.px(x, y + 1, fe[0])
    t.poli_linha([(15, 6), (17, 9), (15, 11)], fe[0])
    t.contorno()
    t.poli_linha([(4, 17), (2, 21), (3, 26)], R['couro'][3]); t.px(3, 27, R['ouro'][3])
    t.poli_linha([(28, 17), (30, 22), (29, 27), (30, 30)], R['couro'][3]); t.px(30, 31, R['ouro'][3])
    return t

# ---------------------------------------------------------------- 2 Mariposa da Vela Morta
@reg('M02A')
def vela_que_nao_apaga():
    d = Diag(46)
    md, ce = R['madeira'], CERA
    d.haste(1, 31, 2.6, md, faixas=[(8, R['bronze'][3]), (18, R['bronze'][3])])
    # pratinho de bronze e a vela torta, com cera escorrendo pelo cabo
    d.forma([(29, -6), (32, -7), (33.5, 0), (32, 7), (29, 6)], lambda u, v, dd: R['bronze'][3] if v < 0 else R['bronze'][2])
    d.forma([(32, -3.4), (44, -3), (44, 3), (32, 3.4)], lambda u, v, dd: ce[4] if v < -1.2 else ce[3] if v < 1.4 else ce[2])
    for (u, v, n) in ((28, 2.4, 5), (25, -2.2, 3), (22, 1.6, 4)):
        for k in range(n): d.px(u - k, v, ce[3] if k < n - 1 else ce[2])
    d.px(45, 0, md[0]); d.px(46, 0.3, md[0])
    t = d.fim()
    # chama no pavio (fica por cima do contorno)
    x, y = d.P(49, 0)
    t.halo(x, y - 2, 7, (255, 190, 100), 0.55)
    chama(t, x, y + 2, 9, 6, [cor('#b83410'), cor('#f07818'), cor('#ffc23a'), cor('#fff8c0'), cor('#ffffff')], inclina=0.03)
    return t

@reg('M02B')
def asa_de_cera():
    t = Tela(36, 36)
    ce = CERA
    am = R['ambar']
    # asa de mariposa em meia-lua, de cera, com o olho da asa e o fio afiado
    for y in range(36):
        for x in range(36):
            dx, dy = x - 20.0, y - 18.0
            r = math.hypot(dx, dy)
            ang = math.degrees(math.atan2(dy, dx)) % 360
            fora = 15.5 - 2.2 * abs(math.sin(math.radians(ang * 2.5)))     # borda ondulada da asa
            dentro = math.hypot(dx - 6.5, dy + 1.0)
            if r <= fora and dentro > 9.2 and not (300 < ang or ang < 20):
                k = (r - 6) / 9.5
                tom = ce[4] if k > 0.86 else ce[3] if k > 0.55 else ce[2] if k > 0.25 else ce[1]
                if int(ang / 14) % 2 == 0 and 0.3 < k < 0.82: tom = ce[2] if tom == ce[3] else tom    # nervuras
                t.px(x, y, tom)
    t.disco(9, 22, 3.2, am); t.px(9, 22, cor('#2a1408')); t.px(8, 21, am[4])
    t.disco(11, 10, 2.0, am); t.px(11, 10, cor('#2a1408'))
    t.contorno()
    for (x, y) in ((4, 17), (7, 28), (16, 33)): t.px(x, y, (255, 255, 255, 255))
    return t

@reg('M02C')
def po_de_mariposa():
    t = Tela(32, 34)
    pn = [cor('#2c1c14'), cor('#5a3c28'), cor('#8a6240'), cor('#b88c5c'), cor('#dcbc8c')]
    # saquinho de pano amarrado, aberto, com o pó dourado subindo
    t.disco(16, 23, 9.5, pn, ry=8.5)
    t.poli([(10, 15), (22, 15), (24, 11), (19, 13), (16, 10), (13, 13), (8, 11)], pn)
    t.linha(10, 16, 22, 16, R['ouro'][3]); t.linha(10, 17, 22, 17, R['ouro'][1])
    t.px(23, 17, R['ouro'][3]); t.px(24, 19, R['ouro'][2]); t.px(24, 20, R['ouro'][3])
    # mariposa bordada
    for (x, y, c) in ((16, 23, pn[0]), (16, 24, pn[0]), (14, 22, CERA[3]), (13, 23, CERA[3]), (14, 24, CERA[2]), (18, 22, CERA[3]), (19, 23, CERA[3]), (18, 24, CERA[2]),
                      (13, 22, CERA[4]), (19, 22, CERA[4])): t.px(x, y, c)
    t.contorno()
    # pó brilhando
    t.halo(16, 7, 8, (255, 200, 110), 0.4, ry=6)
    for (x, y, tam) in ((16, 8, 1), (11, 5, 0), (21, 4, 1), (14, 2, 0), (19, 9, 0), (24, 8, 0), (8, 9, 0)):
        t.brilho(x, y, (255, 240, 180, 255), tam)
    return t

# ---------------------------------------------------------------- 3 Coro de Quartzo
@reg('M03A')
def diapasao_partido():
    d = Diag(46)
    qz, pr = R['quartzo'], R['branco']
    d.haste(1, 22, 2.6, pr, faixas=[(4, pr[0]), (7, pr[0]), (10, pr[0])])
    d.bola(1.5, 0, 2.4, qz)
    d.forma([(20, -3), (26, -6.5), (30, -6.5), (30, 6.5), (26, 6.5), (20, 3)], lambda u, v, dd: pr[4] if v < -2 else pr[3] if v < 2 else pr[2])
    # dente inteiro (em cima) e dente partido (embaixo)
    d.forma([(29, -7), (56, -6.4), (58, -4.6), (56, -3), (29, -3)], lambda u, v, dd: qz[4] if v < -5.4 else qz[3] if v < -4 else qz[2])
    d.forma([(29, 3), (42, 3), (44.5, 4.2), (41.5, 5.2), (43.5, 7), (29, 7)], lambda u, v, dd: qz[3] if v < 4.4 else qz[2] if v < 6 else qz[1])
    # o pedaço que caiu, ainda vibrando
    d.forma([(48, 4), (53, 3.4), (54, 6.6), (49.4, 7)], lambda u, v, dd: qz[3] if v < 5 else qz[2])
    t = d.fim()
    for (u, v) in ((46, 2), (51, 9.6), (57, -9)): t.brilho(*d.P(u, v), (255, 230, 250, 255), 0)
    x, y = d.P(40, -10); t.anel(x, y, 3, (255, 200, 235, 200), de=200, ate=300)
    x, y = d.P(46, -12); t.anel(x, y, 5, (255, 200, 235, 140), de=200, ate=300)
    return t

@reg('M03B')
def nota_unica():
    t = Tela(28, 48)
    qz, pr = R['quartzo'], R['branco']
    # arco de cristal: duas lâminas facetadas, corda única, e a cabeça de nota no punho
    for sn in (-1, 1):
        pts = [(13, 24 + 3 * sn), (17, 24 + 8 * sn), (16, 24 + 15 * sn), (11, 24 + 21 * sn), (6, 24 + 23 * sn), (10, 24 + 16 * sn), (12, 24 + 9 * sn)]
        t.poli(pts, qz, luz=(-0.7, -0.5 * 1))
        t.poli_linha([(13, 24 + 5 * sn), (14, 24 + 10 * sn), (13, 24 + 15 * sn), (9, 24 + 20 * sn)], qz[4])
    t.linha(6, 2, 6, 46, (240, 240, 255, 255))
    t.disco(14, 24, 3.6, R['roxo'], ry=3.0); t.px(13, 23, R['roxo'][4])
    t.linha(17, 24, 17, 14, R['roxo'][2]); t.linha(18, 14, 21, 16, R['roxo'][2]); t.linha(18, 15, 21, 17, R['roxo'][3])
    t.contorno()
    t.brilho(17, 7, (255, 235, 250, 255), 1); t.brilho(15, 41, (255, 235, 250, 255), 0)
    return t

@reg('M03C')
def coral_de_cristal():
    d = Diag(48)
    qz, pr = R['quartzo'], R['prata'] if 'prata' in R else R['branco']
    d.haste(1, 34, 3.0, R['roxo'], faixas=[(5, pr[3]), (9, pr[3]), (26, pr[3])])
    d.bola(1.5, 0, 2.4, pr)
    # colar de prata e os tubos de cristal, como um órgão: cinco vozes de alturas diferentes
    d.forma([(32, -9), (36, -10), (36, 10), (32, 9)], lambda u, v, dd: pr[4] if v < -4 else pr[3] if v < 3 else pr[2])
    for k, (v, alto) in enumerate(((-8, 50), (-4, 56), (0, 60), (4, 54), (8, 47))):
        def tubo(u, vv, dd, v=v, alto=alto):
            if u > alto - 2.5 + abs(vv - v) * 1.0: return None
            return qz[4] if vv < v - 0.8 else qz[3] if vv < v + 0.7 else qz[2]
        d.forma([(36, v - 2), (alto, v - 2), (alto, v + 2), (36, v + 2)], tubo)
        d.px(40, v + 0.4, qz[1]); d.px(41, v + 0.4, qz[1])       # boca do tubo
    t = d.fim()
    for (u, v) in ((62, -3), (55, -11), (52, 12)): t.brilho(*d.P(u, v), (255, 225, 250, 255), 0)
    return t

# ---------------------------------------------------------------- 4 Escaravelho das Areias Tecidas
@reg('M04A')
def novelo_de_areia():
    t = Tela(36, 36)
    ar, ou = R['areia'], R['ouro']
    # cabo curto com cabeça de escaravelho, e o novelo de fio de areia enrolado
    t.poli([(3, 33), (6, 34), (15, 25), (12, 22)], R['madeira'])
    t.linha(6, 29, 9, 32, ou[3]); t.linha(9, 26, 12, 29, ou[3])
    t.disco(21, 15, 11, ar)
    # voltas do fio
    for k in range(-3, 4):
        t.anel(21 + k * 0.4, 15 + k * 2.6, 10.6 * math.sqrt(max(0.05, 1 - (k * 2.6 / 11.0) ** 2)), ar[1] if k % 2 else ar[2], ry=2.2, de=10, ate=170)
    for k in range(-2, 3):
        t.anel(21 + k * 2.8, 15, 2.4, ar[4] if k < 0 else ar[3], ry=10.4 * math.sqrt(max(0.05, 1 - (k * 2.8 / 11.0) ** 2)), de=185, ate=300)
    t.contorno()
    # ponta solta do fio com o besourinho de ouro
    t.poli_linha([(30, 21), (33, 25), (31, 29), (33, 32)], ar[3])
    t.disco(32.5, 33, 1.6, ou);
    return t

@reg('M04B')
def ovo_bomba_tecido():
    t = Tela(28, 34)
    ar = R['areia']
    cas = [cor('#3a2c1a'), cor('#7a6238'), cor('#b89a5c'), cor('#e0cc94'), cor('#fff6d8')]
    t.disco(14, 20, 10, cas, ry=12.5)
    # a trama: fios cruzados cobrindo o ovo
    for y in range(8, 33):
        for x in range(3, 26):
            if t.pega(x, y)[3] == 0: continue
            if (x + y) % 5 == 0: t.px(x, y, cas[1])
            elif (x - y) % 5 == 0: t.px(x, y, cas[4] if x < 13 else cas[3])
    # rachadura com brilho de dentro
    t.poli_linha([(11, 13), (13, 17), (11, 20), (14, 24), (13, 27)], cor('#ffb030'))
    t.poli_linha([(12, 13), (14, 17), (12, 20), (15, 24)], cor('#fff0a0'))
    t.contorno()
    # pavio trançado e fagulha
    t.poli_linha([(14, 7), (15, 4), (18, 3), (20, 5)], R['madeira'][3])
    t.brilho(21, 5, (255, 220, 120, 255), 1); t.px(23, 3, (255, 160, 60, 255)); t.px(19, 2, (255, 240, 200, 255))
    return t

@reg('M04C')
def elitro_dourado():
    t = Tela(32, 32)
    ou = R['ouro']
    # um élitro: a metade da carapaça da asa, em gota comprida, com estrias e reflexo esverdeado
    pts = [(9, 3), (17, 2), (23, 6), (26, 14), (25, 22), (20, 29), (15, 30), (13, 24), (11, 15), (8, 8)]
    t.poli(pts, ou, luz=(-0.7, -0.6), bisel=3)
    for k in range(4):
        t.poli_linha([(12 + k * 3, 5 + k), (15 + k * 2.8, 14 + k * 0.6), (16 + k * 1.9, 26 - k * 1.2)], ou[1])
    t.poli_linha([(10, 5), (12.5, 14), (15, 25)], ou[4])
    t.px(19, 9, cor('#b8f0a0')); t.px(20, 10, cor('#b8f0a0')); t.px(21, 13, cor('#dcffc8'))
    t.contorno()
    # dobradiça e pedacinho de asa transparente
    t.disco(11, 4, 2.2, R['bronze'])
    for (x, y) in ((6, 13), (5, 16), (6, 19), (8, 22), (4, 14), (7, 17)): t.px(x, y, (220, 240, 255, 150))
    t.brilho(24, 5, (255, 255, 230, 255), 1)
    return t

# ---------------------------------------------------------------- 5 Mãe das Marés Paradas
@reg('M05A')
def ampulheta_de_mare():
    d = Diag(38, 2)
    ac, ag = R['aco'], R['agua']
    d.haste(1, 12, 2.6, R['couro'], faixas=[(4, R['ouro'][3]), (8, R['ouro'][3])])
    d.bola(1.2, 0, 2.0, R['ouro'])
    # a guarda é uma ampulheta deitada, com água parada dentro
    d.forma([(12, -6.5), (14, -6.5), (17, -1.2), (20, -6.5), (22, -6.5), (22, 6.5), (20, 6.5), (17, 1.2), (14, 6.5), (12, 6.5)],
            lambda u, v, dd: R['ouro'][3] if (u < 13.2 or u > 20.8) else (ag[4] if v < -2 else ag[3] if abs(v) < 2 else ag[2]) if dd > 0.5 else R['vidro'][3])
    d.lamina([(22, -3.2), (40, -2.6), (47, 0), (40, 2.6), (22, 3.2)], ac, sulco=True)
    t = d.fim()
    t.brilho(*d.P(44, -3.5), (230, 250, 255, 255), 1)
    return t

@reg('M05B')
def perola_da_mare_parada():
    d = Diag(46)
    co = [cor('#3a0c1c'), cor('#8a2038'), cor('#d04860'), cor('#f08c94'), cor('#ffd4d0')]
    d.haste(1, 34, 2.8, co, faixas=[(6, co[4]), (16, co[0]), (24, co[4])])
    # raminhos de coral abraçando a pérola
    for sn in (-1, 1):
        d.linha(31, 0, 37, 7 * sn, co[2], 2); d.linha(37, 7 * sn, 45, 8.5 * sn, co[3], 2); d.linha(45, 8.5 * sn, 50, 5 * sn, co[3])
        d.linha(39, 8 * sn, 41, 11.5 * sn, co[2]); d.px(42, 12 * sn, co[4])
    t = d.fim()
    x, y = d.P(43.5, 0)
    t.halo(x, y, 10, (150, 230, 245), 0.45)
    pe = [cor('#5a7c98'), cor('#9cc4d8'), cor('#d4eef4'), cor('#f2fcff'), cor('#ffffff')]
    t.disco(x, y, 6.2, pe)
    t.anel(x, y, 6.8, cor('#3a5870'))
    t.px(x + 2, y + 3, cor('#ffd8ec')); t.px(x + 3, y + 2, cor('#ffd8ec'))
    return t

@reg('M05C')
def onda_imovel():
    d = Diag(50)
    ag, ge = R['agua'], R['gelo']
    d.haste(1, 13, 2.8, R['aco'], faixas=[(4, R['aco'][0]), (7, R['aco'][0]), (10, R['aco'][0])])
    d.bola(1.4, 0, 2.3, R['agua'])
    # guarda em concha
    d.forma([(12, -7), (15, -8), (17, 0), (15, 8), (12, 7), (14, 0)], lambda u, v, dd: ge[4] if v < -2 else ge[3] if v < 3 else ge[2])
    # a lâmina é uma onda congelada: dorso curvo e a crista enrolando na ponta
    def onda(u, v, dd):
        if dd < 1.0 and v < 0: return ge[4]
        f = (v + 5) / 10.0
        return ag[3] if f < 0.35 else ag[2] if f < 0.7 else ag[1]
    d.forma([(16, -3.5), (30, -5.5), (44, -6.5), (54, -4), (60, 1), (61, 6), (57, 9), (53, 7.5), (56, 4.5), (54, 1.5), (46, 3.2), (30, 4.2), (16, 3.5)], onda)
    # espuma na crista
    for (u, v) in ((58.5, 8.5), (56, 9.6), (53.5, 9), (60.6, 3.6), (59.6, 6.4), (51.6, 6.6)):
        d.px(u, v, (255, 255, 255, 255))
    for u in range(20, 50, 6): d.px(u, 1.0, ag[4])
    t = d.fim()
    t.brilho(*d.P(50, -8.5), (230, 250, 255, 255), 1); t.px(*d.P(62, 11), (255, 255, 255, 255))
    return t

# ---------------------------------------------------------------- 6 A Lanterneira
@reg('M06A')
def pavio_eterno():
    t = Tela(30, 34)
    cp = [cor('#0e0a12'), cor('#241a2c'), cor('#3c2c44'), cor('#5c4664'), cor('#84688c')]
    pg = R['osso']
    # livro negro fechado por uma tira; na capa, o pavio aceso
    t.poli([(4, 9), (24, 7), (26, 30), (6, 32)], cp, luz=(-0.6, -0.7))
    t.poli([(24, 7), (27, 9), (28, 31), (26, 30)], pg)
    t.linha(6, 32, 26, 30, cp[0]); t.linha(7, 33, 27, 31, pg[2])
    t.linha(4, 9, 6, 32, cp[4])
    for (x, y) in ((6, 11), (23, 9), (24, 28), (8, 30)): t.px(x, y, R['bronze'][3])
    t.linha(5, 21, 26, 19, R['bronze'][2]); t.px(27, 20, R['bronze'][4])
    # emblema: vela curta
    t.ret(14, 17, 16, 24, CERA[3]); t.linha(14, 17, 14, 24, CERA[4]); t.linha(16, 18, 16, 24, CERA[2]); t.px(15, 16, cp[0])
    t.contorno()
    t.halo(15, 11, 7, (255, 170, 80), 0.5)
    chama(t, 15, 15, 9, 6, [cor('#b83410'), cor('#f07818'), cor('#ffc23a'), cor('#fff8c0'), cor('#ffffff')], inclina=-0.03)
    return t

@reg('M06B')
def lanterna_dos_mortos():
    d = Diag(48)
    os_ = R['osso']
    d.haste(1, 40, 2.6, os_, faixas=[(6, os_[0]), (7, os_[0]), (18, os_[0]), (30, os_[0])])
    d.bola(1.4, 0, 2.2, os_)
    # o gancho curvo no alto
    d.linha(40, 0, 45, 1.5, os_[3], 2); d.linha(45, 1.5, 48, 6, os_[3], 2); d.linha(48, 6, 46, 10, os_[2], 2)
    t = d.fim()
    # lanterna pendurada (em pé), com chama verde-alaranjada dos mortos
    x, y = d.P(46, 10)
    x, y = int(x), int(y)
    fe = R['ferro']
    t.linha(x, y, x, y + 2, fe[2])
    t.ret(x - 3, y + 3, x + 3, y + 4, fe[3]); t.ret(x - 4, y + 12, x + 4, y + 13, fe[2])
    t.ret(x - 3, y + 5, x + 3, y + 11, (255, 190, 90, 120))
    t.linha(x - 4, y + 5, x - 4, y + 11, fe[3]); t.linha(x + 4, y + 5, x + 4, y + 11, fe[1])
    chama(t, x, y + 11, 6, 5, [cor('#1c5c54'), cor('#3ea888'), cor('#86e8b8'), cor('#fff0b0'), cor('#ffffff')])
    for yy in range(y + 2, y + 15):
        for xx in range(x - 5, x + 6):
            if t.pega(xx, yy)[3] == 0 and any(t.pega(xx + a, yy + b)[3] > 200 for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                t.px(xx, yy, (20, 16, 22, 255))
    t.halo(x, y + 8, 9, (140, 255, 190), 0.35)
    return t

@reg('M06C')
def capuz_do_breu():
    t = Tela(32, 32)
    br = [cor('#07060c'), cor('#15121e'), cor('#262034'), cor('#3c3450'), cor('#5a5072')]
    # capuz pontudo caído para o lado; dentro, só breu e dois olhos de brasa
    t.poli([(16, 3), (22, 5), (27, 12), (28, 22), (25, 29), (7, 29), (4, 22), (5, 12), (10, 5)], br, luz=(-0.6, -0.7), bisel=4)
    t.poli([(16, 3), (21, 2), (26, 4), (29, 9), (27, 12), (22, 5)], br, luz=(-0.5, -0.8))
    t.disco(16, 19, 7.5, [br[0]], ry=8.5)
    # dobras do pano
    t.poli_linha([(8, 10), (6, 18), (8, 27)], br[4]); t.poli_linha([(24, 10), (26, 19), (24, 27)], br[1])
    t.poli_linha([(10, 29), (13, 27), (19, 27), (22, 29)], br[3])
    t.contorno(cor('#04030a'))
    for x in (13, 19):
        t.halo(x, 18, 3.2, (255, 160, 60), 0.6)
        t.px(x, 18, (255, 240, 180, 255)); t.px(x - 1, 18, (255, 150, 50, 255)); t.px(x + 1, 18, (255, 150, 50, 255))
    # broche
    t.px(16, 28, R['ouro'][3]); t.px(16, 29, R['ouro'][2])
    return t

# ---------------------------------------------------------------- 7 O Sineiro Afogado
@reg('M07A')
def badalo_invertido():
    d = Diag(46)
    bz, vd = R['bronze'], VERDETE
    # argola de corda em baixo, haste de ferro, e a bola pesada do badalo em cima (de cabeça para baixo)
    d.haste(8, 38, 2.6, R['ferro'], faixas=[(14, R['ferro'][0]), (30, R['ferro'][0])])
    t = d.t
    x, y = d.P(4, 0); t.anel(x, y, 3.4, R['areia'][3], esp=2); t.anel(x, y, 3.4, R['areia'][1])
    d.forma([(36, -4), (39, -5), (39, 5), (36, 4)], lambda u, v, dd: bz[3] if v < 0 else bz[2])
    x, y = d.P(46.5, 0)
    t.disco(x, y, 8, bz)
    # zinabre e cracas
    for (a, b) in ((2, 4), (4, 2), (5, 5), (-4, 5), (1, 6), (6, -1)):
        t.px(x + a, y + b, vd[3])
    t.px(x + 3, y + 5, vd[4]); t.px(x - 5, y + 2, vd[2])
    t.disco(x - 4, y + 5, 1.3, MARFIM); t.disco(x + 6, y + 3, 1.2, MARFIM)
    t.contorno()
    t.anel(x, y, 11.5, (120, 220, 230, 150), de=210, ate=300); t.anel(x, y, 14, (120, 220, 230, 90), de=220, ate=290)
    return t

@reg('M07B')
def sino_do_fundo():
    d = Diag(50)
    bz, vd = R['bronze'], VERDETE
    d.haste(1, 36, 3.2, R['madeira'], faixas=[(5, R['ferro'][3]), (10, R['ferro'][3]), (30, R['ferro'][3])])
    d.bola(1.5, 0, 2.4, R['ferro'])
    # o sino atravessado no cabo: boca virada para um lado, coroa para o outro
    def sino(u, v, dd):
        if dd < 1: return bz[1]
        tom = bz[4] if (v < -6 and u < 44) else bz[3] if u < 44 else bz[2] if u < 49 else bz[1]
        if ruido(u / 2.2, v / 2.2, 5) > 0.72: tom = vd[3] if u < 46 else vd[2]
        return tom
    d.forma([(37, -5), (39, -11), (43, -14.5), (52, -15), (50, -8), (50, 8), (52, 15), (43, 14.5), (39, 11), (37, 5)], sino)
    d.linha(40.5, -11, 40.5, 11, bz[1]); d.linha(47, -13.5, 47, 13.5, bz[4])
    # a boca escura e o badalo
    d.forma([(50, -8), (53, -8), (53, 8), (50, 8)], lambda u, v, dd: cor('#1a0e08'))
    d.bola(55, 0, 2.6, R['ferro'])
    # coroa do sino
    d.forma([(33, -2.5), (37, -4), (37, 4), (33, 2.5)], lambda u, v, dd: bz[3] if v < 0 else bz[2])
    t = d.fim()
    for (u, v) in ((45, 12), (51, -12)): t.disco(*d.P(u, v), 1.4, MARFIM)
    for (u, v) in ((42, 16), (40, 18.5)): t.px(*d.P(u, v), (150, 230, 240, 200))
    return t

@reg('M07C')
def eco_submerso():
    d = Diag(46)
    co = [cor('#3c2a3a'), cor('#7c5a6c'), cor('#c098a0'), cor('#ecd0c8'), cor('#fff6ec')]
    d.haste(1, 30, 2.6, VERDETE, faixas=[(6, VERDETE[0]), (12, VERDETE[0]), (24, VERDETE[4])])
    t = d.t
    # búzio em espiral preso na ponta, a boca virada para a frente
    x, y = d.P(39, 0)
    t.disco(x, y, 9, co)
    espiral(t, x - 1, y + 1, 1.0, 8.2, 2.2, co[1], fase=0.6)
    t.px(x - 1, y + 1, co[0])
    t.poli([(x + 4, y - 9), (x + 11, y - 12), (x + 12, y - 4), (x + 8, y - 2)], co, luz=(-0.5, -0.8))
    t.poli([(x + 7, y - 8), (x + 10, y - 9), (x + 10, y - 5), (x + 8, y - 4)], [cor('#ff9cb0')])
    t.contorno()
    for k, r in enumerate((5, 8, 11)):
        t.anel(x + 10, y - 9, r, (120, 220, 230, 220 - k * 60), de=265, ate=365)
    return t
