# Prepara as texturas das estruturas do céu: peças de 64 px viram objetos de 8x8 blocos (2x, passo de 18 px),
# ícones dos itens e as texturas-base de 32 px dos blocos novos (o mod monta a folha completa no jogo).
import json, os
from PIL import Image
B = '/mnt/project-files/ruptura/arte/bruto/'
T = '/mnt/project-files/ruptura/src/Ruptura/Content/Tiles/Ceu/'; I = '/mnt/project-files/ruptura/src/Ruptura/Content/Items/Ceu/'
esc = json.load(open(B + 'estruturas/escolhas_ceu.json'))
pecas = {'Observatorio': 'ceu_observatorio', 'GaiolaDeLuz': 'ceu_gaiola', 'TearSuspenso': 'ceu_tear', 'NinhoDoArauto': 'ceu_ninho', 'EstandarteCosturado': 'ceu_estandarte'}
for nome, pasta in pecas.items():
    im = Image.open(f'{B}estruturas/{pasta}/{esc[pasta]:02d}.png').convert('RGBA')
    g = im.resize((128, 128), Image.NEAREST)
    folha = Image.new('RGBA', (8 * 18 - 2, 8 * 18 - 2), (0, 0, 0, 0))
    for cy in range(8):
        for cx in range(8):
            folha.paste(g.crop((cx * 16, cy * 16, cx * 16 + 16, cy * 16 + 16)), (cx * 18, cy * 18))
    folha.save(T + nome + '.png')
    ic = im.crop(im.getbbox()); ic.thumbnail((32, 32), Image.NEAREST); ic.save(I + nome + '.png')
for nome, k in [('NuvemCosturada', 'nuvem_costurada'), ('MarmoreCeleste', 'marmore_celeste'), ('NuvemDoVeu', 'nuvem')]:
    im = Image.open(f'{B}blocos/ceu/{esc["blocos_ceu"][k]:02d}.png').convert('RGBA').resize((32, 32), Image.NEAREST)
    im = im.crop((3, 3, 29, 29)).resize((32, 32), Image.NEAREST)   # tira o contorno e os cantos do ícone gerado
    im.save(T + nome + '_base.png')
    # folha provisória (até o mod montar a definitiva no jogo): a textura repetida em células de 16 com passo de 18
    f = Image.new('RGBA', (288, 270), (0, 0, 0, 0))
    for fy in range(15):
        for fx in range(16):
            f.paste(im.crop(((fx % 2) * 16, (fy % 2) * 16, (fx % 2) * 16 + 16, (fy % 2) * 16 + 16)), (fx * 18, fy * 18))
    f.save(T + nome + '.png')
    im.crop((8, 8, 24, 24)).save(I + nome + '.png')
# plataforma de fio dourado (Pontes de Fio): fio de 2 px com nós, folha provisória no formato de plataforma
fio = Image.new('RGBA', (16, 16), (0, 0, 0, 0)); px = fio.load()
for x in range(16):
    px[x, 1] = (240, 200, 90, 255); px[x, 2] = (176, 128, 40, 255)
    if x % 8 == 3: px[x, 0] = (255, 236, 160, 255); px[x, 3] = (140, 96, 30, 255)
f = Image.new('RGBA', (486, 18 * 1), (0, 0, 0, 0))
for fx in range(27): f.paste(fio, (fx * 18, 0))
f.save(T + 'FioDourado.png'); fio.save(I + 'FioDourado.png')
print(sorted(os.listdir(T)), sorted(os.listdir(I)))
