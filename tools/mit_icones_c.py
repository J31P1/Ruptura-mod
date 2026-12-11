# Ícones míticos dos chefes 15 a 21, desenhados um a um.
import math
from mit_base import *
from mit_icones_a import ruido, FERRUGEM, CERA, VERDETE, MARFIM
from mit_icones_b import PELE, PRATA, ESPELHO, FOGO

CORRUP = [cor('#150c24'), cor('#30184c'), cor('#583088'), cor('#8858c0'), cor('#c4a0f0')]
CARMIM = [cor('#2a060c'), cor('#6a0e18'), cor('#b01c28'), cor('#e8484a'), cor('#ffa89a')]
MALDITO = [cor('#1c4408'), cor('#4c9410'), cor('#a4e020'), cor('#e4ff70'), cor('#ffffe0')]
ICOR = [cor('#6a4a08'), cor('#c89810'), cor('#ffd828'), cor('#fff488'), cor('#ffffff')]
COGU = R['cogumelo']
PENA = [cor('#142448'), cor('#284c8c'), cor('#4c84cc'), cor('#8cc0f0'), cor('#dcf0ff')]
VID = R['vidro']
PEDRA = R['pedra']
AMB = R['ambar']
FANT = R['fantasma']
LATAO = [cor('#3a2408'), cor('#7a5414'), cor('#b88a28'), cor('#e8c050'), cor('#fff0a8')]

def arco_iris(k):
    cs = [(255, 90, 90), (255, 180, 70), (255, 240, 110), (120, 230, 130), (110, 200, 255), (170, 130, 255)]
    return cs[int(k) % len(cs)] + (255,)

# ---------------------------------------------------------------- 15 A Chaga Bifronte
@reg('M15A')
def lamina_das_duas_chagas():
    d = Diag(50)
    d.haste(1, 12, 3.0, R['osso'], faixas=[(4, CARMIM[2]), (7, CORRUP[2]), (10, CARMIM[2])])
    d.bola(1.4, 0, 2.3, R['osso'])
    # guarda: de um lado espinho roxo, do outro vértebra carmim
    d.forma([(12, -9), (15, -10), (17, -4), (17, 0), (12, 0)], lambda u, v, dd: CORRUP[4] if dd < 0.9 and v < -5 else CORRUP[3] if v < -4 else CORRUP[2])
    d.forma([(12, 0), (17, 0), (17, 4), (15, 10), (12, 9)], lambda u, v, dd: CARMIM[3] if v < 4 else CARMIM[2])
    # lâmina partida ao meio no comprimento: a metade de cima corrompida com chama verde, a de baixo carmim com icor
    def lam(u, v, dd):
        if abs(v) < 0.5: return cor('#0a0608')
        if v < 0:
            if dd < 1.0: return MALDITO[3] if int(u) % 3 else MALDITO[4]
            return CORRUP[3] if v < -2.4 else CORRUP[2]
        if dd < 1.0: return ICOR[2] if int(u) % 4 else ICOR[3]
        return CARMIM[3] if v < 2.2 else CARMIM[2]
    d.forma([(17, -5), (48, -5.5), (59, -0.4), (59, 0.4), (50, 5), (17, 5)], lam)
    # dentes da chaga no fio de baixo e labaredas no de cima
    for u in (24, 31, 38, 45): d.px(u, 6, ICOR[2]); d.px(u + 0.6, 7.2, ICOR[3])
    for u in (22, 28, 35, 42, 49): d.px(u, -6.6, MALDITO[2]); d.px(u + 1, -7.8, MALDITO[3])
    t = d.fim()
    t.brilho(*d.P(57, -4), (230, 255, 140, 255), 1); t.px(*d.P(47, 10), ICOR[3]); t.px(*d.P(46, 12), ICOR[2])
    return t

@reg('M15B')
def cetro_bifronte():
    d = Diag(48)
    d.haste(1, 31, 2.8, R['osso'], faixas=[(5, CARMIM[2]), (6, CARMIM[2]), (16, CORRUP[2]), (17, CORRUP[2]), (26, R['osso'][0])])
    d.bola(1.4, 0, 2.2, R['osso'])
    t = d.fim()
    # duas caras de costas uma para a outra: a roxa de olho verde, a vermelha de olho amarelo
    x, y = d.P(40, 0)
    f = Tela(48, 48)
    for yy in range(int(y - 9), int(y + 10)):
        for xx in range(int(x - 10), int(x + 11)):
            dx, dy = xx - x, yy - y
            if (dx / 9.5) ** 2 + (dy / 8.5) ** 2 > 1: continue
            ramp = CORRUP if dx < 0 else CARMIM
            l = (-dx * 0.5 - dy * 0.8) / 9
            f.px(xx, yy, ramp[3] if l > 0.35 else ramp[2] if l > -0.25 else ramp[1])
    # narizes de perfil e bocas
    f.poli([(x - 9, y - 1), (x - 12, y + 2), (x - 8, y + 3)], [CORRUP[3]]); f.poli([(x + 9, y - 1), (x + 12, y + 2), (x + 8, y + 3)], [CARMIM[2]])
    f.linha(x, y - 8, x, y + 8, cor('#0a0608'))
    f.linha(x - 7, y + 5, x - 3, y + 5, CORRUP[0]); f.linha(x + 3, y + 5, x + 7, y + 5, CARMIM[0])
    # chifres
    f.poli([(x - 6, y - 7), (x - 9, y - 12), (x - 3, y - 8)], R['osso']); f.poli([(x + 6, y - 7), (x + 9, y - 12), (x + 3, y - 8)], R['osso'])
    f.contorno()
    t.cola(f)
    t.halo(x - 4, y - 2, 3, (170, 255, 60), 0.7); t.px(x - 4, y - 2, MALDITO[3]); t.px(x - 5, y - 2, MALDITO[2])
    t.halo(x + 4, y - 2, 3, (255, 220, 50), 0.7); t.px(x + 4, y - 2, ICOR[3]); t.px(x + 5, y - 2, ICOR[2])
    return t

@reg('M15C')
def costura_malfeita():
    t = Tela(32, 32)
    # retalho de duas peles costuradas tortas, o fio grosso, um ponto arrebentado
    t.poli([(4, 6), (17, 3), (15, 12), (18, 20), (14, 29), (5, 26), (2, 15)], CORRUP, luz=(-0.6, -0.7), bisel=4)
    t.poli([(17, 3), (28, 7), (30, 18), (26, 27), (14, 29), (18, 20), (15, 12)], CARMIM, luz=(-0.6, -0.7), bisel=4)
    t.contorno()
    fio = R['osso'][3]
    for k, (x, y) in enumerate(((16, 5), (15, 9), (16, 13), (17, 17), (17, 21), (15, 25))):
        t.linha(x - 3, y - 1 + (k % 2), x + 3, y + 1 - (k % 2), fio)
        t.px(x - 3, y - 1 + (k % 2), R['osso'][1]); t.px(x + 3, y + 1 - (k % 2), R['osso'][1])
    t.poli_linha([(15, 27), (17, 30), (20, 31)], fio)        # ponta solta
    # olho em cada pele
    t.px(9, 14, MALDITO[3]); t.px(9, 15, MALDITO[1]); t.px(23, 15, ICOR[3]); t.px(23, 16, ICOR[1])
    t.px(8, 20, CORRUP[0]); t.px(10, 21, CORRUP[0]); t.px(24, 22, CARMIM[0])
    return t

# ---------------------------------------------------------------- 16 Rainha Micélia
@reg('M16A')
def esporo_mae():
    d = Diag(48)
    tl = [cor('#1c1c30'), cor('#3c3c58'), cor('#646488'), cor('#9494b4'), cor('#d0d0e4')]
    d.haste(1, 32, 2.8, tl, faixas=[(6, COGU[3]), (14, COGU[2]), (24, COGU[3])])
    # fios de micélio subindo pelo cabo
    for u in range(4, 30, 3): d.px(u, 1.8 if (u // 3) % 2 else -1.8, COGU[4])
    t = d.fim()
    x, y = d.P(40, 0)
    t.halo(x, y, 13, (110, 200, 255), 0.4)
    f = Tela(48, 48)
    # chapéu grande de cogumelo com as lamelas por baixo, e a vagem de esporos no centro
    f.disco(x, y - 2, 10, COGU, ry=6.5)
    f.poli([(x - 9, y), (x + 9, y), (x + 5, y + 3), (x - 5, y + 3)], [COGU[1]])
    for k in range(-4, 5, 2): f.linha(x + k * 1.9, y, x + k * 1.1, y + 3, COGU[4])
    f.ret(x - 2, y + 3, x + 2, y + 6, tl[3])
    for (a, b, r) in ((-5, -4, 1.6), (2, -5, 2.0), (6, -2, 1.3), (-1, -1, 1.2)): f.disco(x + a, y + b, r, [COGU[3], COGU[4], cor('#ffffff')])
    f.contorno()
    t.cola(f)
    for (a, b) in ((-12, -8), (10, -10), (13, 2), (-9, 7), (3, -13)): t.px(x + a, y + b, (200, 240, 255, 255))
    return t

@reg('M16B')
def sopro_de_micelio():
    t = Tela(32, 34)
    cp = [cor('#0c1430'), cor('#1c2c5c'), cor('#30488c'), cor('#4c6cb8'), cor('#7c9cdc')]
    t.poli([(4, 10), (24, 8), (26, 30), (6, 32)], cp, luz=(-0.6, -0.7))
    t.poli([(24, 8), (27, 10), (28, 31), (26, 30)], R['osso'])
    t.linha(7, 33, 27, 31, R['osso'][2]); t.linha(4, 10, 6, 32, cp[4])
    # micélio tomando a capa
    for pts in ([(6, 30), (10, 25), (9, 20), (13, 16)], [(10, 25), (15, 26), (19, 23)], [(24, 28), (21, 24), (23, 19)], [(13, 16), (17, 15), (20, 11)]):
        t.poli_linha(pts, (200, 235, 255, 255))
    t.contorno()
    # cogumelos crescendo da capa e a baforada
    for (x, y, r) in ((13, 13, 4.2), (20, 9, 3.2), (8, 17, 2.4)):
        t.ret(x - 0.5, y, x + 0.5, y + 3, (220, 235, 255, 255))
        t.disco(x, y - 1, r, COGU, ry=r * 0.62)
        t.linha(x - r + 1, y + 1, x + r - 1, y + 1, COGU[0])
    t.halo(22, 4, 7, (120, 210, 255), 0.4, ry=4)
    for (x, y) in ((24, 3), (27, 5), (21, 2), (29, 2), (26, 0)): t.px(x, y, (220, 245, 255, 255))
    return t

@reg('M16C')
def coroa_de_memorias():
    t = Tela(34, 30)
    tl = [cor('#1c1c30'), cor('#3c3c58'), cor('#646488'), cor('#9494b4'), cor('#d0d0e4')]
    # aro de raízes entrelaçadas, e no lugar das pontas, cinco cogumelos de tamanhos diferentes
    t.poli([(4, 18), (30, 18), (31, 26), (3, 26)], tl, luz=(-0.4, -0.9))
    for x in range(4, 31):
        t.px(x, 20 + (1 if (x // 2) % 2 else 0), tl[4]); t.px(x, 24 - (1 if (x // 3) % 2 else 0), tl[1])
    for (x, r, h, lum) in ((6, 3.4, 5, 0), (11.5, 2.6, 8, 1), (17, 4.4, 10, 0), (22.5, 2.6, 7, 1), (28, 3.4, 5, 0)):
        t.ret(x - 0.6, 18 - h, x + 0.6, 18, (215, 230, 250, 255))
        t.disco(x, 18 - h - 1, r, COGU, ry=r * 0.66)
        t.linha(x - r + 1, 18 - h + 1, x + r - 1, 18 - h + 1, COGU[0])
        if lum: t.px(x, 18 - h - 2, (255, 255, 255, 255))
    t.contorno()
    t.halo(17, 6, 6, (120, 210, 255), 0.45)
    # as memórias: pontinhos de luz subindo
    for (x, y) in ((8, 6), (14, 2), (24, 4), (29, 8), (3, 10)): t.px(x, y, (210, 240, 255, 255))
    for (x, y) in ((10, 22), (17, 22), (24, 22)): t.px(x, y, COGU[4])
    return t

# ---------------------------------------------------------------- 17 Arauto da Cicatriz
@reg('M17A')
def pena_da_cicatriz():
    t = Tela(30, 50)
    # arco de duas grandes penas de voo; no punho, a cicatriz do céu: uma fenda estrelada
    for sn in (-1, 1):
        raque = [(13, 25 + 3 * sn), (17, 25 + 10 * sn), (15, 25 + 18 * sn), (8, 25 + 23 * sn)]
        t.poli([(12, 25 + 3 * sn), (20, 25 + 7 * sn), (22, 25 + 14 * sn), (17, 25 + 21 * sn), (8, 25 + 24 * sn), (12, 25 + 17 * sn), (13, 25 + 10 * sn)], PENA, luz=(-0.8, -0.3))
        t.poli_linha(raque, PENA[4])
        for k in range(5):
            y = 25 + (6 + k * 3.4) * sn
            t.linha(15 - k * 0.6, y, 20 - k * 0.5, y + 2 * sn, PENA[1])
    t.linha(6, 2, 6, 48, (230, 240, 255, 255))
    t.ret(11, 22, 14, 28, [cor('#1c1c30')][0]); t.linha(11, 22, 11, 28, cor('#646488'))
    t.contorno()
    t.halo(13, 25, 5, (150, 200, 255), 0.6)
    t.poli_linha([(12, 21), (14, 24), (12, 26), (14, 29)], (255, 255, 255, 255))
    t.brilho(21, 9, (220, 240, 255, 255), 1); t.px(23, 40, (220, 240, 255, 255)); t.px(19, 3, (255, 255, 255, 255))
    return t

@reg('M17B')
def canto_para_o_outro_lado():
    d = Diag(48)
    ou = R['ouro']
    # trombeta de arauto: tubo longo, campana aberta na ponta, e a flâmula rasgada pendurada
    d.haste(3, 34, 2.4, ou, faixas=[(10, ou[1]), (22, ou[1])])
    d.forma([(0, -2.2), (3, -1.4), (3, 1.4), (0, 2.2)], lambda u, v, dd: ou[3] if v < 0 else ou[2])
    d.forma([(33, -2), (42, -4.5), (50, -10), (52, -8), (52, 8), (50, 10), (42, 4.5), (33, 2)],
            lambda u, v, dd: ou[4] if v < -3 else ou[3] if v < 2 else ou[2])
    d.forma([(50, -9), (53, -8), (53, 8), (50, 9)], lambda u, v, dd: cor('#4a2a10') if abs(v) < 6.5 else ou[4])
    t = d.fim()
    # flâmula azul com a estrela da cicatriz
    x, y = d.P(15, 1.5)
    x, y = int(x), int(y)
    t.poli([(x, y), (x + 9, y - 9), (x + 10, y + 3), (x + 7, y + 1), (x + 6, y + 7), (x + 3, y + 4), (x + 1, y + 9)], PENA, luz=(-0.5, -0.8))
    t.brilho(x + 6, y - 1, (255, 255, 255, 255), 1)
    # notas saindo e sumindo
    x, y = d.P(56, 0)
    for k, (a, b) in enumerate(((1, -1), (3, -4), (0, -5))):
        t.px(x + a, y + b, (150, 210, 255, 255 - k * 70))
    t.anel(x - 2, y + 2, 5, (150, 210, 255, 170), de=280, ate=350)
    return t

@reg('M17C')
def garra_do_arauto():
    t = Tela(32, 34)
    es = [cor('#1c1a24'), cor('#3a3644'), cor('#5c566a'), cor('#888296'), cor('#bcb6c8')]
    # pata de ave de rapina: tarso emplumado em cima, três dedos fechados segurando uma estrela
    t.poli([(11, 1), (21, 1), (20, 9), (12, 9)], PENA, luz=(-0.6, -0.6))
    for x in (12, 15, 18): t.poli([(x, 8), (x + 3, 8), (x + 1.5, 12)], PENA)
    t.poli([(13, 9), (19, 9), (20, 15), (12, 15)], es, luz=(-0.7, -0.4))
    for y in (11, 13): t.linha(13, y, 19, y, es[1])
    # dedos e unhas
    for (pts, un) in (([(12, 14), (6, 19), (5, 25), (8, 27)], (10, 30)), ([(16, 15), (16, 21), (16, 26)], (16, 31)), ([(20, 14), (26, 19), (27, 25), (24, 27)], (22, 30))):
        t.poli_linha(pts, es[3], 3); t.poli_linha([(p[0] + 1, p[1] + 1) for p in pts], es[1], 1)
        t.linha(pts[-1][0], pts[-1][1], un[0], un[1], cor('#0c0a12'), 2)
    t.poli([(14, 5), (10, 8), (7, 5)], PENA)        # esporão de trás
    t.contorno()
    t.halo(16, 22, 6.5, (150, 210, 255), 0.75)
    t.brilho(16, 22, (255, 255, 255, 255), 3)
    t.px(15, 21, (255, 255, 255, 255)); t.px(17, 23, (255, 255, 255, 255)); t.px(17, 21, (220, 240, 255, 255)); t.px(15, 23, (220, 240, 255, 255))
    return t

# ---------------------------------------------------------------- 18 O Eclipse Vivo
@reg('M18A')
def coroa_do_sol_negro():
    d = Diag(48)
    es = [cor('#0c0a10'), cor('#221c2a'), cor('#3c3446'), cor('#5c5266'), cor('#8a7e92')]
    d.haste(1, 30, 2.8, es, faixas=[(5, R['brasa'][3]), (6, R['brasa'][2]), (18, R['brasa'][3]), (26, R['ouro'][3])])
    d.bola(1.4, 0, 2.2, R['brasa'])
    t = d.fim()
    x, y = d.P(40, 0)
    # o disco negro com a coroa de fogo em volta: raios de comprimentos alternados
    t.halo(x, y, 14, (255, 110, 50), 0.5)
    for k in range(16):
        a = math.radians(k * 22.5 + 8)
        r1 = 11.5 if k % 2 == 0 else 9
        t.linha(x + math.cos(a) * 6, y + math.sin(a) * 6, x + math.cos(a) * r1, y + math.sin(a) * r1, R['brasa'][3] if k % 2 else R['fogo'][3])
    t.anel(x, y, 7.4, R['fogo'][3], esp=2); t.anel(x, y, 8.2, R['fogo'][2])
    t.disco(x, y, 6.4, [cor('#050308'), cor('#0e0a14'), cor('#1c1626')])
    t.anel(x, y, 6.6, (255, 245, 200, 255), de=200, ate=290)
    return t

@reg('M18B')
def devora_luz():
    d = Diag(46)
    es = [cor('#0c0a10'), cor('#221c2a'), cor('#3c3446'), cor('#5c5266'), cor('#8a7e92')]
    d.haste(1, 27, 2.6, es, faixas=[(5, R['brasa'][2]), (12, es[4]), (22, R['brasa'][2])])
    t = d.fim()
    x, y = d.P(37, 0)
    # boca em crescente fechando sobre uma luz: metade já foi comida
    t.halo(x + 2, y - 2, 12, (255, 130, 60), 0.4)
    for yy in range(int(y - 11), int(y + 12)):
        for xx in range(int(x - 11), int(x + 12)):
            r = math.hypot(xx - x, yy - y)
            r2 = math.hypot(xx - (x + 4), yy - (y - 4))
            if r <= 10 and r2 > 7:
                l = (-(xx - x) * 0.6 - (yy - y) * 0.7) / 10
                t.px(xx, yy, es[3] if l > 0.3 else es[2] if l > -0.3 else es[1])
            elif r <= 10.9 and r2 > 6.2 and t.pega(xx, yy)[3] < 200: t.px(xx, yy, cor('#040306'))
    # dentes de brasa na borda de dentro
    for a in (150, 185, 220, 255, 290, 110):
        ar = math.radians(a - 45)
        t.px(x + 4 + math.cos(ar) * 6.4, y - 4 + math.sin(ar) * 6.4, R['fogo'][3])
    t.disco(x + 4, y - 4, 3.4, [cor('#ffc23a'), cor('#fff8c0'), cor('#ffffff')])
    t.px(x + 9, y - 9, (255, 255, 255, 255)); t.px(x + 11, y - 6, (255, 220, 150, 255))
    return t

@reg('M18C')
def lamina_da_penumbra():
    t = Tela(38, 38)
    es = [cor('#0c0a10'), cor('#221c2a'), cor('#3c3446'), cor('#5c5266'), cor('#8a7e92')]
    br = R['brasa']
    # glaive de arremesso: três lâminas em foice saindo de um anel; cada lâmina metade sombra, metade brasa
    for k in range(3):
        a0 = math.radians(k * 120 - 90)
        pts, pts2 = [], []
        for i in range(9):
            f = i / 8
            a = a0 + f * 1.25
            r = 5 + f * 12.5
            larg = 3.6 * math.sin(min(1, f * 1.15) * math.pi) + 0.4
            pts.append((19 + math.cos(a) * (r + larg * 0.5), 19 + math.sin(a) * (r + larg * 0.5)))
            pts2.append((19 + math.cos(a - 0.22) * (r - larg * 0.7), 19 + math.sin(a - 0.22) * (r - larg * 0.7)))
        t.poli(pts + pts2[::-1], es, luz=(-0.6, -0.7))
        t.poli_linha(pts, br[3]); t.poli_linha(pts[5:], br[4])
    t.disco(19, 19, 5.4, es); t.anel(19, 19, 5.2, br[2]); t.disco(19, 19, 2.2, [cor('#050308')]); t.px(18, 18, br[4])
    t.contorno(cor('#040306'))
    t.px(33, 9, br[4]); t.px(6, 12, br[3]); t.px(20, 35, br[3])
    return t

# ---------------------------------------------------------------- 19 A Serpente de Vidro
@reg('M19A')
def prisma_vivo():
    d = Diag(48)
    d.haste(1, 30, 2.6, PRATA, faixas=[(5, VID[2]), (10, PRATA[0]), (24, VID[2])])
    d.bola(1.4, 0, 2.2, VID)
    # a serpente de prata enrolada segurando o prisma
    for u in range(8, 30, 4): d.linha(u, -2, u + 2, 2, PRATA[4])
    t = d.fim()
    x, y = d.P(39, 0)
    # prisma triangular e o feixe branco entrando, saindo em leque de cores
    t.linha(x - 13, y - 4, x - 5, y, (255, 255, 255, 255))
    for k in range(6):
        t.linha(x + 3, y - 1, x + 12, y - 9 + k * 2.2, arco_iris(k))
    f = Tela(48, 48)
    f.poli([(x, y - 9), (x + 8, y + 6), (x - 8, y + 6)], VID, luz=(-0.7, -0.6), bisel=3)
    f.linha(x, y - 8, x - 2, y + 5, VID[4]); f.linha(x, y - 8, x + 3, y + 5, VID[1])
    f.contorno()
    t.cola(f)
    t.px(x - 3, y - 2, (255, 255, 255, 255)); t.brilho(x - 1, y - 11, (255, 255, 255, 255), 1)
    return t

@reg('M19B')
def presa_refrataria():
    d = Diag(50)
    d.haste(1, 12, 2.8, PRATA, faixas=[(4, VID[1]), (7, VID[1]), (10, VID[1])])
    d.bola(1.4, 0, 2.2, VID)
    # guarda: cabeça de serpente mordendo a lâmina
    d.forma([(11, -6), (17, -7), (20, -3), (20, 3), (17, 7), (11, 6)], lambda u, v, dd: PRATA[4] if v < -3 else PRATA[3] if v < 2 else PRATA[2])
    d.px(15, -4, (120, 255, 220, 255)); d.px(15, 4, (60, 160, 140, 255))
    # sabre curvo de vidro: transparente no miolo, o fio decompondo a luz
    def lam(u, v, dd):
        if v < 0 and dd < 1.1: return arco_iris((u - 18) / 7)
        if dd < 1.0: return VID[2]
        return (VID[4][0], VID[4][1], VID[4][2], 235) if v < 0 else (VID[3][0], VID[3][1], VID[3][2], 215)
    d.forma([(19, -3.6), (34, -5.6), (48, -5), (58, -1), (61.5, 4), (55, 3.4), (46, 1.6), (34, 2.2), (19, 3.6)], lam)
    d.linha(24, 0, 44, -1.2, (255, 255, 255, 255))
    t = d.fim()
    t.brilho(*d.P(52, -6.5), (255, 255, 255, 255), 1); t.px(*d.P(60, 7), (200, 250, 255, 255))
    return t

@reg('M19C')
def escama_de_cristal():
    t = Tela(32, 32)
    # escama grande em gota facetada; cada faceta pega uma cor
    c = (16, 16)
    borda = [(16, 2), (24, 6), (28, 15), (24, 25), (16, 30), (8, 25), (4, 15), (8, 6)]
    for i in range(8):
        a, b = borda[i], borda[(i + 1) % 8]
        tom = [VID[4], VID[3], VID[2], VID[1], VID[1], VID[2], VID[3], VID[4]][i]
        t.poli([c, a, b], [tom])
    miolo = [(16, 8), (21, 12), (21, 20), (16, 24), (11, 20), (11, 12)]
    t.poli(miolo, VID, luz=(-0.6, -0.7))
    for i in range(8): t.linha(c[0], c[1], borda[i][0], borda[i][1], VID[2] if i % 2 else VID[4])
    t.poli(miolo, VID, luz=(-0.6, -0.7))
    t.contorno()
    for k, (x, y) in enumerate(((10, 9), (22, 9), (25, 16), (21, 24), (11, 24), (7, 16))): t.px(x, y, arco_iris(k))
    t.brilho(13, 11, (255, 255, 255, 255), 1); t.px(19, 21, (255, 255, 255, 255))
    return t

# ---------------------------------------------------------------- 20 Colosso Petrificado
@reg('M20A')
def punho_do_colosso():
    d = Diag(50)
    d.haste(1, 30, 3.6, PEDRA, faixas=[(6, AMB[3]), (7, AMB[2]), (16, PEDRA[0]), (24, AMB[3])])
    d.bola(1.5, 0, 2.6, PEDRA)
    t = d.fim()
    # o punho fechado de pedra, em pé: quatro dedos dobrados, o polegar por cima, runa acesa nas costas da mão
    x, y = d.P(41, 0)
    x, y = int(x), int(y)
    f = Tela(50, 50)
    f.poli([(x - 10, y - 6), (x + 8, y - 8), (x + 11, y - 2), (x + 10, y + 8), (x - 6, y + 10), (x - 11, y + 4)], PEDRA, luz=(-0.6, -0.7), bisel=4)
    for k in range(4):
        xx = x - 9 + k * 5
        f.poli([(xx, y - 11 + k * 0.4), (xx + 4.4, y - 11.6 + k * 0.4), (xx + 4.6, y - 5), (xx + 0.2, y - 4.4)], PEDRA, luz=(-0.5, -0.8))
        f.linha(xx, y - 4, xx + 4, y - 5, PEDRA[0])
    f.poli([(x - 12, y - 2), (x - 3, y - 3), (x - 2, y + 2), (x - 11, y + 3)], PEDRA, luz=(-0.4, -0.9))     # polegar
    f.poli_linha([(x + 6, y + 9), (x + 4, y + 5), (x + 7, y + 2)], PEDRA[0])                              # trinca
    f.contorno()
    t.cola(f)
    t.halo(x + 3, y + 3, 5, (255, 190, 80), 0.6)
    for (a, b) in ((2, 0), (2, 1), (2, 2), (2, 3), (2, 4), (2, 5), (3, 1), (4, 2), (3, 3), (4, 4), (1, 5), (0, 6)):
        t.px(x + a, y + b, AMB[3] if (a + b) % 2 else AMB[4])
    return t

@reg('M20B')
def runa_do_peso():
    t = Tela(32, 34)
    # laje de pedra pendurada numa corrente; a runa de âmbar afunda a própria pedra
    t.poli([(7, 10), (24, 9), (27, 14), (26, 29), (21, 32), (9, 31), (5, 27), (5, 15)], PEDRA, luz=(-0.6, -0.7), bisel=4)
    t.poli_linha([(20, 10), (22, 14), (21, 18)], PEDRA[0]); t.poli_linha([(8, 26), (11, 28)], PEDRA[0])
    t.contorno()
    for k, (x, y) in enumerate(((16, 8), (16, 5), (16, 2))):
        t.anel(x, y, 2.2, R['ferro'][3] if k % 2 == 0 else R['ferro'][2], ry=2.2 if k % 2 == 0 else 1.4)
    t.halo(16, 21, 8, (255, 190, 80), 0.5)
    # runa: seta para baixo com dois travessões
    for (x, y) in ((16, 14), (16, 15), (16, 16), (16, 17), (16, 18), (16, 19), (16, 20), (16, 21), (16, 22), (16, 23), (16, 24), (16, 25), (16, 26),
                   (12, 22), (13, 23), (14, 24), (15, 25), (20, 22), (19, 23), (18, 24), (17, 25),
                   (12, 16), (13, 16), (14, 16), (18, 16), (19, 16), (20, 16), (13, 19), (14, 19), (18, 19), (19, 19)):
        t.px(x, y, AMB[4] if y < 20 else AMB[3])
    return t

@reg('M20C')
def lasca_runica():
    t = Tela(50, 28)
    # besta de pedra: coronha de tronco petrificado, canhão de laje com runas, uma lasca de âmbar carregada
    md = R['madeira']
    t.poli([(1, 13), (9, 11), (13, 14), (13, 19), (9, 24), (3, 25), (2, 19)], md, luz=(-0.4, -0.9))
    t.poli([(14, 19), (18, 19), (17, 25), (14, 26)], md)
    t.poli([(11, 9), (40, 8), (43, 11), (43, 17), (40, 20), (12, 20)], PEDRA, luz=(-0.4, -0.9), bisel=3)
    t.linha(12, 14, 42, 13, PEDRA[0])
    t.poli([(40, 6), (45, 9), (45, 19), (40, 22), (42, 14)], PEDRA, luz=(-0.6, -0.6))
    t.poli([(20, 20), (25, 20), (24, 23), (21, 23)], [R['ferro'][1]])
    t.contorno()
    # runas acesas e a lasca na boca
    for (x, y) in ((17, 11), (17, 12), (18, 10), (22, 10), (22, 11), (22, 12), (23, 11), (27, 10), (28, 11), (27, 12), (32, 10), (32, 12), (33, 11), (37, 10), (37, 11), (37, 12)):
        t.px(x, y, AMB[3])
    t.halo(47, 14, 5, (255, 190, 80), 0.6)
    t.poli([(44, 12), (49, 14), (44, 16)], AMB, luz=(-0.4, -0.9))
    return t

# ---------------------------------------------------------------- 21 O Almirante Afogado
@reg('M21A')
def bordada_fantasma():
    t = Tela(52, 30)
    fe = R['ferro']
    md = R['madeira']
    # canhão de convés carregado no braço: carreta de madeira podre, cano de bronze esverdeado, boca com fogo-fátuo
    t.poli([(3, 16), (22, 15), (26, 19), (24, 25), (6, 26), (2, 22)], md, luz=(-0.4, -0.9))
    t.disco(8, 25, 3.4, md); t.disco(20, 25, 3.4, md); t.px(8, 25, fe[3]); t.px(20, 25, fe[3])
    t.poli([(12, 19), (16, 19), (15, 24), (12, 24)], md)
    def cano(x):
        return 6.2 - (x - 6) * 0.045
    for x in range(6, 46):
        h = cano(x)
        for y in range(int(13 - h), int(13 + h) + 1):
            k = (y - 13) / h
            tom = R['bronze'][4] if k < -0.6 else R['bronze'][3] if k < -0.1 else R['bronze'][2] if k < 0.55 else R['bronze'][1]
            if ruido(x / 2.5, y / 2.5, 21) > 0.74: tom = VERDETE[3] if k < 0.2 else VERDETE[2]
            t.px(x, y, tom)
    for x in (11, 12, 26, 27, 41, 42):
        h = cano(x) + 1
        t.linha(x, 13 - h, x, 13 + h, R['bronze'][1] if x % 2 else R['bronze'][3])
    t.disco(5, 13, 3.0, R['bronze'])
    t.ret(45, 7, 47, 19, R['bronze'][2]); t.linha(45, 7, 45, 19, R['bronze'][4]); t.ret(47, 9, 47, 17, cor('#0c1c18'))
    for (x, y) in ((18, 18), (33, 17), (30, 8)): t.disco(x, y, 1.3, MARFIM)
    t.contorno()
    t.halo(49, 13, 6, (110, 255, 190), 0.6)
    chama(t, 49, 16, 7, 4, [FANT[1], FANT[2], FANT[3], FANT[4], cor('#ffffff')])
    t.poli_linha([(14, 6), (13, 3), (15, 1)], md[3]); t.px(15, 0, (110, 255, 190, 255))
    return t

@reg('M21B')
def sabre_da_abordagem():
    d = Diag(50)
    ac = R['aco']
    d.haste(1, 11, 2.8, R['couro'], faixas=[(4, R['ouro'][2]), (8, R['ouro'][2])])
    d.bola(1.4, 0, 2.2, R['ouro'])
    # copo de latão em meia-lua protegendo a mão
    t = d.t
    d.linha(2, 2, 4, 6.5, R['ouro'][3], 2); d.linha(4, 6.5, 9, 8, R['ouro'][3], 2); d.linha(9, 8, 12, 5.5, R['ouro'][2], 2)
    d.forma([(11, -5), (14, -5.5), (15, 0), (14, 6), (11, 5.5)], lambda u, v, dd: R['ouro'][4] if v < -1 else R['ouro'][3] if v < 3 else R['ouro'][2])
    # sabre de abordagem: largo, curvo, dorso reto e a barriga do fio brilhando em verde-fantasma
    def lam(u, v, dd):
        if v > 0 and dd < 1.2: return FANT[4] if dd < 0.6 else FANT[3]
        if v < -2.6: return ac[3]
        return ac[4] if v < -1.2 else ac[2]
    d.forma([(15, -4), (40, -5), (54, -4.4), (61, -1), (57, 3.6), (48, 6.4), (36, 6.6), (15, 4)], lam)
    d.linha(18, -1.4, 46, -1.8, ac[1])
    # alga presa e entalhes
    for u in (26, 34): d.px(u, -5.6, ac[0])
    t = d.fim()
    x, y = d.P(22, 6)
    t.poli_linha([(x, y), (x + 1, y + 3), (x - 1, y + 6), (x + 1, y + 9)], (60, 150, 90, 255))
    t.px(x + 2, y + 4, (100, 200, 120, 255))
    t.brilho(*d.P(55, 6.5), (200, 255, 230, 255), 1)
    return t

@reg('M21C')
def diario_de_bordo():
    t = Tela(32, 34)
    cp = [cor('#0c2420'), cor('#1c4840'), cor('#2c6c5c'), cor('#48947c'), cor('#74bca0')]
    # diário encharcado: capa de couro verde-mar inchada, âncora de latão, páginas onduladas, craca no canto
    t.poli([(4, 8), (24, 6), (26, 30), (6, 32)], cp, luz=(-0.6, -0.7))
    for k in range(3):
        t.poli_linha([(24 + k, 7 + k), (25 + k, 14), (24 + k, 21), (26 + k, 29 + min(k, 1))], R['osso'][3 - k])
    t.linha(6, 32, 26, 30, cp[0]); t.linha(7, 33, 28, 31, R['osso'][2])
    t.linha(4, 8, 6, 32, cp[4])
    # âncora
    la = LATAO
    t.linha(15, 12, 15, 25, la[3]); t.linha(12, 15, 18, 15, la[3]); t.anel(15, 11, 1.8, la[4])
    t.anel(15, 21, 5, la[3], de=20, ate=160); t.px(10, 22, la[4]); t.px(20, 22, la[4]); t.px(10, 21, la[3]); t.px(20, 21, la[3])
    for (x, y) in ((6, 10), (22, 8), (8, 29), (23, 27)): t.px(x, y, la[2])
    t.disco(7, 28, 1.8, MARFIM)
    t.contorno()
    # gota e brilho fantasma
    t.halo(22, 5, 6, (110, 255, 190), 0.45)
    for (x, y) in ((23, 3), (20, 2), (26, 5)): t.px(x, y, (190, 255, 225, 255))
    t.px(12, 33, (120, 200, 230, 220))
    return t
