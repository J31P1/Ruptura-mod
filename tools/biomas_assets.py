# Arte dos biomas da V1 (Pântano de Ferrugem e Geodo Uivante) a partir do que já foi gerado:
# - blocos: 8 variantes de 32 px de cada tipo (arte/bruto/blocos/<bioma>), em folha de 256x32, mais bordas e folha provisória;
# - inimigos: 9 quadros de andar + 9 de atacar (64 px) em tira vertical recortada;
# - fundos (3 camadas do Pântano e o subterrâneo do Geodo) e os ícones dos debuffs.
# Escreve em Content/Biomas e gera Content/Biomas/Biomas.g.cs. Uso: python3 biomas_assets.py (cwd=/tmp)
import os, json, shutil
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
BR = R + '/arte/bruto'
OUT = R + '/src/Ruptura/Content/Biomas'
for sub in ('Blocos', 'Inimigos', 'Fundos', 'Buffs'):
    os.makedirs(f'{OUT}/{sub}', exist_ok=True)

# nome da classe: (bioma, coluna da folha 8x8 de variantes)
BLOCOS = {
    'LamaEnferrujada': ('pantano', 5), 'PedraAcida': ('pantano', 2), 'MinerioFerrugita': ('pantano', 1), 'ChapaEnferrujada': ('pantano', 0),
    'PedraDoGeodo': ('geodo', 6), 'NoduloDeGeodo': ('geodo', 1), 'MinerioQuartzoVivo': ('geodo', 0), 'VidroDoGeodo': ('geodo', 2),
}
INIMIGOS = ['mosca_ferrugem', 'slime_acido', 'sapo_ferrugem', 'golem_sucata', 'enguia_ferrugem', 'rastejador_engrenagem',
            'morcego_vidro', 'redemoinho_uivante', 'golem_quartzo', 'aranha_cristal', 'tartaruga_geodo', 'lobo_cristal', 'escorpiao_cristal']
FUNDOS = ['pantano_longe', 'pantano_meio', 'pantano_perto', 'pantano_sub', 'geodo']
BUFFS = {'Ferrugem': 0, 'AcidoDoBrejo': 1, 'Estilhaco': 3}


def pascal(s):
    return ''.join(p.capitalize() for p in s.split('_'))


def bordas(base, destino):
    a = np.array(base).astype(np.float32)
    rgb = a[..., :3].reshape(-1, 3); lum = rgb @ [0.3, 0.59, 0.11]
    escuro = rgb[lum <= np.percentile(lum, 8)].mean(0) * 0.6
    claro = rgb[lum >= np.percentile(lum, 92)].mean(0)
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
    Image.fromarray(out.clip(0, 255).astype(np.uint8)).save(destino)


cores = {}
for nome, (bioma, col) in BLOCOS.items():
    vs = []
    for row in range(8):
        im = Image.open(f'{BR}/blocos/{bioma}/{row * 8 + col:02d}.png').convert('RGBA').resize((32, 32), Image.NEAREST)
        a = np.array(im); a[..., 3] = 255
        vs.append(Image.fromarray(a))
    folha = Image.new('RGBA', (256, 32))
    for k, v in enumerate(vs):
        folha.paste(v, (k * 32, 0))
    folha.save(f'{OUT}/Blocos/{nome}_base.png')
    bordas(vs[0], f'{OUT}/Blocos/{nome}_bordas.png')
    prov = Image.new('RGBA', (288, 270), (0, 0, 0, 0))
    for fy in range(15):
        for fx in range(16):
            prov.paste(vs[0].crop(((fx % 2) * 16, (fy % 2) * 16, (fx % 2) * 16 + 16, (fy % 2) * 16 + 16)), (fx * 18, fy * 18))
    prov.save(f'{OUT}/Blocos/{nome}.png')
    vs[0].crop((8, 8, 24, 24)).save(f'{OUT}/Blocos/{nome}_Item.png')
    m = np.array(vs[0])[..., :3].reshape(-1, 3).mean(0)
    cores[nome] = tuple(int(x) for x in m)

# inimigos: tira vertical com os 18 quadros recortados pela união
quadros = {}
for n in INIMIGOS:
    bioma = 'pantano' if INIMIGOS.index(n) < 6 else 'geodo'
    d = f'{BR}/inimigos/anim/{bioma}'
    fs = [f'{d}/{n}_mover_{i:02d}.png' for i in range(9)] + [f'{d}/{n}_atacar_{i:02d}.png' for i in range(9)]
    ims = [Image.open(f).convert('RGBA') for f in fs]
    U = None
    for im in ims:
        bb = im.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox()
        if bb:
            U = bb if U is None else (min(U[0], bb[0]), min(U[1], bb[1]), max(U[2], bb[2]), max(U[3], bb[3]))
    x0, y0, x1, y1 = max(0, U[0] - 1), max(0, U[1] - 1), min(64, U[2] + 1), min(64, U[3] + 1)
    w, h = x1 - x0, y1 - y0
    tira = Image.new('RGBA', (w, h * 18))
    for k, im in enumerate(ims):
        tira.alpha_composite(im.crop((x0, y0, x1, y1)), (0, k * h))
    tira.save(f'{OUT}/Inimigos/{pascal(n)}.png')
    quadros[pascal(n)] = (w, h)

for f in FUNDOS:
    Image.open(f'{BR}/fundos/{f}/00.png').convert('RGBA').save(f'{OUT}/Fundos/{pascal(f)}.png')
for nome, i in BUFFS.items():
    Image.open(f'{BR}/itens/B01/{i:02d}.png').convert('RGBA').save(f'{OUT}/Buffs/{nome}.png')

cs = ['// Gerado por tools/biomas_assets.py: não editar à mão.', 'namespace Ruptura.Content.Biomas;', '', 'public static class ArteBiomas', '{']
for n, (w, h) in quadros.items():
    cs.append(f'    public const int {n}L = {w}, {n}A = {h};')
cs.append('}')
open(f'{OUT}/Biomas.g.cs', 'w').write('\n'.join(cs) + '\n')
json.dump(cores, open('/tmp/biomas_cores.json', 'w'))
print(quadros)
print(cores)
