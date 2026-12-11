# aplica as máscaras (fora do corpo do templo só nuvem e fumaça), acha o piso e o centro, recorta e grava o modelo
import numpy as np, json
from collections import deque
from PIL import Image
g = np.load('/tmp/templo/grade2_bruta.npy').copy()
ny, nx = g.shape
# piso: a linha com mais magenta/rosado no meio
cont = [(int(((g[j, 70:205] == 9) | (g[j, 70:205] == 8)).sum()), j) for j in range(80, 130)]
piso = max(cont)[1]
print('piso na linha', piso, max(cont))
corpo = np.zeros_like(g, bool)
corpo[28:piso + 1, 74:202] = True
corpo[piso + 1:124, 116:160] = True       # pingente embaixo do centro
out = np.zeros_like(g)
for j in range(ny):
    for i in range(nx):
        k = g[j, i]
        if corpo[j, i]:
            out[j, i] = k
        elif k == 1:
            out[j, i] = 1
        elif k in (5, 6) and j < 80 and 112 <= i <= 165:
            out[j, i] = 10                 # fumaça (parede)
out[135:, :25] = 0
out[:, 270:] = 0
# dentro do corpo: nuvem pequena e solta é luz
vis = np.zeros_like(out, bool)
for j in range(ny):
    for i in range(nx):
        if out[j, i] != 1 or vis[j, i] or not corpo[j, i]: continue
        q = deque([(j, i)]); vis[j, i] = True; comp = []
        while q:
            a, b = q.popleft(); comp.append((a, b))
            for da, db in ((1,0),(-1,0),(0,1),(0,-1)):
                c, d = a + da, b + db
                if 0 <= c < ny and 0 <= d < nx and not vis[c, d] and out[c, d] == 1 and corpo[c, d]:
                    vis[c, d] = True; q.append((c, d))
        if len(comp) <= 6:
            for a, b in comp: out[a, b] = 7
# linha do piso: sólida por todo o corpo (piso rosado), mantendo as gemas
for i in range(74, 202):
    if out[piso, i] not in (9,):
        if out[piso, i] != 0 or (out[piso, i - 1] != 0 and out[piso, i + 1] != 0):
            out[piso, i] = 8
# recorte
ys, xs = np.where(out != 0)
y0, y1, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max()
m = out[y0:y1 + 1, x0:x1 + 1]
# centro: coluna de simetria do corpo
corpoCols = np.where((out[28:piso + 1] != 0).any(axis=0))[0]
cx = int(round((corpoCols.min() + corpoCols.max()) / 2))
print('recorte', (x0, y0, x1, y1), 'tamanho', m.shape[::-1], 'centro col', cx - x0, 'piso linha', piso - y0)
np.save('/tmp/templo/modelo.npy', m)
json.dump({'piso': int(piso - y0), 'centro': int(cx - x0), 'w': int(m.shape[1]), 'h': int(m.shape[0])}, open('/tmp/templo/modelo.json', 'w'))
cores = {0:(95,110,245),1:(240,245,255),2:(185,185,195),3:(70,70,78),4:(200,160,60),5:(110,60,180),6:(150,40,255),7:(255,250,120),8:(215,180,185),9:(230,40,220),10:(150,90,220)}
o = np.zeros(m.shape + (3,), np.uint8)
for k, c in cores.items(): o[m == k] = c
Image.fromarray(o).resize((m.shape[1] * 5, m.shape[0] * 5), Image.NEAREST).save('/tmp/templo/modelo.png')
print(np.bincount(m.ravel(), minlength=11))
