# Ferreiro Cego: caminhada das três fases feita no código, com as pernas recortadas da própria arte.
# uso: python3 pernas_ferreiro.py <folha original> <folha nova> [painel.png]
import sys
from PIL import Image
sys.path.insert(0, __file__.rsplit('/', 1)[0])
from boneco import *

L, A, C = 160, 147, 12
N_ORIG = 138
orig = Image.open(sys.argv[1]).convert('RGBA')
import numpy as np
_a = np.array(orig.crop((0, 0, C * L, 12 * A)))
for i in range(N_ORIG, 144):
    _a[(i // C) * A:(i // C) * A + A, (i % C) * L:(i % C) * L + L] = 0
orig = Image.fromarray(_a)
Q = lambda i: quadro(orig, i, L, A, C)

F1 = [([(47, 104.5), (66.5, 104.5), (66.5, 116), (63, 119), (62, 128), (57, 131), (56, 139.5), (37, 139.5), (37, 128), (45, 116), (47, 108)], 104, 118),
      ([(99, 105), (111, 108.5), (111.5, 117), (109, 121), (109, 127), (118.5, 131), (118.5, 139.5), (93.5, 139.5), (93.5, 119), (97, 117), (97, 110)], 105, 118)]
F2 = [([(52.5, 97), (66, 97), (66.5, 109), (64, 113), (62, 118), (58, 127.5), (44, 127.5), (44, 119), (49, 110), (52.5, 104)], 97, 109),
      ([(93.5, 90), (104, 88), (109, 98), (108.5, 106), (106, 110), (106, 116), (113, 120), (113, 127.5), (92.5, 127.5), (92.5, 106), (93.5, 100)], 91, 105)]
F3 = [([(69, 108), (82, 108), (84, 118), (84, 126), (76, 129), (70, 133), (68, 146.5), (53, 146.5), (53, 133), (60, 125), (66, 116)], 108, 122),
      ([(108.5, 102), (118, 100), (126, 106), (128, 118), (125, 124), (122, 128), (122, 134), (129.5, 138), (129.5, 146.5), (105.5, 146.5), (105.5, 126), (108.5, 122)], 102, 124)]

N = 6
grupos = [
    ('F1Passo', andar_recorte([Q(i) for i in (0, 1, 3, 4, 6, 7)], Q(0), F1, N, tg=0.18, levanta=5, dobra=0.24)),
    ('F2Passo', andar_recorte([Q(52 + i) for i in (0, 1, 2, 2, 1, 0)], Q(52), F2, N, tg=0.2, levanta=5, dobra=0.26)),
    ('F3Passo', andar_recorte([Q(95 + i) for i in (0, 1, 3, 4, 6, 7)], Q(95), F3, N, tg=0.17, levanta=5, dobra=0.24)),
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
    painel(todos, sys.argv[3], 3, 6)
