# Monta as folhas dos cinco chefes finais (V5) a partir de arte/bruto/chefes/<pasta>/anim: Estrela Devoradora, Fiandeiros,
# Juiz Sem Fio, Tecelã Sem Rosto e Primeiro Fio. Diferente da V1 a V4, um chefe pode ter mais de uma folha (as fases
# mudam de tamanho: 96, 128, 160 e 192 px), para nenhuma textura passar de ~2048 x 2300.
# Gera também lacaio, ícone da cabeça, fundos, sons e Content/NPCs/Chefes/FolhasV5.g.cs.
# Uso: python3 folhas_v5.py   (cwd=/tmp)
import os, json, subprocess
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
BR = R + '/arte/bruto'
SRC = R + '/src/Ruptura'
OUT = SRC + '/Content/NPCs/Chefes'
SONS = SRC + '/Assets/Sons/Chefes'
NOTAS = json.load(open(BR + '/chefes/notas_anim.json'))
# ajustes que as notas pedem e o formato antigo não cobria
NOTAS['16_primeiro_fio/f5_pulso'] = {'quadros': [[1, 3], [13, 16]]}

CHEFES = {
    'EstrelaDevoradora': dict(pasta='26_estrela', tema='celeste', fundos=['chefe26_estrela'],
        folhas=[['f1_idle', 'f1_engolir', 'trans_12', 'f2_idle', 'f2_poco', 'trans_23', 'f3_idle', 'f3_erupcao', 'trans_34',
                 'f4_idle', 'f4_devorar', 'morte']],
        idle=['f1_idle', 'f2_idle', 'f3_idle', 'f4_idle']),
    'Fiandeiros': dict(pasta='14_fiandeiros', tema='veu', fundos=['chefe14_fiandeiros'],
        folhas=[['irmao_idle', 'irmao_ataque', 'irmao_trans', 'irmao_furia_idle', 'irmao_furia_ataque', 'irmao_morte',
                 'irma_idle', 'irma_ataque', 'irma_trans', 'irma_furia_idle', 'irma_furia_ataque', 'irma_morte']],
        idle=['irmao_idle', 'irma_idle']),
    'JuizSemFio': dict(pasta='27_juiz', tema='veu', fundos=['chefe27_juiz'],
        folhas=[['f1_idle', 'f1_martelo', 'trans_12', 'f2_idle', 'f2_balanca', 'trans_23', 'f3_idle', 'f3_armas', 'trans_34',
                 'f4_idle', 'f4_veredito', 'morte']],
        idle=['f1_idle', 'f2_idle', 'f3_idle', 'f4_idle']),
    'TeceloaSemRosto': dict(pasta='15_tecela', tema='veu', fundos=['chefe15_tecela_a', 'chefe15_tecela_b'],
        folhas=[['f1_idle', 'f1_agulhas', 'f1_ecos', 'f1_desfazer', 'trans_12', 'f2_idle', 'f2_estocada', 'f2_puxar', 'trans_23',
                 'f3_idle', 'f3_bordado', 'f3_apagar'],
                ['trans_34', 'f4_idle', 'f4_refazer', 'f4_final', 'morte']],
        idle=['f1_idle', 'f2_idle', 'f3_idle', 'f4_idle']),
    'PrimeiroFio': dict(pasta='16_primeiro_fio', tema='veu', fundos=['chefe16_fio_a', 'chefe16_fio_b'],
        folhas=[['f1_idle', 'f1_corte'],
                ['trans_12', 'f2_idle', 'f2_laco', 'f2_explosao', 'f5_idle', 'f5_pulso', 'f5_refazer', 'morte'],
                ['trans_23', 'f3_idle', 'f3_trama'],
                ['trans_34', 'f4_idle', 'f4_tecer', 'f4_inverter', 'trans_45']],
        idle=['f1_idle', 'f2_idle', 'f3_idle', 'f4_idle', 'f5_idle']),
}


def pascal(s):
    return ''.join(p.capitalize() for p in s.split('_'))


def quadros(pasta, anim):
    d = f'{BR}/chefes/{pasta}/anim'
    fs = sorted(f for f in os.listdir(d) if f.startswith(anim + '_') and f[len(anim) + 1:-4].isdigit())
    ims = [Image.open(f'{d}/{f}').convert('RGBA') for f in fs]
    q = NOTAS.get(f'{pasta}/{anim}', {}).get('quadros')
    if q:
        faixas = q if isinstance(q[0], list) else [q]
        keep = [i for a, b in faixas for i in range(a, b + 1) if i < len(ims)]
        ims = [ims[i] for i in keep]
    return ims


def limpa(im, lim=24):
    # tira os pixels quase transparentes (sujeira da geração) e deixa a borda dura, como o resto da arte
    a = np.array(im)
    a[a[..., 3] < lim] = 0
    return Image.fromarray(a)


def bbox_uniao(ims, lim=20):
    U = None
    for im in ims:
        bb = im.getchannel('A').point(lambda v: 255 if v > lim else 0).getbbox()
        if bb:
            U = bb if U is None else (min(U[0], bb[0]), min(U[1], bb[1]), max(U[2], bb[2]), max(U[3], bb[3]))
    return U


def centrar(ims):
    W = max(i.width for i in ims); H = max(i.height for i in ims)
    out = []
    for im in ims:
        if im.size != (W, H):
            c = Image.new('RGBA', (W, H))
            c.alpha_composite(im, ((W - im.width) // 2, (H - im.height) // 2))
            im = c
        out.append(im)
    return out


def folha(lista, limite=2048, pad=2):
    todos = centrar([im for _, ims in lista for im in ims])
    x0, y0, x1, y1 = bbox_uniao(todos)
    W0, H0 = todos[0].size
    # recorte simétrico em volta do centro do quadro: o centro do desenho continua sendo o centro do chefe
    mx = max(W0 / 2 - x0, x1 - W0 / 2) + pad; my = max(H0 / 2 - y0, y1 - H0 / 2) + pad
    x0, x1 = int(max(0, W0 / 2 - mx)), int(min(W0, W0 / 2 + mx))
    y0, y1 = int(max(0, H0 / 2 - my)), int(min(H0, H0 / 2 + my))
    w, h = x1 - x0, y1 - y0
    cols = max(1, min(len(todos), limite // w))
    rows = (len(todos) + cols - 1) // cols
    img = Image.new('RGBA', (cols * w, rows * h))
    idx, tab = 0, {}
    for nome, ims in lista:
        tab[nome] = (idx, len(ims))
        for _ in ims:
            img.alpha_composite(todos[idx].crop((x0, y0, x1, y1)), (idx % cols * w, idx // cols * h))
            idx += 1
    return img, w, h, cols, tab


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


def especiais(nome, anim, ims, c):
    # Primeiro Fio, 3 -> 4: o fim da transição sai azulado; os 3 últimos quadros se misturam com o tear da fase 4
    if nome == 'PrimeiroFio' and anim == 'trans_34':
        alvo = quadros(c['pasta'], 'f4_idle')[0]
        for k, mix in zip((-3, -2, -1), (0.35, 0.65, 0.9)):
            a, b = centrar([ims[k], alvo])
            ims[k] = Image.blend(a, b, mix)
    # Primeiro Fio, morte: depois dos quadros bons o novelo encolhe até uma faísca
    if nome == 'PrimeiroFio' and anim == 'morte':
        base = ims[-1]
        for s in (0.8, 0.6, 0.42, 0.28, 0.16, 0.08):
            w = max(2, int(base.width * s)); p = base.resize((w, w), Image.NEAREST)
            arr = np.array(p).astype(float); arr[..., :3] = arr[..., :3] * s + 255 * (1 - s); p = Image.fromarray(arr.astype('uint8'))
            q = Image.new('RGBA', base.size); q.alpha_composite(p, ((base.width - w) // 2, (base.height - w) // 2))
            ims.append(q)
    return ims


cs = ['// Gerado por tools/folhas_v5.py: não editar à mão.', 'namespace Ruptura.Content.NPCs.Chefes;', '']
for nome, c in CHEFES.items():
    os.makedirs(f'{OUT}/{nome}', exist_ok=True)
    cs.append(f'public static class Folha{nome}')
    cs.append('{')
    primeira = None
    for k, anims in enumerate(c['folhas']):
        lista = [(a, especiais(nome, a, [limpa(i) for i in quadros(c['pasta'], a)], c)) for a in anims]
        img, w, h, cols, tab = folha(lista)
        suf = '' if k == 0 else str(k + 1)
        img.save(f'{OUT}/{nome}/{nome}{suf}.png')
        if primeira is None:
            primeira = lista[0][1][0]
        cs.append(f'    public const int L{suf} = {w}, A{suf} = {h}, Colunas{suf} = {cols};')
        for a, (i, n) in tab.items():
            cs.append(f'    public static readonly Anim {pascal(a)} = new({i}, {n});')
        print(nome, k, img.size, (w, h, cols), tab)
    for k, a in enumerate(c['idle']):
        ims = quadros(c['pasta'], a)
        x0, y0, x1, y1 = bbox_uniao(ims, 60)
        cs.append(f'    public const int CaixaL{k + 1} = {x1 - x0}, CaixaA{k + 1} = {y1 - y0};')
    lac = [(a, [limpa(i) for i in quadros(c['pasta'], a)]) for a in ('lacaio_mover', 'lacaio_atacar')]
    limg, lw, lh, lcols, ltab = folha(lac)
    limg.save(f'{OUT}/{nome}/{nome}Lacaio.png')
    cs.append(f'    public const int LacL = {lw}, LacA = {lh}, LacColunas = {lcols};')
    for a, (i, n) in ltab.items():
        cs.append(f'    public static readonly Anim {pascal(a)} = new({i}, {n});')
    icone(primeira).save(f'{OUT}/{nome}/{nome}_Head_Boss.png')
    for k, f in enumerate(c['fundos']):
        Image.open(f'{BR}/fundos/{f}/00.png').convert('RGB').save(f'{OUT}/{nome}/{nome}_Fundo{"" if k == 0 else "B"}.png')
    ss = sons(nome, c['pasta'])
    cs.append('    public static readonly string[] Sons = { ' + ', '.join(f'"{s}"' for s in ss) + ' };')
    cs.append('}')
    cs.append('')
    print(nome, 'lacaio', limg.size, 'sons', ss)

open(f'{OUT}/FolhasV5.g.cs', 'w').write('\n'.join(cs) + '\n')
