# Sprites de ataque, magia e lacaio dos itens míticos (Content/Miticos/Efeitos), desenhados um a um.
# Quadros empilhados na vertical. O que voa na direção do movimento aponta para a direita.
import math
import numpy as np
from mit_base import *
from mit_icones_a import ruido, FERRUGEM, CERA, VERDETE, MARFIM
from mit_icones_b import PELE, PRATA, ESPELHO, FOGO
from mit_icones_c import LATAO, PEDRA, AMB, COGU, PENA, VID, FANT, CORRUP, CARMIM, MALDITO, ICOR, arco_iris
from mit_icones_d import ESTRELA, LUA, SEDA, VAZIO, PORC, FIO, NOGUEIRA

BRANCO = (255, 255, 255, 255)
ESC = [cor('#0c0a10'), cor('#221c2a'), cor('#3c3446'), cor('#5c5266'), cor('#8a7e92')]

def pilha(quadros):
    w, h = quadros[0].w, quadros[0].h
    t = Tela(w, h * len(quadros))
    for k, q in enumerate(quadros): t.a[k * h:(k + 1) * h, :, :] = q.a
    return t

def dardo(w, h, ramp, ponta=0.35, cauda=None):
    """projétil em gota deitada: ponta clara à direita, cauda afinando à esquerda"""
    t = Tela(w, h)
    cy = (h - 1) / 2
    for x in range(w):
        k = x / (w - 1)
        larg = (h / 2) * (math.sin(k ** 0.8 * math.pi * 0.5) if k < 1 - ponta else math.sqrt(max(0, 1 - ((k - (1 - ponta)) / ponta) ** 2)))
        for y in range(h):
            dd = abs(y - cy) / max(0.5, larg)
            if dd > 1: continue
            i = 1 + (dd < 0.7) + (dd < 0.4 and k > 0.35) + (dd < 0.2 and k > 0.6)
            c = ramp[min(len(ramp) - 1, i)]
            if cauda and k < 0.4: c = (c[0], c[1], c[2], int(255 * (0.25 + k / 0.4 * 0.75)))
            t.px(x, y, c)
    return t

# ------------------------------------------------------------ 1 Ferromandíbula
@efe('placa')
def placa():
    t = Tela(16, 18)
    fe, fr = R['ferro'], FERRUGEM
    t.poli([(3, 1), (12, 1), (14, 5), (13, 14), (8, 16), (3, 14), (1, 5)], fe, luz=(-0.6, -0.7), bisel=3)
    for (x, y) in ((5, 10), (6, 11), (9, 6), (10, 7), (10, 12)): t.px(x, y, fr[3])
    t.px(4, 4, fe[4]); t.px(11, 4, fe[4]); t.px(7, 13, fe[0])
    return t.contorno()

@efe('broca')
def broca():
    qs = []
    for f in range(2):
        t = Tela(34, 18)
        fe = R['ferro']
        t.ret(0, 6, 7, 11, fe[2]); t.linha(0, 6, 7, 6, fe[4]); t.linha(0, 11, 7, 11, fe[1]); t.linha(3, 6, 3, 11, fe[1])
        for x in range(8, 33):
            larg = 8.0 * (1 - (x - 8) / 25.0)
            for y in range(18):
                dy = y - 8.5
                if abs(dy) > larg: continue
                fase = (x * 1.2 + dy * 0.9 + f * 3) % 6
                c = fe[1] if fase < 1.7 else fe[4] if dy < -larg * 0.3 else fe[3] if dy < larg * 0.4 else fe[2]
                t.px(x, y, c)
        t.px(12, 14, cor('#4a7a24')); t.px(20, 5, cor('#86b43c'))
        qs.append(t.contorno())
    return pilha(qs)

@efe('sol_negro')
def sol_negro():
    t = Tela(64, 64)
    for y in range(64):
        for x in range(64):
            r = math.hypot(x - 31.5, y - 31.5)
            if r <= 27:
                k = r / 27
                v = int(4 + 18 * k ** 3)
                t.px(x, y, (v + 4, v, v + 10, 255))
            elif r <= 31:
                k = (r - 27) / 4
                ang = math.atan2(y - 31.5, x - 31.5)
                lab = 0.5 + 0.5 * math.sin(ang * 9)
                if k < 0.35 + 0.65 * lab:
                    c = mistura((255, 248, 190, 255), (255, 110, 40, 255), k)
                    t.px(x, y, (c[0], c[1], c[2], int(255 * (1 - k * 0.6))))
    return t

@efe('olho_lua')
def olho_lua():
    t = Tela(24, 24)
    t.halo(12, 12, 12, (120, 255, 210), 0.5)
    t.disco(12, 12, 8.5, [cor('#7c98a0'), cor('#b8d0d0'), cor('#e4f2ec'), cor('#ffffff')])
    t.anel(12, 12, 9, cor('#24403c'))
    t.disco(12, 12, 4.8, [LUA[1], LUA[2], LUA[3], LUA[4]])
    t.poli([(12, 8), (13.6, 12), (12, 16), (10.4, 12)], [cor('#04080c')])
    t.px(10, 10, BRANCO); t.px(5, 14, (220, 110, 120, 255)); t.px(6, 15, (220, 110, 120, 255)); t.px(18, 8, (220, 110, 120, 255))
    return t

# ------------------------------------------------------------ 2 Mariposa
@efe('chama_cera')
def chama_cera():
    t = Tela(10, 14)
    chama(t, 4.5, 12, 11, 8, [cor('#b83410'), cor('#f0a030'), cor('#ffd870'), cor('#fff8d0'), BRANCO])
    t.px(4, 13, CERA[3]); t.px(5, 13, CERA[2])
    return t

@efe('vela')
def vela():
    qs = []
    for f in range(2):
        t = Tela(12, 20)
        t.ret(4, 10, 7, 18, CERA[3]); t.linha(4, 10, 4, 18, CERA[4]); t.linha(7, 11, 7, 18, CERA[2])
        t.px(3, 13, CERA[3]); t.px(3, 14, CERA[2]); t.px(8, 15, CERA[3]); t.px(8, 16, CERA[2])
        t.ret(3, 18, 8, 19, R['bronze'][2]); t.linha(3, 18, 8, 18, R['bronze'][4])
        t.contorno()
        chama(t, 5.5 + (0.6 if f else -0.3), 9, 8 + f, 6, FOGO, inclina=0.04 if f else -0.04)
        qs.append(t)
    return pilha(qs)

@efe('mariposa')
def mariposa():
    qs = []
    for f in range(2):
        t = Tela(14, 10)
        c1, c2 = CERA[3], CERA[2]
        if f == 0:
            t.poli([(6, 5), (1, 0), (0, 4), (4, 6)], [c1]); t.poli([(7, 5), (12, 0), (13, 4), (9, 6)], [c1])
            t.px(2, 2, AMB[3]); t.px(11, 2, AMB[3])
        else:
            t.poli([(6, 5), (1, 7), (2, 9), (5, 7)], [c2]); t.poli([(7, 5), (12, 7), (11, 9), (8, 7)], [c2])
            t.px(3, 8, AMB[3]); t.px(10, 8, AMB[3])
        t.ret(6, 3, 7, 7, cor('#5a3a1c')); t.px(6, 2, cor('#2a1408')); t.px(7, 2, cor('#2a1408'))
        qs.append(t.contorno())
    return pilha(qs)

# ------------------------------------------------------------ 4 Escaravelho
@efe('besouro')
def besouro():
    qs = []
    ou = R['ouro']
    for f in range(2):
        t = Tela(14, 12)
        t.disco(7, 7, 4.2, ou, ry=3.2)
        t.linha(4, 7, 9, 7, ou[1]); t.px(11, 6, ou[0]); t.px(11, 8, ou[0]); t.px(12, 7, ou[1])
        for x in (4, 7, 9): t.px(x, 10, ou[0])
        if f == 0:
            t.poli([(6, 4), (2, 0), (5, 1), (8, 4)], [(220, 240, 255, 190)])
        else:
            t.poli([(6, 4), (1, 3), (3, 5), (7, 5)], [(220, 240, 255, 150)])
        qs.append(t.contorno())
    return pilha(qs)

@efe('ovo')
def ovo():
    t = Tela(14, 16)
    cas = [cor('#3a2c1a'), cor('#7a6238'), cor('#b89a5c'), cor('#e0cc94'), cor('#fff6d8')]
    t.disco(7, 8.5, 5.6, cas, ry=6.8)
    for y in range(16):
        for x in range(14):
            if t.pega(x, y)[3] and (x + y) % 4 == 0: t.px(x, y, cas[1])
    t.poli_linha([(6, 4), (8, 7), (6, 10), (8, 12)], cor('#ffb030')); t.px(8, 7, cor('#fff0a0'))
    return t.contorno()

# ------------------------------------------------------------ 5 Mãe das Marés
@efe('perola')
def perola():
    t = Tela(20, 20)
    t.halo(10, 10, 10, (150, 230, 245), 0.5)
    t.disco(10, 10, 6.5, [cor('#5a7c98'), cor('#9cc4d8'), cor('#d4eef4'), cor('#f2fcff'), BRANCO])
    t.px(12, 13, cor('#ffd8ec')); t.px(13, 12, cor('#ffd8ec'))
    return t

@efe('onda')
def onda():
    qs = []
    ag = R['agua']
    for f in range(3):
        t = Tela(28, 64)
        for y in range(4, 64):
            k = (y - 4) / 60.0                       # 0 crista .. 1 pé
            cx = 14 + math.sin(y * 0.18 + f * 2.1) * 2.6 * (1 - k * 0.5)
            larg = 5 + 7.5 * k ** 0.7
            for x in range(28):
                dx = (x - cx) / larg
                if abs(dx) > 1: continue
                c = ag[4] if dx < -0.6 else ag[3] if dx < -0.1 else ag[2] if dx < 0.55 else ag[1]
                if (int(y + f * 5) // 5 + int(x) // 3) % 4 == 0 and abs(dx) < 0.8: c = ag[3] if c == ag[2] else c
                t.px(x, y, (c[0], c[1], c[2], 235))
        # a crista enrolando para a frente, com espuma
        for (x, y) in ((12, 3), (13, 2), (15, 2), (17, 3), (19, 5), (20, 7), (19, 9), (17, 10), (11, 5 + f % 2), (9, 8), (21, 4 + f)):
            t.px(x + (f - 1), y, BRANCO)
        t.disco(15 + (f - 1), 6, 4, [ag[3], ag[4], BRANCO])
        t.contorno(cor('#0c1c44'))
        qs.append(t)
    return pilha(qs)

# ------------------------------------------------------------ 6 Lanterneira
@efe('pavio')
def pavio():
    t = Tela(10, 16)
    t.ret(3, 9, 6, 14, CERA[3]); t.linha(3, 9, 3, 14, CERA[4]); t.linha(6, 10, 6, 14, CERA[2]); t.px(2, 12, CERA[3]); t.px(7, 13, CERA[2])
    t.contorno()
    chama(t, 4.5, 8, 8, 6, [cor('#5a2a70'), cor('#f07818'), cor('#ffc23a'), cor('#fff8c0'), BRANCO])
    return t

@efe('chama_fantasma')
def chama_fantasma():
    t = Tela(12, 16)
    chama(t, 5.5, 14, 13, 10, [FANT[1], FANT[2], FANT[3], cor('#fff0b0'), BRANCO], inclina=0.03)
    t.px(4, 11, cor('#0c2a2a')); t.px(7, 11, cor('#0c2a2a'))
    return t

@efe('lanterna')
def lanterna():
    qs = []
    fe = R['ferro']
    for f in range(2):
        t = Tela(16, 24)
        t.anel(8, 3, 2, fe[3]); t.ret(5, 5, 10, 6, fe[3]); t.ret(4, 18, 11, 19, fe[2]); t.linha(4, 18, 11, 18, fe[4])
        t.linha(4, 7, 4, 17, fe[3]); t.linha(11, 7, 11, 17, fe[1]); t.linha(7, 7, 7, 17, fe[2])
        t.ret(6, 20, 9, 21, fe[1])
        t.contorno(cor('#101018'))
        for y in range(7, 18):
            for x in range(5, 11):
                if x != 7: t.px(x, y, (255, 200, 110, 110))
        chama(t, 7.5 + (0.5 if f else -0.5), 17, 8 + f, 5, [FANT[1], FANT[2], FANT[3], cor('#fff0b0'), BRANCO])
        qs.append(t)
    return pilha(qs)

# ------------------------------------------------------------ 7 Sineiro
@efe('crescente')
def crescente():
    t = Tela(14, 28)
    for y in range(28):
        for x in range(14):
            r = math.hypot(x + 4, y - 13.5); r2 = math.hypot(x + 9, y - 13.5)
            if r <= 16 and r2 > 15.2 and abs(y - 13.5) < 13:
                k = (16 - r) / 3.2
                c = (230, 255, 255, 255) if k < 0.3 else (120, 220, 230, 235) if k < 0.7 else (60, 140, 190, 170)
                t.px(x, y, c)
    return t

@efe('sino')
def sino():
    qs = []
    bz, vd = R['bronze'], VERDETE
    for f in range(2):
        t = Tela(24, 24)
        t.anel(12, 3, 2.2, bz[3])
        pts = [(9, 5), (15, 5), (18, 10), (19, 16), (22, 19), (22, 20), (2, 20), (2, 19), (5, 16), (6, 10)]
        t.poli(pts, bz, luz=(-0.7, -0.5), bisel=3)
        t.linha(3, 19, 21, 19, bz[4]); t.linha(6, 12, 18, 12, bz[1])
        for (x, y) in ((15, 8), (16, 14), (8, 15), (17, 16)): t.px(x, y, vd[3])
        t.disco(12 + (4 if f else 0), 21.5, 1.8, R['ferro'])
        t.contorno()
        if f:
            t.anel(12, 12, 11.5, (120, 220, 230, 200), de=150, ate=210); t.anel(12, 12, 11.5, (120, 220, 230, 200), de=-30, ate=30)
        qs.append(t)
    return pilha(qs)

# ------------------------------------------------------------ 9 Leviatã
@efe('arpao')
def arpao():
    t = Tela(22, 10)
    fe = R['ferro']
    t.ret(0, 4, 14, 5, fe[3]); t.linha(0, 5, 14, 5, fe[1])
    t.poli([(13, 1), (21, 4.5), (13, 8), (15, 4.5)], R['aco'], luz=(-0.3, -0.9))
    t.poli([(8, 1), (12, 3), (9, 3)], [fe[3]]); t.poli([(8, 8), (12, 6), (9, 6)], [fe[2]])
    t.px(1, 3, (200, 150, 255, 255)); t.px(0, 2, (200, 150, 255, 255))
    return t.contorno()

@efe('cruzeta')
def cruzeta():
    t = Tela(24, 12)
    md = R['madeira']
    t.poli([(1, 4), (22, 5), (22, 8), (1, 7)], md, luz=(-0.3, -0.9))
    t.poli([(9, 1), (14, 1), (15, 11), (10, 11)], md, luz=(-0.7, -0.5))
    t.disco(12, 6, 1.4, R['bronze'])
    return t.contorno()

# ------------------------------------------------------------ 11 Rainha Espelho
@efe('caco')
def caco():
    t = Tela(10, 14)
    t.poli([(4, 0), (8, 4), (9, 10), (5, 13), (1, 9), (2, 3)], ESPELHO, luz=(-0.6, -0.7))
    t.linha(4, 1, 5, 12, ESPELHO[4]); t.px(3, 3, BRANCO)
    return t.contorno()

@efe('espelho')
def espelho():
    t = Tela(22, 32)
    t.disco(11, 14, 9.5, PRATA, ry=13)
    t.disco(11, 14, 7.3, ESPELHO, ry=10.8)
    t.linha(6, 17, 12, 7, BRANCO); t.linha(9, 20, 15, 10, (230, 245, 255, 255)); t.linha(13, 21, 15, 18, (230, 245, 255, 255))
    for (x, y) in ((11, 1), (2, 14), (20, 14)): t.disco(x, y, 1.5, PRATA)
    t.poli([(8, 27), (14, 27), (16, 31), (6, 31)], PRATA, luz=(-0.5, -0.8))
    return t.contorno()

@efe('caco_servo')
def caco_servo():
    t = Tela(18, 24)
    t.poli([(8, 0), (14, 6), (17, 15), (11, 23), (5, 20), (1, 11), (3, 4)], ESPELHO, luz=(-0.6, -0.7), bisel=3)
    t.poli_linha([(8, 0), (9, 8), (5, 20)], ESPELHO[4]); t.poli_linha([(9, 8), (17, 15)], ESPELHO[1])
    sm = cor('#34507c')
    t.px(7, 10, sm); t.px(11, 10, sm); t.px(7, 11, sm); t.px(11, 11, sm)
    t.poli_linha([(7, 15), (9, 16), (11, 15)], sm)
    t.contorno()
    t.px(4, 5, BRANCO); t.px(5, 4, BRANCO)
    return t

# ------------------------------------------------------------ 12 Carcereiro
@efe('chave_luz')
def chave_luz():
    t = Tela(20, 10)
    c1, c2 = (140, 220, 255, 255), (235, 250, 255, 255)
    t.halo(10, 5, 10, (140, 220, 255), 0.4, ry=5)
    t.anel(4, 5, 3, c1, esp=2); t.anel(4, 5, 3, c2)
    t.ret(7, 4, 18, 5, c2); t.linha(7, 6, 18, 6, c1)
    t.ret(14, 6, 15, 8, c1); t.ret(17, 6, 18, 9, c1); t.px(19, 5, BRANCO)
    return t

@efe('gaiola')
def gaiola():
    t = Tela(40, 46)
    c1, c2, c3 = (140, 220, 255, 255), (235, 250, 255, 255), (70, 130, 200, 255)
    t.anel(20, 5, 3, c1)
    t.anel(20, 20, 17, c1, ry=13, de=180, ate=360); t.anel(20, 20, 16, c2, ry=12, de=200, ate=300)
    for dx in (-17, -11, -5.5, 0, 5.5, 11, 17):
        alto = 20 - 13 * math.sqrt(max(0, 1 - (dx / 17.0) ** 2))
        t.linha(20 + dx, alto, 20 + dx, 40, c2 if dx <= 0 else c1)
        t.linha(20 + dx + 1, alto + 1, 20 + dx + 1, 40, c3)
    t.ret(2, 40, 38, 42, c1); t.linha(2, 40, 38, 40, c2); t.linha(2, 43, 38, 43, c3)
    t.ret(2, 26, 38, 27, c1); t.linha(2, 26, 38, 26, c2)
    return t

@efe('elo')
def elo():
    t = Tela(12, 8)
    fe = R['ferro']
    t.anel(5.5, 3.5, 4.4, fe[3], ry=2.6, esp=1); t.anel(5.5, 3.5, 4.4, fe[4], ry=2.6, de=180, ate=300)
    return t.contorno()

# ------------------------------------------------------------ 13 Hidra
@efe('goela_fogo')
def goela_fogo():
    return dardo(18, 10, [cor('#8a2408'), cor('#e05010'), cor('#ff9a2a'), cor('#ffe88a'), BRANCO], cauda=True)

@efe('goela_gelo')
def goela_gelo():
    t = Tela(18, 10)
    ge = R['gelo']
    t.poli([(1, 4.5), (8, 1), (17, 4.5), (8, 8)], ge, luz=(-0.4, -0.9))
    t.linha(3, 4.5, 16, 4.5, ge[4]); t.px(6, 2, BRANCO)
    t.contorno(cor('#1c2c58'))
    return t

@efe('goela_raio')
def goela_raio():
    t = Tela(18, 10)
    am, cl = (255, 230, 90, 255), (255, 255, 220, 255)
    pts = [(0, 6), (5, 3), (8, 6), (12, 2), (14, 5), (17, 4)]
    t.halo(9, 5, 9, (255, 240, 120), 0.4, ry=5)
    t.poli_linha(pts, am, 2); t.poli_linha(pts, cl)
    t.px(17, 4, BRANCO); t.px(16, 3, cl); t.px(16, 5, cl)
    return t

@efe('cabeca_hidra')
def cabeca_hidra():
    qs = []
    for f in range(2):
        t = Tela(26, 30)
        # pescoço subindo do chão e a cabeça virada para a esquerda; no quadro 2 a boca abre e a goela acende
        for y in range(12, 30):
            cx = 15 + math.sin((y - 12) * 0.3) * 2.2
            for dx in range(-3, 4):
                c = ESC[3] if dx < -1 else ESC[2] if dx < 2 else ESC[1]
                if (y + dx) % 4 == 0: c = ESC[1]
                t.px(cx + dx, y, c)
        t.poli([(18, 6), (19, 2), (21, 6)], ESC); t.poli([(14, 5), (14, 1), (17, 5)], ESC)      # chifres
        if f == 0:
            t.poli([(2, 9), (10, 5), (19, 5), (22, 10), (20, 15), (11, 15), (3, 12)], ESC, luz=(-0.5, -0.8))
            t.linha(3, 11, 12, 12, ESC[0])
        else:
            t.poli([(1, 6), (10, 4), (19, 5), (22, 10), (19, 12), (11, 10)], ESC, luz=(-0.5, -0.8))
            t.poli([(3, 16), (11, 14), (20, 13), (19, 17), (10, 18)], ESC, luz=(-0.5, -0.8))
            t.poli([(6, 10), (12, 11), (18, 13), (11, 14), (5, 14)], [cor('#ffb030')])
            t.px(8, 12, cor('#fff2a0')); t.px(10, 12, cor('#fff2a0'))
            for x in (4, 7): t.px(x, 9, MARFIM[4]); t.px(x + 1, 15, MARFIM[4])
        t.contorno(cor('#040306'))
        t.px(14, 8, cor('#ffb030')); t.px(15, 8, cor('#fff2a0'))
        qs.append(t)
    return pilha(qs)

# ------------------------------------------------------------ 14 Ferreiro
@efe('agulha_fundida')
def agulha_fundida():
    t = Tela(22, 6)
    t.halo(11, 3, 11, (255, 150, 60), 0.45, ry=3)
    t.linha(1, 3, 20, 3, cor('#ffb030')); t.linha(8, 2, 20, 2, cor('#fff2a0')); t.linha(3, 4, 16, 4, cor('#e06414'))
    t.px(21, 2, BRANCO); t.px(21, 3, cor('#fff2a0')); t.px(0, 3, cor('#8a3414'))
    return t

@efe('gota')
def gota():
    return dardo(10, 8, [cor('#8a3414'), cor('#e06414'), cor('#ffb030'), cor('#fff2a0'), BRANCO])

# ------------------------------------------------------------ 15 Chaga
@efe('bola_maldita')
def bola_maldita():
    t = Tela(16, 16)
    t.halo(8, 8, 8, (170, 255, 60), 0.5)
    t.disco(8, 8, 5.4, [MALDITO[0], MALDITO[1], MALDITO[2], MALDITO[3], MALDITO[4]])
    for a in range(0, 360, 60):
        t.px(8 + math.cos(math.radians(a)) * 6.6, 8 + math.sin(math.radians(a)) * 6.6, MALDITO[2])
    t.px(7, 7, cor('#150c24')); t.px(9, 9, cor('#150c24')); t.px(9, 7, cor('#30184c'))
    return t

@efe('icor')
def icor():
    return dardo(16, 8, [ICOR[0], ICOR[1], ICOR[2], ICOR[3], BRANCO], cauda=True)

# ------------------------------------------------------------ 16 Micélia
@efe('esporo')
def esporo():
    t = Tela(12, 12)
    t.halo(6, 6, 6, (110, 200, 255), 0.5)
    t.disco(6, 6, 3.6, [COGU[1], COGU[2], COGU[3], COGU[4]])
    for (x, y) in ((1, 6), (10, 5), (6, 1), (5, 10), (2, 2), (9, 9)): t.px(x, y, (200, 235, 255, 230))
    return t

@efe('cogumelo')
def cogumelo():
    qs = []
    for f in range(2):
        t = Tela(20, 22)
        alto = 6 if f == 0 else 8
        t.ret(8, alto + 4, 11, 20, (215, 230, 250, 255)); t.linha(8, alto + 4, 8, 20, BRANCO); t.linha(11, alto + 5, 11, 20, (150, 170, 210, 255))
        t.disco(9.5, alto + 2, 8.5 if f == 0 else 7.5, COGU, ry=5.2 if f == 0 else 6.4)
        t.ret(2, alto + 5, 17, alto + 6, COGU[0])
        for k in range(-3, 4): t.px(9.5 + k * 2, alto + 5, COGU[4])
        for (x, y) in ((5, alto), (13, alto + 1), (9, alto - 2)): t.disco(x, y, 1.3, [COGU[3], COGU[4], BRANCO])
        t.contorno()
        if f:
            for (x, y) in ((3, 3), (16, 2), (10, 0), (6, 1), (14, 4)): t.px(x, y, (200, 240, 255, 255))
        qs.append(t)
    return pilha(qs)

# ------------------------------------------------------------ 17 Arauto
@efe('pena')
def pena():
    t = Tela(22, 10)
    t.poli([(1, 5), (8, 1), (17, 2), (21, 5), (17, 8), (8, 9)], PENA, luz=(-0.3, -0.9))
    t.linha(0, 5, 21, 5, PENA[4])
    for x in (6, 10, 14): t.linha(x, 5, x - 2, 2, PENA[1]); t.linha(x, 5, x - 2, 8, PENA[1])
    t.contorno()
    t.px(21, 5, BRANCO)
    return t

@efe('nota_fenda')
def nota_fenda():
    t = Tela(12, 16)
    c1, c2 = (120, 190, 255, 255), (220, 240, 255, 255)
    t.halo(5, 11, 6, (120, 190, 255), 0.4)
    t.disco(4.5, 12, 3.2, [cor('#284c8c'), cor('#4c84cc'), cor('#8cc0f0'), cor('#dcf0ff')], ry=2.6)
    t.linha(7, 12, 7, 2, c1); t.linha(8, 12, 8, 2, c2)
    t.poli([(8, 2), (11, 4), (11, 7), (8, 5)], [c1])
    return t

# ------------------------------------------------------------ 18 Eclipse
@efe('devora_luz')
def devora_luz():
    t = Tela(16, 16)
    for y in range(16):
        for x in range(16):
            r = math.hypot(x - 7.5, y - 7.5); r2 = math.hypot(x - 10.5, y - 5.5)
            if r <= 7 and r2 > 5:
                t.px(x, y, ESC[2] if r < 5.5 else cor('#ff9a2a'))
    t.contorno(cor('#040306'))
    t.px(10, 5, cor('#fff8c0')); t.px(11, 6, cor('#ffc23a'))
    return t

# ------------------------------------------------------------ 19 Serpente
@efe('cobra_seg')
def cobra_seg():
    t = Tela(10, 10)
    t.disco(5, 5, 4.2, [(98, 180, 184, 220), (176, 236, 220, 230), (246, 255, 250, 240)])
    t.px(4, 4, BRANCO); t.px(7, 7, (255, 150, 240, 255)); t.px(2, 6, (120, 230, 255, 255))
    return t

@efe('cobra_cabeca')
def cobra_cabeca():
    t = Tela(18, 12)
    t.poli([(1, 3), (9, 1), (15, 3), (17, 6), (15, 9), (9, 11), (1, 9), (3, 6)], VID, luz=(-0.4, -0.9), bisel=2)
    t.px(12, 4, (255, 90, 120, 255)); t.px(13, 4, (255, 200, 210, 255))
    t.contorno()
    t.px(17, 5, BRANCO); t.px(17, 7, BRANCO)
    t.px(6, 3, BRANCO)
    return t

# ------------------------------------------------------------ 20 Colosso
@efe('pilar')
def pilar():
    t = Tela(22, 64)
    for y in range(64):
        larg = 5 + min(5.5, y * 0.35) + (1 if (y // 7) % 2 else 0)
        for x in range(22):
            dx = (x - 10.5) / larg
            if abs(dx) > 1: continue
            c = PEDRA[4] if dx < -0.6 else PEDRA[3] if dx < -0.05 else PEDRA[2] if dx < 0.6 else PEDRA[1]
            if ruido(x / 2.5, y / 2.5, 31) > 0.8: c = PEDRA[1] if c != PEDRA[1] else PEDRA[0]
            t.px(x, y, c)
    for y in range(0, 5):
        for x in range(22):
            if abs(x - 10.5) > y * 1.4 + 1: t.apaga(x, y)
    t.contorno()
    for y0 in (14, 30, 46):
        for (a, b) in ((0, 0), (0, 1), (0, 2), (0, 3), (0, 4), (0, 5), (-2, 3), (-1, 4), (2, 3), (1, 4), (-2, 0), (-1, 0), (1, 0), (2, 0)):
            t.px(10 + a, y0 + b, AMB[3] if b % 2 else AMB[4])
    return t

@efe('lasca')
def lasca():
    t = Tela(16, 8)
    t.poli([(0, 4), (5, 1), (15, 3.5), (6, 7)], AMB, luz=(-0.3, -0.9))
    t.linha(2, 4, 14, 3.5, AMB[4])
    t.contorno()
    return t

# ------------------------------------------------------------ 21 Almirante
@efe('bala_fantasma')
def bala_fantasma():
    t = Tela(16, 16)
    t.halo(8, 8, 8, (110, 255, 190), 0.55)
    t.disco(8, 8, 5.2, [cor('#0c2420'), cor('#1c5c54'), cor('#3ea888'), cor('#86e8b8')])
    t.px(6, 7, cor('#0c2a2a')); t.px(9, 7, cor('#0c2a2a')); t.px(7, 10, cor('#0c2a2a')); t.px(8, 10, cor('#0c2a2a'))
    return t

@efe('corrente_bala')
def corrente_bala():
    t = Tela(30, 14)
    for cx in (6, 23):
        t.halo(cx, 7, 7, (110, 255, 190), 0.45)
        t.disco(cx, 7, 4.6, [cor('#0c2420'), cor('#1c5c54'), cor('#3ea888'), cor('#86e8b8')])
    for x in range(11, 19, 3): t.anel(x + 0.5, 7, 1.6, (190, 255, 225, 255), ry=1.2)
    return t

@efe('navio')
def navio():
    qs = []
    md = [cor('#0c2420'), cor('#1c4840'), cor('#2c6c5c'), cor('#48947c'), cor('#74bca0')]
    for f in range(2):
        t = Tela(46, 38)
        dy = f
        # casco (proa à direita), castelo de popa, dois mastros, velas rasgadas
        t.poli([(3, 24 + dy), (38, 24 + dy), (45, 21 + dy), (39, 31 + dy), (9, 32 + dy), (4, 29 + dy)], md, luz=(-0.4, -0.9))
        t.poli([(3, 18 + dy), (12, 18 + dy), (12, 24 + dy), (3, 24 + dy)], md, luz=(-0.4, -0.9))
        for x in (16, 23, 30): t.px(x, 27 + dy, cor('#c8ffe8')); t.px(x + 1, 27 + dy, cor('#0c2420'))
        t.linha(5, 28 + dy, 40, 27 + dy, md[1])
        t.linha(17, 4 + dy, 17, 24 + dy, md[1]); t.linha(29, 7 + dy, 29, 24 + dy, md[1])
        t.contorno(cor('#061412'))
        vela = (200, 255, 230, 200)
        t.poli([(18, 6 + dy), (26, 8 + dy), (25 + f, 15 + dy), (18, 17 + dy)], [vela]); t.poli([(30, 9 + dy), (37, 11 + dy), (36 + f, 17 + dy), (30, 19 + dy)], [vela])
        t.px(22, 12 + dy, (0, 0, 0, 0)); t.px(23, 13 + dy, (0, 0, 0, 0)); t.px(33, 15 + dy, (0, 0, 0, 0))
        t.poli([(17, 2 + dy), (11 + f, 3 + dy), (17, 5 + dy)], [cor('#0c2420')])
        t.px(13, 3 + dy, BRANCO)
        for x in range(5, 42, 4): t.px(x + f * 2, 35, (110, 255, 190, 150)); t.px(x + 1 + f * 2, 36, (110, 255, 190, 90))
        qs.append(t)
    return pilha(qs)

# ------------------------------------------------------------ 22 Engrenagem
@efe('serra')
def serra():
    t = Tela(30, 30)
    la = LATAO
    for k in range(9):
        a = math.radians(k * 40); b = a + math.radians(28)
        t.poli([(15 + math.cos(a) * 9, 15 + math.sin(a) * 9), (15 + math.cos(b) * 14, 15 + math.sin(b) * 14), (15 + math.cos(b + 0.2) * 9, 15 + math.sin(b + 0.2) * 9)], la, luz=(-0.6, -0.7))
    t.disco(15, 15, 10, la); t.anel(15, 15, 7, la[1])
    for k in range(4):
        a = math.radians(k * 90 + 20)
        t.linha(15 + math.cos(a) * 3, 15 + math.sin(a) * 3, 15 + math.cos(a) * 6.5, 15 + math.sin(a) * 6.5, la[1])
    t.disco(15, 15, 3, R['ferro']); t.px(15, 15, cor('#0e0c14'))
    return t.contorno()

@efe('dente')
def dente():
    t = Tela(12, 12)
    la = LATAO
    for k in range(6):
        a = math.radians(k * 60)
        t.ret(5.5 + math.cos(a) * 4.4 - 0.5, 5.5 + math.sin(a) * 4.4 - 0.5, 5.5 + math.cos(a) * 4.4 + 0.5, 5.5 + math.sin(a) * 4.4 + 0.5, la[3])
    t.disco(5.5, 5.5, 3.8, la); t.px(5, 5, cor('#1a1208')); t.px(6, 6, cor('#1a1208')); t.px(5, 6, cor('#1a1208')); t.px(6, 5, cor('#1a1208'))
    return t.contorno()

@efe('torreta')
def torreta():
    t = Tela(26, 26)
    la = LATAO
    for k in range(8):
        a = math.radians(k * 45)
        t.poli([(13 + math.cos(a - 0.2) * 8, 13 + math.sin(a - 0.2) * 8), (13 + math.cos(a - 0.12) * 12, 13 + math.sin(a - 0.12) * 12),
                (13 + math.cos(a + 0.12) * 12, 13 + math.sin(a + 0.12) * 12), (13 + math.cos(a + 0.2) * 8, 13 + math.sin(a + 0.2) * 8)], la, luz=(-0.6, -0.7))
    t.disco(13, 13, 9, la); t.anel(13, 13, 6.4, la[1])
    t.disco(13, 13, 4.6, [cor('#3a1208'), cor('#a83410'), cor('#ff8a2a'), cor('#ffe88a')])
    t.px(12, 12, BRANCO)
    return t.contorno()

# ------------------------------------------------------------ 23 Estrela Devoradora
@efe('poco')
def poco():
    t = Tela(48, 48)
    for y in range(48):
        for x in range(48):
            dx, dy = x - 23.5, y - 23.5
            r = math.hypot(dx, dy)
            if r > 23: continue
            ang = math.atan2(dy, dx)
            if r < 7:
                t.px(x, y, (4, 2, 10, 255))
            else:
                braco = math.sin(ang * 3 - math.log(r) * 4.2)
                k = (r - 7) / 16.0
                if braco > 0.15:
                    c = mistura((255, 235, 200, 255), (130, 100, 235, 255), min(1, k * 1.3))
                    t.px(x, y, (c[0], c[1], c[2], int(255 * (1 - k) ** 0.8 * min(1, (braco - 0.15) * 3 + 0.3))))
                elif r < 9:
                    t.px(x, y, (170, 140, 255, 200))
    return t

@efe('estrelinha')
def estrelinha():
    t = Tela(14, 14)
    t.halo(7, 7, 7, (170, 140, 255), 0.5)
    for k in range(5):
        a = math.radians(k * 72 - 90)
        t.poli([(7 + math.cos(a) * 6.2, 7 + math.sin(a) * 6.2), (7 + math.cos(a + 0.63) * 2.6, 7 + math.sin(a + 0.63) * 2.6), (7, 7), (7 + math.cos(a - 0.63) * 2.6, 7 + math.sin(a - 0.63) * 2.6)],
               [(232, 220, 255, 255)])
    t.disco(7, 7, 2.2, [BRANCO])
    return t

@efe('fragmento')
def fragmento():
    t = Tela(16, 16)
    rc = [cor('#1c1830'), cor('#3c3460'), cor('#645a94'), cor('#948cc4'), cor('#ccc8ec')]
    t.poli([(4, 1), (11, 2), (14, 7), (12, 13), (5, 14), (1, 9)], rc, luz=(-0.6, -0.7), bisel=2)
    t.poli_linha([(6, 5), (8, 8), (7, 11)], (170, 140, 255, 255)); t.px(8, 8, (232, 220, 255, 255))
    return t.contorno()

@efe('cometa')
def cometa():
    t = Tela(34, 14)
    for x in range(0, 24):
        k = x / 23.0
        larg = 0.6 + 5.2 * k
        for y in range(14):
            dy = abs(y - 6.5)
            if dy <= larg:
                c = mistura((120, 160, 255, 255), (220, 240, 255, 255), max(0, 1 - dy / max(0.6, larg)))
                t.px(x, y, (c[0], c[1], c[2], int(60 + 180 * k)))
    ge = R['gelo']
    f = Tela(34, 14)
    f.poli([(21, 1.5), (28, 2.5), (33, 6.5), (28, 10.5), (21, 11.5), (23, 6.5)], ge, luz=(-0.5, -0.8), bisel=2)
    f.linha(23, 6.5, 32, 6.5, ge[4])
    f.contorno()
    t.cola(f)
    return t

# ------------------------------------------------------------ 24 Senhor da Lua
@efe('mao_lua')
def mao_lua():
    qs = []
    cn = [cor('#101c20'), cor('#24403c'), cor('#3c6c60'), cor('#5c9c88'), cor('#98d4bc')]
    for f in range(2):
        t = Tela(28, 30)
        if f == 0:
            # mão aberta, dedos para a direita
            t.poli([(2, 9), (14, 8), (15, 22), (3, 21)], cn, luz=(-0.5, -0.8), bisel=2)
            for k, (y, comp) in enumerate(((8, 24), (12, 27), (16, 26), (20, 22))):
                t.poli([(13, y - 1.6), (comp - 2, y - 1.4), (comp, y), (comp - 2, y + 1.4), (13, y + 1.6)], cn, luz=(-0.3, -0.9))
                t.px(comp, y, cor('#e4f2ec')); t.linha(19, y - 1, 19, y + 1, cn[1])
            t.poli([(5, 9), (8, 2), (11, 2), (10, 9)], cn); t.px(9, 1, cor('#e4f2ec'))
            t.contorno()
            t.disco(8, 15, 3.2, [cor('#b8d0d0'), cor('#e4f2ec'), BRANCO], ry=2.6); t.disco(9, 15, 1.4, [LUA[2], LUA[4]]); t.px(9, 15, cor('#04080c'))
        else:
            # punho fechado apertando
            t.poli([(3, 8), (16, 7), (21, 11), (21, 20), (16, 24), (4, 23), (2, 16)], cn, luz=(-0.5, -0.8), bisel=3)
            for y in (10, 14, 18, 22): t.linha(14, y, 20, y, cn[0])
            for y in (9, 13, 17, 21): t.linha(15, y, 20, y, cn[4])
            t.poli([(6, 8), (12, 4), (16, 6), (14, 11), (8, 11)], cn, luz=(-0.5, -0.8))
            t.contorno()
            for (x, y) in ((23, 9), (24, 15), (23, 21)): t.px(x, y, (120, 255, 210, 255))
        qs.append(t)
    return pilha(qs)

@efe('lua')
def lua():
    t = Tela(44, 44)
    lu = [cor('#3c5860'), cor('#6c8c90'), cor('#a0bcb8'), cor('#d0e4dc'), cor('#f4fff8')]
    t.disco(22, 22, 20, lu)
    for (cx, cy, r) in ((14, 15, 4.5), (28, 12, 3), (30, 27, 5.5), (16, 30, 3.5), (22, 21, 2.2), (35, 19, 2)):
        t.disco(cx, cy, r, [lu[1], lu[2]]); t.anel(cx, cy, r, lu[0], de=180, ate=320); t.anel(cx, cy, r, lu[4], de=0, ate=140)
    t.anel(22, 22, 20.4, (120, 255, 210, 255)); t.anel(22, 22, 21.2, (120, 255, 210, 130))
    return t

# ------------------------------------------------------------ 25 Fiandeiros
@efe('corte')
def corte():
    t = Tela(14, 30)
    for y in range(30):
        for x in range(14):
            r = math.hypot(x + 6, y - 14.5); r2 = math.hypot(x + 10.5, y - 14.5)
            if r <= 19 and r2 > 20.2:
                k = (19 - r) / 4.0
                t.px(x, y, BRANCO if k < 0.25 else (200, 170, 255, 240) if k < 0.6 else (120, 90, 200, 170))
    return t

@efe('fuso')
def fuso():
    t = Tela(22, 10)
    md = NOGUEIRA
    t.linha(0, 5, 21, 5, md[3]); t.linha(0, 4, 21, 4, md[4])
    for x in range(5, 17):
        larg = 3.6 * math.sin((x - 5) / 11.0 * math.pi)
        for y in range(10):
            if abs(y - 4.5) <= larg:
                t.px(x, y, SEDA[4] if y < 3.5 else SEDA[3] if (x % 2) else SEDA[2])
    t.contorno()
    t.px(21, 4, BRANCO)
    return t

@efe('no')
def no():
    t = Tela(18, 18)
    t.halo(9, 9, 9, (255, 225, 150), 0.5)
    f = Tela(18, 18)
    ant = None
    for i in range(0, 181):
        a = i / 180 * 2 * math.pi
        r = 4.2 + 2.8 * math.cos(3 * a)
        p = (9 + math.cos(a) * r, 9 + math.sin(a) * r)
        if ant: f.linha(ant[0], ant[1], p[0], p[1], FIO[2], 2)
        ant = p
    f.anel(9, 9, 2.6, FIO[4])
    f.contorno()
    t.cola(f)
    t.px(9, 9, BRANCO)
    return t

# ------------------------------------------------------------ 26 Juiz
@efe('jurado')
def jurado():
    qs = []
    po = PORC
    for f in range(2):
        t = Tela(20, 26)
        for (cx, cy, r) in ((5, 6, 3), (5, 10, 2.6), (14, 6, 3), (14, 10, 2.6), (7, 3, 3), (12, 3, 3)): t.disco(cx, cy, r, po)
        t.disco(9.5, 8.5, 4.4, po, ry=5)
        t.poli([(3, 16), (8, 13), (11, 13), (16, 16), (17, 25), (2, 25)], VAZIO, luz=(-0.6, -0.7))
        t.poli([(8, 13), (9.5, 17), (11, 13)], po)
        if f:
            t.linha(15, 16, 18, 9, VAZIO[3], 2)          # braço erguido com a plaquinha do voto
        t.contorno()
        for x in (8, 11): t.px(x, 9, VAZIO[1])
        t.px(7, 11, (255, 170, 190, 255)); t.px(12, 11, (255, 170, 190, 255))
        if f:
            t.ret(16, 3, 19, 8, BRANCO); t.linha(16, 3, 19, 3, po[1]); t.linha(16, 8, 19, 8, po[1])
        qs.append(t)
    return pilha(qs)

# ------------------------------------------------------------ 27 Tecelã
@efe('ponto')
def ponto():
    t = Tela(8, 10)
    c = (235, 235, 255, 255)
    t.linha(1, 1, 6, 8, c); t.linha(6, 1, 1, 8, c)
    t.px(1, 1, BRANCO); t.px(6, 1, BRANCO)
    return t
