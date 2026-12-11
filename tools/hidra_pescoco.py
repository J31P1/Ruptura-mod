"""Hidra de Fuligem com cabeças soltas (estilo Devoradora de Homens).

1. HidraPescoco.png: faixa de pescoço que o jogo dobra do toco no corpo até a nuca de cada cabeça. Três linhas de 24
   pixels de altura (0 = cabeça de cima, 1 = gelo, 2 = fogo), 16 de comprimento (o desenho repete a cada 10). As
   linhas 0 e 2 são tiradas da própria arte do pescoço, então a emenda com a cabeça não aparece; a de gelo é pintada
   com as cores da cabeça de gelo. O lado das costas fica em cima e a garganta embaixo.
2. HidraCabeca0.png: tira a nuvem roxa pintada atrás da cabeça de cima na fase 2 (a cabeça agora gira e estica; a
   fumaça passa a ser feita pelo jogo).

uso: python3 hidra_pescoco.py <pasta das texturas> <HidraCabeca0 original> <pasta de saída>
"""
import sys, os
from PIL import Image
import numpy as np

CELS = [(126, 78), (49, 56), (52, 70)]
ALT, COMP, PERIODO = 24, 16, 10

def cel(im, c, k):
    w, h = CELS[c]
    return np.array(im.crop(((k % 13) * w, (k // 13) * h, (k % 13) * w + w, (k // 13) * h + h)))

def espelho(u):
    u %= PERIODO
    return u if u < PERIODO // 2 else PERIODO - 1 - u

def pescocos(pasta):
    out = np.zeros((ALT * 3, COMP, 4), dtype=np.uint8)
    # linha 0: pescoço de cima, que na arte sobe reto. Corte de lado a lado (x) em cinco linhas acima do toco.
    a = cel(Image.open(os.path.join(pasta, 'HidraCabeca0.png')).convert('RGBA'), 0, 0)
    for u in range(COMP):
        y = 54 - espelho(u)
        for j in range(ALT):
            x = 70 + j
            p = a[y, x]
            if p[3] > 200: out[j, u] = p
    # linha 2: pescoço de fogo, que na arte sai de lado. Corte de cima a baixo (y) nas cinco primeiras colunas.
    a = cel(Image.open(os.path.join(pasta, 'HidraCabeca2.png')).convert('RGBA'), 2, 0)
    for u in range(COMP):
        x = espelho(u)
        for j in range(ALT):
            y = 20 + j
            p = a[y, x]
            if p[3] > 200: out[2 * ALT + j, u] = p
    # linha 1: gelo, pintado com as cores da cabeça de gelo (do mais escuro ao mais claro)
    a = cel(Image.open(os.path.join(pasta, 'HidraCabeca1.png')).convert('RGBA'), 1, 0)
    cores = {}
    for p in a.reshape(-1, 4):
        if p[3] > 200: cores[tuple(int(v) for v in p[:3])] = cores.get(tuple(int(v) for v in p[:3]), 0) + 1
    pal = sorted([c for c, n in cores.items() if n >= 6], key=lambda c: c[0] * 0.3 + c[1] * 0.59 + c[2] * 0.11)
    def tom(k): return pal[min(len(pal) - 1, max(0, int(k * (len(pal) - 1) + 0.5)))] + (255,)
    y0, y1 = 7, 16                       # 10 de grossura, no meio da linha
    for u in range(COMP):
        m = u % PERIODO
        for y in range(y0, y1 + 1):
            n = (y - y0) / (y1 - y0)
            k = 0.95 - 0.55 * n if n > 0.25 else 0.55 + 1.6 * n      # costas médias, faixa clara, garganta mais escura
            if (m + (y % 2) * 2) % 5 == 0: k -= 0.18                 # escamas
            out[ALT + y, u] = tom(k)
        out[ALT + y0 - 1, u] = tom(0.0); out[ALT + y1 + 1, u] = tom(0.0)   # contorno
        if m in (1, 2):                                               # espinhos de gelo nas costas
            out[ALT + y0 - 1, u] = tom(0.8); out[ALT + y0 - 2, u] = tom(1.0 if m == 1 else 0.0)
            if m == 1: out[ALT + y0 - 3, u] = tom(0.0)
        if m == 6:
            out[ALT + y0 - 1, u] = tom(0.7); out[ALT + y0 - 2, u] = tom(0.0)
    return Image.fromarray(out, 'RGBA')

def roxo(p):
    r, g, b, a = [int(v) for v in p]
    return a > 0 and b - g > 14 and r - g > 2 and max(r, g, b) < 190

def sem_nuvem(orig):
    """apaga a nuvem roxa (e o que sobra dela) dos quadros da fase 2 da cabeça de cima"""
    a = np.array(orig.convert('RGBA'))
    w, h = CELS[0]
    for k in range(47, 78):
        x0, y0 = (k % 13) * w, (k // 13) * h
        if y0 + h > a.shape[0]: break
        f = a[y0:y0 + h, x0:x0 + w]
        for y in range(h):
            for x in range(w):
                # tudo à esquerda da cabeça, a nuvem roxa atrás dela e os rabiscos da raiz da nuvem embaixo
                if x < 60 or (x < 84 and roxo(f[y, x])) or (x < 76 and y > 56): f[y, x] = 0
    return Image.fromarray(a, 'RGBA')

if __name__ == '__main__':
    pasta, original, saida = sys.argv[1], sys.argv[2], sys.argv[3]
    sem_nuvem(Image.open(original)).save(os.path.join(saida, 'HidraCabeca0.png'), optimize=True)
    pescocos(pasta).save(os.path.join(saida, 'HidraPescoco.png'), optimize=True)
