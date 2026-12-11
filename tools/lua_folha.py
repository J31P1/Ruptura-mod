# ANTIGO: a folha de quadros foi trocada pelas peças de tools/lua_realista.py (que agora escreve o FolhaLua.g.cs). Não rodar.
# Monta a arte do Senhor da Lua Restaurado (fase 4 do Senhor da Lua) a partir de arte/bruto/chefes/00_lua_restaurada:
# folha do corpo inteiro (anim_v3), ícone da cabeça, fundo, tentáculo e braço soltos (golpes), a lua que cai (desenhada aqui,
# sem gerar nada) e os sons. Gera Content/NPCs/Chefes/LuaRestaurada/FolhaLua.g.cs.
# Uso: python3 lua_folha.py   (rodar com cwd=/tmp)
import os, json, subprocess, math, random
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
BR = R + '/arte/bruto'
D = BR + '/chefes/00_lua_restaurada'
SRC = R + '/src/Ruptura'
OUT = SRC + '/Content/NPCs/Chefes/LuaRestaurada'
SONS = SRC + '/Assets/Sons/Chefes/SenhorDaLuaRestaurado'
NOME = 'SenhorDaLuaRestaurado'

# pontos medidos no quadro parado (256 px): centro da caixa principal (tronco), cabeça, coração, mãos
PONTOS = {'Tronco': (128, 112), 'Cabeca': (128, 50), 'Coracao': (128, 94), 'MaoE': (50, 137), 'MaoD': (205, 137), 'Tentaculos': (128, 165)}
ESCALA = 8  # desenhado a 8x no jogo (o dobro do Senhor da Lua do jogo base)


def abre(n):
    return Image.open(f'{D}/anim_v3/{n}.png').convert('RGBA')


ANIMS = [
    ('idle', [abre(f'corpo_idle_{i:02d}') for i in range(9)]),
    ('rugido', [abre(f'corpo_rugido_{i:02d}') for i in range(9)]),
    ('pilares', [abre(f'corpo_pilares_{i:02d}') for i in range(9)]),
    ('morte', [abre(f'corpo_morte_a_{i:02d}') for i in range(9)] + [abre(f'corpo_morte_b_{i:02d}') for i in range(1, 9)]),
]


def bbox_uniao(ims, lim=20):
    U = None
    for im in ims:
        bb = im.getchannel('A').point(lambda v: 255 if v > lim else 0).getbbox()
        if bb:
            U = bb if U is None else (min(U[0], bb[0]), min(U[1], bb[1]), max(U[2], bb[2]), max(U[3], bb[3]))
    return U


def folha(lista, limite=2048, pad=2):
    todos = [im for _, ims in lista for im in ims]
    x0, y0, x1, y1 = bbox_uniao(todos)
    W0, H0 = todos[0].size
    x0, y0, x1, y1 = max(0, x0 - pad), max(0, y0 - pad), min(W0, x1 + pad), min(H0, y1 + pad)
    w, h = x1 - x0, y1 - y0
    cols = max(1, min(len(todos), limite // w))
    rows = (len(todos) + cols - 1) // cols
    img = Image.new('RGBA', (cols * w, rows * h))
    idx, tab = 0, {}
    for nome, ims in lista:
        tab[nome] = (idx, len(ims))
        for im in ims:
            img.alpha_composite(im.crop((x0, y0, x1, y1)), (idx % cols * w, idx // cols * h))
            idx += 1
    return img, w, h, cols, tab, (x0, y0)


def icone(im, lado=44):
    c = im.crop(bbox_uniao([im]))
    # só a cabeça e o peito: o corpo inteiro fica pequeno demais no ícone
    c = c.crop((c.width // 2 - 32, 14, c.width // 2 + 32, 84))
    k = lado / max(c.size)
    c = c.resize((max(1, round(c.width * k)), max(1, round(c.height * k))), Image.LANCZOS)
    a = np.array(c); a[..., 3] = np.where(a[..., 3] > 110, 255, 0)
    return Image.fromarray(a)


def recorta(p):
    im = Image.open(p).convert('RGBA')
    return im.crop(bbox_uniao([im]))


def lua(n=96, seed=7):
    """Lua em pixel art: disco claro com sombra à direita, mares escuros e crateras. n px de lado."""
    rnd = random.Random(seed)
    a = np.zeros((n, n, 4), dtype=np.uint8)
    c = (n - 1) / 2; r = n / 2 - 1
    crat = [(rnd.uniform(0.15, 0.85) * n, rnd.uniform(0.15, 0.85) * n, rnd.uniform(2, n * 0.09)) for _ in range(14)]
    mares = [(n * 0.38, n * 0.4, n * 0.17), (n * 0.6, n * 0.62, n * 0.13), (n * 0.3, n * 0.68, n * 0.09)]
    pal = [(28, 52, 58), (52, 92, 96), (88, 140, 136), (140, 196, 182), (196, 236, 220), (232, 252, 244)]
    for y in range(n):
        for x in range(n):
            dx, dy = x - c, y - c
            d = math.hypot(dx, dy)
            if d > r:
                continue
            z = math.sqrt(max(0.0, 1 - (d / r) ** 2))
            luz = 0.25 + 0.75 * max(0.0, (-dx / r) * 0.55 + (-dy / r) * 0.35 + z * 0.75)
            for mx, my, mr in mares:
                if math.hypot(x - mx, y - my) < mr:
                    luz -= 0.18
            for cx, cy, cr in crat:
                e = math.hypot(x - cx, y - cy)
                if e < cr:
                    luz -= 0.22 if (x - cx) + (y - cy) > 0 else -0.08
                elif e < cr + 1.2:
                    luz += 0.1
            if d > r - 1.5:
                luz = min(luz, 0.35)
            i = max(0, min(len(pal) - 1, int(luz * (len(pal) - 0.01))))
            a[y, x] = (*pal[i], 255)
    return Image.fromarray(a)


os.makedirs(OUT, exist_ok=True)
img, w, h, cols, tab, (ox, oy) = folha(ANIMS)
img.save(f'{OUT}/{NOME}.png')
icone(ANIMS[0][1][0]).save(f'{OUT}/{NOME}_Head_Boss.png')
Image.open(f'{BR}/fundos/lua_restaurada/00.png').convert('RGB').save(f'{OUT}/{NOME}_Fundo.png')
recorta(f'{D}/tentaculo_c/00.png').save(f'{OUT}/Tentaculo.png')
recorta(f'{D}/braco/00.png').save(f'{OUT}/Braco.png')
lua().save(f'{OUT}/Lua.png')

# sons
os.makedirs(SONS, exist_ok=True)
sons = []
sd = f'{R}/audio/sfx/chefes/00_lua_restaurada'
for f in sorted(os.listdir(sd)):
    if f.endswith('.wav'):
        o = f'{SONS}/{f[:-4]}.ogg'
        if not os.path.exists(o):
            subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', f'{sd}/{f}', '-ac', '1', '-c:a', 'libvorbis', '-q:a', '4', o], check=True)
        sons.append(f[:-4])

# centro do quadro recortado, em coordenadas do quadro original
fcx, fcy = ox + w / 2, oy + h / 2
tx, ty = PONTOS['Tronco']
cs = ['// Gerado por tools/lua_folha.py: não editar à mão.', 'using Microsoft.Xna.Framework;', '',
      'namespace Ruptura.Content.NPCs.Chefes.LuaRestaurada;', '', 'public static class FolhaLua', '{',
      f'    public const int L = {w}, A = {h}, Colunas = {cols}, EscalaDesenho = {ESCALA};']
for a, (i, n) in tab.items():
    cs.append(f'    public static readonly Anim {a.capitalize()} = new({i}, {n});')
cs.append('    // desvio do desenho em relação ao centro da caixa (tronco), já na escala do jogo')
cs.append(f'    public static Vector2 Desvio => new({(fcx - tx) * ESCALA:.1f}f, {(fcy - ty) * ESCALA:.1f}f);')
cs.append('    // pontos do corpo em relação ao centro da caixa, já na escala do jogo (olhando para a frente)')
for k, (x, y) in PONTOS.items():
    if k == 'Tronco':
        continue
    cs.append(f'    public static Vector2 {k} => new({(x - tx) * ESCALA:.1f}f, {(y - ty) * ESCALA:.1f}f);')
cs.append('    public static readonly string[] Sons = { ' + ', '.join(f'"{s}"' for s in sons) + ' };')
cs.append('}')
open(f'{OUT}/FolhaLua.g.cs', 'w').write('\n'.join(cs) + '\n')
print(img.size, (w, h, cols), tab, (ox, oy), sons)
