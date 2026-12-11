# Ícones míticos dos chefes 22 a 28, desenhados um a um.
import math
from mit_base import *
from mit_icones_a import ruido, FERRUGEM, CERA, VERDETE, MARFIM
from mit_icones_b import PELE, PRATA, ESPELHO, FOGO
from mit_icones_c import LATAO, PEDRA, AMB, arco_iris

ESTRELA = [cor('#14103a'), cor('#342c7c'), cor('#6c58c8'), cor('#aa8cff'), cor('#e8dcff')]
LUA = [cor('#0c2c34'), cor('#1c5c5c'), cor('#3ca08c'), cor('#78dcb4'), cor('#d8fff0')]
SEDA = [cor('#2c1c50'), cor('#5c4494'), cor('#9478d0'), cor('#c8aaff'), cor('#f2e8ff')]
VAZIO = [cor('#080618'), cor('#181238'), cor('#2e2870'), cor('#5448b8'), cor('#8273e1')]
PORC = [cor('#6c7088'), cor('#a8acc4'), cor('#d4d8ec'), cor('#f0f2ff'), cor('#ffffff')]
FIO = [cor('#7a5414'), cor('#c89a30'), cor('#ffd870'), cor('#fff2b8'), cor('#ffffff')]
NOGUEIRA = [cor('#1c0c08'), cor('#3a1c12'), cor('#5c2e1c'), cor('#82462a'), cor('#ac6a42')]

# ---------------------------------------------------------------- 22 A Engrenagem Primeva
@reg('M22A')
def dente_da_primeira_maquina():
    t = Tela(38, 38)
    la = LATAO
    # serra-engrenagem: dentes em gancho, todos virados no sentido do giro
    for k in range(10):
        a = math.radians(k * 36)
        b = a + math.radians(26)
        t.poli([(19 + math.cos(a) * 11, 19 + math.sin(a) * 11), (19 + math.cos(b) * 17.5, 19 + math.sin(b) * 17.5), (19 + math.cos(b + 0.16) * 11, 19 + math.sin(b + 0.16) * 11)],
               la, luz=(-0.6, -0.7))
    t.disco(19, 19, 12.5, la)
    t.anel(19, 19, 9, la[1]); t.anel(19, 19, 8, la[4], de=180, ate=290)
    # raios e cubo
    for k in range(5):
        a = math.radians(k * 72 + 18)
        t.linha(19 + math.cos(a) * 4, 19 + math.sin(a) * 4, 19 + math.cos(a) * 8, 19 + math.sin(a) * 8, la[1], 2)
    t.disco(19, 19, 4, R['ferro']); t.disco(19, 19, 1.6, [cor('#0e0c14')])
    t.contorno()
    t.brilho(10, 9, (255, 250, 200, 255), 1); t.px(31, 27, (255, 240, 170, 255))
    # óleo e faísca
    t.px(27, 9, (255, 230, 120, 255)); t.px(29, 7, (255, 255, 220, 255))
    return t

@reg('M22B')
def mola_mestra():
    t = Tela(32, 32)
    la = LATAO
    az = [cor('#0c1c3c'), cor('#1c3c74'), cor('#3464b0'), cor('#6c9ce0'), cor('#c0dcff')]
    # tambor aberto de latão; dentro, a mola de aço azulado enrolada, a ponta presa num pino
    t.disco(15, 17, 12.5, la)
    t.disco(15, 17, 10, [cor('#1a1208'), cor('#2c2010')])
    espiral(t, 15, 17, 1.5, 9.2, 3.6, az[3], esp=1, fase=0.5)
    espiral(t, 15.6, 17.6, 1.5, 9.2, 3.6, az[1], esp=1, fase=0.5)
    t.disco(15, 17, 1.8, R['ferro'])
    t.px(24, 17, R['ferro'][4])
    for k in range(8):
        a = math.radians(k * 45 + 22)
        t.px(15 + math.cos(a) * 11.4, 17 + math.sin(a) * 11.4, la[0])
    t.contorno()
    # a chave de dar corda
    t.ret(24, 5, 25, 11, la[2]); t.anel(22, 3, 2.4, la[3], esp=1); t.anel(27, 3, 2.4, la[3], esp=1); t.px(24, 12, la[1])
    t.brilho(7, 9, (255, 250, 200, 255), 1)
    return t

@reg('M22C')
def coracao_que_gira_sozinho():
    d = Diag(48)
    la = LATAO
    d.haste(1, 28, 2.8, R['ferro'], faixas=[(5, la[3]), (6, la[2]), (16, la[3]), (24, la[3])])
    d.bola(1.4, 0, 2.2, la)
    # rosca de parafuso no cabo
    for u in range(9, 15): d.px(u, -1.4 + (u % 2) * 2.8, R['ferro'][4])
    t = d.fim()
    x, y = d.P(39, 0)
    x, y = int(x), int(y)
    f = Tela(48, 48)
    # coração de latão: dois lóbulos e a ponta; uma janela redonda mostra a engrenagem que gira sem ninguém
    f.disco(x - 4.5, y - 3, 5.6, la); f.disco(x + 4.5, y - 3, 5.6, la)
    f.poli([(x - 9.6, y - 1), (x + 9.6, y - 1), (x + 6, y + 5), (x, y + 10.5), (x - 6, y + 5)], la, luz=(-0.6, -0.7))
    f.contorno()
    t.cola(f)
    t.disco(x, y, 4.6, [cor('#1a1208')])
    for k in range(8):
        a = math.radians(k * 45 + 10)
        t.px(x + math.cos(a) * 3.8, y + math.sin(a) * 3.8, la[4])
    t.anel(x, y, 2.6, la[3]); t.px(x, y, (255, 230, 120, 255))
    t.anel(x, y, 5, la[1])
    for (a, b) in ((-7, -6), (7, -6), (0, 8)): t.px(x + a, y + b, la[4])
    t.halo(x, y, 3, (255, 200, 90), 0.5)
    t.brilho(x - 7, y - 8, (255, 250, 210, 255), 1)
    return t

# ---------------------------------------------------------------- 23 A Estrela Devoradora
@reg('M23A')
def estomago_de_estrela():
    d = Diag(48)
    d.haste(1, 29, 2.8, ESTRELA, faixas=[(5, ESTRELA[4]), (12, ESTRELA[0]), (22, ESTRELA[4])])
    d.bola(1.4, 0, 2.2, ESTRELA)
    # garras que seguram o poço
    for sn in (-1, 1):
        d.linha(28, 0, 33, 8 * sn, ESTRELA[2], 2); d.linha(33, 8 * sn, 40, 10.5 * sn, ESTRELA[3], 2)
    t = d.fim()
    x, y = d.P(40, 0)
    t.halo(x, y, 14, (170, 140, 255), 0.45)
    # disco de acreção inclinado: metade atrás, o poço negro, metade na frente
    t.anel(x, y, 11.5, (255, 200, 140, 255), ry=4.2, de=180, ate=360); t.anel(x, y, 9.5, (255, 240, 200, 255), ry=3.2, de=180, ate=360)
    t.disco(x, y, 6.2, [cor('#030208'), cor('#0a0618'), cor('#140c2c')])
    t.anel(x, y, 6.6, ESTRELA[3]); t.anel(x, y, 7.2, (232, 220, 255, 255), de=190, ate=260)
    t.anel(x, y, 11.5, (255, 180, 110, 255), ry=4.2, de=0, ate=180); t.anel(x, y, 9.5, (255, 235, 180, 255), ry=3.2, de=0, ate=180)
    for (a, b) in ((-12, -8), (11, -10), (13, 7), (-9, 10)): t.px(x + a, y + b, (232, 220, 255, 255))
    t.brilho(x + 9, y - 11, (255, 255, 255, 255), 1)
    return t

@reg('M23B')
def fragmento_orbital():
    t = Tela(36, 36)
    rc = [cor('#1c1830'), cor('#3c3460'), cor('#645a94'), cor('#948cc4'), cor('#ccc8ec')]
    t.halo(18, 18, 9, (170, 140, 255), 0.6)
    # órbita inclinada (metade de trás), núcleo de estrela, três fragmentos de rocha em pontos da órbita
    t.anel(18, 18, 15, (150, 130, 230, 200), ry=6.5, de=180, ate=360)
    t.disco(18, 18, 5.2, [cor('#6c58c8'), cor('#aa8cff'), cor('#e8dcff'), cor('#ffffff')])
    t.brilho(18, 18, (255, 255, 255, 255), 2)
    t.anel(18, 18, 15, (200, 180, 255, 255), ry=6.5, de=0, ate=180)
    for (cx, cy, pts) in ((5, 21, [(-3, -2), (1, -4), (4, -1), (3, 3), (-2, 3)]), (30, 22, [(-3, 0), (0, -3), (3, -2), (4, 2), (0, 4)]), (22, 8, [(-2, -2), (2, -3), (3, 1), (-1, 3)])):
        f = Tela(36, 36)
        f.poli([(cx + a, cy + b) for a, b in pts], rc, luz=(-0.6, -0.7))
        f.contorno()
        t.cola(f)
        t.px(cx - 1, cy - 1, rc[4])
    for (x, y) in ((9, 6), (29, 9), (12, 31), (31, 31)): t.px(x, y, (232, 220, 255, 255))
    return t

@reg('M23C')
def cauda_de_cometa():
    d = Diag(48)
    ge = R['gelo']
    # dardo: a cauda em três fitas de luz que afinam para trás, a cabeça de gelo e rocha na ponta
    for (v0, c, u0) in ((-3.2, (170, 140, 255, 255), 6), (0, (220, 235, 255, 255), 1), (3.2, (120, 200, 255, 255), 9)):
        for u in range(u0, 44):
            k = (u - u0) / (44.0 - u0)
            larg = 0.4 + 1.6 * k
            for dv in range(-2, 3):
                if abs(dv) <= larg:
                    a = int(90 + 165 * k)
                    d.px(u, v0 * (0.35 + 0.65 * k) + dv * 0.7, (c[0], c[1], c[2], a))
    t = d.t
    x, y = d.P(49, 0)
    t.halo(x, y, 10, (170, 200, 255), 0.55)
    f = Tela(48, 48)
    pts = [d.P(42, -5.5), d.P(52, -4), d.P(60, 0), d.P(52, 4), d.P(42, 5.5), d.P(45, 0)]
    f.poli(pts, ge, luz=(-0.6, -0.7), bisel=3)
    f.poli_linha([d.P(45, 0), d.P(59, 0)], ge[4])
    f.contorno()
    t.cola(f)
    t.brilho(*d.P(56, -4.5), (255, 255, 255, 255), 1)
    for (u, v) in ((30, -7), (22, 6), (14, -3)): t.px(*d.P(u, v), (255, 255, 255, 255))
    return t

# ---------------------------------------------------------------- 24 Senhor da Lua Restaurado
@reg('M24A')
def olho_verdadeiro():
    d = Diag(48)
    cn = [cor('#101c20'), cor('#24403c'), cor('#3c6c60'), cor('#5c9c88'), cor('#98d4bc')]
    d.haste(1, 30, 2.8, cn, faixas=[(5, cn[4]), (14, cn[0]), (24, cn[4])])
    # nervos que sobem do cabo e seguram o olho
    for sn in (-1, 1):
        d.linha(27, 0, 33, 6.5 * sn, cn[3], 2); d.linha(33, 6.5 * sn, 38, 9.5 * sn, cn[3])
    d.linha(8, -1.6, 12, 1.6, cn[4]); d.linha(17, -1.6, 21, 1.6, cn[4])
    t = d.fim()
    x, y = d.P(40, 0)
    t.halo(x, y, 13, (120, 255, 210), 0.45)
    # o olho: esclera pálida com veias, íris ciano em anéis, pupila fendida
    es = [cor('#7c98a0'), cor('#b8d0d0'), cor('#e4f2ec'), cor('#ffffff')]
    t.disco(x, y, 9, es)
    t.anel(x, y, 9.4, cn[1])
    for pts in ([(-8, 2), (-5, 3), (-4, 5)], [(7, 4), (5, 5)], [(-2, -8), (-3, -6)], [(6, -6), (4, -5)]):
        t.poli_linha([(x + a, y + b) for a, b in pts], (220, 110, 120, 255))
    t.disco(x + 1, y - 1, 5.2, [LUA[1], LUA[2], LUA[3], LUA[4]])
    t.anel(x + 1, y - 1, 3.4, LUA[1])
    t.poli([(x + 1, y - 5), (x + 2.6, y - 1), (x + 1, y + 3), (x - 0.6, y - 1)], [cor('#04080c')])
    t.px(x - 1, y - 3, (255, 255, 255, 255)); t.px(x - 2, y - 3, (255, 255, 255, 255))
    return t

@reg('M24B')
def mao_que_agarra():
    t = Tela(34, 38)
    cn = [cor('#101c20'), cor('#24403c'), cor('#3c6c60'), cor('#5c9c88'), cor('#98d4bc')]
    # mão aberta, de palma para a frente: quatro dedos compridos, polegar de lado, e o olho no meio da palma
    t.poli([(9, 19), (25, 19), (26, 30), (21, 36), (13, 36), (8, 30)], cn, luz=(-0.6, -0.7), bisel=3)
    for k, (x, alto) in enumerate(((10, 7), (14.5, 3), (19, 2), (23.5, 6))):
        t.poli([(x - 1.8, 20), (x - 1.6, alto + 2), (x, alto), (x + 1.6, alto + 2), (x + 1.8, 20)], cn, luz=(-0.7, -0.5))
        for yy in (alto + 6, alto + 11): t.linha(x - 1, yy, x + 1, yy, cn[1])
        t.px(x, alto, cor('#e4f2ec'))
    t.poli([(8, 28), (3, 22), (2, 17), (4, 16), (7, 20), (10, 24)], cn, luz=(-0.7, -0.5))
    t.px(2, 16, cor('#e4f2ec'))
    t.contorno()
    t.halo(17, 27, 6, (120, 255, 210), 0.5)
    t.disco(17, 27, 4.2, [cor('#b8d0d0'), cor('#e4f2ec'), cor('#ffffff')], ry=3.2)
    t.disco(17, 27, 2.0, [LUA[2], LUA[3], LUA[4]]); t.px(17, 27, cor('#04080c')); t.px(16, 26, (255, 255, 255, 255))
    t.anel(17, 27, 4.6, cn[0], ry=3.6)
    return t

@reg('M24C')
def queda_da_lua():
    d = Diag(52)
    cn = [cor('#101c20'), cor('#24403c'), cor('#3c6c60'), cor('#5c9c88'), cor('#98d4bc')]
    d.haste(1, 14, 3.0, cn, faixas=[(4, cn[0]), (7, cn[0]), (10, cn[0])])
    d.bola(1.4, 0, 2.4, LUA)
    t = d.t
    # montante: lâmina larga, pálida, com crateras; o fio de luz ciano
    def lam(u, v, dd):
        if dd < 1.1: return LUA[4] if v < 0 else LUA[3]
        if abs(v) < 0.6: return cor('#5c7c84')
        return cor('#e4f2ec') if v < -2 else cor('#c0d8d4') if v < 2 else cor('#94b4b4')
    d.forma([(14, -4.6), (50, -5.2), (61, 0), (50, 5.2), (14, 4.6)], lam)
    for (u, v, r) in ((29, -2.2, 1.5), (37, 2.2, 1.8), (45, -2.0, 1.3), (52, 1.4, 1.1)):
        xx, yy = d.P(u, v)
        t.anel(xx, yy, r, cor('#7c9ca0')); t.px(xx, yy, cor('#a8c4c4'))
    # guarda: uma lua crescente abraçando o começo da lâmina, as pontas viradas para a frente
    x, y = d.P(16, 0)
    cx2, cy2 = d.P(21.5, 0)
    for yy in range(int(y - 13), int(y + 14)):
        for xx in range(int(x - 13), int(x + 14)):
            r = math.hypot(xx - x, yy - y); r2 = math.hypot(xx - cx2, yy - cy2)
            if r <= 10.5 and r2 > 8.4:
                l = (-(xx - x) * 0.6 - (yy - y) * 0.7) / 10.5
                t.px(xx, yy, LUA[4] if l > 0.45 else LUA[3] if l > -0.1 else LUA[2])
    d.fim()
    t.brilho(*d.P(57, -5), (255, 255, 255, 255), 1); t.px(*d.P(40, -9), LUA[4]); t.px(*d.P(47, 9), LUA[4])
    return t

# ---------------------------------------------------------------- 25 Os Fiandeiros
@reg('M25A')
def tesoura_da_irma():
    d = Diag(52)
    # tesoura de costureira aberta: duas lâminas longas, o parafuso no cruzamento, os olhais de seda lilás
    t = d.t
    for (sn, ramp) in ((1, [PRATA[0], PRATA[1], PRATA[2], PRATA[3], PRATA[3]]), (-1, PRATA)):
        ang = 0.11 * sn
        def R2(u, v, ang=ang):
            du = u - 22
            return (22 + du * math.cos(ang) - v * math.sin(ang), du * math.sin(ang) + v * math.cos(ang))
        d.forma([R2(8, -1.6 * sn), R2(22, -3.2 * sn), R2(48, -2.6 * sn), R2(62, 0.6 * sn), R2(48, 1.8 * sn), R2(22, 1.8 * sn), R2(8, 1.4 * sn)],
                lambda u, v, dd, ramp=ramp: ramp[4] if dd < 0.9 else ramp[3] if dd < 2 else ramp[2])
        x, y = d.P(*R2(5, -0.4 * sn))
        t.anel(x, y, 4.6, SEDA[3], esp=2, ry=3.6 if sn > 0 else 4.6); t.anel(x, y, 5.4, SEDA[4], de=180, ate=290, ry=4.2 if sn > 0 else 5.4)
    x, y = d.P(22, 0)
    t.disco(x, y, 2.2, R['ouro'])
    d.fim()
    t.brilho(*d.P(57, -6), (255, 255, 255, 255), 1); t.px(*d.P(40, 7.5), (242, 232, 255, 255))
    # fio cortado caindo
    x, y = d.P(46, 8)
    t.poli_linha([(x, y), (x + 2, y + 3), (x, y + 6)], (200, 170, 255, 255))
    return t

@reg('M25B')
def fuso_do_irmao():
    d = Diag(46)
    md = NOGUEIRA
    # fuso de fiar: haste afinada nas duas pontas, o volante (disco) embaixo, a maçaroca de fio lilás no meio, o gancho em cima
    d.forma([(1, 0), (10, -1.6), (46, -1.2), (56, 0), (46, 1.2), (10, 1.6)], lambda u, v, dd: md[4] if v < -0.4 else md[3] if v < 0.6 else md[2])
    d.forma([(10, -8), (13.5, -8.5), (14.5, 0), (13.5, 8.5), (10, 8), (11, 0)], lambda u, v, dd: md[4] if v < -3 else md[3] if v < 3 else md[1])
    def macaroca(u, v, dd):
        larg = 6.6 * max(0.0, math.sin(min(1.0, max(0.0, (u - 16) / 24.0)) * math.pi)) ** 0.7
        if abs(v) > larg: return None
        tom = SEDA[4] if v < -larg * 0.45 else SEDA[3] if v < larg * 0.3 else SEDA[2]
        if int(u * 1.6 + v * 0.5) % 3 == 0: tom = SEDA[2] if tom != SEDA[2] else SEDA[1]
        return tom
    d.forma([(16, -7), (40, -7), (40, 7), (16, 7)], macaroca)
    t = d.fim()
    x, y = d.P(57, 0)
    t.anel(x - 1, y - 1, 2.2, PRATA[3], de=160, ate=400)
    # o fio que sai da ponta e dança
    xx, yy = d.P(40, 5)
    t.poli_linha([(xx, yy), (xx + 4, yy + 4), (xx + 2, yy + 8), (xx + 5, yy + 11)], (200, 170, 255, 255))
    t.brilho(*d.P(30, -9.5), (255, 255, 255, 255), 1)
    return t

@reg('M25C')
def no_gemeo():
    t = Tela(34, 30)
    ou, pr = FIO, PRATA
    # dois cordões, um de ouro e um de prata, dando um nó um no outro: duas laçadas que se atravessam
    def laco(cx, cy, ramp, espelha):
        for esp_, tom in ((3, ramp[2]), (1, ramp[3])):
            t.anel(cx, cy, 7, tom, esp=esp_, ry=5.5)
        sgn = -1 if espelha else 1
        t.linha(cx + 7 * sgn, cy, cx + 13 * sgn, cy + 9, ramp[2], 3); t.linha(cx + 7 * sgn, cy, cx + 13 * sgn, cy + 9, ramp[3], 1)
    laco(12, 12, ou, False)
    laco(22, 12, pr, True)
    # onde um passa por cima do outro
    t.anel(12, 12, 7, ou[2], esp=3, ry=5.5, de=-40, ate=40); t.anel(12, 12, 7, ou[4], esp=1, ry=5.5, de=-40, ate=40)
    t.anel(22, 12, 7, pr[2], esp=3, ry=5.5, de=120, ate=175); t.anel(22, 12, 7, pr[4], esp=1, ry=5.5, de=120, ate=175)
    t.contorno()
    # pontas desfiadas
    for (x, y, c) in ((25, 22, ou[2]), (26, 24, ou[3]), (24, 24, ou[2]), (9, 22, pr[2]), (8, 24, pr[3]), (10, 24, pr[2])): t.px(x, y, c)
    t.brilho(17, 12, (255, 255, 255, 255), 2)
    return t

# ---------------------------------------------------------------- 26 O Juiz Sem Fio
@reg('M26A')
def martelo_do_veredito():
    d = Diag(50)
    md, ou = NOGUEIRA, R['ouro']
    d.haste(1, 34, 3.0, md, faixas=[(4, ou[3]), (5, ou[2]), (14, md[0]), (28, ou[3]), (29, ou[2])])
    d.bola(1.4, 0, 2.6, md)
    # malhete: barril de nogueira torneado, com aros de ouro e as duas faces vazias de fio
    def barril(u, v, dd):
        larg = 1.0
        k = (u - 33) / 14.0
        tom = md[4] if k < 0.22 else md[3] if k < 0.55 else md[2] if k < 0.82 else md[1]
        if abs(abs(v) - 8) < 1.1 or abs(v) < 0.8: tom = ou[4] if k < 0.3 else ou[3] if k < 0.7 else ou[2]
        return tom
    d.forma([(33, -11), (35, -13), (45, -13), (47, -11), (47, 11), (45, 13), (35, 13), (33, 11)], barril)
    for sn in (-1, 1):
        d.forma([(34.5, 13 * sn), (45.5, 13 * sn), (44.5, 15 * sn), (35.5, 15 * sn)], lambda u, v, dd: VAZIO[3] if u < 40 else VAZIO[2])
    t = d.fim()
    t.brilho(*d.P(36, -9), (255, 250, 220, 255), 1)
    # o som da batida
    x, y = d.P(40, 18)
    t.anel(x, y, 3.4, (130, 115, 225, 220), de=10, ate=110); t.anel(x, y, 6, (130, 115, 225, 130), de=20, ate=100)
    return t

@reg('M26B')
def balanca_sem_fio():
    t = Tela(34, 34)
    ou = R['ouro']
    # balança de dois pratos: coluna, travessão inclinado, e os pratos flutuando soltos, sem corrente nenhuma
    t.ret(16, 7, 17, 27, ou[2]); t.linha(16, 7, 16, 27, ou[4])
    t.poli([(10, 28), (23, 28), (25, 31), (8, 31)], ou, luz=(-0.4, -0.9))
    t.poli([(3, 10), (30, 6), (30, 8), (3, 12)], ou, luz=(-0.3, -0.9))
    t.disco(16.5, 6, 2.6, ou); t.px(16, 5, (255, 255, 230, 255))
    # pratos: o da esquerda mais baixo (pesa mais), o da direita mais alto
    for (cx, cy) in ((6, 23), (28, 17)):
        t.poli([(cx - 5, cy), (cx + 5, cy), (cx + 3, cy + 3), (cx - 3, cy + 3)], ou, luz=(-0.4, -0.9))
        t.linha(cx - 5, cy, cx + 5, cy, ou[4])
    t.contorno()
    # onde seriam os fios, só o vazio cintilando
    for (x0, y0, x1, y1) in ((3, 13, 3, 21), (9, 13, 9, 21), (25, 9, 25, 15), (31, 9, 31, 15)):
        for k in range(0, y1 - y0, 3):
            t.px(x0, y0 + k, (130, 115, 225, 200 - k * 12))
    t.disco(6, 20.5, 1.6, [VAZIO[3], VAZIO[4]]); t.px(28, 15, (255, 255, 255, 255))
    return t

@reg('M26C')
def juri_de_porcelana():
    t = Tela(30, 36)
    po = PORC
    # busto de porcelana de um jurado: peruca de cachos, rosto liso sem boca, gola de toga, uma trinca
    for (cx, cy, r) in ((8, 9, 4), (8, 15, 3.6), (7, 20, 3), (22, 9, 4), (22, 15, 3.6), (23, 20, 3), (11, 5, 4), (15, 4, 4.2), (19, 5, 4)):
        t.disco(cx, cy, r, po)
    t.disco(15, 14, 6.6, po, ry=7.6)
    t.poli([(5, 26), (12, 22), (18, 22), (25, 26), (27, 34), (3, 34)], VAZIO, luz=(-0.6, -0.7))
    t.poli([(12, 22), (15, 28), (18, 22)], po)
    t.poli([(14, 28), (16, 28), (17, 33), (13, 33)], po, luz=(-0.5, -0.5))
    t.contorno()
    # olhos fechados em arco, bochechas pintadas, trinca dourada
    for x in (12, 18):
        t.px(x - 1, 14, VAZIO[1]); t.px(x, 15, VAZIO[1]); t.px(x + 1, 14, VAZIO[1])
    t.px(11, 17, (255, 170, 190, 255)); t.px(19, 17, (255, 170, 190, 255))
    t.poli_linha([(17, 7), (18, 10), (16, 12), (17, 14)], FIO[2])
    for (x, y) in ((6, 28), (24, 28), (9, 31), (21, 31)): t.px(x, y, VAZIO[4])
    return t

# ---------------------------------------------------------------- 27 A Tecelã Sem Rosto
@reg('M27A')
def agulha_da_tecela():
    d = Diag(50)
    pr = PRATA
    # agulha de costura do tamanho de uma lança: corpo fino e reto, o olho comprido junto do punho, o fio branco passado e solto
    d.forma([(1, 0), (6, -3), (14, -2.6), (50, -1.5), (63, 0), (50, 1.5), (14, 2.6), (6, 3)],
            lambda u, v, dd: pr[4] if v < -0.5 else pr[3] if v < 0.8 else pr[2])
    d.forma([(5, 0), (8, -1.2), (14, -1.0), (16, 0), (14, 1.0), (8, 1.2)], lambda u, v, dd: None)
    t = d.t
    for u in range(6, 16):
        for v in (-0.8, 0, 0.8):
            if 6.5 < u < 15 and abs(v) < 1:
                x, y = d.P(u, v); t.apaga(int(round(x)), int(round(y)))
    d.fim()
    # fio de porcelana-branca passando pelo olho e enrolando na agulha
    x, y = d.P(10, 0)
    t.poli_linha([(x, y), (x + 5, y + 6), (x + 3, y + 11), (x + 8, y + 14), (x + 6, y + 18)], (240, 240, 255, 255))
    for u in (20, 26, 32): d.linha(u, -2.6, u + 2.5, 2.6, (235, 235, 255, 255))
    t.brilho(*d.P(58, -3.5), (255, 255, 255, 255), 1); t.px(*d.P(44, 4), (235, 235, 255, 255))
    return t

@reg('M27B')
def mascara_de_porcelana():
    t = Tela(32, 36)
    po = PORC
    # máscara sem rosto: testa larga, maçãs, queixo fino; nem olhos nem boca, só a sombra de onde estariam; trinca remendada com ouro
    forma = [(9, 3), (23, 3), (28, 9), (28, 18), (24, 27), (16, 33), (8, 27), (4, 18), (4, 9)]
    t.poli(forma, po, luz=(-0.6, -0.7), bisel=5)
    # cavas rasas dos olhos e a aresta do nariz, tudo liso
    for cx in (11, 21):
        for (a, b) in ((-2, 0), (-1, 0), (0, 0), (1, 0), (2, 0), (-1, 1), (0, 1), (1, 1)): t.px(cx + a, 14 + b, po[1])
        for a in (-2, -1, 0, 1, 2): t.px(cx + a, 13, po[2])
    t.linha(16, 12, 16, 21, po[4]); t.linha(17, 14, 17, 21, po[1]); t.px(15, 22, po[1]); t.px(17, 22, po[1])
    t.contorno()
    t.poli_linha([(20, 2), (18, 8), (22, 12), (19, 18), (21, 24)], FIO[2]); t.poli_linha([(22, 12), (26, 13)], FIO[2]); t.px(18, 8, FIO[4]); t.px(19, 18, FIO[4])
    t.poli_linha([(3, 13), (1, 18), (2, 25), (0, 30)], VAZIO[3]); t.poli_linha([(29, 13), (31, 19), (29, 26), (31, 31)], VAZIO[3])
    t.px(3, 13, VAZIO[1]); t.px(29, 13, VAZIO[1])
    t.px(8, 7, (255, 255, 255, 255)); t.px(9, 6, (255, 255, 255, 255)); t.px(7, 9, (255, 255, 255, 255))
    return t

@reg('M27C')
def eco_dos_derrotados():
    t = Tela(34, 38)
    md = NOGUEIRA
    # pedaço de tapeçaria pendurado numa vareta: no pano escuro, três vultos de chefes bordados em fio claro, a barra desfiando
    t.poli([(6, 6), (28, 6), (28, 30), (6, 30)], VAZIO, luz=(-0.5, -0.8))
    for x in range(6, 29, 2):
        alto = 32 + (x * 7 % 5)
        t.linha(x, 30, x, alto, VAZIO[3] if x % 4 else VAZIO[4])
    t.ret(3, 3, 31, 5, md[3]); t.linha(3, 3, 31, 3, md[4]); t.disco(3, 4, 2, R['ouro']); t.disco(31, 4, 2, R['ouro'])
    t.contorno()
    eco = (235, 235, 255, 255); eco2 = (170, 170, 225, 255)
    # vulto 1: mariposa; vulto 2: coroa/rainha; vulto 3: serpente
    for (x, y) in ((10, 11), (10, 12), (8, 10), (9, 11), (12, 10), (11, 11), (8, 12), (12, 12)): t.px(x, y, eco)
    for (x, y) in ((16, 15), (17, 14), (18, 15), (19, 14), (20, 15), (16, 16), (17, 16), (18, 16), (19, 16), (20, 16), (17, 17), (18, 17), (19, 17), (18, 18), (17, 19), (18, 19), (19, 19), (16, 20), (20, 20)): t.px(x, y, eco)
    t.poli_linha([(9, 24), (12, 22), (15, 24), (18, 26), (22, 24), (25, 22)], eco); t.px(26, 21, eco); t.px(26, 22, eco2)
    t.borda = None
    for (x, y) in ((7, 8), (27, 8), (7, 28), (27, 28)): t.px(x, y, FIO[2])
    t.halo(17, 17, 9, (235, 235, 255), 0.0)
    return t

# ---------------------------------------------------------------- 28 O Primeiro Fio
@reg('M28A')
def fio_da_origem():
    d = Diag(52)
    ou = FIO
    # o punho é um carretel antigo; a lâmina é um só fio esticado, tão fino que é quase só luz
    d.forma([(1, -4), (3, -5), (5, -4), (5, 4), (3, 5), (1, 4)], lambda u, v, dd: ou[2] if v > 1 else ou[3])
    d.forma([(5, -2.6), (14, -2.6), (14, 2.6), (5, 2.6)], lambda u, v, dd: (ou[3] if int(u * 1.5) % 2 else ou[4]) if v < 0.6 else ou[1])
    d.forma([(14, -5.5), (16, -6.5), (18, -5.5), (18, 5.5), (16, 6.5), (14, 5.5)], lambda u, v, dd: ou[4] if v < -1.5 else ou[3] if v < 2 else ou[2])
    t = d.fim()
    a, b = d.P(18, 0), d.P(64, 0)
    for k in range(0, 100):
        f = k / 99
        x, y = a[0] + (b[0] - a[0]) * f, a[1] + (b[1] - a[1]) * f
        t.halo(x, y, 3.2, (255, 225, 150), 0.33)
    t.linha(a[0], a[1], b[0], b[1], (255, 250, 215, 255))
    t.linha(a[0] + 1, a[1], b[0], b[1] + 1, (255, 225, 140, 255))
    t.linha(a[0], a[1] - 1, b[0] - 1, b[1], (255, 255, 255, 255))
    for (u, tam) in ((30, 1), (44, 1), (60, 2)): t.brilho(*d.P(u, 0), (255, 255, 255, 255), tam)
    return t

@reg('M28B')
def o_no():
    d = Diag(48)
    ou = FIO
    d.haste(1, 28, 2.6, NOGUEIRA, faixas=[(5, ou[2]), (6, ou[1]), (15, ou[2]), (24, ou[2])])
    d.bola(1.4, 0, 2.2, ou)
    t = d.fim()
    x, y = d.P(39.5, 0)
    t.halo(x, y, 14, (255, 225, 150), 0.45)
    # nó sem ponta: três laçadas entrelaçadas (trifólio), passando por cima e por baixo
    f = Tela(48, 48)
    def trevo(fase, c, esp):
        ant = None
        for i in range(0, 241):
            a = i / 240 * 2 * math.pi
            r = 6.2 + 4.2 * math.cos(3 * a + fase)
            p = (x + math.cos(a) * r, y + math.sin(a) * r)
            if ant: f.linha(ant[0], ant[1], p[0], p[1], c, esp)
            ant = p
    trevo(0, ou[1], 3); trevo(0, ou[3], 1)
    f.anel(x, y, 4.4, ou[1], esp=3); f.anel(x, y, 4.4, ou[4], esp=1)
    f.contorno()
    t.cola(f)
    t.brilho(x, y, (255, 255, 255, 255), 2)
    for (a, b) in ((-11, -9), (12, -6), (9, 11)): t.px(x + a, y + b, (255, 250, 215, 255))
    return t

@reg('M28C')
def a_trama():
    t = Tela(32, 32)
    ou = FIO
    t.halo(16, 16, 15, (255, 225, 150), 0.35)
    # quadrado de pano tecido em losango: fios de urdidura e de trama passando por cima e por baixo, as franjas nas pontas
    f = Tela(32, 32)
    for y in range(32):
        for x in range(32):
            a, b = (x - 16) + (y - 16), (x - 16) - (y - 16)
            if abs(a) <= 13 and abs(b) <= 13:
                ia, ib = (a + 14) // 3, (b + 14) // 3
                cima = (ia + ib) % 2 == 0
                ma, mb = (a + 14) % 3, (b + 14) % 3
                if cima: tom = ou[4] if mb == 0 else ou[3] if mb == 1 else ou[2]
                else: tom = ou[3] if ma == 0 else ou[2] if ma == 1 else ou[1]
                f.px(x, y, tom)
    f.contorno()
    t.cola(f)
    for (x, y, dx, dy) in ((16, 1, 0, -1), (16, 30, 0, 1), (1, 16, -1, 0), (30, 16, 1, 0)):
        t.px(x + dx, y + dy, ou[3]); t.px(x + dx * 2, y + dy * 2, ou[2])
    t.brilho(11, 10, (255, 255, 255, 255), 1); t.px(22, 21, (255, 255, 255, 255))
    return t
