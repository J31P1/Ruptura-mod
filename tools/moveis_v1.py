# Blocos e móveis da V1 a partir dos ícones do catálogo (sem gerar nada novo).
# Blocos: textura-base de 32 px (2x2 recortes de 16 px da face do ícone), bordas e folha provisória, como os blocos do céu.
# Móveis: o ícone de 32 px vira um objeto de 2x2 blocos (folha de 34x34 com o passo de 18 px) e o ícone do item.
# Gera Content/Tiles/Moveis/*.png e Content/Tiles/Moveis/Moveis.g.cs. Uso: python3 moveis_v1.py (cwd=/tmp)
import os
import numpy as np
from PIL import Image

R = '/mnt/project-files/ruptura'
B = R + '/arte/bruto/itens/'
T = R + '/src/Ruptura/Content/Tiles/Moveis/'
os.makedirs(T, exist_ok=True)

# id, lote, ícone, origem (enum Origem), tipo, recorte da face (só blocos), cor no mapa, luz (r, g, b), poeira, nome pt, nome en
O = {'Coro': 'CoroDeQuartzo', 'Ferro': 'Ferromandibula', 'Geodo': 'GeodoUivante', 'Mae': 'MaeDasMaresParadas',
     'Pantano': 'PantanoDeFerrugem', 'Sonho': 'SonhoAfogado'}
ROSA, VIOLETA, CIANO, LARANJA, AZUL = (0.9, 0.5, 0.8), (0.6, 0.4, 1.0), (0.4, 0.9, 1.0), (1.0, 0.6, 0.3), (0.4, 0.6, 1.0)
ITENS = [
    # blocos
    ('I0109', 'L003', 48, 'Coro', 'Bloco', (8, 8), (220, 120, 170), None, 'PinkCrystalShard', 'Tijolo de Quartzo Rosa', 'Pink Quartz Brick'),
    ('I0227', 'L006', 3, 'Ferro', 'Bloco', (8, 9, 'm'), (120, 116, 112), None, 'Iron', 'Placas de Sucata', 'Scrap Plating'),
    ('I0382', 'L011', 12, 'Geodo', 'Bloco', (7, 13, 'm'), (120, 112, 132), None, 'Stone', 'Pedra do Geodo', 'Geode Stone'),
    ('I0384', 'L011', 13, 'Geodo', 'Bloco', (8, 13, 'm'), (170, 220, 240), None, 'IceTorch', 'Cristal Uivante', 'Howling Crystal'),
    ('I0386', 'L011', 14, 'Geodo', 'Bloco', (8, 9), (140, 80, 200), None, 'PurpleCrystalShard', 'Tijolo Ametista', 'Amethyst Brick'),
    ('I0388', 'L011', 15, 'Geodo', 'Bloco', (8, 8), (60, 40, 80), None, 'PurpleCrystalShard', 'Geodo Bruto', 'Raw Geode'),
    ('I0485', 'L014', 56, 'Mae', 'Bloco', (5, 14, 'm'), (90, 200, 220), None, 'IceTorch', 'Tijolo da Maré', 'Tide Brick'),
    ('I0487', 'L014', 57, 'Mae', 'Bloco', (8, 12), (70, 170, 200), None, 'IceTorch', 'Bloco Ornado da Maré', 'Ornate Tide Block'),
    ('I0641', 'L019', 61, 'Pantano', 'Bloco', (9, 12), (140, 90, 60), None, 'Mud', 'Tijolo Musgoso', 'Mossy Brick'),
    ('I0643', 'L019', 62, 'Pantano', 'Bloco', (11, 16, 'm'), (110, 90, 60), None, 'Iron', 'Monte de Sucata', 'Scrap Heap'),
    ('I0788', 'L024', 48, 'Sonho', 'Bloco', (8, 9), (50, 90, 130), None, 'BlueTorch', 'Tijolo Afogado', 'Drowned Brick'),
    ('I0790', 'L024', 49, 'Sonho', 'Bloco', (8, 13, 'm'), (210, 220, 230), None, 'Marble', 'Mármore Afogado', 'Drowned Marble'),
    # luzes (no chão) e lustres (no teto)
    ('I0112', 'L003', 37, 'Coro', 'Luz', None, (230, 130, 190), ROSA, 'PinkTorch', 'Gaiola de Luz Rosa', 'Pink Light Cage'),
    ('I0113', 'L003', 38, 'Coro', 'LuzTeto', None, (230, 130, 190), ROSA, 'PinkTorch', 'Lustre de Sinos', 'Chime Chandelier'),
    ('I0114', 'L003', 49, 'Coro', 'Luz', None, (230, 130, 190), ROSA, 'PinkTorch', 'Lanterna de Quartzo', 'Quartz Lantern'),
    ('I0385', 'L011', 54, 'Geodo', 'LuzTeto', None, (160, 100, 230), VIOLETA, 'PurpleTorch', 'Lustre Ametista', 'Amethyst Chandelier'),
    ('I0387', 'L011', 56, 'Geodo', 'Luz', None, (160, 100, 230), VIOLETA, 'PurpleTorch', 'Lanterna do Geodo', 'Geode Lantern'),
    ('I0488', 'L014', 59, 'Mae', 'Luz', None, (110, 220, 230), CIANO, 'IceTorch', 'Lanterna da Maré', 'Tide Lantern'),
    ('I0489', 'L014', 60, 'Mae', 'Luz', None, (110, 220, 230), CIANO, 'IceTorch', 'Lampião da Maré', 'Tide Lamp'),
    ('I0792', 'L024', 52, 'Sonho', 'Luz', None, (90, 130, 200), AZUL, 'BlueTorch', 'Poste do Sino', 'Bell Post'),
    ('I0794', 'L024', 54, 'Sonho', 'Luz', None, (90, 130, 200), AZUL, 'BlueTorch', 'Lanterna Afogada', 'Drowned Lantern'),
    # enfeites
    ('I0110', 'L003', 33, 'Coro', 'Enfeite', None, (220, 140, 180), None, 'PinkCrystalShard', 'Harpa do Coro', 'Choir Harp'),
    ('I0111', 'L003', 34, 'Coro', 'Enfeite', None, (220, 140, 180), None, 'PinkCrystalShard', 'Harpa Afinada', 'Tuned Harp'),
    ('I0228', 'L006', 37, 'Ferro', 'Enfeite', None, (100, 90, 80), None, 'Iron', 'Cela de Sucata', 'Scrap Cell'),
    ('I0229', 'L006', 57, 'Ferro', 'Enfeite', None, (110, 90, 80), None, 'Iron', 'Cofre Enferrujado', 'Rusty Safe'),
    ('I0230', 'L006', 63, 'Ferro', 'Enfeite', None, (120, 90, 60), None, 'Iron', 'Cadeado Gigante', 'Giant Padlock'),
    ('I0389', 'L011', 57, 'Geodo', 'Enfeite', None, (180, 200, 220), None, 'Stone', 'Gárgula Uivante', 'Howling Gargoyle'),
    ('I0490', 'L014', 63, 'Mae', 'Enfeite', None, (120, 210, 220), None, 'IceTorch', 'Vaso das Marés', 'Tide Vase'),
    ('I0642', 'L019', 48, 'Pantano', 'Enfeite', None, (110, 90, 70), None, 'Iron', 'Canhão Enferrujado', 'Rusty Cannon'),
    ('I0644', 'L019', 49, 'Pantano', 'Enfeite', None, (130, 90, 60), None, 'Iron', 'Gaiola de Ferrugem', 'Rust Cage'),
    ('I0645', 'L019', 50, 'Pantano', 'Enfeite', None, (110, 120, 60), None, 'Grass', 'Gaiola Musgosa', 'Mossy Cage'),
    ('I0793', 'L024', 53, 'Sonho', 'EnfeiteTeto', None, (90, 150, 220), None, 'BlueTorch', 'Sino Afogado', 'Drowned Bell'),
    ('I0795', 'L024', 55, 'Sonho', 'Enfeite', None, (130, 200, 230), None, 'BlueTorch', 'Espelho do Sonho', 'Dream Mirror'),
    # estações, cadeira e mesa
    ('I0391', 'L011', 60, 'Geodo', 'Forno', None, (120, 110, 130), LARANJA, 'Stone', 'Forno do Geodo', 'Geode Furnace'),
    ('I0646', 'L019', 57, 'Pantano', 'Bigorna', None, (90, 80, 80), None, 'Iron', 'Bigorna do Pântano', 'Swamp Anvil'),
    ('I0647', 'L019', 58, 'Pantano', 'Bigorna', None, (90, 80, 80), None, 'Iron', 'Bigorna Pesada', 'Heavy Anvil'),
    ('I0789', 'L024', 51, 'Sonho', 'Cadeira', None, (80, 160, 200), None, 'BlueTorch', 'Cadeira Afogada', 'Drowned Chair'),
    ('I0791', 'L024', 50, 'Sonho', 'Mesa', None, (80, 160, 200), None, 'BlueTorch', 'Mesa Afogada', 'Drowned Table'),
]


def icone(lote, i):
    return Image.open(f'{B}{lote}/{i:02d}.png').convert('RGBA').resize((32, 32), Image.NEAREST)


def bordas(base, destino):
    a = np.array(base).astype(np.float32)
    rgb = a[..., :3].reshape(-1, 3); lum = rgb @ [0.3, 0.59, 0.11]
    escuro = rgb[lum <= np.percentile(lum, 8)].mean(0) * 0.6
    claro = rgb[lum >= np.percentile(lum, 92)].mean(0)
    out = np.zeros((16, 64, 4), np.float32)

    def lado(k, linhas):
        for d, cor, al in linhas:
            if k == 0: out[d, 0:16] = [*cor, al]
            if k == 1: out[15 - d, 16:32] = [*cor, al]
            if k == 2: out[:, 32 + d] = [*cor, al]
            if k == 3: out[:, 48 + 15 - d] = [*cor, al]
    preto = [0, 0, 0]
    lado(0, [(0, escuro, 255), (1, claro, 150), (2, preto, 30)])
    lado(1, [(0, escuro, 255), (1, preto, 90), (2, preto, 45)])
    lado(2, [(0, escuro, 255), (1, preto, 60)])
    lado(3, [(0, escuro, 255), (1, preto, 70)])
    Image.fromarray(out.clip(0, 255).astype(np.uint8)).save(destino)


cs = ['// Gerado por tools/moveis_v1.py: não editar à mão.', 'using Microsoft.Xna.Framework;', 'using Microsoft.Xna.Framework.Graphics;', 'using Ruptura.Content.Gerados;', 'using Terraria.ID;', '',
      'namespace Ruptura.Content.Tiles.Moveis;', '', 'public static partial class DadosMoveis', '{', '    public static readonly DefMovel[] Todos =', '    {']
nomes = {}
for (id_, lote, ic, ori, tipo, rec, mapa, luz, poeira, pt, en) in ITENS:
    im = icone(lote, ic)
    if tipo == 'Bloco':
        x, y = rec[0], rec[1]
        if len(rec) > 2:   # cubo: amostra de 8 px da face, espelhada em 2x2 (sem emenda)
            s8 = im.crop((x, y, x + 8, y + 8))
            c = Image.new('RGBA', (16, 16))
            c.paste(s8, (0, 0)); c.paste(s8.transpose(Image.FLIP_LEFT_RIGHT), (8, 0))
            c.paste(s8.transpose(Image.FLIP_TOP_BOTTOM), (0, 8)); c.paste(s8.transpose(Image.ROTATE_180), (8, 8))
        else:
            c = im.crop((x, y, x + 16, y + 16))
        a = np.array(c); a[..., 3] = 255; c = Image.fromarray(a)   # face do bloco: sem buracos
        base = Image.new('RGBA', (32, 32))
        for k in range(4):
            base.paste(c, ((k % 2) * 16, (k // 2) * 16))
        base.save(f'{T}{id_}_base.png')
        bordas(base, f'{T}{id_}_bordas.png')
        f = Image.new('RGBA', (288, 270), (0, 0, 0, 0))
        for fy in range(15):
            for fx in range(16):
                f.paste(c, (fx * 18, fy * 18))
        f.save(f'{T}{id_}.png')
        item = c.copy()
    else:
        folha = Image.new('RGBA', (34, 34), (0, 0, 0, 0))
        for k in range(4):
            cx, cy = k % 2, k // 2
            folha.paste(im.crop((cx * 16, cy * 16, cx * 16 + 16, cy * 16 + 16)), (cx * 18, cy * 18))
        folha.save(f'{T}{id_}.png')
        item = im.crop(im.getbbox())
    item.save(f'{T}{id_}_Item.png')
    lz = f'new Vector3({luz[0]}f, {luz[1]}f, {luz[2]}f)' if luz else 'Vector3.Zero'
    cs.append(f'        new("{id_}", Origem.{O[ori]}, TipoMovel.{tipo}, new Color({mapa[0]}, {mapa[1]}, {mapa[2]}), {lz}, DustID.{poeira}),')
    nomes[id_] = (pt, en, tipo, ori)
cs += ['    };', '}', '']
open(T + 'Moveis.g.cs', 'w').write('\n'.join(cs))

# textos (entram no hjson principal por um script à parte)
import json
json.dump(nomes, open('/tmp/moveis_nomes.json', 'w'), ensure_ascii=False, indent=1)
print(len(ITENS), 'itens;', sorted(os.listdir(T))[:6])
