# Sineiro Afogado, fase 2: separa o sino do corpo para a batida no chão ser animada pelo jogo (sino solto na corrente).
# Quadro 138 = corpo da fase 2 sem o sino; quadro 139 = o sino sozinho com a argola no centro do quadro.
# Uso: python3 sineiro_sino.py <folha.png> [previa.png]   (reescreve a folha no lugar; pode rodar de novo sem estragar)
import sys
from PIL import Image
import numpy as np

L = A = 119; COLS = 17
BASE = 52          # F2Idle, primeiro quadro
CORPO, SINO = 138, 139

def quadro(im, i): return im.crop(((i % COLS) * L, (i // COLS) * A, (i % COLS) * L + L, (i // COLS) * A + A))

def dentro(x, y, pts):
    d = False; j = len(pts) - 1
    for i in range(len(pts)):
        xi, yi = pts[i]; xj, yj = pts[j]
        if ((yi > y) != (yj > y)) and (x < (xj - xi) * (y - yi) / (yj - yi + 1e-9) + xi): d = not d
        j = i
    return d

# contorno do sino no quadro 52 (com a argola e o elo pendurado nela)
POLI = [(8, 18), (30, 15), (47, 13), (57, 15), (61, 20), (61, 29), (55, 31), (54, 41), (49, 48), (41, 55), (32, 60), (21, 60), (7, 41)]
ARGOLA = (53, 19)   # por onde a corrente segura o sino

im = Image.open(sys.argv[1]).convert('RGBA')
f = np.array(quadro(im, BASE))
corpo = f.copy(); sino = np.zeros_like(f)
for y in range(A):
    for x in range(L):
        if f[y, x, 3] == 0: continue
        if dentro(x + 0.5, y + 0.5, POLI):
            sino[y, x] = f[y, x]; corpo[y, x] = 0
        elif x < 74 and y < 27 and x >= 55:
            corpo[y, x] = 0            # corrente entre a argola e a mão: o jogo redesenha
        elif (x < 44 and y < 99) or (x < 62 and y < 36):
            corpo[y, x] = 0            # gotas que pingavam do sino
# corrente sobrando do lado direito: fica, é a folga que o Sineiro solta

# sino centrado pela argola
dx, dy = 59 - ARGOLA[0], 59 - ARGOLA[1]
s2 = np.zeros_like(f)
for y in range(A):
    for x in range(L):
        if sino[y, x, 3] and 0 <= x + dx < L and 0 <= y + dy < A: s2[y + dy, x + dx] = sino[y, x]

arr = np.array(im)
for i, q in ((CORPO, corpo), (SINO, s2)):
    x0, y0 = (i % COLS) * L, (i // COLS) * A
    arr[y0:y0 + A, x0:x0 + L] = q
Image.fromarray(arr, 'RGBA').save(sys.argv[1])
if len(sys.argv) > 2:
    p = Image.new('RGBA', (L * 2 * 6, A * 6), (46, 48, 66, 255))
    for k, q in enumerate((corpo, s2)):
        qi = Image.fromarray(q, 'RGBA').resize((L * 6, A * 6), Image.NEAREST)
        p.paste(qi, (k * L * 6, 0), qi)
    p.save(sys.argv[2])
print('ok')
