# Folhas dos Selos do Véu (os blocos que fecham as camadas das dimensões até a etapa certa do jogo).
# O recorte vem da folha de pedra do jogo base (arte/vanilla/tiles/Tiles_1.png): só a forma de cada quadro e o
# contorno; o miolo é uma trama própria, em quatro cores (uma por etapa). Uso: python3 -I selos_veu.py (cwd=/tmp)
import os
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
MOLDE = R + '/arte/vanilla/tiles/Tiles_1.png'
OUT = R + '/src/Ruptura/Content/Subworlds/Selos'
os.makedirs(OUT, exist_ok=True)

# nome: (fundo, fio escuro, fio claro, brilho)
SELOS = {
    'SeloDoHardmode': ((34, 36, 62), (96, 110, 170), (170, 190, 245), (240, 246, 255)),
    'SeloDosMecanicos': ((52, 26, 28), (140, 60, 52), (214, 112, 84), (255, 214, 170)),
    'SeloDaPlantera': ((22, 48, 32), (52, 132, 74), (110, 210, 120), (255, 160, 210)),
    'SeloDaLua': ((16, 44, 54), (40, 138, 140), (90, 222, 205), (255, 232, 150)),
}


def trama(u, v):
    # 0 = fundo, 1 = fio escuro, 2 = fio claro; quadrados de 4 px alternando fio deitado e fio em pé
    bu, bv = u // 4, v // 4
    if (bu + bv) % 2 == 0:
        r = v % 4
        return 2 if r == 1 else 1 if r == 2 else 0
    r = u % 4
    return 2 if r == 1 else 1 if r == 2 else 0


molde = np.array(Image.open(MOLDE).convert('RGBA'))
a = molde[..., 3] > 0
lum = molde[..., :3].astype(float) @ [0.3, 0.59, 0.11]
vals = lum[a]
escuro_lim = np.percentile(vals, 10)
claro_lim = np.percentile(vals, 93)

for nome, (fundo, f1, f2, br) in SELOS.items():
    out = np.zeros_like(molde)
    H, W = a.shape
    for y in range(H):
        for x in range(W):
            if not a[y, x]:
                continue
            u, v = x % 18, y % 18
            if u > 15 or v > 15:
                continue
            k = trama(u, v)
            cor = (fundo, f1, f2)[k]
            # pontinhos de brilho nos cruzamentos, espalhados sem padrão visível
            if k == 2 and (u * 7 + v * 13) % 23 == 0:
                cor = br
            L = lum[y, x]
            if L <= escuro_lim:
                cor = tuple(int(c * 0.45) for c in fundo)
            elif L >= claro_lim and k > 0:
                cor = tuple(int(c * 0.5 + b * 0.5) for c, b in zip(cor, br))
            out[y, x, :3] = cor
            out[y, x, 3] = 255
    Image.fromarray(out).save(f'{OUT}/{nome}.png')
    print(nome, 'ok')
