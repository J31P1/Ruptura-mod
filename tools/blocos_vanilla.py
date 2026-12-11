# Folhas de blocos no formato do jogo base (288x270, mesmos recortes e cantos), recoloridas com a paleta da arte do mod.
# O molde é a folha do jogo base (arte/vanilla/tiles); cada pixel vira a cor da nossa paleta no mesmo nível de brilho.
# Pixels de terra (as junções com a terra) ficam como no jogo. Pixels saturados do molde (gemas, minério) usam a
# paleta das partes brilhantes da nossa arte. Uso: python3 blocos_vanilla.py (cwd=/tmp)
import colorsys
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
V = R + '/arte/vanilla/tiles'
OUT = R + '/src/Ruptura/Content/Biomas/Blocos'

# nome: (molde, usa gemas do molde, saturação mínima da gema na nossa arte)
BLOCOS = {
    'LamaEnferrujada': (59, False, 0),
    'PedraAcida': (63, True, 0.45),
    'ChapaEnferrujada': (1, False, 0),
    'MinerioFerrugita': (7, True, 0.5),
    'PedraDoGeodo': (25, False, 0),
    'VidroDoGeodo': (68, True, 0.25),
    'NoduloDeGeodo': (63, True, 0.3),
    'MinerioQuartzoVivo': (68, True, 0.35),
}

terra = Image.open(f'{V}/Tiles_0.png').convert('RGBA')
cores_terra = {tuple(p) for p in np.array(terra).reshape(-1, 4) if p[3] > 0}


def lum(a):
    return a[..., 0] * 0.3 + a[..., 1] * 0.59 + a[..., 2] * 0.11


def sat(a):
    mx = a[..., :3].max(-1).astype(float)
    mn = a[..., :3].min(-1).astype(float)
    return np.where(mx > 0, (mx - mn) / np.maximum(mx, 1), 0)


def rampa(px, n=64):
    # cores da arte ordenadas por brilho, amostradas em n quantis
    if len(px) == 0:
        return None
    o = px[np.argsort(lum(px.astype(float)))]
    # corta os extremos (pontinhos soltos da arte) para a paleta ficar uniforme
    idx = np.linspace(len(o) * 0.04, (len(o) - 1) * 0.9, n).astype(int)
    return o[idx, :3]


for nome, (molde, gemas, smin) in BLOCOS.items():
    arte = np.array(Image.open(f'{OUT}/{nome}_base.png').convert('RGBA'))
    # tira a moldura escura de 3 px de cada variante de 32 px
    m = np.zeros(arte.shape[:2], bool)
    for v in range(arte.shape[1] // 32):
        m[3:29, v * 32 + 3:v * 32 + 29] = True
    px = arte[m & (arte[..., 3] > 0)]
    if nome == 'LamaEnferrujada':
        px = px[px[:, 0].astype(int) >= px[:, 2].astype(int) + 12]   # só os tons de lama e ferrugem
    s = sat(px)
    if gemas:
        r_base = rampa(px[s < smin]) if (s < smin).sum() > 50 else rampa(px)
        r_gema = rampa(px[s >= smin]) if (s >= smin).sum() > 20 else r_base
    else:
        r_base = r_gema = rampa(px)

    tpl = np.array(Image.open(f'{V}/Tiles_{molde}.png').convert('RGBA'))
    a = tpl[..., 3] > 0
    eh_terra = np.zeros(a.shape, bool)
    if molde not in (0, 59):
        for y, x in zip(*np.nonzero(a)):
            if tuple(tpl[y, x]) in cores_terra:
                eh_terra[y, x] = True
    st = sat(tpl)
    eh_gema = a & ~eh_terra & (st > 0.42 if gemas else np.zeros(a.shape, bool))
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
    Image.fromarray(out).save(f'{OUT}/{nome}.png')
    print(nome, 'molde', molde, 'base', eh_base.sum(), 'gema', eh_gema.sum(), 'terra', eh_terra.sum())
