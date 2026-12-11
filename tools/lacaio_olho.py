# Lacaio do Senhor da Lua Restaurado para os cajados de invocação: um Olho da Lua pequeno, com tentáculos atrás.
# Folha deitada de 18 quadros (9 flutuando + 9 atacando, com a pupila acesa), virada para a esquerda como os lacaios dos chefes.
#   python3 lacaio_olho.py <saida.png>
import sys, math
import numpy as np
from PIL import Image
from realista import cor_da_rampa, PELE, BRILHO, OSSO

L = A = 40


def quadro(i, ataque):
    t = i / 9 * 2 * math.pi
    img = np.zeros((A, L, 4), np.uint8)
    yy, xx = np.mgrid[0:A, 0:L].astype(np.float32)
    cx, cy = 17.0, 18.0 + math.sin(t) * 1.2
    # tentáculos atrás (para a direita), ondulando
    for k, (dy, comp) in enumerate(((-6, 15), (0, 18), (6, 15))):
        for s in range(comp * 2):
            u = s / (comp * 2)
            px = cx + 9 + u * comp
            py = cy + dy * (1 - 0.3 * u) + math.sin(t + u * 5 + k * 1.7) * (1.5 + 3.0 * u)
            r = 2.6 * (1 - u) + 0.8
            m = (xx - px) ** 2 + (yy - py) ** 2 <= r * r
            tom = 0.55 - 0.3 * u + 0.25 * np.clip((py - yy) / (r + 0.1), -1, 1)
            c = cor_da_rampa(PELE, np.round(np.clip(tom, 0, 1) * 7) / 7)
            img[m, :3] = c[m]; img[m, 3] = 255
    # globo
    R = 11.0
    d2 = (xx - cx) ** 2 + (yy - cy) ** 2
    globo = d2 <= R * R
    luz = 0.62 + 0.38 * np.clip(((cx - 4 - xx) + (cy - 5 - yy)) / (R * 1.6) + 0.35, -1, 1) - 0.25 * (d2 / (R * R)) ** 2
    c = cor_da_rampa(OSSO, np.round(np.clip(luz, 0, 1) * 6) / 6)
    img[globo, :3] = c[globo]; img[globo, 3] = 255
    # íris (olhando para a esquerda) e pupila em fenda
    ix, iy = cx - 3.5, cy
    di = np.sqrt((xx - ix) ** 2 / 0.8 + (yy - iy) ** 2)
    iris = (di <= 6.0) & globo
    pulso = 0.5 + 0.5 * math.sin(t * 2) if ataque else 0.0
    tom = 0.45 + 0.4 * (1 - di / 6.0) + 0.25 * pulso
    c = cor_da_rampa(BRILHO, np.round(np.clip(tom, 0, 1) * 7) / 7)
    img[iris, :3] = c[iris]
    fenda = (np.abs(xx - ix) <= (0.9 if not ataque else 0.5 + 1.6 * (1 - pulso))) & (np.abs(yy - iy) <= 4.2) & iris
    img[fenda, :3] = (10, 30, 34) if not ataque else (240, 255, 250)
    brilho = ((xx - (ix - 2.5)) ** 2 + (yy - (iy - 2.5)) ** 2 <= 1.3) & iris
    img[brilho, :3] = (246, 255, 250)
    # contorno escuro de 1 pixel em volta de tudo
    op = img[..., 3] > 0
    borda = np.zeros_like(op)
    borda[1:, :] |= op[:-1, :]; borda[:-1, :] |= op[1:, :]; borda[:, 1:] |= op[:, :-1]; borda[:, :-1] |= op[:, 1:]
    borda &= ~op
    img[borda] = (38, 26, 30, 255)
    return Image.fromarray(img, 'RGBA')


folha = Image.new('RGBA', (L * 18, A), (0, 0, 0, 0))
for i in range(18):
    folha.paste(quadro(i % 9, i >= 9), (i * L, 0))
folha.save(sys.argv[1])
print('ok', folha.size)
