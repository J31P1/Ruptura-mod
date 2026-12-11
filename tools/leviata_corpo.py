"""Corpo inteiro do Leviatã de Cordas, desenhado em código.

Antes o corpo eram blocos de carne soltos e uma espinha só de ossos. Agora é uma faixa contínua de carne, da emenda
com a frente do peixe até o pedúnculo da cauda, que o jogo dobra em fatias ao longo dos gomos: afina aos poucos, tem
escamas, nadadeira dorsal, nadadeiras de baixo, um resto de costelas perto do peito e as cordas que o amarram.

Saída: LeviataDeCordasCorpo.png, COMP x ALT em duas linhas (0 = fases 1 e 2, 1 = fase 3 com as cordas acesas).
O lado da cabeça fica à esquerda e o dorso em cima. A linha da espinha fica em y = EIXO.

uso: python3 leviata_corpo.py <destino.png>
"""
import sys, math, random
from PIL import Image

COMP, ALT, EIXO = 246, 64, 32

CONTORNO = (2, 5, 14)
AZUL = [(19, 23, 50), (25, 35, 72), (32, 45, 84), (44, 61, 110), (53, 76, 126), (68, 97, 143), (92, 124, 165), (118, 144, 173)]
OSSO = [(72, 73, 72), (112, 113, 104), (139, 139, 126), (171, 171, 155), (194, 196, 186)]
ROXO = [(15, 6, 28), (30, 14, 48), (47, 29, 72), (46, 34, 110)]
CORDA = [(72, 51, 101), (124, 76, 190), (158, 104, 232), (208, 168, 255)]
CORDA_ACESA = [(120, 40, 150), (214, 86, 255), (255, 150, 255), (255, 232, 255)]
COSTELA_ACESA = [(120, 40, 150), (190, 70, 235), (236, 110, 255), (255, 200, 255)]
CORDAS_EM = (58, 108, 156, 202)

def grossura(u):
    s = min(1.0, max(0.0, (u - 10) / (COMP - 10)))
    g = 10 + 24 * (1 - s ** 1.7)             # cheio até o meio, afinando só perto da cauda
    for c in CORDAS_EM:                      # a corda aperta a carne: afina no laço e estufa dos lados
        d = abs(u - c)
        if d < 2: g -= 1.4
        elif d < 6: g += 0.9 * (1 - (d - 2) / 4)
    return g

def topo(u): return EIXO - grossura(u) * 0.54
def base(u): return EIXO + grossura(u) * 0.46

def ruido(x, y, s=0):
    n = (x * 374761393 + y * 668265263 + s * 1442695041) & 0xFFFFFFFF
    n = (n ^ (n >> 13)) * 1274126177 & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0

def mancha(x, y, s=0):
    """ruído suave (média de vizinhos numa grade de 5)"""
    gx, gy = x / 5.0, y / 4.0
    x0, y0 = int(math.floor(gx)), int(math.floor(gy))
    fx, fy = gx - x0, gy - y0
    a = ruido(x0, y0, s); b = ruido(x0 + 1, y0, s); c = ruido(x0, y0 + 1, s); d = ruido(x0 + 1, y0 + 1, s)
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy

def desenhar(aceso):
    px = {}
    def por(x, y, cor):
        if 0 <= x < COMP and 0 <= y < ALT: px[(x, y)] = cor

    # ---- nadadeira dorsal: raios de osso inclinados para trás com membrana entre eles
    raios = list(range(6, 150, 7))
    def alt_raio(u): return max(0.0, 12.5 * (1 - (u / 150.0) ** 1.4))
    for u in range(4, 152):
        k = (u - 6) / 7.0
        frac = k - math.floor(k)
        h = alt_raio(u) * (0.45 + 0.55 * (1 - frac) ** 1.5)       # vela rasgada: alta no raio, cai até o próximo
        t = int(round(topo(u)))
        for j in range(1, int(round(h)) + 1):
            x = u + int(j * 0.45)
            tom = 3 if j < h * 0.5 else 4
            if (u + j) % 4 == 0: tom -= 1
            por(x, t - j, AZUL[tom])
    for r in raios:
        h = alt_raio(r)
        t = int(round(topo(r)))
        for j in range(0, int(round(h)) + 2):
            por(r + int(j * 0.45), t - j, OSSO[3] if j < h * 0.6 else OSSO[2])
    # barbatanas pequenas até a cauda
    for c in (164, 180, 196, 212, 226):
        t = int(round(topo(c)))
        for j in range(1, 4):
            for i in range(0, 5 - j):
                por(c + i + j, t - j, AZUL[3] if i else OSSO[2])

    # ---- nadadeiras de baixo
    def nadadeira(u0, larg, fundo):
        for i in range(larg):
            u = u0 + i
            f = i / (larg - 1.0)
            h = fundo * (f / 0.25 if f < 0.25 else (1 - (f - 0.25) / 0.75) ** 0.8)
            h *= 0.8 + 0.2 * (1 if (i % 4) < 2 else 0.55)       # ponta rasgada
            b = int(round(base(u)))
            for j in range(0, int(round(h)) + 1):
                x = u + int(j * 0.7)
                tom = 2 if j > h * 0.55 else 3
                if i % 4 == 0: tom = 5 if j < h * 0.8 else 4      # raios claros
                por(x, b + j, AZUL[tom])
    nadadeira(60, 24, 12)
    nadadeira(150, 20, 8)

    # ---- carne
    cordas = CORDA_ACESA if aceso else CORDA
    for u in range(COMP):
        t, b = topo(u), base(u)
        y0, y1 = int(round(t)), int(round(b))
        for y in range(y0, y1 + 1):
            n = (y - t) / max(1.0, b - t)
            if n < 0.10: tom = 0.22
            elif n < 0.30: tom = 0.22 + (n - 0.10) / 0.20 * 0.62
            elif n < 0.55: tom = 0.84 - (n - 0.30) / 0.25 * 0.36
            elif n < 0.85: tom = 0.48 - (n - 0.55) / 0.30 * 0.26
            else: tom = 0.16
            # escamas: arcos deslocados linha sim, linha não
            fileira = (y - y0) // 4
            dentro = (y - y0) % 4
            ux = (u + (fileira % 2) * 3) % 6
            if (dentro in (1, 2) and ux == 0) or (dentro in (0, 3) and ux in (1, 5)): tom -= 0.19
            elif dentro == 1 and ux == 2 and 0.15 < n < 0.6: tom += 0.10
            tom += (mancha(u, y, 3) - 0.5) * 0.16
            # linha lateral pontilhada
            if abs(n - 0.47) < 0.5 / max(4.0, b - t) and u % 4 < 2: tom += 0.16
            cor = AZUL[max(0, min(7, int(tom * 8)))]
            # manchas roxas na barriga, como na frente do peixe
            if n > 0.56 and mancha(u, y, 11) > 0.63:
                cor = ROXO[1 if n > 0.8 else 2] if mancha(u, y, 12) < 0.6 else ROXO[3]
            por(u, y, cor)

    # ---- resto das costelas perto do peito: a carne vai fechando até cobrir tudo
    for k, uc in enumerate(range(9, 44, 7)):
        t, b = topo(uc), base(uc)
        n0, n1 = 0.22 + 0.03 * k, 0.82 - 0.085 * k
        for y in range(int(round(t)), int(round(b)) + 1):
            n = (y - t) / max(1.0, b - t)
            if n < n0 or n > n1: continue
            x = uc - int(round((n - 0.5) * 7))
            escuro = ROXO[0] if n > 0.5 else AZUL[0]
            if n0 + 0.04 < n < n1 - 0.04:
                por(x + 2, y, escuro)
                if k < 4: por(x + 3, y, escuro)
            if aceso:
                por(x, y, COSTELA_ACESA[3 if abs(n - 0.5) < 0.12 else 2]); por(x + 1, y, COSTELA_ACESA[1])
            else:
                por(x, y, OSSO[4] if n < n0 + 0.12 else OSSO[3]); por(x + 1, y, OSSO[1])

    # ---- cordas: laço atravessado, com o torcido marcado, nó no dorso e uma ponta solta
    for c in CORDAS_EM:
        t, b = topo(c), base(c)
        for y in range(int(round(t)) - 1, int(round(b)) + 2):
            n = (y - t) / max(1.0, b - t)
            x = c + int(round((n - 0.5) * 5))
            por(x, y, cordas[3] if y % 3 == 0 else cordas[2])
            por(x + 1, y, cordas[1] if y % 3 else cordas[2])
            por(x + 2, y, cordas[0])
            por(x - 1, y, AZUL[1] if 0.05 < n < 0.95 else cordas[0])   # sulco na carne
        ty = int(round(t)) - 2
        xn = c - 3
        for dx, dy in ((0, 0), (1, 0), (2, 0), (0, -1), (1, -1), (2, -1), (1, -2), (1, 1)):
            por(xn + dx, ty + dy, cordas[2])
        por(xn + 1, ty - 1, cordas[3])
        for j in range(1, 6):                                       # ponta solta caindo para trás
            por(xn + 3 + j, ty - 1 + (j * j) // 6, cordas[1] if j % 2 else cordas[2])

    # ---- contorno por fora
    cheio = set(px.keys())
    for (x, y) in cheio:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            q = (x + dx, y + dy)
            if q not in cheio and 0 <= q[0] < COMP and 0 <= q[1] < ALT:
                px[q] = CONTORNO
    return px

def gerar():
    im = Image.new('RGBA', (COMP, ALT * 2), (0, 0, 0, 0))
    for linha, aceso in enumerate((False, True)):
        for (x, y), cor in desenhar(aceso).items():
            im.putpixel((x, y + linha * ALT), cor + (255,))
    return im

if __name__ == '__main__':
    gerar().save(sys.argv[1], optimize=True)
