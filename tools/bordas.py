# Bordas dos blocos do mod: para cada textura-base de 32 px gera <nome>_bordas.png (64x16: cima, baixo, esquerda, direita),
# que o jogo desenha por cima nos lados sem vizinho. Uso: python3 bordas.py base1.png [base2.png ...]
import sys
import numpy as np
from PIL import Image
for p in sys.argv[1:]:
    a = np.array(Image.open(p).convert('RGBA')).astype(np.float32)
    rgb = a[..., :3].reshape(-1, 3); lum = rgb @ [0.3, 0.59, 0.11]
    escuro = rgb[lum <= np.percentile(lum, 8)].mean(0) * 0.6          # contorno: o tom mais escuro, ainda mais fundo
    claro = rgb[lum >= np.percentile(lum, 92)].mean(0)                 # brilho na borda de cima
    out = np.zeros((16, 64, 4), np.float32)
    def lado(k, linhas):
        for d, cor, al in linhas:
            if k == 0: out[d, 0:16] = [*cor, al]
            if k == 1: out[15 - d, 16:32] = [*cor, al]
            if k == 2: out[:, 32 + d] = [*cor, al]
            if k == 3: out[:, 48 + 15 - d] = [*cor, al]
    preto = [0, 0, 0]
    lado(0, [(0, escuro, 255), (1, claro, 150), (2, preto, 30)])
    lado(1, [(0, escuro, 255), (1, preto, 90), (2, preto, 45)])
    lado(2, [(0, escuro, 255), (1, preto, 60)])
    lado(3, [(0, escuro, 255), (1, preto, 70)])
    Image.fromarray(out.clip(0, 255).astype(np.uint8)).save(p.replace('_base.png', '_bordas.png'))
    print(p, escuro.astype(int), claro.astype(int))
