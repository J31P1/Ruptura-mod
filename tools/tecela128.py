# 0.8.0n: a Tecelã Sem Rosto redesenhada em 128 px (pedido do João: o desenho da fase 4 passava do quadro de 192 px).
# Monta as duas folhas a partir de arte/bruto/chefes/15_tecela_128/anim com quadros fixos de 128 x 128 (sem recorte,
# nada encosta na borda), refaz o ícone da cabeça e troca só o bloco FolhaTeceloaSemRosto em FolhasV5.g.cs.
# O lacaio, os fundos e os sons continuam os mesmos. Uso: python3 tecela128.py   (cwd=/tmp)
import os, re
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
D = R + '/arte/bruto/chefes/15_tecela_128/anim'
OUT = R + '/src/Ruptura/Content/NPCs/Chefes'
Q, COLS = 128, 16

FOLHAS = [['f1_idle', 'f1_agulhas', 'f1_ecos', 'f1_desfazer', 'trans_12', 'f2_idle', 'f2_estocada', 'f2_puxar', 'trans_23',
           'f3_idle', 'f3_bordado', 'f3_apagar'],
          ['trans_34', 'f4_idle', 'f4_refazer', 'f4_final', 'morte']]
IDLE = ['f1_idle', 'f2_idle', 'f3_idle', 'f4_idle']


def limpa(im, lim=24):
    a = np.array(im)
    a[a[..., 3] < lim] = 0
    return Image.fromarray(a)


def quadros(anim):
    fs = sorted(f for f in os.listdir(D) if f.startswith(anim + '_') and f[len(anim) + 1:-4].isdigit())
    ims = [limpa(Image.open(f'{D}/{f}').convert('RGBA')) for f in fs]
    assert all(i.size == (Q, Q) for i in ims), anim
    return ims


def vai_e_volta(ims, ate):
    # as animações de golpe repetem em laço: ir até o meio e voltar evita o salto do último quadro para o primeiro
    ida = ims[:ate + 1]
    return ida + ida[-2:0:-1]


def desfaz(base, passos=(0.82, 0.62, 0.44, 0.28, 0.15, 0.06)):
    # morte: depois dos quadros gerados ela some aos poucos, puxando para o dourado
    out = []
    for s in passos:
        a = np.array(base).astype(float)
        a[..., 0] = a[..., 0] * s + 255 * (1 - s)
        a[..., 1] = a[..., 1] * s + 214 * (1 - s)
        a[..., 2] = a[..., 2] * s + 120 * (1 - s)
        a[..., 3] = np.where(a[..., 3] * s < 24, 0, a[..., 3] * s)
        out.append(Image.fromarray(a.astype('uint8')))
    return out


def ajusta(anim, ims):
    if anim == 'f4_idle':
        ims = ims[:7] + ims[8:]          # o quadro 7 sai num clarão branco
    elif anim == 'f1_ecos':
        ims = vai_e_volta(ims, 14)       # os dois últimos ficam brancos demais
    elif anim == 'f3_apagar':
        ims = vai_e_volta(ims, 10)       # some até a metade e volta
    elif anim == 'f4_refazer':
        ims = vai_e_volta(ims, 16)       # o brilho cresce e diminui
    elif anim == 'morte':
        ims = ims + desfaz(ims[-1])
    return ims


def bbox_uniao(ims, lim=20):
    U = None
    for im in ims:
        bb = im.getchannel('A').point(lambda v: 255 if v > lim else 0).getbbox()
        if bb:
            U = bb if U is None else (min(U[0], bb[0]), min(U[1], bb[1]), max(U[2], bb[2]), max(U[3], bb[3]))
    return U


def icone(im, lado=44):
    c = im.crop(bbox_uniao([im]))
    k = lado / max(c.size)
    if k < 1:
        c = c.resize((max(1, round(c.width * k)), max(1, round(c.height * k))), Image.LANCZOS)
        a = np.array(c); a[..., 3] = np.where(a[..., 3] > 110, 255, 0); c = Image.fromarray(a)
    return c


def pascal(s):
    return ''.join(p.capitalize() for p in s.split('_'))


linhas = ['public static class FolhaTeceloaSemRosto', '{']
for k, anims in enumerate(FOLHAS):
    lista = [(a, ajusta(a, quadros(a))) for a in anims]
    n = sum(len(ims) for _, ims in lista)
    rows = (n + COLS - 1) // COLS
    img = Image.new('RGBA', (COLS * Q, rows * Q))
    idx, tab = 0, {}
    for nome, ims in lista:
        tab[nome] = (idx, len(ims))
        for im in ims:
            bb = bbox_uniao([im])
            assert bb is None or (bb[0] > 0 and bb[1] > 0 and bb[2] < Q and bb[3] < Q), (nome, bb)
            img.alpha_composite(im, (idx % COLS * Q, idx // COLS * Q))
            idx += 1
    suf = '' if k == 0 else str(k + 1)
    img.save(f'{OUT}/TeceloaSemRosto/TeceloaSemRosto{suf}.png')
    linhas.append(f'    public const int L{suf} = {Q}, A{suf} = {Q}, Colunas{suf} = {COLS};')
    for a, (i, c) in tab.items():
        linhas.append(f'    public static readonly Anim {pascal(a)} = new({i}, {c});')
    print('folha', k + 1, img.size, tab)
for k, a in enumerate(IDLE):
    x0, y0, x1, y1 = bbox_uniao(ajusta(a, quadros(a)), 60)
    linhas.append(f'    public const int CaixaL{k + 1} = {x1 - x0}, CaixaA{k + 1} = {y1 - y0};')
icone(quadros('f1_idle')[0]).save(f'{OUT}/TeceloaSemRosto/TeceloaSemRosto_Head_Boss.png')

# o lacaio e os sons ficam como estavam: copia as linhas deles do bloco antigo
g = open(f'{OUT}/FolhasV5.g.cs').read()
m = re.search(r'public static class FolhaTeceloaSemRosto\n\{\n(.*?)\n\}\n', g, re.S)
velho = m.group(1).split('\n')
linhas += [l for l in velho if re.match(r'\s+public (const int Lac|static readonly Anim Lacaio|static readonly string\[\] Sons)', l)]
linhas.append('}')
novo = g[:m.start()] + '\n'.join(linhas) + '\n' + g[m.end():]
open(f'{OUT}/FolhasV5.g.cs', 'w').write(novo)
print('\n'.join(linhas))
