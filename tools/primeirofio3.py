"""Completa a folha da fase 3 do Primeiro Fio.

A arte original (quadros de 144x144) tem a trama cortada em linha reta nas quatro bordas do quadro. Este script
refaz a folha em quadros de 192x192: a trama continua para fora por espelhamento (um xadrez de fios espelhado
continua sendo um xadrez de fios) e termina num contorno redondo e desfiado, com fios soltos de tamanhos
diferentes, em vez de um corte de régua.

uso: python3 primeirofio3.py <original.png> <destino.png>
"""
import sys, math, random
from PIL import Image
import numpy as np

L = 144; C = 14; N = 192; PAD = (N - L) // 2
C0, C1 = 2, 141          # caixa do desenho dentro do quadro original

def contorno(seed=7):
    """raio de corte por ângulo (720 fatias): base ondulada + fios soltos."""
    rnd = random.Random(seed)
    n = 720
    base = [0.0] * n
    for h, amp in ((3, 3.0), (5, 2.2), (9, 1.4)):
        f = rnd.uniform(0, math.tau)
        for i in range(n):
            base[i] += amp * math.sin(h * i / n * math.tau + f)
    fio = [0.0] * n
    i = 0
    while i < n:
        larg = rnd.choice((2, 2, 3, 3, 4))
        v = rnd.choice((0, 0, 1, 2, 3, 5, 7, 9, 11, 13, 14))
        for k in range(larg):
            fio[(i + k) % n] = v
        i += larg
    return [min(93.0, 74.0 + base[i] * 0.8 + fio[i]) for i in range(n)]

def limpar(g, d):
    """tira os pedacinhos de fio que ficaram soltos do corpo depois do corte (ilhas pequenas na borda)."""
    op = g[..., 3] > 20
    visto = np.zeros(op.shape, dtype=bool)
    H, W = op.shape
    for y, x in zip(*np.nonzero(op & (d > 64))):
        if visto[y, x]:
            continue
        pilha = [(y, x)]; visto[y, x] = True; ilha = []
        grande = False
        while pilha:
            cy, cx = pilha.pop()
            ilha.append((cy, cx))
            if len(ilha) > 40 or d[cy, cx] <= 64:
                grande = True
            for dy in (-1, 0, 1):
                for dx in (-1, 0, 1):
                    ny, nx = cy + dy, cx + dx
                    if 0 <= ny < H and 0 <= nx < W and op[ny, nx] and not visto[ny, nx]:
                        visto[ny, nx] = True
                        if not grande or d[ny, nx] > 64:
                            pilha.append((ny, nx))
                        if d[ny, nx] <= 64:
                            grande = True
        if not grande and len(ilha) < 9:
            for cy, cx in ilha:
                g[cy, cx] = 0

def refazer(orig):
    a = np.array(orig.convert('RGBA'))
    linhas = a.shape[0] // L
    out = np.zeros((linhas * N, C * N, 4), dtype=np.uint8)
    raio = contorno()
    # mapa de espelhamento e máscara, iguais para todos os quadros (a borda não pisca)
    idx = np.zeros(N, dtype=np.int64)
    for x in range(N):
        s = x - PAD
        if s < C0: s = 2 * C0 - s
        if s > C1: s = 2 * C1 - s
        idx[x] = min(max(s, 0), L - 1)
    yy, xx = np.mgrid[0:N, 0:N]
    cx = cy = (N - 1) / 2.0
    d = np.hypot(xx - cx, yy - cy)
    ang = (np.arctan2(yy - cy, xx - cx) % math.tau) / math.tau * 720
    corte = np.array(raio)[ang.astype(np.int64) % 720]
    dentro = d <= corte
    # perto da ponta o fio escurece um pouco (some no escuro em vez de acabar aceso)
    apaga = np.clip((corte - d) / 7.0, 0.0, 1.0)
    brilho = 0.62 + 0.38 * apaga
    for q in range(linhas * C):
        x0 = (q % C) * L; y0 = (q // C) * L
        f = a[y0:y0 + L, x0:x0 + L]
        g = f[idx][:, idx].copy()
        g[~dentro] = 0
        limpar(g, d)
        rgb = g[..., :3].astype(np.float32) * brilho[..., None]
        g[..., :3] = np.clip(rgb, 0, 255).astype(np.uint8)
        X0 = (q % C) * N; Y0 = (q // C) * N
        out[Y0:Y0 + N, X0:X0 + N] = g
    return Image.fromarray(out, 'RGBA')

if __name__ == '__main__':
    refazer(Image.open(sys.argv[1])).save(sys.argv[2], optimize=True)
