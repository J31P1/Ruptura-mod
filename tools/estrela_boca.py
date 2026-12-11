# Folha da boca da Estrela Devoradora: abrir e fechar a boca, 9 quadros por fase (4 fases), no mesmo recorte de
# 154x150 da folha principal. Os quadros brutos (160x160) vêm de arte/bruto/chefes/26_estrela/anim/f{fase}_boca_NN.png.
# Na fase 4 o miolo preto do buraco negro sai transparente da geração: aqui ele volta a ser preto.
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

R = '/mnt/project-files/ruptura'
B = R + '/arte/bruto/chefes/26_estrela/anim/'
OUT = R + '/src/Ruptura/Content/NPCs/Chefes/EstrelaDevoradora/EstrelaDevoradoraBoca.png'
L, A, N = 154, 150, 9
X0, Y0 = (160 - L) // 2, (160 - A) // 2

def limpa(a, lim=24):
    a = a.copy(); a[a[..., 3] < lim] = 0; a[a[..., 3] >= lim, 3] = 255
    return a

folha = np.zeros((4 * A, N * L, 4), np.uint8)
for fase in (1, 2, 3, 4):
    ref = limpa(np.array(Image.open(B + f'f{fase}_idle_00.png').convert('RGBA')))
    miolo = None
    if fase == 4:
        # o disco preto do quadro de referência
        escuro = (ref[..., 3] > 0) & (ref[..., :3].max(-1) < 40)
        r, n = ndi.label(escuro)
        t = ndi.sum(escuro, r, range(1, n + 1))
        miolo = ndi.binary_dilation(r == (1 + int(np.argmax(t))), iterations=2)
    for i in range(N):
        a = limpa(np.array(Image.open(B + f'f{fase}_boca_{i:02d}.png').convert('RGBA')))
        if fase == 4:
            solido = a[..., 3] > 0
            furo = (ndi.binary_fill_holes(solido) & ~solido) | (miolo & ~solido)
            # só o furo do meio: componentes grandes
            r, n = ndi.label(furo)
            for k in range(1, n + 1):
                m = r == k
                if m.sum() >= 60: a[m] = (7, 4, 14, 255)
        folha[(fase - 1) * A:fase * A, i * L:(i + 1) * L] = a[Y0:Y0 + A, X0:X0 + L]
Image.fromarray(folha).save(OUT)
print('EstrelaDevoradoraBoca', folha.shape[1], 'x', folha.shape[0])
P = Image.new('RGBA', (folha.shape[1], folha.shape[0]), (70, 70, 70, 255)); P.alpha_composite(Image.fromarray(folha))
P.convert('RGB').save('/tmp/pf/estrela/boca_folha.png')
