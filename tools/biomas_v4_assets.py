# Arte da Floresta Petrificada (V4), a partir do que já foi gerado:
# - blocos no formato do jogo base (molde de arte/vanilla/tiles recolorido com a paleta da nossa arte, como biomas_v3_assets.py);
#   aqui a folha de arte é organizada por linhas, então cada bloco lista os índices dos quadros de onde tira as cores;
# - inimigos: 9 quadros de andar + 9 de atacar (64 px) em tira vertical recortada;
# - as 3 camadas do fundo.
# Escreve em Content/Biomas e gera Content/Biomas/BiomasV4.g.cs. Uso: python3 biomas_v4_assets.py (cwd=/tmp)
import os
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
BR = R + '/arte/bruto'
V = R + '/arte/vanilla/tiles'
OUT = R + '/src/Ruptura/Content/Biomas'

AMBAR = list(range(0, 16))
# nome: (quadros da base, filtro da base, quadros da gema ou None, molde, brilho médio)
# filtros: 'pedra' = só os pixels pouco saturados (tira o âmbar), 'tudo' = todos, 'verde' = só o musgo
BLOCOS = {
    'TerraPetrificada': ([27, 28, 38, 39], 'tudo', None, 0, 62),   # primeiro: a rampa dela pinta a borda de terra dos outros
    'PedraPetrificada': (AMBAR, 'pedra', None, 1, 78),
    'MusgoPetrificado': (list(range(40, 48)), 'verde', None, 1, 84),
    'TroncoPetrificado': ([27, 28], 'tudo', None, 0, 96),
    'CopaPetrificada': (list(range(40, 48)), 'verde', None, 25, 74),
    'TijoloRunico': ([32, 33, 34, 35, 36, 37], 'tudo', None, 1, 96),
    'MinerioAmbarFossil': (AMBAR, 'pedra', AMBAR, 63, 78),
}
INIMIGOS = ['golem_pedra', 'lobo_fossil', 'arvore_petrificada', 'besouro_ambar', 'cervo_pedra', 'javali_pedra', 'vespa_ambar']
FUNDOS = ['floresta_longe', 'floresta_meio', 'floresta_perto']

terra = Image.open(f'{V}/Tiles_0.png').convert('RGBA')
cores_terra = {tuple(p) for p in np.array(terra).reshape(-1, 4) if p[3] > 0}


def pascal(s):
    return ''.join(p.capitalize() for p in s.split('_'))


def lum(a):
    return a[..., 0] * 0.3 + a[..., 1] * 0.59 + a[..., 2] * 0.11


def sat(a):
    mx = a[..., :3].max(-1).astype(float)
    mn = a[..., :3].min(-1).astype(float)
    return np.where(mx > 0, (mx - mn) / np.maximum(mx, 1), 0)


def rampa(px, n=64):
    o = px[np.argsort(lum(px.astype(float)))]
    idx = np.linspace(len(o) * 0.04, (len(o) - 1) * 0.9, n).astype(int)
    return o[idx, :3]


def pixels(indices):
    out = []
    for i in indices:
        a = np.array(Image.open(f'{BR}/blocos/floresta/{i:02d}.png').convert('RGBA').resize((32, 32), Image.NEAREST))
        out.append(a[3:29, 3:29].reshape(-1, 4))
    return np.concatenate(out)


def clarear(r, alvo):
    m = lum(r.astype(float)).mean()
    f = min(2.5, max(0.6, alvo / max(1.0, m)))
    return np.clip(r.astype(float) * f, 0, 255).astype(np.uint8)


os.makedirs(f'{OUT}/Blocos', exist_ok=True)
cores = {}
for nome, (ibase, filtro, igema, molde, alvo) in BLOCOS.items():
    px = pixels(ibase)
    s = sat(px)
    if filtro == 'pedra':
        px = px[s < 0.42]
    elif filtro == 'verde':
        sel = (px[:, 1].astype(int) >= px[:, 0].astype(int)) & (px[:, 1].astype(int) >= px[:, 2].astype(int) - 12)
        px = px[sel]
    r_base = clarear(rampa(px), alvo)
    if igema:
        pg = pixels(igema)
        sel = (sat(pg) >= 0.55) & (pg[:, 0].astype(int) > pg[:, 2].astype(int) + 60) & (lum(pg.astype(float)) > 90)
        r_gema = rampa(pg[sel])
    else:
        r_gema = r_base
    tpl = np.array(Image.open(f'{V}/Tiles_{molde}.png').convert('RGBA'))
    a = tpl[..., 3] > 0
    eh_terra = np.zeros(a.shape, bool)
    if molde not in (0, 59):
        for y, x in zip(*np.nonzero(a)):
            if tuple(tpl[y, x]) in cores_terra:
                eh_terra[y, x] = True
    st = sat(tpl)
    eh_gema = a & ~eh_terra & ((st > 0.42) if igema else np.zeros(a.shape, bool))
    eh_base = a & ~eh_terra & ~eh_gema
    out = tpl.copy()
    L = lum(tpl.astype(float))
    for classe, r in ((eh_base, r_base), (eh_gema, r_gema)):
        if classe.sum() == 0:
            continue
        vals = L[classe]
        ordem = np.argsort(np.argsort(vals))
        q = ordem / max(1, len(vals) - 1)
        out[classe, :3] = r[(q * (len(r) - 1)).astype(int)]
    # a borda de terra dos moldes de pedra vira a nossa terra petrificada, para as junções ficarem da mesma família
    if eh_terra.sum() > 0 and 'TerraPetrificada' in cores:
        rt = cores['_rampa_terra']
        vals = L[eh_terra]
        q = np.argsort(np.argsort(vals)) / max(1, len(vals) - 1)
        out[eh_terra, :3] = rt[(q * (len(rt) - 1)).astype(int)]
    Image.fromarray(out).save(f'{OUT}/Blocos/{nome}.png')
    Image.fromarray(out[18:34, 18:34]).save(f'{OUT}/Blocos/{nome}_Item.png')
    m = r_base.mean(0) if not igema else r_gema.mean(0)
    cores[nome] = tuple(int(x) for x in m)
    if nome == 'TerraPetrificada':
        cores['_rampa_terra'] = r_base
    print(nome, 'molde', molde, 'base', eh_base.sum(), 'gema', eh_gema.sum(), 'terra', eh_terra.sum())

os.makedirs(f'{OUT}/Inimigos', exist_ok=True)
quadros = {}
d = f'{BR}/inimigos/anim/floresta'
for n in INIMIGOS:
    fs = [f'{d}/{n}_mover_{i:02d}.png' for i in range(9)] + [f'{d}/{n}_atacar_{i:02d}.png' for i in range(9)]
    ims = [Image.open(f).convert('RGBA') for f in fs]
    U = None
    for im in ims:
        bb = im.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox()
        if bb:
            U = bb if U is None else (min(U[0], bb[0]), min(U[1], bb[1]), max(U[2], bb[2]), max(U[3], bb[3]))
    W, H = ims[0].size
    x0, y0, x1, y1 = max(0, U[0] - 1), max(0, U[1] - 1), min(W, U[2] + 1), min(H, U[3] + 1)
    w, h = x1 - x0, y1 - y0
    tira = Image.new('RGBA', (w, h * 18))
    for k, im in enumerate(ims):
        tira.alpha_composite(im.crop((x0, y0, x1, y1)), (0, k * h))
    tira.save(f'{OUT}/Inimigos/{pascal(n)}.png')
    quadros[pascal(n)] = (w, h)

os.makedirs(f'{OUT}/Fundos', exist_ok=True)
for f in FUNDOS:
    im = Image.open(f'{BR}/fundos/{f}/00.png').convert('RGBA')
    im.save(f'{OUT}/Fundos/{pascal(f)}.png')
    print(f, im.size)

cs = ['// Gerado por tools/biomas_v4_assets.py: não editar à mão.', 'namespace Ruptura.Content.Biomas;', '', 'public static class ArteBiomasV4', '{']
for n, (w, h) in quadros.items():
    cs.append(f'    public const int {n}L = {w}, {n}A = {h};')
cs.append('}')
open(f'{OUT}/BiomasV4.g.cs', 'w').write('\n'.join(cs) + '\n')
print(quadros)
print({k: v for k, v in cores.items() if not k.startswith('_')})
