# Ícones das espadas mágicas (0.7.1), desenhados em código, pixel a pixel: a lâmina vai do pomo (embaixo, à esquerda)
# até a ponta (em cima, à direita), como as espadas do jogo. Cada pixel ganha coordenadas ao longo da espada (u) e de
# través (v); cada espada tem o próprio perfil de lâmina, guarda, pomo e cores. Depois vem o contorno escuro e os brilhos.
# Uso: python3 espadas_icones.py <pasta de saída>
import sys, math, colorsys
from PIL import Image

W = 46
P0 = (4.5, 41.5)   # pomo
P1 = (41.5, 4.5)   # ponta
DX, DY = P1[0] - P0[0], P1[1] - P0[1]
L = math.hypot(DX, DY)
UX, UY = DX / L, DY / L          # ao longo
VX, VY = -UY, UX                 # de través (v > 0 = lado de baixo/direita, a "sombra")
U_GUARDA = 0.27                  # onde a guarda fica (fração do comprimento)

def mix(a, b, k): return tuple(int(round(a[i] + (b[i] - a[i]) * max(0, min(1, k)))) for i in range(3))
def claro(c, k): return mix(c, (255, 255, 255), k)
def escuro(c, k): return mix(c, (14, 10, 22), k)

def coords(x, y):
    px, py = x + 0.5 - P0[0], y + 0.5 - P0[1]
    return (px * UX + py * UY) / L, px * VX + py * VY   # u em 0..1, v em pixels

def ponta(t, inicio=0.78, hw=3.0):
    """meia-largura de uma lâmina reta que afina para a ponta a partir de 'inicio' (t = 0..1 da lâmina)"""
    if t < inicio: return hw
    return hw * max(0.0, (1 - t) / (1 - inicio)) ** 0.9

# ---------- peças comuns ----------
def cabo(u, v, cor_cabo, cor_faixa, faixas=3):
    """cabo de couro enrolado entre o pomo e a guarda"""
    a, b = 0.085, U_GUARDA - 0.02
    if a <= u <= b and abs(v) <= 1.6:
        k = (u - a) / (b - a)
        enrolado = (int(k * faixas * 2 + v * 0.35) % 2) == 0
        c = cor_cabo if enrolado else escuro(cor_cabo, 0.3)
        if v < -0.6: c = claro(c, 0.25)
        if v > 0.8: c = escuro(c, 0.25)
        return c
    return None

def pomo_gema(u, v, metal, gema):
    d = math.hypot((u - 0.045) * L, v)
    if d <= 2.6:
        if d <= 1.4: return claro(gema, 0.5) if (u * L - 0.045 * L) + v < -0.4 else gema
        return claro(metal, 0.3) if v < 0 else escuro(metal, 0.25)
    return None

def guarda_reta(u, v, metal, largura=7.5, espessura=1.6, ponta_cor=None):
    du = (u - U_GUARDA) * L
    if abs(du) <= espessura and abs(v) <= largura:
        c = metal
        if du < -0.3: c = claro(metal, 0.35)
        if du > 0.6: c = escuro(metal, 0.3)
        if ponta_cor and abs(v) > largura - 1.6: c = ponta_cor
        return c
    return None

def lamina_basica(t, v, hw, base, luz, sombra, gume, sulco=None, sulco_larg=0.7):
    """lâmina com bisel: lado de cima mais claro, gume fino nas bordas, sulco no meio"""
    if hw <= 0.15 or abs(v) > hw: return None
    r = v / hw
    if abs(v) > hw - 0.9: return gume if r < 0 else mix(gume, sombra, 0.45)
    if sulco is not None and abs(v) <= sulco_larg and t < 0.86: return sulco
    return luz if r < -0.05 else (base if r < 0.35 else sombra)

# ---------- as oito espadas ----------
def es01(u, v):   # Aurora de Quartzo: lâmina de cristal facetada, guarda de lascas, gema no pomo
    cor = (255, 150, 210)
    t = (u - U_GUARDA) / (1 - U_GUARDA)
    if u > U_GUARDA + 0.02:
        hw = ponta(t, 0.72, 3.4)
        if abs(v) <= hw:
            faceta = (int((t * 9) + (v > 0) * 0.5) % 2)
            base = mix(cor, (255, 220, 240), 0.35)
            luz = claro(cor, 0.75) if faceta else claro(cor, 0.5)
            sombra = mix(cor, (150, 60, 140), 0.45 if faceta else 0.3)
            c = lamina_basica(t, v, hw, base, luz, sombra, (255, 245, 252), None)
            if c and abs(v) < 0.6 and t < 0.9: c = (255, 255, 255) if faceta else claro(cor, 0.85)
            return c
    # guarda: três lascas de cristal para cada lado
    du = (u - U_GUARDA) * L
    for s in (-1, 1):
        for k, (dv, alt) in enumerate(((2.5, 3.2), (4.8, 4.4), (6.8, 2.6))):
            vv = v * s - dv
            if abs(vv) <= 1.0 and -1.2 <= du <= alt - abs(vv) * 0.8:
                return claro(cor, 0.55) if vv < 0 else mix(cor, (150, 60, 140), 0.25)
    if abs(du) <= 1.3 and abs(v) <= 3.0: return (190, 180, 210) if du < 0 else (120, 110, 150)
    return cabo(u, v, (120, 70, 110), cor) or pomo_gema(u, v, (200, 190, 220), cor)

def es02(u, v):   # Lâmina das Marés: lâmina ondulada, do azul fundo à espuma, guarda de concha
    cor = (140, 230, 240)
    fundo, meio, espuma = (24, 70, 130), (60, 150, 200), (230, 252, 255)
    t = (u - U_GUARDA) / (1 - U_GUARDA)
    if u > U_GUARDA + 0.02:
        centro = math.sin(t * math.pi * 3.2) * 1.3 * (1 - t * 0.6)
        hw = ponta(t, 0.76, 3.3)
        vv = v - centro
        if abs(vv) <= hw:
            r = (vv / hw + 1) / 2      # 0 = lado claro, 1 = lado fundo
            if abs(vv) > hw - 0.9 and vv < 0: return espuma
            c = mix(claro(cor, 0.3), meio, r * 1.3) if r < 0.75 else mix(meio, fundo, (r - 0.75) * 4)
            # bolhas de espuma
            if ((int(t * 40) * 7 + int(vv + 5) * 3) % 11) == 0 and r < 0.6: c = espuma
            return c
    du = (u - U_GUARDA) * L
    # guarda: concha em leque
    if -1.6 <= du <= 2.2:
        ang = abs(v) / 7.0
        if abs(v) <= 7.0 - max(0, du) * 1.4:
            raio = int(abs(v) * 1.1) % 2
            c = (250, 220, 200) if raio else (220, 170, 160)
            if du > 1.0: c = escuro(c, 0.25)
            return c
    return cabo(u, v, (40, 90, 120), cor, 4) or pomo_gema(u, v, (220, 200, 190), cor)

def es03(u, v):   # Juramento do Limiar: lâmina larga de prata com sulco de ouro e guarda alada
    ouro, prata = (255, 210, 120), (205, 212, 228)
    t = (u - U_GUARDA) / (1 - U_GUARDA)
    if u > U_GUARDA + 0.02:
        hw = ponta(t, 0.8, 3.6)
        c = lamina_basica(t, v, hw, prata, (245, 248, 255), (130, 136, 160), (255, 255, 255), ouro, 0.8)
        if c == ouro and int(t * 14) % 3 == 0: c = claro(ouro, 0.55)
        return c
    du = (u - U_GUARDA) * L
    # guarda alada: barra com pontas que sobem em direção à lâmina
    if abs(v) <= 8.5:
        sobe = max(0.0, abs(v) - 4.0) * 0.55
        if -1.8 + sobe <= du <= 1.9 + sobe:
            c = ouro if du < 0.4 + sobe else escuro(ouro, 0.3)
            if abs(v) < 1.5: c = claro(ouro, 0.4)
            return c
    return cabo(u, v, (110, 40, 40), ouro) or pomo_gema(u, v, ouro, (120, 200, 255))

def es04(u, v):   # Sol Negro: lâmina negra serrilhada de chamas, disco de eclipse na guarda
    fogo = (255, 110, 60)
    t = (u - U_GUARDA) / (1 - U_GUARDA)
    if u > U_GUARDA + 0.04:
        serra = (abs(((t * 7) % 1) - 0.5) * 2) * 1.6
        hw_cima, hw_baixo = ponta(t, 0.74, 2.8 + serra), ponta(t, 0.74, 3.0)
        if -hw_cima <= v <= hw_baixo:
            borda = (v < -hw_cima + 1.2) or (v > hw_baixo - 0.9)
            if borda: return (255, 220, 120) if v < 0 and serra > 1.0 else fogo
            if abs(v) < 0.7: return mix((60, 20, 30), fogo, 0.35 + 0.3 * math.sin(t * 30))
            return (36, 24, 44) if v < 0 else (18, 12, 26)
    # o disco: centro negro, coroa de fogo
    d = math.hypot((u - U_GUARDA) * L, v)
    if d <= 5.4:
        if d <= 3.0: return (10, 6, 16)
        if d <= 4.0: return (255, 230, 150)
        return fogo if int(math.atan2(v, (u - U_GUARDA) * L) * 4) % 2 else (200, 60, 30)
    return cabo(u, v, (50, 30, 40), fogo) or pomo_gema(u, v, (80, 60, 70), fogo)

def es05(u, v):   # Prisma de Vidro: vidro que decompõe a luz num arco-íris de través
    t = (u - U_GUARDA) / (1 - U_GUARDA)
    if u > U_GUARDA + 0.02:
        hw = ponta(t, 0.7, 3.4)
        if abs(v) <= hw:
            if abs(v) > hw - 0.9 and v < 0: return (255, 255, 255)
            h = ((v / max(hw, 0.5)) * 0.5 + 0.5) * 0.8 + t * 0.15
            r, g, b = colorsys.hsv_to_rgb(h % 1, 0.45, 1.0)
            c = (int(r * 255), int(g * 255), int(b * 255))
            if abs(v) < 0.6: c = claro(c, 0.6)
            return c + (215,)
    du = (u - U_GUARDA) * L
    # guarda: um prisma triangular
    if -1.8 <= du <= 3.4 and abs(v) <= 6.8 - (du + 1.8) * 1.2:
        h = (v + 5.5) / 11.0
        r, g, b = colorsys.hsv_to_rgb(h, 0.3, 1.0)
        return (int(r * 255), int(g * 255), int(b * 255))
    return cabo(u, v, (90, 110, 140), (200, 240, 255)) or pomo_gema(u, v, (200, 220, 240), (255, 255, 255))

def es06(u, v):   # Espada do Colosso: espadão de pedra rachada com runas de âmbar acesas
    ambar, pedra = (240, 180, 80), (138, 128, 118)
    t = (u - U_GUARDA) / (1 - U_GUARDA)
    if u > U_GUARDA + 0.02:
        hw = ponta(t, 0.84, 5.0) if t < 0.84 else 5.0 * max(0, (1 - t) / 0.16)
        if abs(v) <= hw:
            if abs(v) > hw - 1.0: return (196, 186, 172) if v < 0 else (78, 70, 66)
            # runas: blocos acesos no meio, um sim, um não
            if abs(v) < 1.2 and t < 0.86 and int(t * 12) % 2 == 0: return ambar if abs(v) < 0.6 else escuro(ambar, 0.25)
            # rachaduras
            if abs(v - math.sin(t * 17) * 2.4) < 0.45 and int(t * 5) % 2: return (60, 52, 50)
            return claro(pedra, 0.2) if v < 0 else escuro(pedra, 0.2)
    du = (u - U_GUARDA) * L
    if abs(du) <= 2.2 and abs(v) <= 8.0:
        if abs(v) > 6.2 and abs(du) < 1.0: return ambar
        return (170, 160, 150) if du < 0 else (96, 88, 82)
    return cabo(u, v, (90, 70, 50), ambar, 2) or pomo_gema(u, v, (150, 140, 130), ambar)

def es07(u, v):   # Tesoura dos Fiandeiros: duas lâminas finas que se cruzam num pino, com um fio violeta
    cor = (200, 170, 255)
    t = (u - U_GUARDA) / (1 - U_GUARDA)
    if u > U_GUARDA:
        abertura = 2.4 * (1 - t) + 0.2
        for s in (-1, 1):
            vv = v - s * abertura
            hw = ponta(t, 0.7, 1.5)
            if abs(vv) <= hw:
                if abs(vv) > hw - 0.7: return (255, 255, 255) if vv < 0 else (150, 140, 190)
                return claro(cor, 0.55) if s < 0 else mix(cor, (90, 70, 150), 0.4)
        # o fio entre as lâminas
        if abs(v) < 0.45 and t < 0.75 and int(t * 30) % 2 == 0: return (255, 200, 255)
    du = (u - U_GUARDA) * L
    d = math.hypot(du, v)
    if d <= 2.0: return (255, 235, 160) if d < 1.0 else (180, 140, 80)   # o pino
    # cabos em argola, um para cada lado
    for s in (-1, 1):
        cu, cv = (U_GUARDA - 0.13) * L, s * 3.2
        dd = math.hypot(u * L - cu, v - cv)
        if 1.6 <= dd <= 3.1: return mix(cor, (60, 40, 110), 0.5) if s > 0 else mix(cor, (60, 40, 110), 0.2)
    if U_GUARDA - 0.06 <= u <= U_GUARDA and abs(v) <= 1.3: return (110, 90, 160)
    return None

def es08(u, v):   # Lâmina do Primeiro Fio: lâmina fina de luz dourada, com um fio que corre em espiral
    ouro = (255, 235, 170)
    t = (u - U_GUARDA) / (1 - U_GUARDA)
    if u > U_GUARDA + 0.02:
        espiral = math.sin(t * math.pi * 6) * 2.6
        if abs(v - espiral) < 0.55 and t < 0.92: return (255, 200, 90) if math.cos(t * math.pi * 6) > 0 else (190, 130, 50)
        hw = ponta(t, 0.7, 2.1)
        if abs(v) <= hw:
            if abs(v) < 0.8: return (255, 255, 255)
            return claro(ouro, 0.4) if v < 0 else mix(ouro, (200, 150, 80), 0.4)
    du = (u - U_GUARDA) * L
    # guarda: um carretel
    if abs(du) <= 2.2 and abs(v) <= 5.0:
        if abs(du) > 1.2: return (230, 200, 130) if du < 0 else (150, 110, 60)
        return (255, 170, 80) if int(v + 5) % 2 else (220, 130, 60)
    # pomo: laço de fio
    d = math.hypot((u - 0.05) * L, v)
    if 1.2 <= d <= 2.6: return (255, 210, 110) if v < 0 else (200, 140, 60)
    return cabo(u, v, (110, 80, 60), ouro)

ESPADAS = [es01, es02, es03, es04, es05, es06, es07, es08]
BRILHO = [(255, 150, 210), (140, 230, 240), (255, 210, 120), (255, 110, 60),
          (200, 240, 255), (240, 180, 80), (200, 170, 255), (255, 235, 170)]

def desenhar(f, cor):
    img = Image.new('RGBA', (W, W), (0, 0, 0, 0))
    px = img.load()
    for y in range(W):
        for x in range(W):
            u, v = coords(x, y)
            if u < -0.02 or u > 1.02: continue
            c = f(u, v)
            if c: px[x, y] = c if len(c) == 4 else c + (255,)
    # contorno escuro, puxado para a cor da espada
    contorno = escuro(cor, 0.82) + (255,)
    cheio = [[px[x, y][3] > 0 for x in range(W)] for y in range(W)]
    for y in range(W):
        for x in range(W):
            if cheio[y][x]: continue
            if any(0 <= x + dx < W and 0 <= y + dy < W and cheio[y + dy][x + dx] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[x, y] = contorno
    # brilho em cruz perto da ponta
    bx, by = int(P0[0] + DX * 0.86 - 4), int(P0[1] + DY * 0.86 - 3)
    for dx, dy, a in ((0, 0, 255), (1, 0, 170), (-1, 0, 170), (0, 1, 170), (0, -1, 170), (2, 0, 80), (-2, 0, 80), (0, 2, 80), (0, -2, 80)):
        x, y = bx + dx, by + dy
        if 0 <= x < W and 0 <= y < W and px[x, y][3] == 0:
            c = claro(cor, 0.6)
            px[x, y] = c + (a,)
    return img

if __name__ == '__main__':
    import os
    saida = sys.argv[1]
    os.makedirs(saida, exist_ok=True)
    for i, f in enumerate(ESPADAS):
        desenhar(f, BRILHO[i]).save(os.path.join(saida, f'ES{i + 1:02}.png'))
    print('feito', len(ESPADAS))
