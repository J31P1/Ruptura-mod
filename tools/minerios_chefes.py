# Folhas dos minérios de chefe (veios que surgem quando o chefe cai), no formato do jogo base.
# Mesmo método do blocos_vanilla.py (molde do jogo recolorido por nível de brilho), mas com a paleta escrita à mão:
# uma rampa para a rocha e outra para o minério. Molde 7 = minério maciço (metade escura vira rocha, metade clara vira metal);
# moldes 63 e 68 = pedra com cristais (os pixels saturados do molde viram o minério).
# Uso: python3 minerios_chefes.py [prévia.png]
import sys
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
V = R + '/arte/vanilla/tiles'
OUT = R + '/src/Ruptura/Content/Biomas/Blocos'


def h(c):
    c = c.lstrip('#')
    return (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16))


def rampa(cores, n=64):
    cs = np.array([h(c) for c in cores], float)
    t = np.linspace(0, len(cs) - 1, n)
    i = np.minimum(t.astype(int), len(cs) - 2)
    f = (t - i)[:, None]
    return (cs[i] * (1 - f) + cs[i + 1] * f).round().astype(np.uint8)


# nome: (molde, rocha, minério, fração de rocha no molde 7)
MINERIOS = {
    'MinerioSucata': (7, ['#1e1a18', '#3a3430', '#5a524a', '#7c7266'], ['#5a2a10', '#9a4c1c', '#c87a3a', '#dcae7c', '#f0e0c8'], 0.5),
    'MinerioCristalCantante': (68, ['#1c1424', '#342640', '#52405e', '#74607e', '#9a88a0'], ['#7c4484', '#c080c4', '#f0bcec', '#fff0ff'], 0),
    'MinerioPerolaParada': (63, ['#101c2c', '#1e3448', '#324e66', '#4c6c84', '#6c8ea4'], ['#6a9aa8', '#a8d4d8', '#dcf2f0', '#ffffff'], 0),
    'MinerioPrataOnirica': (7, ['#0c1024', '#1c2444', '#303c68', '#465688'], ['#4a5a9a', '#7a8cd0', '#a8b8f0', '#d4dcff', '#ffffff'], 0.5),
    'MinerioLimiar': (7, ['#16161c', '#2c2c38', '#484858', '#646474'], ['#6a5624', '#a48c3c', '#d4bc64', '#f0e09c', '#fffce0'], 0.55),
    'MinerioBronzeAfogado': (7, ['#0c1c1c', '#1c3434', '#305050', '#487070'], ['#5e3a1c', '#96652e', '#c9984a', '#f2d488', '#fff4c8'], 0.5),
    'MinerioCarvaoHidra': (63, ['#08070a', '#16131a', '#28242e', '#3e3844', '#58525e'], ['#c8440e', '#ff7a1a', '#ffb43a', '#ffe88a'], 0),
    'MinerioFerroCego': (7, ['#100c0c', '#241c1a', '#3c302c', '#544440'], ['#3a4a66', '#5c7494', '#8ea8c4', '#c0d8e8', '#f0faff'], 0.55),
    'MinerioMicelio': (68, ['#0c1020', '#1a2038', '#2c3458', '#444e7c', '#6470a0'], ['#3c5cd8', '#7ca4ff', '#b8d4ff', '#f0f8ff'], 0),
    'MinerioCeuTrincado': (68, ['#2c3450', '#4a5880', '#7084b0', '#9cb0d8', '#c8d8f0'], ['#d8a828', '#ffe060', '#fff8b0', '#ffffff'], 0),
    'MinerioHeliolita': (63, ['#140c08', '#2c1c10', '#4a301c', '#6c4a2c', '#8a6640'], ['#1a0c04', '#f07c10', '#ffb84a', '#ffecb8'], 0),
    'MinerioRochaRunica': (63, ['#1a1c16', '#34382c', '#545a46', '#787e64', '#a0a688'], ['#d88414', '#ffc444', '#fff2b0', '#ffffff'], 0),
    'MinerioLataoPrimevo': (7, ['#14100c', '#2a2218', '#463a28', '#62523a'], ['#6a5214', '#a48424', '#d4b040', '#f0d878', '#fffac8'], 0.45),
    'MinerioPrataDeFuso': (7, ['#0a0614', '#1a1030', '#30204e', '#4a346e'], ['#6a7088', '#a0a8bc', '#d0d6e2', '#f0f2f8', '#ffffff'], 0.55),
    'MinerioFioDoVeu': (68, ['#0a0818', '#181434', '#2c2458', '#463a80', '#6856a8'], ['#a07cf0', '#d0b8ff', '#f0e4ff', '#ffffff'], 0),
    'MinerioPorcelana': (63, ['#1c1820', '#383040', '#584c64', '#7c6e8a', '#a496b0'], ['#d8b040', '#f4f0e4', '#fcfcff', '#ffffff'], 0),
    'MinerioFioCriacao': (68, ['#050408', '#100c18', '#1e1830', '#30284c', '#483c6c'], ['#ffd27a', '#fff4c0', '#c8f0ff', '#ffffff'], 0),
}

terra = Image.open(f'{V}/Tiles_0.png').convert('RGBA')
cores_terra = {tuple(p) for p in np.array(terra).reshape(-1, 4) if p[3] > 0}


def lum(a):
    return a[..., 0] * 0.3 + a[..., 1] * 0.59 + a[..., 2] * 0.11


def sat(a):
    mx = a[..., :3].max(-1).astype(float)
    mn = a[..., :3].min(-1).astype(float)
    return np.where(mx > 0, (mx - mn) / np.maximum(mx, 1), 0)


def gerar(nome):
    molde, rocha, minerio, corte = MINERIOS[nome]
    tpl = np.array(Image.open(f'{V}/Tiles_{molde}.png').convert('RGBA'))
    a = tpl[..., 3] > 0
    eh_terra = np.zeros(a.shape, bool)
    for y, x in zip(*np.nonzero(a)):
        if tuple(tpl[y, x]) in cores_terra:
            eh_terra[y, x] = True
    out = tpl.copy()
    L = lum(tpl.astype(float))
    if molde == 7:
        classe = a & ~eh_terra
        vals = L[classe]
        q = np.argsort(np.argsort(vals)) / max(1, len(vals) - 1)
        rr, rm = rampa(rocha), rampa(minerio)
        cores = np.where((q < corte)[:, None],
                         rr[np.clip((q / max(corte, 1e-6) * 63).astype(int), 0, 63)],
                         rm[np.clip(((q - corte) / max(1 - corte, 1e-6) * 63).astype(int), 0, 63)])
        out[classe, :3] = cores
    else:
        eh_gema = a & ~eh_terra & (sat(tpl) > 0.42)
        eh_base = a & ~eh_terra & ~eh_gema
        for classe, r in ((eh_base, rampa(rocha)), (eh_gema, rampa(minerio))):
            vals = L[classe]
            q = np.argsort(np.argsort(vals)) / max(1, len(vals) - 1)
            out[classe, :3] = r[(q * 63).astype(int)]
    Image.fromarray(out).save(f'{OUT}/{nome}.png')
    return out


if __name__ == '__main__':
    folhas = {n: gerar(n) for n in MINERIOS}
    print(len(folhas), 'folhas')
    if len(sys.argv) > 1:
        from PIL import ImageDraw
        nomes = list(folhas)
        cw, ch = 108 * 3 + 10, 54 * 3 + 16
        cols = 6
        lin = (len(nomes) + cols - 1) // cols
        im = Image.new('RGBA', (cw * cols, ch * lin), (50, 52, 70, 255))
        d = ImageDraw.Draw(im)
        for k, n in enumerate(nomes):
            c = Image.fromarray(folhas[n]).crop((0, 0, 108, 54)).resize((324, 162), Image.NEAREST)
            x, y = (k % cols) * cw + 5, (k // cols) * ch + 14
            im.alpha_composite(c, (x, y))
            d.text((x, y - 12), n, fill=(255, 255, 140, 255))
        im.save(sys.argv[1])
