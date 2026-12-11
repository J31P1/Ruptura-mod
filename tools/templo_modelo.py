# limpa o ruído, abre o corredor do piso e a câmara do altar, e grava o modelo em C#
import numpy as np, json, sys
from collections import deque
m = np.load('/tmp/templo/modelo.npy').copy()
meta = json.load(open('/tmp/templo/modelo.json'))
H, W = m.shape; piso = meta['piso']; cx = meta['centro']
# 1) ruído: grupos pequenos de escuro (galhos das árvores do fundo) que não encostam em outro material
vis = np.zeros_like(m, bool); tirados = 0
for j in range(H):
    for i in range(W):
        if m[j, i] != 3 or vis[j, i]: continue
        q = deque([(j, i)]); vis[j, i] = True; comp = []; toca = False
        while q:
            a, b = q.popleft(); comp.append((a, b))
            for da in (-1, 0, 1):
                for db in (-1, 0, 1):
                    c, d = a + da, b + db
                    if not (0 <= c < H and 0 <= d < W): continue
                    if m[c, d] == 3 and not vis[c, d]: vis[c, d] = True; q.append((c, d))
                    elif m[c, d] not in (0, 3): toca = True
        if len(comp) <= 12 and not toca:
            for a, b in comp: m[a, b] = 0
            tirados += len(comp)
print('ruído tirado', tirados)
# 2) códigos: . vazio, c nuvem, m mármore, d escuro, g ouro, p roxo (parede), b roxo aceso, l luz, f piso, x gema, s fumaça (parede)
cod = {0:'.', 1:'c', 2:'m', 3:'d', 4:'g', 5:'p', 6:'b', 7:'l', 8:'f', 9:'x', 10:'s'}
g = np.vectorize(lambda k: cod[int(k)])(m).astype('<U1')
parede = {'m':'M', 'd':'D', 'g':'G', 'b':'B', 'l':'L', 'c':'C', 'f':'M', 'x':'B'}
# colunas do corpo (tem algo acima do piso)
cols = [i for i in range(W) if any(g[j, i] not in ('.', 'c', 's') for j in range(max(0, piso - 60), piso))]
c0, c1 = min(cols), max(cols)
def abrir(j0, j1, i0, i1):
    for j in range(j0, j1 + 1):
        for i in range(i0, i1 + 1):
            if 0 <= j < H and 0 <= i < W and g[j, i] in parede: g[j, i] = parede[g[j, i]]
# corredor de 4 blocos de altura em cima do piso, de ponta a ponta do corpo
abrir(piso - 4, piso - 1, c0, c1)
# câmara do altar (6x4) e da Fenda (6x6) em cima dele, no centro
ax = cx - 3
abrir(piso - 12, piso - 1, ax - 2, ax + 7)
# piso firme embaixo do altar e do corredor
for i in range(c0, c1 + 1):
    if g[piso, i] in ('.', 'p', 's') or g[piso, i].isupper(): g[piso, i] = 'f'
linhas = [''.join(g[j]) for j in range(H)]
meta.update({'altarX': ax, 'altarY': piso - 4, 'corpo0': c0, 'corpo1': c1})
json.dump(meta, open('/tmp/templo/modelo.json', 'w'))
out = sys.argv[1]
with open(out, 'w', encoding='utf-8') as f:
    f.write('// Gerado por tools/templo_modelo.py a partir da construção que o João mandou (um bloco por letra). Não editar à mão.\n')
    f.write('// . vazio, c nuvem, m mármore, d escuro, g ouro, p roxo (parede), b roxo aceso, l luz, f piso, x gema, s fumaça (parede);\n')
    f.write('// maiúsculas: a parede do mesmo material (corredor e câmara do altar abertos para o jogador passar).\n')
    f.write('namespace Ruptura.Content.Templos;\n\npublic static class ModeloTemplo\n{\n')
    f.write(f'    public const int Largura = {W}, Altura = {H}, Piso = {piso}, AltarX = {ax}, AltarY = {piso - 4}, Corpo0 = {c0}, Corpo1 = {c1};\n\n')
    f.write('    public static readonly string[] Linhas =\n    {\n')
    for l in linhas: f.write(f'        "{l}",\n')
    f.write('    };\n}\n')
print(meta)
