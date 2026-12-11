# Separa o fundo do menu (arte/menu/lore_fundo/00.png, 640x360) em camadas para a animação.
# Saída em arte/menu/camadas/: base.png, fios.png, agulhas (agulha_N.png + agulhas.json), máscaras de brilho (b_*.png), estrelas.json
import json, os
import numpy as np
from PIL import Image
from scipy import ndimage as nd

R = '/mnt/project-files/ruptura/arte/menu/'
O = R + 'camadas/'
os.makedirs(O, exist_ok=True)
src = np.array(Image.open(R + 'sem_cristais/fundo.png').convert('RGB'))   # versão sem os cristais roxos
im = src.astype(float) / 255
H, W, _ = im.shape
r, g, b = im[..., 0], im[..., 1], im[..., 2]
mx = im.max(2); mn = im.min(2); d = mx - mn + 1e-6
h = np.zeros_like(mx)
m = mx == r; h[m] = ((g - b) / d)[m] % 6
m = mx == g; h[m] = ((b - r) / d)[m] + 2
m = mx == b; h[m] = ((r - g) / d)[m] + 4
h *= 60; s = d / (mx + 1e-6); v = mx
Y, X = np.mgrid[0:H, 0:W]

def caixa(x0, y0, x1, y1): return (X >= x0) & (X < x1) & (Y >= y0) & (Y < y1)

# vazio (céu estrelado dentro do rasgo): escuro e ligado ao ponto (300,60)
escuro = (v < 0.27) & (Y < 130)
lab, nl = nd.label(escuro)
vazio = np.zeros_like(escuro)
for i, sl in enumerate(nd.find_objects(lab), 1):
    comp = lab[sl] == i
    cy = (sl[0].start + sl[0].stop) / 2
    if comp.sum() > 300 and cy < 80 and sl[1].start > 80 and sl[1].stop < 600:
        vazio[sl] |= comp
vazio_cheio = nd.binary_fill_holes(vazio)
cor_vazio = np.median(src[vazio], axis=0).astype(np.uint8)

ouro = (h > 25) & (h < 65) & (s > 0.3) & (v > 0.4) & (Y < 230)
tear = caixa(238, 38, 346, 112)            # o tear dourado
feixe = caixa(312, 100, 348, 215)          # o feixe de luz até a montanha
borda = nd.binary_dilation(vazio_cheio, iterations=3)
# fios pendurados: tons dourados abaixo da borda de baixo do rasgo
rasgo = nd.binary_dilation(vazio_cheio, iterations=4)
fundo_rasgo = np.full(W, -1)
for x in range(W):
    ys = np.where(rasgo[:, x])[0]
    if len(ys): fundo_rasgo[x] = ys.max()
dourado = (h > 18) & (h < 70) & (s > 0.18) & (v > 0.28)
abaixo = (fundo_rasgo[None, :] >= 0) & (Y > fundo_rasgo[None, :]) & (Y < np.minimum(fundo_rasgo[None, :] + 90, 175))
fios = dourado & abaixo & ~tear & ~feixe & ~((X < 115) & (Y > 88))
lf, nf = nd.label(fios, structure=np.ones((3, 3)))
tam = nd.sum(fios, lf, range(1, nf + 1))
fios = np.isin(lf, [i + 1 for i, t_ in enumerate(tam) if t_ >= 4])
fios_raiz = fundo_rasgo
mascara = caixa(345, 28, 414, 114) & vazio_cheio & ~escuro      # máscara de porcelana (vai para o logo)
mascara = nd.binary_fill_holes(nd.binary_closing(mascara, iterations=4))
mascara = nd.binary_dilation(mascara, iterations=2) & caixa(343, 26, 416, 116)

# agulhas: componentes claros e alongados dentro do vazio, fora da máscara e do tear
cor_vazio_tmp = np.median(src[vazio], axis=0).astype(int)
claro = vazio_cheio & ~escuro & ~mascara & ~tear & ~ouro
lab2, n2 = nd.label(nd.binary_dilation(claro, iterations=1))
agulhas = []
objs = nd.find_objects(lab2)
for i in range(1, n2 + 1):
    sl = objs[i - 1]
    hh, ww = sl[0].stop - sl[0].start, sl[1].stop - sl[1].start
    if max(hh, ww) >= 12:
        rem = nd.binary_dilation(lab2 == i, iterations=3) & vazio_cheio & ~mascara & ~tear
        spr = rem & ((np.abs(src.astype(int) - cor_vazio_tmp).sum(2) > 30) | (lab2 == i))
        agulhas.append((nd.find_objects(spr.astype(int))[0], spr, rem))

base = src.copy()
def apagar(msk, cor=None):
    """Troca os pixels da máscara por vizinhos de fora dela (ou por uma cor)."""
    global base
    if cor is not None:
        base[msk] = cor; return
    dist, (iy, ix) = nd.distance_transform_edt(msk, return_indices=True)
    base[msk] = base[iy[msk], ix[msk]]

anel_m = caixa(330, 16, 430, 126) & ~caixa(343, 26, 416, 116) & vazio & (v < 0.21)
apagar(mascara, np.median(src[anel_m], axis=0).astype(np.uint8))
for sl, mk, rem in agulhas: apagar(rem, cor_vazio)
# os fios ficam na base (o brilho deles anda pela máscara b_fios)
# sombra que sobra das agulhas grandes à direita: pinta com o céu do vazio em volta
caixa_sombra = caixa(412, 28, 474, 80) & vazio_cheio & ~mascara
anel = caixa(400, 20, 486, 92) & ~caixa(412, 28, 474, 80) & vazio & (v < 0.25)
base[caixa_sombra & (v < 0.55)] = np.median(src[anel], axis=0).astype(np.uint8)
# estrelas de volta no lugar da máscara apagada (poucas, fracas)
rng = np.random.default_rng(7)
for _ in range(10):
    yy, xx = np.argwhere(mascara)[rng.integers(mascara.sum())]
    base[yy, xx] = (180, 180, 220)

Image.fromarray(base).save(O + 'base.png')
f = np.zeros((H, W, 4), np.uint8); f[fios, :3] = src[fios]; f[fios, 3] = 255
Image.fromarray(f).save(O + 'fios.png')
info = []
for k, (sl, mk, rem) in enumerate(agulhas):
    a = np.zeros((H, W, 4), np.uint8); a[mk, :3] = src[mk]; a[mk, 3] = 255
    Image.fromarray(a[sl]).save(O + f'agulha_{k}.png')
    info.append({'x': int(sl[1].start), 'y': int(sl[0].start), 'arquivo': f'agulha_{k}.png'})
json.dump(info, open(O + 'agulhas.json', 'w'))

sum_agulhas = np.zeros_like(mascara)
for _sl, _mk, _rem in agulhas: sum_agulhas |= _rem
brilhos = {
    'fios': fios,
    'ouro': ouro & (tear | feixe | borda) & ~nd.binary_dilation(mascara, iterations=3),                      # tear, feixe e a costura dourada da borda
    'borda': (h > 250) & (h < 320) & (v > 0.45) & nd.binary_dilation(vazio_cheio, iterations=6) & ~vazio_cheio & ~tear,
    'cristal': (h > 265) & (h < 320) & (s > 0.3) & (v > 0.62) & (Y > 215),
    'horizonte': (h > 265) & (h < 320) & (s > 0.3) & (v > 0.62) & (Y > 192) & (Y <= 215),
    'lava': ((h < 28) | (h > 350)) & (s > 0.6) & (v > 0.55) & (Y > 240) & (X > 380),
    'cachoeira': (np.abs(r - g) < 0.1) & (b > 0.5) & (b - r > 0.3) & (caixa(588, 100, 608, 200) | caixa(486, 145, 502, 200) | caixa(226, 160, 240, 195)),
    'fogo': (h > 10) & (h < 60) & (s > 0.4) & (v > 0.65) & caixa(150, 218, 186, 252),
}
for k, mk in brilhos.items():
    a = np.zeros((H, W, 4), np.uint8); a[mk] = (255, 255, 255, 255)
    Image.fromarray(a).save(O + f'b_{k}.png')
estrelas = np.argwhere(vazio_cheio & (v > 0.5) & ~mascara & ~tear & (s < 0.35))
pick = [] if len(estrelas) == 0 else estrelas[rng.choice(len(estrelas), min(60, len(estrelas)), replace=False)]
json.dump([[int(x), int(y)] for y, x in pick], open(O + 'estrelas.json', 'w'))
print('fios', int(fios.sum()), 'mascara', int(mascara.sum()), 'agulhas', len(agulhas),
      {k: int(m.sum()) for k, m in brilhos.items()}, 'estrelas', len(pick), 'cor_vazio', cor_vazio)
