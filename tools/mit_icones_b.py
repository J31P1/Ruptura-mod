# Ícones míticos dos chefes 8 a 14, desenhados um a um.
import math
from mit_base import *
from mit_icones_a import ruido, FERRUGEM, CERA, VERDETE, MARFIM

PELE = [cor('#5a6470'), cor('#96a2ae'), cor('#c8d2da'), cor('#eaf0f4'), cor('#ffffff')]
PRATA = [cor('#2a3040'), cor('#5a6478'), cor('#98a4b8'), cor('#d0dae8'), cor('#ffffff')]
ESPELHO = [cor('#3a4c6c'), cor('#7494b8'), cor('#b4d0e8'), cor('#e4f2ff'), cor('#ffffff')]
FOGO = [cor('#b83410'), cor('#f07818'), cor('#ffc23a'), cor('#fff8c0'), cor('#ffffff')]

# ---------------------------------------------------------------- 8 A Matriarca da Geada Muda
@reg('M08A')
def presa_do_silencio():
    d = Diag(50)
    ge = R['gelo']
    # punho forrado de pelo, guarda de osso, e a lâmina: uma presa curva com o fio de gelo
    d.haste(1, 13, 3.4, PELE)
    for u in (3, 6, 9, 12): d.px(u, -2.2, PELE[4]); d.px(u + 1, 2.2, PELE[0])
    d.forma([(12, -7), (16, -6), (17, 0), (16, 6), (12, 7), (14, 0)], lambda u, v, dd: MARFIM[4] if v < -2 else MARFIM[3] if v < 3 else MARFIM[2])
    def presa(u, v, dd):
        if v < 0 and dd < 1.2: return ge[4]
        f = (u - 16) / 44.0
        meio = -5 * f * f * 4 * 0
        if v < -1.2: return MARFIM[4]
        if v < 1.6: return MARFIM[3]
        return ge[2] if dd < 1.4 else MARFIM[2]
    d.forma([(16, -4.6), (30, -6), (44, -5), (54, -1.5), (60, 4.5), (52, 3.6), (42, 2.4), (30, 3.6), (16, 4.6)], presa)
    for u in (22, 28, 34): d.linha(u, -1.5, u + 2, 1.5, MARFIM[2])
    t = d.fim()
    for (u, v) in ((48, -6.5), (58, 7.5), (38, 6)): t.brilho(*d.P(u, v), (220, 245, 255, 255), 0)
    t.brilho(*d.P(54, -5), (255, 255, 255, 255), 1)
    return t

@reg('M08B')
def uivo_mudo():
    t = Tela(30, 48)
    ge = R['gelo']
    # arco de gelo: os dois braços terminam em cabeça de loba, uivando para fora, sem som
    for sn in (-1, 1):
        t.poli([(12, 24 + 3 * sn), (16, 24 + 9 * sn), (16, 24 + 15 * sn), (12, 24 + 19 * sn), (9, 24 + 19 * sn), (12, 24 + 14 * sn), (12, 24 + 9 * sn), (10, 24 + 4 * sn)], ge, luz=(-0.8, -0.3))
        # cabeça: focinho apontando para fora, orelha para trás
        y = 24 + 19 * sn
        t.poli([(8, y), (13, y), (14, y + 3 * sn), (9, y + 4 * sn), (5, y + 3 * sn)], PELE, luz=(-0.6, -0.6 * 1))
        t.px(4, y + 3 * sn, PELE[0]); t.px(10, y + 1 * sn, (120, 220, 255, 255))
        t.poli([(13, y), (15, y - 2 * sn), (15, y + 1 * sn)], PELE)
    t.linha(6, 3, 6, 45, (235, 245, 255, 255))
    t.ret(10, 21, 13, 27, R['couro'][2]); t.linha(10, 21, 10, 27, R['couro'][4]); t.linha(10, 24, 13, 24, R['couro'][0])
    t.contorno()
    t.brilho(19, 12, (230, 250, 255, 255), 1); t.px(20, 34, (230, 250, 255, 255)); t.px(22, 30, (200, 235, 255, 255))
    return t

@reg('M08C')
def manto_da_geada_muda():
    t = Tela(34, 32)
    ge = R['gelo']
    az = [cor('#141c34'), cor('#243458'), cor('#3a5488'), cor('#5c80b8'), cor('#8cb0dc')]
    # manto: gola de pelo branco, pano azul-noite caindo em dobras, fecho de gelo
    t.poli([(6, 10), (28, 10), (32, 28), (26, 31), (17, 29), (8, 31), (2, 28)], az, luz=(-0.5, -0.8))
    for x0, c in ((9, az[4]), (14, az[1]), (20, az[4]), (25, az[1])):
        t.poli_linha([(x0, 13), (x0 - 1, 20), (x0, 29)], c)
    # barra de geada
    for x in range(3, 32):
        y = 28 + (1 if x % 4 < 2 else 0) + (2 if 10 < x < 24 and x % 6 < 3 else 0)
        if t.pega(x, y)[3]: t.px(x, y, ge[4])
    # gola de pelo
    for (cx, cy, r) in ((7, 9, 4), (12, 7, 4.2), (17, 6.5, 4.4), (22, 7, 4.2), (27, 9, 4)):
        t.disco(cx, cy, r, PELE)
    for (x, y) in ((5, 12), (10, 11), (15, 11), (20, 11), (25, 11), (29, 12)): t.px(x, y, PELE[1]); t.px(x, y + 1, PELE[2])
    t.contorno()
    losango(t, 17, 13, 2.6, 3.4, ge); t.px(16, 12, (255, 255, 255, 255))
    t.brilho(28, 3, (230, 250, 255, 255), 1)
    return t

# ---------------------------------------------------------------- 9 O Leviatã de Cordas
@reg('M09A')
def arpao_do_titereiro():
    t = Tela(52, 28)
    md, fe, rx = R['madeira'], R['ferro'], R['roxo']
    # coronha e corpo
    t.poli([(1, 12), (9, 11), (12, 14), (30, 13), (30, 18), (14, 19), (10, 23), (3, 24), (2, 18)], md, luz=(-0.4, -0.9))
    t.poli([(14, 19), (18, 19), (17, 24), (14, 25)], md)                      # punho
    t.poli([(20, 18), (25, 18), (24, 21), (21, 21)], [fe[1]]); t.px(22, 20, fe[3])   # gatilho
    # trilho de ferro e os braços de besta
    t.ret(12, 11, 40, 12, fe[3]); t.linha(12, 13, 40, 13, fe[1])
    t.poli([(32, 11), (35, 11), (33, 3), (30, 2)], fe, luz=(-0.8, -0.4)); t.poli([(32, 14), (35, 14), (33, 24), (30, 25)], fe, luz=(-0.8, 0.4))
    t.linha(30, 2, 15, 11, (220, 190, 255, 255)); t.linha(30, 25, 15, 14, (220, 190, 255, 255))
    # carretel de fio roxo
    t.disco(8, 8, 4.5, rx); t.anel(8, 8, 2.4, rx[1]); t.px(8, 8, fe[4]); t.anel(8, 8, 4.6, fe[2])
    # o arpão farpado
    t.ret(36, 11, 46, 12, fe[4])
    t.poli([(44, 8), (51, 11.5), (44, 15), (46, 11.5)], R['aco'], luz=(-0.3, -0.9))
    t.poli([(40, 8), (43, 10), (41, 10)], [fe[3]]); t.poli([(40, 15), (43, 13), (41, 13)], [fe[2]])
    t.contorno()
    t.poli_linha([(8, 13), (6, 18), (9, 22), (7, 26)], (200, 150, 255, 255))
    return t

@reg('M09B')
def cruzeta_de_marionete():
    t = Tela(34, 36)
    md, rx = R['madeira'], R['roxo']
    # a cruzeta: duas ripas cruzadas, com os fios descendo até um peixinho de pano
    t.poli([(3, 5), (29, 9), (29, 12), (3, 8)], md, luz=(-0.3, -0.9))
    t.poli([(20, 1), (23, 2), (12, 16), (9, 15)], md, luz=(-0.7, -0.5))
    t.disco(16, 8.5, 1.6, R['bronze'])
    t.contorno()
    for (x0, x1, y1) in ((4, 9, 25), (28, 25, 25), (10, 15, 23), (22, 20, 23)):
        t.linha(x0, 9 if x0 < 12 or x0 > 22 else 15, x1, y1, (210, 170, 255, 230))
    # peixe-marionete
    px = Tela(34, 36)
    px.disco(17, 28, 7, rx, ry=4.2)
    px.poli([(23, 28), (29, 24), (28, 28), (29, 32)], rx, luz=(-0.5, -0.8))
    px.poli([(14, 24), (18, 21), (20, 24)], rx)
    px.px(13, 27, (255, 240, 120, 255)); px.px(13, 28, (20, 10, 30, 255))
    for x in (16, 19, 21): px.px(x, 29, rx[1])
    px.contorno()
    t.cola(px)
    return t

@reg('M09C')
def ioio_da_enguia():
    t = Tela(26, 26)
    rx = R['roxo']
    ci = [cor('#101830'), cor('#203460'), cor('#3454a0'), cor('#5c84d8'), cor('#a4c8ff')]
    t.disco(13, 13, 11.5, ci)
    t.anel(13, 13, 11.5, rx[2]); t.anel(13, 13, 10.5, rx[3], de=180, ate=300)
    # a enguia enrolada em espiral, com a cabeça no centro
    espiral(t, 13, 13, 2.5, 8.6, 1.75, rx[4], esp=2, fase=0.4)
    espiral(t, 13, 13, 2.5, 8.6, 1.75, rx[2], esp=1, fase=0.55)
    t.disco(13, 13, 2.6, rx); t.px(12, 12, (255, 240, 120, 255)); t.px(14, 14, rx[0])
    t.contorno()
    for (x, y) in ((4, 5), (21, 20), (22, 6)): t.px(x, y, (255, 250, 160, 255))
    return t

# ---------------------------------------------------------------- 10 O Cavaleiro do Limiar
@reg('M10A')
def juramento_do_limiar():
    d = Diag(50)
    ac, ou = R['aco'], R['ouro']
    d.haste(3, 13, 2.8, R['couro'], faixas=[(5, ou[2]), (8, ou[2]), (11, ou[2])])
    # pomo em arco de porta
    d.forma([(0, -3), (3, -3.4), (4, 0), (3, 3.4), (0, 3)], lambda u, v, dd: ou[4] if v < -1 else ou[3] if v < 1.5 else ou[2])
    d.px(1.6, 0, cor('#2a1408'))
    # guarda em cruz com as pontas abertas
    d.forma([(13, -10), (16, -11), (17, -9), (16.5, 0), (17, 9), (16, 11), (13, 10), (14, 0)], lambda u, v, dd: ou[4] if v < -4 else ou[3] if v < 4 else ou[2])
    d.bola(15, 0, 1.8, R['sangue'])
    d.lamina([(17, -3.6), (50, -3.0), (58, 0), (50, 3.0), (17, 3.6)], ac, sulco=True)
    # filete de ouro no começo da lâmina
    d.linha(18, -1.6, 30, -1.4, ou[3]); d.linha(18, 1.6, 30, 1.4, ou[2])
    t = d.fim()
    # a fita do juramento amarrada na guarda
    x, y = d.P(15, 9)
    t.poli_linha([(x, y), (x + 3, y + 4), (x + 2, y + 8), (x + 5, y + 11)], (220, 60, 70, 255), 2)
    t.poli_linha([(x + 1, y), (x + 4, y + 4)], (255, 140, 130, 255))
    t.brilho(*d.P(54, -4), (255, 250, 220, 255), 1)
    return t

@reg('M10B')
def chave_da_passagem():
    d = Diag(36, 2)
    ou = R['ouro']
    # cabeça da chave: um arco de porta vazado
    t = d.t
    x, y = d.P(7.5, 0)
    t.disco(x, y, 6.2, ou);
    for yy in range(int(y - 3), int(y + 4)):
        for xx in range(int(x - 3), int(x + 4)):
            if math.hypot(xx - x, yy - y) < 2.9: t.apaga(xx, yy)
    d.haste(13, 40, 2.6, ou, faixas=[(16, ou[1]), (18, ou[1])])
    # os dentes: uma porta e seu degrau
    d.forma([(31, 1), (34, 1), (34, 6.5), (31, 6.5)], lambda u, v, dd: ou[3] if u < 32.6 else ou[2])
    d.forma([(36.5, 1), (41, 1), (41, 8), (39, 8), (39, 4.5), (36.5, 4.5)], lambda u, v, dd: ou[3] if u < 38.6 else ou[2])
    d.bola(41.5, 0, 1.8, ou)
    d.fim()
    t.px(x - 3, y - 3, (255, 255, 230, 255)); t.brilho(*d.P(44, -3), (255, 250, 200, 255), 1)
    return t

@reg('M10C')
def escudo_do_ultimo_guarda():
    t = Tela(40, 44)
    ac, ou = R['aco'], R['ouro']
    # escudo de torneio: aço com borda de ouro, a fechadura no centro, amassado de tanta guarda
    fora = [(6, 4), (34, 4), (36, 8), (35, 24), (30, 35), (20, 41), (10, 35), (5, 24), (4, 8)]
    t.poli(fora, ou, luz=(-0.6, -0.7))
    dentro = [(9, 8), (31, 8), (32, 11), (31, 23), (27, 32), (20, 36.5), (13, 32), (9, 23), (8, 11)]
    t.poli(dentro, ac, luz=(-0.6, -0.7), bisel=5)
    # faixa vertical e fechadura
    t.ret(19, 8, 21, 36, ou[2]); t.linha(19, 8, 19, 36, ou[3])
    t.disco(20, 18, 4.6, ou); t.disco(20, 17, 1.7, [cor('#1a1208')]); t.poli([(19, 18), (21, 18), (22, 22), (18, 22)], [cor('#1a1208')])
    # rebites e amassados
    for (x, y) in ((7, 7), (33, 7), (7, 23), (33, 23), (20, 39)): t.px(x, y, ou[4])
    t.poli_linha([(26, 12), (28, 15), (27, 18)], ac[1]); t.poli_linha([(12, 26), (14, 28)], ac[1]); t.poli_linha([(27, 13), (29, 16)], ac[4])
    t.contorno()
    t.brilho(11, 10, (255, 255, 255, 255), 1)
    return t

# ---------------------------------------------------------------- 11 A Rainha Espelho
@reg('M11A')
def reflexo_verdadeiro():
    d = Diag(48)
    d.haste(1, 28, 2.6, PRATA, faixas=[(5, PRATA[0]), (8, PRATA[0]), (22, PRATA[0])])
    d.bola(1.4, 0, 2.2, R['rosa'])
    t = d.t
    x, y = d.P(41, 0)
    # moldura oval de prata com florões, e o vidro com o reflexo cruzado
    t.disco(x, y, 10.5, PRATA, ry=10.5)
    for a in range(0, 360, 45):
        t.disco(x + math.cos(math.radians(a)) * 10.5, y + math.sin(math.radians(a)) * 10.5, 1.5, PRATA)
    t.disco(x, y, 8, ESPELHO)
    for k in (-3, 0):
        t.linha(x - 5 + k, y + 3 + k, x + 2 + k, y - 5 + k, (255, 255, 255, 255))
    t.linha(x + 1, y + 5, x + 5, y + 1, (230, 245, 255, 255))
    t.anel(x, y, 8.3, PRATA[1])
    t.contorno()
    t.brilho(x - 8, y - 9, (255, 255, 255, 255), 1); t.px(x + 9, y + 9, (255, 255, 255, 255))
    return t

@reg('M11B')
def rapieira_de_dois_lados():
    d = Diag(50)
    es = ESPELHO
    d.haste(2, 11, 2.4, PRATA, faixas=[(4, PRATA[0]), (6, PRATA[0]), (8, PRATA[0])])
    d.bola(1.4, 0, 2.0, PRATA)
    t = d.t
    # copo da guarda e o arco que protege a mão
    x, y = d.P(13, 0)
    t.disco(x, y, 5.2, PRATA)
    t.anel(x - 3, y + 6, 6, PRATA[3], de=20, ate=120); t.anel(x - 3, y + 6, 5, PRATA[1], de=20, ate=120)
    d.linha(13, -7, 13, 7, PRATA[3], 2)
    # lâmina fina de duas faces: de um lado claro, do outro o reflexo escuro
    d.forma([(16, -1.6), (56, -1.0), (61, 0), (56, 1.0), (16, 1.6)],
            lambda u, v, dd: es[4] if v < -0.2 else cor('#34507c') if v > 0.5 else es[2])
    d.fim()
    for (u, v) in ((30, -4), (45, 4), (58, -3)): t.brilho(*d.P(u, v), (255, 255, 255, 255), 0)
    t.brilho(*d.P(59, 3), (200, 230, 255, 255), 1)
    return t

@reg('M11C')
def caco_que_te_imita():
    t = Tela(30, 36)
    es = ESPELHO
    # caco comprido de espelho; dentro, o vulto de quem segura
    pts = [(13, 1), (22, 9), (26, 22), (19, 34), (10, 30), (4, 17), (7, 7)]
    t.poli(pts, es, luz=(-0.6, -0.7), bisel=4)
    t.poli_linha([(13, 1), (14, 12), (10, 30)], es[4]); t.poli_linha([(14, 12), (26, 22)], es[1]); t.poli_linha([(14, 12), (4, 17)], es[1])
    # o vulto (cabeça e ombros) refletido
    sm = cor('#3c5078')
    t.disco(16, 17, 3.2, [sm]); t.poli([(11, 27), (12, 22), (20, 22), (22, 28), (17, 31)], [sm])
    t.px(15, 16, (255, 255, 255, 255)); t.px(17, 16, (255, 255, 255, 255))
    t.contorno()
    t.brilho(8, 6, (255, 255, 255, 255), 1); t.px(24, 12, (255, 255, 255, 255)); t.px(6, 26, (220, 240, 255, 255))
    return t

# ---------------------------------------------------------------- 12 O Carcereiro do Véu
@reg('M12A')
def gaiola_de_luz():
    d = Diag(48)
    fe = R['ferro']
    d.haste(1, 30, 2.8, fe, faixas=[(5, fe[0]), (9, fe[0]), (24, fe[4])])
    d.bola(1.4, 0, 2.2, fe)
    t = d.fim()
    # gaiolinha em pé na ponta, com a luz presa dentro
    x, y = d.P(39, 0)
    x, y = int(x), int(y)
    t.halo(x, y, 11, (140, 220, 255), 0.5)
    t.disco(x, y + 1, 3.4, [cor('#8cdcff'), cor('#d0f4ff'), cor('#ffffff')])
    for dx in (-6, -3, 0, 3, 6):
        alto = 8 - abs(dx) * 0.5
        t.linha(x + dx, y - alto, x + dx, y + 7, fe[3] if dx <= 0 else fe[2])
    t.ret(x - 7, y + 7, x + 7, y + 8, fe[2]); t.linha(x - 7, y + 7, x + 7, y + 7, fe[4])
    t.anel(x, y - 3, 6.4, fe[3], ry=5.5, de=180, ate=360)
    t.ret(x - 1, y - 11, x + 1, y - 9, fe[3]); t.anel(x, y - 12, 1.6, fe[4])
    for yy in range(y - 15, y + 11):
        for xx in range(x - 9, x + 10):
            p = t.pega(xx, yy)
            if p[3] < 250 and any(t.pega(xx + a, yy + b)[:3] in (fe[2][:3], fe[3][:3], fe[4][:3]) and t.pega(xx + a, yy + b)[3] == 255 for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                if p[3] < 130: t.px(xx, yy, (16, 18, 28, 255))
    return t

@reg('M12B')
def corrente_do_carcereiro():
    t = Tela(36, 36)
    fe = R['ferro']
    # grilhão aberto numa ponta, elos grossos, e o peso de ferro na outra
    t.disco(25, 11, 8.5, fe)
    for (x, y) in ((21, 7), (29, 14), (24, 16), (30, 8)): t.px(x, y, fe[1])
    t.poli([(30, 4), (34, 1), (33, 6)], fe); t.poli([(17, 5), (14, 2), (19, 3)], fe)       # espigões
    t.poli([(31, 16), (35, 18), (31, 19)], fe)
    for k, (x, y) in enumerate(((17, 18), (14, 21), (11, 24))):
        t.anel(x, y, 2.6, fe[3] if k % 2 == 0 else fe[2], esp=2, ry=2.0 if k % 2 else 2.8)
    # grilhão
    t.anel(7, 28, 5, fe[3], esp=2, de=40, ate=330); t.anel(7, 28, 5.8, fe[4], de=180, ate=300)
    t.ret(10, 30, 13, 32, fe[2]); t.px(12, 31, (140, 220, 255, 255))
    t.contorno()
    t.px(21, 7, (255, 255, 255, 255)); t.px(22, 6, (255, 255, 255, 255))
    return t

@reg('M12C')
def molho_de_chaves():
    t = Tela(32, 34)
    fe, ou, bz = R['ferro'], R['ouro'], R['bronze']
    t.anel(16, 9, 6.5, fe[3], esp=2); t.anel(16, 9, 7.3, fe[4], de=180, ate=300); t.anel(16, 9, 5.6, fe[1], de=0, ate=120)
    # cinco chaves diferentes penduradas em leque
    def chave(x0, y0, x1, y1, ramp, dentes):
        t.linha(x0, y0, x1, y1, ramp[3], 2)
        vx, vy = x1 - x0, y1 - y0; n = math.hypot(vx, vy); vx, vy = vx / n, vy / n
        nx, ny = -vy, vx
        for k in range(dentes):
            bx, by = x1 - vx * (1 + k * 2.4), y1 - vy * (1 + k * 2.4)
            t.linha(bx, by, bx + nx * 3, by + ny * 3, ramp[2], 1)
        t.anel(x0, y0, 2.2, ramp[3], esp=1); t.px(x0 - 1, y0 - 1, ramp[4])
    chave(9, 15, 3, 28, bz, 2)
    chave(13, 17, 10, 31, fe, 3)
    chave(16, 18, 17, 32, ou, 2)
    chave(19, 17, 24, 30, fe, 2)
    chave(23, 15, 30, 26, R['cobre'], 3)
    t.contorno()
    t.brilho(17, 26, (255, 250, 200, 255), 1); t.px(11, 3, (255, 255, 255, 255))
    return t

# ---------------------------------------------------------------- 13 Hidra de Fuligem
@reg('M13A')
def triplice_goela():
    d = Diag(50)
    fu = R['fuligem']
    esc = [cor('#0c0a10'), cor('#221c2a'), cor('#3c3446'), cor('#5c5266'), cor('#8a7e92')]
    d.haste(1, 30, 3.0, esc, faixas=[(5, R['brasa'][2]), (10, esc[0]), (20, R['brasa'][2])])
    d.bola(1.4, 0, 2.2, R['brasa'])
    # três pescoços que se abrem em leque, cada um com a sua goela: gelo, fogo, raio
    cores = ((-1, R['gelo'], (150, 220, 255)), (0, R['fogo'], (255, 150, 60)), (1, [cor('#5a4a08'), cor('#a89018'), cor('#f0d830'), cor('#fff890'), cor('#ffffff')], (255, 240, 120)))
    for sn, ramp, luzc in cores:
        ex = 12 * sn
        d.linha(29, 0, 38, ex * 0.55, esc[2], 3); d.linha(38, ex * 0.55, 46, ex * 0.9, esc[3], 3)
        d.linha(29, 0.8, 38, ex * 0.55 + 0.8, esc[1], 1)
    t = d.fim()
    for sn, ramp, luzc in cores:
        ex = 12 * sn
        comp = 52 if sn == 0 else 49
        x, y = d.P(comp, ex * 0.95)
        t.halo(x, y, 6, luzc, 0.5)
        t.disco(x, y, 3.6, esc)
        t.disco(x + 1.5, y - 1.5, 2.0, ramp[1:])
        t.px(x - 2, y - 1, ramp[3]); t.px(x - 1, y - 2, ramp[3])
        t.px(x + 3, y - 3, (255, 255, 255, 255))
    return t

@reg('M13B')
def pescoco_cortado():
    t = Tela(40, 40)
    esc = [cor('#0c0a10'), cor('#221c2a'), cor('#3c3446'), cor('#5c5266'), cor('#8a7e92')]
    br = R['brasa']
    # foice de arremesso: um pescoço de hidra curvado, o corte ainda em brasa, a lâmina na parte de dentro
    for y in range(40):
        for x in range(40):
            dx, dy = x - 22.0, y - 22.0
            r = math.hypot(dx, dy); ang = math.degrees(math.atan2(dy, dx)) % 360
            if not (150 <= ang <= 345): continue
            larg = 5.2 * math.sin((ang - 150) / 195 * math.pi) ** 0.6 + 1.2
            if abs(r - 15) <= larg:
                k = (r - 15) / larg
                if k < -0.55: tom = R['aco'][4] if k < -0.8 else R['aco'][3]          # fio por dentro
                else:
                    tom = esc[3] if k < 0.1 else esc[2] if k < 0.6 else esc[1]
                    if int(ang / 9) % 2 == 0 and k > 0.0: tom = esc[1] if tom == esc[2] else esc[2]   # escamas
                t.px(x, y, tom)
    # espinhos no dorso
    for ang in (175, 205, 235, 265, 295, 322):
        a = math.radians(ang)
        t.linha(22 + math.cos(a) * 19, 22 + math.sin(a) * 19, 22 + math.cos(a) * 22.5, 22 + math.sin(a) * 22.5, esc[3])
    t.contorno()
    # o corte em brasa na ponta de baixo
    t.halo(8, 30, 5, (255, 120, 50), 0.6)
    for (x, y, c) in ((8, 29, br[4]), (9, 30, br[3]), (7, 30, br[3]), (8, 31, br[2]), (10, 31, br[2]), (6, 29, br[2])): t.px(x, y, c)
    t.px(6, 33, br[3]); t.px(9, 35, br[2])
    return t

@reg('M13C')
def coracao_de_fuligem():
    t = Tela(32, 32)
    fu = [cor('#060508'), cor('#16131a'), cor('#2a2630'), cor('#443e4a'), cor('#6a6270')]
    br = R['brasa']
    t.halo(16, 17, 14, (255, 110, 50), 0.4)
    # coração anatômico de carvão: dois lóbulos, ponta torta, veias de brasa
    t.disco(11, 12, 6.5, fu); t.disco(20, 12, 7, fu)
    t.poli([(5, 14), (27, 14), (24, 22), (17, 29), (14, 28), (8, 21)], fu, luz=(-0.6, -0.7))
    t.poli([(13, 5), (16, 2), (18, 3), (17, 8)], fu); t.poli([(19, 5), (23, 3), (24, 5), (21, 8)], fu)       # artérias
    t.contorno(cor('#020203'))
    for pts in ([(10, 9), (12, 13), (10, 17), (13, 21), (15, 26)], [(20, 8), (19, 13), (22, 17), (19, 22)], [(12, 13), (16, 15), (19, 13)], [(13, 21), (17, 20)]):
        t.poli_linha(pts, br[2])
    for (x, y) in ((12, 13), (19, 13), (13, 21), (16, 15)): t.px(x, y, br[4])
    for (x, y) in ((10, 9), (22, 17), (15, 26)): t.px(x, y, br[3])
    # fumaça
    for (x, y, a) in ((17, 1, 150), (21, 0, 110), (14, 0, 90)): t.px(x, y, (90, 84, 96, a))
    return t

# ---------------------------------------------------------------- 14 O Ferreiro Cego
@reg('M14A')
def bigorna_viva():
    d = Diag(50)
    fe = R['ferro']
    qu = [cor('#3a2018'), cor('#8a3414'), cor('#e06414'), cor('#ffb030'), cor('#fff2a0')]
    d.haste(1, 12, 3.0, R['couro'], faixas=[(4, R['couro'][0]), (7, R['couro'][0]), (10, R['couro'][0])])
    d.bola(1.4, 0, 2.4, fe)
    # a guarda é uma bigorna: chifre de um lado, mesa do outro
    d.forma([(12, -5), (14, -12), (16, -12.5), (17, -6), (19, -5), (19, 5), (17, 6), (17.5, 9), (15, 9.5), (13.5, 6), (12, 5)],
            lambda u, v, dd: fe[1] if dd < 0.9 else fe[4] if v < -6 else fe[3] if v < 0 else fe[2])
    # lâmina larga de forja: fria junto da guarda, em brasa para a ponta, com marcas de martelo
    def lam(u, v, dd):
        k = (u - 19) / 40.0
        if k < 0.35: ramp = fe
        else: ramp = qu
        if v < 0 and dd < 1.0: return ramp[4]
        tom = ramp[3] if v < -0.5 else ramp[2] if v < 2.5 else ramp[1]
        if 0.3 < k < 0.42 and (int(u) + int(v)) % 2 == 0: tom = qu[1] if v > 0 else qu[2]
        return tom
    d.forma([(19, -4.6), (50, -5), (60, 0), (52, 4.6), (19, 4.6)], lam)
    for (u, v) in ((24, -1), (29, 1.5), (27, -2.5)): d.px(u, v, fe[1])
    t = d.fim()
    for (u, v, c) in ((56, -5, qu[4]), (50, 8, qu[3]), (60, 5, qu[3]), (45, -8, qu[4])): t.px(*d.P(u, v), c)
    t.brilho(*d.P(57, -2.6), (255, 250, 210, 255), 1)
    return t

@reg('M14B')
def olhos_dados_ao_fogo():
    t = Tela(34, 28)
    pn = [cor('#140c0a'), cor('#30201a'), cor('#503628'), cor('#70503a'), cor('#967252')]
    # a venda do ferreiro: faixa de couro queimada, e onde eram os olhos, duas brasas
    t.poli([(2, 9), (10, 7), (17, 8), (24, 7), (32, 9), (32, 17), (24, 19), (17, 18), (10, 19), (2, 17)], pn, luz=(-0.4, -0.9))
    t.poli_linha([(3, 10), (10, 8), (17, 9), (24, 8), (31, 10)], pn[4])
    for x in range(4, 31, 3): t.px(x, 17 if 8 < x < 26 else 16, pn[0])
    # as pontas amarradas caindo
    t.poli([(30, 10), (33, 13), (31, 21), (29, 26), (28, 20)], pn); t.poli([(29, 12), (26, 22), (27, 26), (30, 18)], pn, luz=(0.5, -0.7))
    t.contorno()
    for x in (10, 23):
        t.halo(x, 13, 5.5, (255, 140, 50), 0.7)
        t.disco(x, 13, 2.8, [cor('#8a2408'), cor('#e06414'), cor('#ffb030'), cor('#fff2a0')])
        t.px(x, 13, (255, 255, 240, 255))
        chama(t, x, 11, 6, 4, FOGO)
    return t

@reg('M14C')
def martelo_da_ultima_agulha():
    d = Diag(50)
    fe = R['ferro']
    qu = [cor('#3a2018'), cor('#8a3414'), cor('#e06414'), cor('#ffb030'), cor('#fff2a0')]
    d.haste(1, 32, 3.2, R['madeira'], faixas=[(5, R['couro'][1]), (8, R['couro'][1]), (11, R['couro'][1]), (27, fe[2])])
    d.bola(1.4, 0, 2.3, fe)
    # cabeça de malho de ferreiro: face chata de um lado, e do outro a agulha em brasa atravessada
    def cab(u, v, dd):
        if dd < 1: return fe[1]
        return fe[4] if (v < -7 and u < 40) else fe[3] if u < 39 else fe[2]
    d.forma([(31, -12), (45, -12), (46, -9), (46, 8), (44, 10), (32, 10), (31, 7)], cab)
    d.linha(34, -11, 34, 9, fe[1]); d.linha(42.5, -11, 42.5, 9, fe[1])
    d.px(38, -8, fe[4]); d.px(38, 5, fe[4])
    # a agulha: sai pela face de baixo, incandescente
    d.forma([(36.6, 9), (39.6, 9), (38.8, 19), (38.1, 22), (37.4, 19)], lambda u, v, dd: qu[4] if v > 16 else qu[3] if v > 12 else qu[2])
    t = d.fim()
    x, y = d.P(38.1, 19)
    t.halo(x, y, 6, (255, 150, 60), 0.6)
    t.px(x, y, (255, 255, 230, 255)); t.px(x - 1, y - 1, (255, 220, 120, 255))
    for (u, v) in ((34, 15), (42, 16), (40, 23)): t.px(*d.P(u, v), qu[3])
    return t
