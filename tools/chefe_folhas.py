# Monta as folhas dos chefes da V1 a partir de arte/bruto/chefes/<pasta>/anim, mais lacaios, ícone da cabeça,
# fundo, molduras da barra de vida (com o miolo vazado) e sons. Gera Content/NPCs/Chefes/Folhas.g.cs.
# Uso: python3 chefe_folhas.py   (rodar com cwd=/tmp)
import os, json, subprocess
import numpy as np
from PIL import Image
from scipy import ndimage

R = '/mnt/project-files/ruptura'
BR = R + '/arte/bruto'
SRC = R + '/src/Ruptura'
OUT = SRC + '/Content/NPCs/Chefes'
SONS = SRC + '/Assets/Sons/Chefes'

CHEFES = {
    'CoroDeQuartzo': dict(pasta='02_coro', tema='celeste', fundo='chefe02_coro',
        anims=['f1_idle', 'f1_notas', 'f1_onda', 'trans_12', 'f2_idle', 'f2_rugido', 'trans_23', 'f3_idle', 'f3_explosao', 'morte'],
        lacaio=['lacaio_voo', 'lacaio_canto'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'MaeDasMares': dict(pasta='03_mae', tema='mar_gelo', fundo='chefe03_mae',
        anims=['f1_idle', 'f1_gotas', 'f1_onda', 'trans_12', 'f2_idle', 'f2_tempo', 'trans_23', 'f3_idle', 'f3_investida', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'MariposaDaVelaMorta': dict(pasta='17_mariposa', tema='natureza', fundo='chefe17_mariposa',
        anims=['f1_idle', 'f1_poeira', 'trans_12', 'f2_idle', 'f2_chamas', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle']),
    'EscaravelhoDasAreias': dict(pasta='18_escaravelho', tema='veu', fundo='chefe18_escaravelho',
        anims=['f1_andar', 'f1_cavar', 'trans_12', 'f2_andar', 'f2_fios', 'trans_23', 'f3_andar', 'f3_furia', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_andar', 'f2_andar', 'f3_andar']),
    'Lanterneira': dict(pasta='04_lanterneira', tema='carne', fundo='chefe04_lanterneira',
        anims=['f1_idle', 'f1_lanternas', 'f1_sumir', 'trans_12', 'f2_idle', 'f2_garras', 'trans_23', 'f3_idle', 'f3_erupcao', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'SineiroAfogado': dict(pasta='05_sineiro', tema='mar_gelo', fundo='chefe05_sineiro',
        anims=['f1_idle', 'f1_andar', 'f1_martelo', 'trans_12', 'f2_idle', 'f2_badalo', 'trans_23', 'f3_idle', 'f3_badalo', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'CavaleiroDoLimiar': dict(pasta='06_cavaleiro', tema='veu', fundo='chefe06_cavaleiro',
        anims=['f1_idle', 'f1_andar', 'f1_combo', 'f1_estocada', 'f1_aparar', 'trans_12', 'f2_idle', 'f2_chaves', 'f2_investida', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle']),
    'MatriarcaDaGeada': dict(pasta='19_matriarca', tema='mar_gelo', fundo='chefe19_matriarca',
        anims=['f1_correr', 'f1_bote', 'trans_12', 'f2_idle', 'f2_espinhos', 'trans_23', 'f3_idle', 'f3_tempestade', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_correr', 'f2_idle', 'f3_idle']),
    'LeviataDeCordas': dict(pasta='20_leviata', tema='natureza', fundo='chefe20_leviata',
        anims=['f1_nadar', 'f1_mordida', 'trans_12', 'f2_nadar', 'f2_debater', 'trans_23', 'f3_nadar', 'f3_investida', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_nadar', 'f2_nadar', 'f3_nadar']),
    # V3
    'HidraDeFuligem': dict(pasta='07_hidra', tema='celeste', fundo='chefe07_hidra',
        anims=['f1_idle', 'f1_andar', 'f1_sopro', 'f1_sopro2', 'trans_12', 'f2_idle', 'f2_mordida', 'trans_23', 'f3_idle', 'f3_tempestade', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'FerreiroCego': dict(pasta='08_ferreiro', tema='mecanico', fundo='chefe08_ferreiro',
        anims=['f1_idle', 'f1_andar', 'f1_martelada', 'trans_12', 'f2_idle', 'f2_golpe', 'trans_23', 'f3_idle', 'f3_bigorna', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'RainhaMicelia': dict(pasta='09_micelia', tema='natureza', fundo='chefe09_micelia',
        anims=['f1_idle', 'f1_andar', 'f1_esporos', 'trans_12', 'f2_idle', 'f2_colmeia', 'trans_23', 'f3_idle', 'f3_enxame', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'RainhaEspelho': dict(pasta='21_rainha_espelho', tema='celeste', fundo='chefe21_rainha_espelho',
        anims=['f1_idle', 'f1_reflexo', 'trans_12', 'f2_idle', 'f2_estilhacos', 'trans_23', 'f3_idle', 'f3_prisma', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'CarcereiroDoVeu': dict(pasta='22_carcereiro', tema='veu', fundo='chefe22_carcereiro',
        anims=['f1_andar', 'f1_corrente', 'trans_12', 'f2_idle', 'f2_fechadura', 'trans_23', 'f3_idle', 'f3_prisao', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_andar', 'f2_idle', 'f3_idle']),
    # V4
    'ArautoDaCicatriz': dict(pasta='10_arauto', tema='celeste', fundo='chefe10_arauto',
        anims=['f1_idle', 'f1_voo', 'f1_rajada', 'trans_12', 'f2_idle', 'f2_fenda', 'trans_23', 'f3_idle', 'f3_buraco', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'EclipseVivo': dict(pasta='11_eclipse', tema='veu', fundo='chefe11_eclipse',
        anims=['f1_idle', 'f1_flare', 'f1_olhar', 'trans_12', 'f2_idle', 'f2_chicote', 'trans_23', 'f3_idle', 'f3_devorar', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'ColossoPetrificado': dict(pasta='12_colosso', tema='natureza', fundo='chefe12_colosso',
        anims=['f1_idle', 'f1_andar', 'f1_soco', 'trans_12', 'f2_idle', 'f2_runas', 'trans_23', 'f3_idle', 'f3_desabar', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
    'EngrenagemPrimeva': dict(pasta='13_engrenagem', tema='mecanico', fundo='chefe13_engrenagem',
        anims=['f1_idle', 'f1_pistao', 'trans_12', 'f2_idle', 'f2_engrenagens', 'trans_23', 'f3_idle', 'f3_arco', 'trans_34', 'f4_idle', 'f4_sobrecarga', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle', 'f4_idle']),
    'ChagaBifronte': dict(pasta='23_chaga', tema='carne', fundo='chefe23_chaga',
        anims=['f1_andar', 'f1_mordida', 'trans_12', 'f2_andar', 'f2_cuspe', 'trans_23', 'f3_idle', 'f3_rugido', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_andar', 'f2_andar', 'f3_idle']),
    'SerpenteDeVidro': dict(pasta='24_serpente', tema='celeste', fundo='chefe24_serpente',
        anims=['cabeca_f1', 'cabeca_f2', 'cabeca_f3', 'laser'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['cabeca_f1', 'cabeca_f2', 'cabeca_f3']),
    'AlmiranteAfogado': dict(pasta='25_almirante', tema='mar_gelo', fundo='chefe25_almirante',
        anims=['f1_idle', 'f1_canhoes', 'trans_12', 'f2_idle', 'f2_abordagem', 'trans_23', 'f3_idle', 'f3_grito', 'morte'],
        lacaio=['lacaio_mover', 'lacaio_atacar'], idle=['f1_idle', 'f2_idle', 'f3_idle']),
}
BARRAS = {'carne': ((240, 75), (70, 76)), 'celeste': ((210, 80), (40, 80)), 'mar_gelo': ((225, 80), (75, 80)),
          'mecanico': ((206, 75), (41, 75)), 'natureza': ((225, 80), (55, 80)), 'veu': ((231, 80), (48, 80))}
NOTAS = json.load(open(BR + '/chefes/notas_anim.json'))


def pascal(s):
    return ''.join(p.capitalize() for p in s.split('_'))


def quadros(pasta, anim):
    d = f'{BR}/chefes/{pasta}/anim'
    fs = sorted(f for f in os.listdir(d) if f.startswith(anim + '_') and f[len(anim) + 1:-4].isdigit())
    ims = [Image.open(f'{d}/{f}').convert('RGBA') for f in fs]
    nota = NOTAS.get(f'{pasta}/{anim}', {})
    q = nota.get('quadros')
    if q:
        faixas = q if isinstance(q[0], list) else [q]
        keep = [i for a, b in faixas for i in range(a, b + 1) if i < len(ims)]
        ims = [ims[i] for i in keep]
    return ims


def bbox_uniao(ims, lim=20):
    U = None
    for im in ims:
        bb = im.getchannel('A').point(lambda v: 255 if v > lim else 0).getbbox()
        if bb:
            U = bb if U is None else (min(U[0], bb[0]), min(U[1], bb[1]), max(U[2], bb[2]), max(U[3], bb[3]))
    return U


def folha(lista, limite=2048, pad=2):
    """lista: [(nome, [quadros])] -> (imagem, w, h, colunas, {nome: (ini, n)}, caixa)"""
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


def barra(tema, T=55, it=3):
    im = np.array(Image.open(f'{BR}/barras/{tema}/00.png').convert('RGBA')).astype(int)
    a = im[..., 3]
    lum = im[..., 0] * 0.3 + im[..., 1] * 0.59 + im[..., 2] * 0.11
    dark = (a > 200) & (lum < T)
    op = ndimage.binary_opening(dark, iterations=it)
    lab, _ = ndimage.label(op)
    geo = {}
    for nome, (sx, sy) in zip(('slot', 'circ'), BARRAS[tema]):
        m = ndimage.binary_dilation(lab == lab[sy, sx], iterations=it + 1) & dark
        m = ndimage.binary_fill_holes(m)
        if nome == 'slot':  # corta vazamentos: só linhas e colunas com boa parte do miolo
            rows = m.sum(1); cols = m.sum(0)
            m &= (rows >= rows.max() * (0.85 if tema == 'mecanico' else 0.5))[:, None] & (cols >= cols.max() * 0.35)[None, :]
            im[m] = [0, 0, 0, 0]
        ys, xs = np.where(m)
        geo[nome] = (int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1)
    out = Image.fromarray(im.astype('uint8'))
    bx = out.getchannel('A').getbbox()
    out = out.crop(bx)
    os.makedirs(OUT + '/Barras', exist_ok=True)
    out.save(f'{OUT}/Barras/{pascal(tema)}.png')
    sx0, sy0, sx1, sy1 = geo['slot']; cx0, cy0, cx1, cy1 = geo['circ']
    return dict(w=out.width, h=out.height, sx=sx0 - bx[0], sy=sy0 - bx[1], sw=sx1 - sx0, sh=sy1 - sy0,
                cx=(cx0 + cx1) / 2 - bx[0], cy=(cy0 + cy1) / 2 - bx[1], cr=min(cx1 - cx0, cy1 - cy0) / 2)


def icone(im, lado=44):
    bb = bbox_uniao([im])
    c = im.crop(bb)
    k = lado / max(c.size)
    if k < 1:
        c = c.resize((max(1, round(c.width * k)), max(1, round(c.height * k))), Image.LANCZOS)
        a = np.array(c); a[..., 3] = np.where(a[..., 3] > 110, 255, 0); c = Image.fromarray(a)
    return c


def sons(nome, pasta):
    d = f'{R}/audio/sfx/chefes/{pasta}'
    if not os.path.isdir(d):
        return []
    os.makedirs(f'{SONS}/{nome}', exist_ok=True)
    feitos = []
    for f in sorted(os.listdir(d)):
        if not f.endswith('.wav'):
            continue
        o = f'{SONS}/{nome}/{f[:-4]}.ogg'
        if not os.path.exists(o):
            subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', f'{d}/{f}', '-ac', '1', '-c:a', 'libvorbis', '-q:a', '4', o], check=True)
        feitos.append(f[:-4])
    return feitos


cs = ['// Gerado por tools/chefe_folhas.py: não editar à mão.', 'namespace Ruptura.Content.NPCs.Chefes;', '',
      'public readonly struct Anim', '{', '    public readonly int Ini, N;', '    public Anim(int ini, int n) { Ini = ini; N = n; }', '}', '',
      'public readonly struct GeoBarra', '{',
      '    public readonly int W, H, SlotX, SlotY, SlotW, SlotH; public readonly float CircX, CircY, CircR;',
      '    public GeoBarra(int w, int h, int sx, int sy, int sw, int sh, float cx, float cy, float cr)',
      '    { W = w; H = h; SlotX = sx; SlotY = sy; SlotW = sw; SlotH = sh; CircX = cx; CircY = cy; CircR = cr; }', '}', '']
geos = {}
for tema in BARRAS:
    geos[tema] = barra(tema)
cs.append('public static class GeoBarras')
cs.append('{')
for tema, g in geos.items():
    cs.append(f'    public static readonly GeoBarra {pascal(tema)} = new({g["w"]}, {g["h"]}, {g["sx"]}, {g["sy"]}, {g["sw"]}, {g["sh"]}, {g["cx"]:.1f}f, {g["cy"]:.1f}f, {g["cr"]:.1f}f);')
cs.append('}')
cs.append('')

for nome, c in CHEFES.items():
    os.makedirs(f'{OUT}/{nome}', exist_ok=True)
    lista = [(a, quadros(c['pasta'], a)) for a in c['anims']]
    img, w, h, cols, tab, (ox, oy) = folha(lista)
    img.save(f'{OUT}/{nome}/{nome}.png')
    # caixa de acerto por fase: bbox do idle, relativa ao centro do quadro recortado
    caixas = []
    for a in c['idle']:
        x0, y0, x1, y1 = bbox_uniao(quadros(c['pasta'], a), 60)
        caixas.append((x1 - x0, y1 - y0, (x0 + x1) / 2 - ox - w / 2, (y0 + y1) / 2 - oy - h / 2))
    lac = [(a, quadros(c['pasta'], a)) for a in c['lacaio']]
    limg, lw, lh, lcols, ltab, _ = folha(lac)
    limg.save(f'{OUT}/{nome}/{nome}Lacaio.png')
    icone(lista[0][1][0]).save(f'{OUT}/{nome}/{nome}_Head_Boss.png')
    Image.open(f'{BR}/fundos/{c["fundo"]}/00.png').convert('RGB').save(f'{OUT}/{nome}/{nome}_Fundo.png')
    ss = sons(nome, c['pasta'])
    cs.append(f'public static class Folha{nome}')
    cs.append('{')
    cs.append(f'    public const int L = {w}, A = {h}, Colunas = {cols};')
    for a, (i, n) in tab.items():
        cs.append(f'    public static readonly Anim {pascal(a)} = new({i}, {n});')
    for k, (cw, ch, dx, dy) in enumerate(caixas):
        cs.append(f'    public const int CaixaL{k + 1} = {cw}, CaixaA{k + 1} = {ch}; public const float CaixaDx{k + 1} = {dx:.1f}f, CaixaDy{k + 1} = {dy:.1f}f;')
    cs.append(f'    public const int LacL = {lw}, LacA = {lh}, LacColunas = {lcols};')
    for a, (i, n) in ltab.items():
        cs.append(f'    public static readonly Anim {pascal(a)} = new({i}, {n});')
    cs.append(f'    public const string Tema = "{pascal(c["tema"])}";')
    cs.append('    public static readonly string[] Sons = { ' + ', '.join(f'"{s}"' for s in ss) + ' };')
    cs.append('}')
    cs.append('')
    print(nome, img.size, (w, h, cols), tab, 'lacaio', limg.size, 'sons', ss, 'caixas', caixas)

open(f'{OUT}/Folhas.g.cs', 'w').write('\n'.join(cs) + '\n')
print('barras', geos)
