# 0.8.0n: folhas das animações novas dos chefes do jogo base (geradas em 07/12, arte/bruto/vanilla_anim) e os sons dos
# golpes (audio/sfx/vanilla). A arte foi feita na metade do tamanho do sprite do jogo (o Cultista no mesmo tamanho), a
# partir do quadro 0. Para o desenho novo cair em cima do do jogo, guarda para cada parte: o centro do desenho no quadro
# gerado (Ox, Oy), o desvio desse centro em relação ao centro do quadro do jogo (Dx, Dy, em pixels do jogo) e a escala.
# Escreve Content/JogoBase/Folhas/<Parte>.png, Content/JogoBase/FolhasJogoBase.g.cs e Assets/Sons/JogoBase/<pasta>/*.ogg.
# Uso: python3 jogobase_folhas.py   (cwd=/tmp)
import os, json, subprocess
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
BR = R + '/arte/bruto/vanilla_anim'
BRE = R + '/arte/bruto/eventos_anim'
VAN = R + '/arte/vanilla'
SRC = R + '/src/Ruptura'
OUT = SRC + '/Content/JogoBase'
SONS = SRC + '/Assets/Sons/JogoBase'

# quadros: None = todos; (a, b) = só de a até b; 'vaievolta' = ida até b e volta (para golpes que repetem)
# Ficam de fora: o giro do Esqueletron e do Prime (não giram, o jogo já gira pela rotação), a cabeça do Senhor da Lua
# (pedido: o Senhor da Lua fica como está) e a morte da cabeça do Golem (no jogo ela se solta, não morre).
PARTES = [
    ('Devorador', '03_devorador', 13, 1, {'cuspir': None, 'mordida': None, 'morte': None}),
    ('Cerebro', '04_cerebro', 266, 8, {'ilusao': (0, 10), 'pulso': None}),
    ('AbelhaRainha', '05_abelha_rainha', 222, 12, {'enxame': None, 'ferrao': None, 'morte': None}),
    ('Esqueletron', '06_esqueletron', 35, 2, {'grito': None, 'morte': None}),
    ('Deerclops', '07_deerclops', 668, (5, 5), {'pisotear': None, 'rugido': None, 'morte': None}),
    ('ParedeBoca', '08_parede_boca', 113, 2, {'rugido': None, 'morte': None}),
    ('ParedeOlho', '08_parede_olho', 114, 2, {'laser_carga': None}),
    ('Retinazer', '10_retinazer', 125, 6, {'laser_carga': (0, 12), 'morte': None}),
    ('Spazmatism', '10_spazmatism', 126, 6, {'chamas': ('vaievolta', 5), 'morte': None}),
    ('Destruidor', '11_destruidor', 134, 1, {'laser_carga': None, 'morte': None}),
    ('Prime', '12_prime', 127, 6, {'grito': (0, 8), 'morte': None}),
    ('Plantera', '13_plantera', 262, 8, {'espinhos': None, 'mordida': None}),
    ('GolemCabeca', '14_golem_cabeca', 246, 6, {'laser_olhos': None}),
    ('GolemCorpo', '14_golem_corpo', 245, 7, {'morte': None}),
    ('Duque', '15_duque', 370, 8, {'investida': None, 'tornado': None, 'morte': (0, 9)}),
    ('Cultista', '17_cultista', 439, 16, {'conjurar': None, 'morte': None}),
]
# chefes de evento (arte em eventos_anim, sons em audio/sfx/eventos/<pasta>); a morte da Árvore do Lamento só até o 8
# (depois vira manchas). Os Magos Negros e Ogros do nível 3 têm outro desenho no jogo: só os do nível 1 e 2 ganham a arte.
EVENTOS = [
    ('ArvoreLamento', 'arvore_lamento', 325, 10, {'galhos': None, 'morte': (0, 8)}),
    ('AboboraRei', 'abobora_rei', 327, 12, {'chamas': None, 'morte': None}),
    ('PinheiroGrito', 'pinheiro_sempre_grito', 344, 10, {'enfeites': None, 'morte': None}),
    ('RainhaGelo', 'rainha_gelo', 345, 6, {'nevasca': None, 'morte': None}),
    ('PapaiNoelNK1', 'papai_noel_nk1', 346, 9, {'metralha': None, 'morte': None}),
    ('DiscoMarciano', 'disco_marciano', 392, 4, {'raio': None, 'morte': None}),
    ('PilarVortex', 'pilar_vortex', 422, 1, {'morte': None}),
    ('PilarPoeira', 'pilar_poeira', 493, 1, {'morte': None}),
    ('PilarNebulosa', 'pilar_nebulosa', 507, 1, {'morte': None}),
    ('PilarSolar', 'pilar_solar', 517, 1, {'morte': None}),
    ('Betsy', 'betsy', 551, 11, {'sopro': None, 'morte': None}),
    ('MagoNegro', 'mago_negro', 564, (5, 9), {'conjurar': None, 'morte': None}),
    ('Ogro', 'ogro', 576, (5, 10), {'porrete': None, 'morte': None}),
]
# sons de cada parte (pasta em audio/sfx/vanilla)
PASTA_SOM = {'Devorador': '03_devorador', 'Cerebro': '04_cerebro', 'AbelhaRainha': '05_abelha_rainha', 'Esqueletron': '06_esqueletron',
             'Deerclops': '07_deerclops', 'ParedeBoca': '08_parede', 'ParedeOlho': '08_parede', 'Retinazer': '10_gemeos',
             'Spazmatism': '10_gemeos', 'Destruidor': '11_destruidor', 'Prime': '12_prime', 'Plantera': '13_plantera',
             'GolemCabeca': '14_golem', 'GolemCorpo': '14_golem', 'Duque': '15_duque', 'Cultista': '17_cultista'}


def bbox(im, lim=20):
    return im.getchannel('A').point(lambda v: 255 if v > lim else 0).getbbox()


def limpa(im, lim=24):
    a = np.array(im)
    a[a[..., 3] < lim] = 0
    return Image.fromarray(a)


def quadros(pasta, anim, sel, br=BR):
    d = f'{br}/{pasta}'
    fs = sorted(f for f in os.listdir(d) if f.startswith(anim + '_') and f[len(anim) + 1:-4].isdigit())
    ims = [limpa(Image.open(f'{d}/{f}').convert('RGBA')) for f in fs]
    if sel is None:
        return ims
    if sel[0] == 'vaievolta':
        ida = ims[:sel[1] + 1]
        return ida + ida[-2:0:-1]
    return ims[sel[0]:sel[1] + 1]


def som_de(pasta, anim, raiz='vanilla'):
    # o som do golpe tem o nome da animação; o olho da Parede usa o laser da Parede; a morte usa o som do jogo
    d = f'{R}/audio/sfx/{raiz}/{pasta}'
    if os.path.exists(f'{d}/{anim}.wav'):
        return anim
    if anim == 'laser_carga' and os.path.exists(f'{d}/laser.wav'):
        return 'laser'
    return ''


def pascal(s):
    return ''.join(p.capitalize() for p in s.split('_'))


os.makedirs(OUT + '/Folhas', exist_ok=True)
cs = ['// Gerado por tools/jogobase_folhas.py: não editar à mão.', 'using Ruptura.Content.NPCs.Chefes;', '',
      'namespace Ruptura.Content.JogoBase;', '', 'public static class FolhasJogoBase', '{']
GRUPOS = [(n, p, c, f, a, BR, PASTA_SOM[n], 'vanilla') for n, p, c, f, a in PARTES] + \
         [(n, p, c, f, a, BRE, p if os.path.isdir(f'{R}/audio/sfx/eventos/{p}') else '', 'eventos') for n, p, c, f, a in EVENTOS]
for nome, pasta, npc, frames, anims, br, psom, raiz in GRUPOS:
    v = Image.open(f'{VAN}/NPC_{npc}.png').convert('RGBA')
    if isinstance(frames, tuple):
        cw, ch = v.width // frames[0], v.height // frames[1]
    else:
        cw, ch = v.width, v.height // frames
    bb = bbox(v.crop((0, 0, cw, ch)))
    base = Image.open(f'{br}/{pasta}/base.png').convert('RGBA')
    bbb = bbox(base)
    esc = round(((bb[2] - bb[0]) / (bbb[2] - bbb[0]) + (bb[3] - bb[1]) / (bbb[3] - bbb[1])) / 2, 3)
    dx, dy = (bb[0] + bb[2]) / 2 - cw / 2, (bb[1] + bb[3]) / 2 - ch / 2
    ox, oy = (bbb[0] + bbb[2]) / 2, (bbb[1] + bbb[3]) / 2
    lista = [(a, quadros(pasta, a, s, br)) for a, s in anims.items()]
    w, h = base.size
    n = sum(len(i) for _, i in lista)
    cols = max(1, min(n, 2048 // w))
    rows = (n + cols - 1) // cols
    img = Image.new('RGBA', (cols * w, rows * h))
    idx, tab = 0, {}
    for a, ims in lista:
        tab[a] = (idx, len(ims))
        for im in ims:
            img.alpha_composite(im, (idx % cols * w, idx // cols * h))
            idx += 1
    img.save(f'{OUT}/Folhas/{nome}.png', optimize=True)
    linha = (f'    public static readonly ParteJogoBase {nome} = new("{nome}", "{psom}", {w}, {h}, {cols}, '
             f'{ox}f, {oy}f, {dx}f, {dy}f, {esc}f, {ch}')
    for a, (i, c) in tab.items():
        linha += f', ("{a}", new Anim({i}, {c}), "{som_de(psom, a, raiz) if psom else ""}")'
    cs.append(linha + ');')
    print(nome, img.size, (w, h, cols), 'esc', esc, 'desvio', (dx, dy), 'origem', (ox, oy), tab)
cs += ['}', '']
open(f'{OUT}/FolhasJogoBase.g.cs', 'w').write('\n'.join(cs))

# sons: wav -> ogg mono, como os dos chefes do mod
for raiz, pasta in sorted({('vanilla', v) for v in PASTA_SOM.values()} | {('eventos', g[6]) for g in GRUPOS if g[7] == 'eventos' and g[6]}):
    d = f'{R}/audio/sfx/{raiz}/{pasta}'
    os.makedirs(f'{SONS}/{pasta}', exist_ok=True)
    for f in sorted(os.listdir(d)):
        if f.endswith('.wav'):
            o = f'{SONS}/{pasta}/{f[:-4]}.ogg'
            if not os.path.exists(o):
                subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', f'{d}/{f}', '-ac', '1', '-c:a', 'libvorbis', '-q:a', '4', o], check=True)
    print('sons', pasta, sorted(os.listdir(f'{SONS}/{pasta}')))
