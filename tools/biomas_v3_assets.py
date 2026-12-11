# Arte da Cicatriz Celeste e da Forja Sem Sol (V3), a partir do que já foi gerado:
# - blocos no formato do jogo base (molde de arte/vanilla/tiles recolorido com a paleta da nossa arte, como blocos_vanilla.py);
# - inimigos: 9 quadros de andar + 9 de atacar (64 px) em tira vertical recortada;
# - fundos (3 camadas da Cicatriz, a Forja e a Chuva de Estilhaços) e os ícones dos debuffs.
# Escreve em Content/Biomas e gera Content/Biomas/BiomasV3.g.cs. Uso: python3 biomas_v3_assets.py (cwd=/tmp)
import os
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
BR = R + '/arte/bruto'
V = R + '/arte/vanilla/tiles'
OUT = R + '/src/Ruptura/Content/Biomas'

# nome: (bioma, colunas da folha 8x8 para a base, colunas para as gemas ou None, molde, saturação mínima da gema, brilho médio)
# A base tira os cristais ciano (g - r > 35) e as rachaduras de lava (saturação alta); o brilho médio clareia as folhas escuras.
BLOCOS = {
    'PedraCelestePartida': ('cicatriz', [0, 2], None, 1, 1.0, 82),
    'NuvemEstrelada': ('cicatriz', [1], None, 0, 1.0, 0),
    'VidroCeleste': ('cicatriz', [3, 4], None, 1, 1.0, 0),
    'TijoloEstelar': ('cicatriz', [7], None, 1, 1.0, 70),
    'MinerioCelestita': ('cicatriz', [0, 2], [0], 63, 0.38, 82),
    'RochaDeEscoria': ('forja', [3], None, 1, 0.5, 58),
    'BasaltoRachado': ('forja', [4, 5], [4, 5], 68, 0.5, 60),
    'ChapaDeAco': ('forja', [0], None, 1, 1.0, 70),
    'TijoloDaForja': ('forja', [1], None, 1, 0.5, 60),
    'MinerioAcoSemSol': ('forja', [0], [5], 63, 0.5, 66),
    'GradeDeVapor': ('forja', [6], None, 1, 1.0, 84),
}
INIMIGOS = {
    'cicatriz': ['ave_estelar', 'olho_celestita', 'fragmento_vivo', 'espectro_fenda', 'fera_rocha_celeste'],
    'forja': ['sentinela_andante', 'torreta_tripe', 'slime_derretido', 'automato_fornalha', 'anao_broca', 'cao_escoria', 'diabrete_fornalha'],
}
FUNDOS = ['cicatriz_longe', 'cicatriz_meio', 'cicatriz_perto', 'forja', 'evento_chuva_estilhacos']
BUFFS = {'Calor': 24}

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
    if len(px) == 0:
        return None
    o = px[np.argsort(lum(px.astype(float)))]
    idx = np.linspace(len(o) * 0.04, (len(o) - 1) * 0.9, n).astype(int)
    return o[idx, :3]


def pixels(bioma, cols):
    # miolo de cada variante (sem a moldura escura de 3 px), nas 8 linhas das colunas pedidas
    out = []
    for c in cols:
        for row in range(8):
            a = np.array(Image.open(f'{BR}/blocos/{bioma}/{row * 8 + c:02d}.png').convert('RGBA').resize((32, 32), Image.NEAREST))
            out.append(a[3:29, 3:29].reshape(-1, 4))
    return np.concatenate(out)


os.makedirs(f'{OUT}/Blocos', exist_ok=True)
cores = {}
def clarear(r, alvo):
    if not alvo:
        return r
    m = lum(r.astype(float)).mean()
    f = min(2.5, max(0.6, alvo / max(1.0, m)))
    return np.clip(r.astype(float) * f, 0, 255).astype(np.uint8)


for nome, (bioma, cbase, cgema, molde, smin, alvo) in BLOCOS.items():
    px = pixels(bioma, cbase)
    if bioma == 'cicatriz' and nome != 'VidroCeleste':
        px = px[px[:, 1].astype(int) - px[:, 0].astype(int) <= 35]
    s = sat(px)
    r_base = rampa(px) if bioma == 'cicatriz' else (rampa(px[s < smin]) if (s < smin).sum() > 50 else rampa(px))
    r_base = clarear(r_base, alvo)
    if cgema:
        pg = pixels(bioma, cgema)
        if bioma == 'cicatriz':
            sel = (pg[:, 1].astype(int) - pg[:, 0].astype(int) > 35) & (lum(pg.astype(float)) > 90)
        else:
            sel = sat(pg) >= smin
        r_gema = rampa(pg[sel]) if sel.sum() > 20 else r_base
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
    eh_gema = a & ~eh_terra & ((st > 0.42) if cgema else np.zeros(a.shape, bool))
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
    Image.fromarray(out).save(f'{OUT}/Blocos/{nome}.png')
    # ícone do item: um bloco inteiro do molde (quadro 18,18 = miolo liso)
    Image.fromarray(out[18:34, 18:34]).save(f'{OUT}/Blocos/{nome}_Item.png')
    m = r_base.mean(0) if not cgema else r_gema.mean(0)
    cores[nome] = tuple(int(x) for x in m)
    print(nome, 'molde', molde, 'base', eh_base.sum(), 'gema', eh_gema.sum())

# inimigos
os.makedirs(f'{OUT}/Inimigos', exist_ok=True)
quadros = {}
for bioma, nomes in INIMIGOS.items():
    for n in nomes:
        d = f'{BR}/inimigos/anim/{bioma}'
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
    Image.open(f'{BR}/fundos/{f}/00.png').convert('RGBA').save(f'{OUT}/Fundos/{pascal(f)}.png')
os.makedirs(f'{OUT}/Buffs', exist_ok=True)
for nome, i in BUFFS.items():
    Image.open(f'{BR}/itens/B01/{i:02d}.png').convert('RGBA').save(f'{OUT}/Buffs/{nome}.png')

cs = ['// Gerado por tools/biomas_v3_assets.py: não editar à mão.', 'namespace Ruptura.Content.Biomas;', '', 'public static class ArteBiomasV3', '{']
for n, (w, h) in quadros.items():
    cs.append(f'    public const int {n}L = {w}, {n}A = {h};')
cs.append('}')
open(f'{OUT}/BiomasV3.g.cs', 'w').write('\n'.join(cs) + '\n')
print(quadros)
print(cores)
