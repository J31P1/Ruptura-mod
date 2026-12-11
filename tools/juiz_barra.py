"""Solta a barra da toga do Juiz Sem Fio.

Nas fases 1 e 4 a arte mostra o juiz de pé, com a toga assentada num chão reto. Como ele voa a luta inteira, a barra
reta fica parecendo dura. Este script recorta a barra em pontas rasgadas que ondulam de um quadro para o outro, só
nos pixels da toga (martelo, balança e clarões ficam como estão), e redesenha o contorno escuro na borda nova.

uso: python3 juiz_barra.py <original.png> <destino.png>
"""
import sys, math
from PIL import Image
import numpy as np

L, A, C = 160, 146, 12
# (primeiro quadro, quantidade, quadros por ciclo da onda)
TRECHOS = [(0, 9, 9.0), (9, 17, 8.5), (26, 8, 8.5), (115, 14, 9.0), (129, 9, 9.0), (138, 17, 8.5)]
CONTORNO = (12, 7, 22, 255)

def toga(p):
    r, g, b, a = [int(v) for v in p]
    if a < 40: return False
    if max(r, g, b) > 150: return False          # ouro, branco, osso
    return b >= r - 12 and b >= g - 6              # roxos, pretos e cinzas frios (o martelo de madeira fica de fora)

def efeito(p):
    """ouro e branco dos golpes: não é pano"""
    return int(p[0]) > 200 and int(p[1]) > 170

def ruido(n):
    n = (n * 374761393 + 1013904223) & 0xFFFFFFFF
    n = (n ^ (n >> 13)) * 1274126177 & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0

def recorte(x, fase):
    """quantos pixels a barra sobe na coluna x"""
    d = 2.0
    d += 5.5 * (0.5 + 0.5 * math.sin(x * 0.40 + fase))
    d += 4.5 * (0.5 + 0.5 * math.sin(x * 0.16 - fase * 2.0 + 1.0))
    # rasgos fundos em lugares fixos, que abrem e fecham um pouco
    cel = x // 9
    if ruido(cel) > 0.45 and (x % 9) in (3, 4):
        d += 3.0 + 4.0 * ruido(cel + 77) * (0.6 + 0.4 * math.sin(fase + cel))
    # pontas: dente de serra curto por cima da onda
    d += abs((x % 6) - 3) * 0.9
    return d

def processar(orig):
    a = np.array(orig.convert('RGBA'))
    for ini, n, ciclo in TRECHOS:
        for k in range(n):
            i = ini + k
            x0 = (i % C) * L; y0 = (i // C) * A
            f = a[y0:y0 + A, x0:x0 + L]
            op = f[..., 3] > 40
            if op.sum() < 50: continue
            ys, xs = np.nonzero(op)
            ymax = int(ys.max())
            # só mexe em quadro de barra reta (a toga assentada)
            fundo = op[ymax] | op[ymax - 1] | op[ymax - 2]
            maior = cur = 0
            for v in fundo:
                cur = cur + 1 if v else 0; maior = max(maior, cur)
            if maior < 40: continue
            fase = 2 * math.pi * k / ciclo
            tirado = np.zeros(op.shape, dtype=bool)
            for x in range(L):
                d = int(round(recorte(x, fase)))
                for y in range(ymax, ymax - d - 1, -1):
                    if y < 0: break
                    if not op[y, x]: continue
                    if not toga(f[y, x]): continue
                    tirado[y, x] = True
            f[tirado] = 0
            op2 = f[..., 3] > 40
            # contorno na borda nova: pixel de toga com vazio recém-aberto embaixo ou do lado
            for y in range(1, A - 1):
                for x in range(1, L - 1):
                    if not op2[y, x] or not toga(f[y, x]): continue
                    if tirado[y + 1, x] or tirado[y, x - 1] or tirado[y, x + 1]:
                        f[y, x] = CONTORNO
            # tira migalhas: ilhas pequenas de toga que sobraram soltas embaixo
            op2 = f[..., 3] > 40
            visto = np.zeros(op.shape, dtype=bool)
            for y in range(max(1, ymax - 32), A):
                for x in range(L):
                    if not op2[y, x] or visto[y, x]: continue
                    pilha = [(y, x)]; visto[y, x] = True; ilha = []
                    while pilha and len(ilha) <= 14:
                        cy, cx = pilha.pop(); ilha.append((cy, cx))
                        for dy in (-1, 0, 1):
                            for dx in (-1, 0, 1):
                                ny, nx = cy + dy, cx + dx
                                if 0 <= ny < A and 0 <= nx < L and op2[ny, nx] and not visto[ny, nx]:
                                    visto[ny, nx] = True; pilha.append((ny, nx))
                    if len(ilha) <= 14 and not pilha and all(toga(f[cy, cx]) or (len(ilha) <= 4 and not efeito(f[cy, cx])) for cy, cx in ilha):
                        for cy, cx in ilha: f[cy, cx] = 0
    return Image.fromarray(a, 'RGBA')

if __name__ == '__main__':
    processar(Image.open(sys.argv[1])).save(sys.argv[2], optimize=True)
