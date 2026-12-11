# Carcereiro do Véu: caminhada das fases 1 e 2 feita no código, com as pernas recortadas da própria arte.
# (a fase 3 é um espectro sem pernas: flutua)
# uso: python3 pernas_carcereiro.py <folha original> <folha nova> [painel.png]
import sys
import numpy as np
from PIL import Image
sys.path.insert(0, __file__.rsplit('/', 1)[0])
from boneco import *

L, A, C = 127, 128, 16
N_ORIG = 124
orig = Image.open(sys.argv[1]).convert('RGBA')
_a = np.array(orig.crop((0, 0, C * L, 8 * A)))
for i in range(N_ORIG, 128):
    _a[(i // C) * A:(i // C) * A + A, (i % C) * L:(i % C) * L + L] = 0
orig = Image.fromarray(_a)
Q = lambda i: quadro(orig, i, L, A, C)

F1 = [([(36.5, 88), (52.5, 88), (53, 104), (52, 116), (50, 121), (50, 128), (29, 128), (29, 121), (33, 117), (34, 104), (36.5, 96)], 90, 103),
      ([(89, 89), (96, 88), (99, 96), (98, 106), (96, 112), (98, 116), (102.5, 119), (102.5, 128), (79.5, 128), (79.5, 112), (80.5, 100), (89, 100)], 92, 105)]
F2 = [([(38, 92), (50, 90), (52, 98), (46, 104), (40, 110), (40, 120), (26, 120), (26, 110), (30, 102), (34, 95)], 92, 103),
      ([(72, 96), (88, 93), (92, 100), (92, 106), (94, 109), (94, 116), (72, 116), (70, 106)], 95, 104)]

N = 8
grupos = [
    ('F1Passo', andar_recorte([Q(i) for i in range(8)], Q(0), F1, N, tg=0.2, levanta=5, dobra=0.26)),
    ('F2Passo', andar_recorte([Q(43 + i % 4) for i in range(8)], Q(43), F2, N, tg=0.22, levanta=5, dobra=0.28)),
]
todos = [q for _, g in grupos for q in g]
nova, ini = nova_folha(orig, L, A, C, todos)
nova.save(sys.argv[2])
i = ini
for nome, g in grupos:
    print(f'    static readonly Anim {nome} = new({i}, {len(g)});')
    i += len(g)
print('folha', nova.size, 'quadros', i)
if len(sys.argv) > 3:
    painel(todos, sys.argv[3], 3, 8)
