# Gera as texturas do menu animado para o mod (src/Ruptura/Assets/Menu) a partir das camadas.
# Máscaras e halos ficam opacos em tons de cinza (fundo preto) para somar com BlendState de soma pura.
import json, math, os
import numpy as np
from PIL import Image, ImageFilter
R = '/mnt/project-files/ruptura/arte/menu/'; C = R + 'camadas/'
O = '/mnt/project-files/ruptura/src/Ruptura/Assets/Menu/'; os.makedirs(O, exist_ok=True)
W, H = 640, 360
def alfa(n): return np.array(Image.open(C + n).convert('RGBA'))[..., 3].astype(np.float32) / 255
def cinza(m, nome):
    g = (np.clip(m, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(np.dstack([g, g, g, np.full_like(g, 255)])).save(O + nome)
def halo(m, r): return np.array(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(np.float32) / 255
Image.open(C + 'base.png').convert('RGBA').save(O + 'base.png')
ag = json.load(open(C + 'agulhas.json'))
for a in ag: Image.open(C + a['arquivo']).convert('RGBA').save(O + a['arquivo'])
mk = {k: alfa(f'b_{k}.png') for k in ['fios', 'ouro', 'borda', 'horizonte', 'lava', 'cachoeira', 'fogo']}
for k in ['ouro', 'borda', 'lava', 'fogo']: cinza(mk[k], f'm_{k}.png')
for k, r in [('borda', 3), ('ouro', 4), ('horizonte', 5), ('lava', 4), ('fogo', 6)]: cinza(halo(mk[k], r), f'h_{k}.png')
Y, X = np.mgrid[0:H, 0:W]
def folha(m, frames, func, nome):
    ys, xs = np.where(m > 0); x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    q = [(m * func(k))[y0:y1, x0:x1] for k in range(frames)]
    cinza(np.concatenate(q, 0), nome); return [int(x0), int(y0), int(x1 - x0), int(y1 - y0), frames]
info = {}
# brilho descendo pelos fios: fase = t*0.6, 16 quadros por ciclo
info['fios'] = folha(mk['fios'], 16, lambda k: (((Y * 0.09 - k / 16 + (X * 0.37 % 1.0)) % 1.0) < 0.12).astype(np.float32), 'fios_brilho.png')
# cachoeiras: deslocamento de 1 px a cada 1/16 s, ciclo de 7 px
info['cachoeira'] = folha(mk['cachoeira'], 7, lambda k: (((Y - k + (X * 0.61 % 1.0) * 7) % 7) < 1.2).astype(np.float32), 'cachoeira.png')
# névoa: ruído que se repete na horizontal, alfa já com o recorte e o esmaecimento nas bordas
def ruido(w, h, esc, seed):
    g = np.random.default_rng(seed).random((h // esc + 2, w // esc + 1)); g = np.concatenate([g, g[:, :1]], 1)
    im = Image.fromarray((g * 255).astype(np.uint8)).resize(((w // esc + 1) * esc, (h // esc + 2) * esc), Image.BICUBIC)
    return np.array(im).astype(np.float32)[:h, :w] / 255
for i, (esc, seed) in enumerate([(22, 1), (14, 2)]):
    n = ruido(W, 70, esc, seed); al = np.clip((n - 0.45) * 2.2, 0, 1) * np.sin(np.linspace(0, math.pi, 70))[:, None]
    a8 = (al * 255).astype(np.uint8); Image.fromarray(np.dstack([np.full_like(a8, 255)] * 3 + [a8])).save(O + f'nevoa{i+1}.png')
# logo e o brilho da fenda violeta
logo = Image.open(R + 'final/logo_lore.png').convert('RGBA'); logo.save(O + 'logo.png')
la = np.array(logo).astype(np.float32) / 255
br = ((la[..., 2] > 0.7) & (la[..., 0] > 0.5) & (la[..., 1] < 0.55) & (la[..., 3] > 0.5)).astype(np.float32)
pad = 12; brp = np.pad(br, pad)
cinza(brp, 'logo_brilho.png'); cinza(halo(brp, 3), 'logo_halo.png'); info['logo_pad'] = pad
# partículas: colunas do fundo do rasgo para as motas douradas
borda_ys = [np.where(mk['borda'][:, x] > 0)[0] for x in range(W)]
info['motas'] = [[x, int(borda_ys[x].max())] for x in range(W) if len(borda_ys[x])][::6]
info['agulhas'] = [[a['x'], a['y']] for a in ag]
info['estrelas'] = json.load(open(C + 'estrelas.json'))
json.dump(info, open('/tmp/menu_info.json', 'w')); print({k: (v if not isinstance(v, list) or len(v) < 8 else len(v)) for k, v in info.items()})
Image.new('RGBA', (1, 1), (0, 0, 0, 0)).save('/mnt/project-files/ruptura/src/Ruptura/Backgrounds/BlankPixel.png') if os.makedirs('/mnt/project-files/ruptura/src/Ruptura/Backgrounds', exist_ok=True) is None else None
